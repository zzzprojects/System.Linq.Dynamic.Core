using System.Collections.Generic;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Exceptions;
using System.Linq.Dynamic.Core.Parser;
using System.Linq.Dynamic.Core.Tests.Entities;
using System.Linq.Dynamic.Core.Tests.Helpers.Models;
using System.Linq.Expressions;
using CultureAwareTesting.xUnit;
using FluentAssertions;
using Moq;
using Xunit;

namespace System.Linq.Dynamic.Core.Tests.Parser;

public partial class ExpressionParserTests
{
    private readonly Mock<IDynamicLinqCustomTypeProvider> _dynamicTypeProviderMock;

    private readonly ParsingConfig _parsingConfig;

    [Flags]
    public enum ExampleFlags
    {
        None = 0,
        A = 1,
        B = 2,
        C = 4,
        D = 8,
    };

    public class MyView
    {
        public Dictionary<string, string>? Properties { get; set; }
    }

    public ExpressionParserTests()
    {
        _dynamicTypeProviderMock = new Mock<IDynamicLinqCustomTypeProvider>();
        _dynamicTypeProviderMock.Setup(dt => dt.GetCustomTypes()).Returns([typeof(Company), typeof(MainCompany)]);
        _dynamicTypeProviderMock.Setup(dt => dt.ResolveType(typeof(Company).FullName!)).Returns(typeof(Company));
        _dynamicTypeProviderMock.Setup(dt => dt.ResolveType(typeof(MainCompany).FullName!)).Returns(typeof(MainCompany));
        _dynamicTypeProviderMock.Setup(dt => dt.ResolveTypeBySimpleName("Company")).Returns(typeof(Company));
        _dynamicTypeProviderMock.Setup(dt => dt.ResolveTypeBySimpleName("MainCompany")).Returns(typeof(MainCompany));

        _parsingConfig = new ParsingConfig
        {
            CustomTypeProvider = _dynamicTypeProviderMock.Object
        };
    }

    private class NullableBitwiseItem
    {
        public bool? NullableBool { get; set; }

        public byte? NullableByte { get; set; }

        public int? NullableInt { get; set; }

        public long? NullableLong { get; set; }

        public ExampleFlags? NullableFlags { get; set; }

        public int Int { get; set; }
    }

    public static TheoryData<string, object?, object?> BitwiseOperatorOnNullableData => new()
    {
        { "NullableInt & 1", 1, null },
        { "1 & NullableInt", 1, null },
        { "NullableInt | 8", 11, null },
        { "NullableInt | Int", 7, null },
        { "NullableByte | Int", 7, null },
        { "NullableBool & true", true, null },
        { "NullableFlags & 1", 1, null },

        // Nullable long should not be converted to an int
        { "NullableLong | 1", 0x100000003L, null },
        { "Int | NullableLong", 0x100000006L, null },
        { "NullableLong & 0x100000000", 0x100000000L, null }
    };

    [Theory]
    [MemberData(nameof(BitwiseOperatorOnNullableData))]
    public void Parse_BitwiseOperator_On_Nullable(string expression, object? expected, object? expectedWhenNull)
    {
        // Arrange
        var items = new[]
        {
            new NullableBitwiseItem { NullableBool = true, NullableByte = 3, NullableInt = 3, NullableLong = 0x100000002L, NullableFlags = ExampleFlags.A | ExampleFlags.B, Int = 4 },
            new NullableBitwiseItem { Int = 4 }
        };

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(NullableBitwiseItem), null, expression);
        var results = items.Select(item => lambda.Compile().DynamicInvoke(item)).ToArray();

        // Assert
        results.Should().Equal(expected, expectedWhenNull);
    }

    [Fact]
    public void Parse_BitwiseOperator_On_NullableV2()
    {
        // Arrange
        var items = new[]
        {
            new NullableBitwiseItem { NullableInt = 5, NullableFlags = ExampleFlags.A | ExampleFlags.C },
            new NullableBitwiseItem { NullableInt = 2, NullableFlags = ExampleFlags.B },
            new NullableBitwiseItem()
        }.AsQueryable();

        // Act
        var result1 = items.Where("(NullableInt & 4) == 4").ToArray();
        var result2 = items.Where("(NullableFlags & @0) == @0", ExampleFlags.C).ToArray();

        // Assert
        result1.Should().Equal(items.Where(x => (x.NullableInt & 4) == 4));
        result2.Should().Equal(items.Where(x => (x.NullableFlags & ExampleFlags.C) == ExampleFlags.C));
    }

    [CulturedTheory("en-US")]
    [InlineData(typeof(int?), "it > 2.5", true, false)]
    [InlineData(typeof(int?), "2.5 < it", true, false)]
    [InlineData(typeof(int?), "it == 3.0", true, false)]
    [InlineData(typeof(int?), "it * 1.5", 4.5, null)]
    [InlineData(typeof(int?), "1.5 - it", -1.5, null)]
    [InlineData(typeof(byte?), "it + 0.5", 3.5, null)]
    [InlineData(typeof(uint?), "it + 0.5", 3.5, null)]
    [InlineData(typeof(long?), "it / 2.0", 1.5, null)]
    public void Parse_NullableInteger_And_RealLiteral(Type type, string expression, object expected, object? expectedWhenNull)
    {
        // Arrange
        var value = Convert.ChangeType(3, Nullable.GetUnderlyingType(type)!);

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(type, null, expression).Compile();
        var result = lambda.DynamicInvoke(value);
        var resultWhenNull = lambda.DynamicInvoke([null]);

        // Assert
        result.Should().Be(expected);
        resultWhenNull.Should().Be(expectedWhenNull);
    }

    [CulturedFact("en-US")]
    public void Parse_NullableInteger_And_Double()
    {
        // Arrange
        var items = new int?[] { 4, 5, null }.AsQueryable();

        // Act
        var result1 = items.Where("it >= 4.5").ToArray();
        var result2 = items.Where("it >= @0", 4.5).ToArray();

        // Assert
        result1.Should().Equal(5);
        result2.Should().Equal(5);
    }

    [Fact]
    public void Parse_BitwiseOperatorOr_On_2EnumFlags()
    {
        // Arrange
        var expression = "@0 | @1";
#if NET48
        var expected = "Convert((Convert(A) | Convert(B)))";
#else
        var expected = "Convert((Convert(A, Int32) | Convert(B, Int32)), ExampleFlags)";
#endif
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, [ExampleFlags.A, ExampleFlags.B], null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(expected);

        // Arrange
        var query = new[] { 0 }.AsQueryable();

        // Act
        var result = query.Select(expression, ExampleFlags.A, ExampleFlags.B).First();

        // Assert
        Assert.IsType<ExampleFlags>(result);
        Assert.Equal(ExampleFlags.A | ExampleFlags.B, result);
    }

    [Fact]
    public void Parse_BitwiseOperatorAnd_On_2EnumFlags()
    {
        // Arrange
        var expression = "@0 & @1";
#if NET48
        var expected = "Convert((Convert(A) & Convert(B)))";
#else
        var expected = "Convert((Convert(A, Int32) & Convert(B, Int32)), ExampleFlags)";
#endif
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, [ExampleFlags.A, ExampleFlags.B], null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(expected);

        // Arrange
        var query = new[] { 0 }.AsQueryable();

        // Act
        var result = query.Select(expression, ExampleFlags.A, ExampleFlags.B).First();

        // Assert
        Assert.IsType<ExampleFlags>(result);
        Assert.Equal(ExampleFlags.A & ExampleFlags.B, result);
    }

    [Fact]
    public void Parse_BitwiseOperatorOr_On_3EnumFlags()
    {
        // Arrange
        var expression = "@0 | @1 | @2";
#if NET48
        var expected = "Convert(((Convert(A) | Convert(B)) | Convert(C)))";
#else
        var expected = "Convert(((Convert(A, Int32) | Convert(B, Int32)) | Convert(C, Int32)), ExampleFlags)";
#endif
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, [ExampleFlags.A, ExampleFlags.B, ExampleFlags.C], null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(expected);

        // Arrange
        var query = new[] { 0 }.AsQueryable();

        // Act
        var result = query.Select(expression, ExampleFlags.A, ExampleFlags.B, ExampleFlags.C).First();

        // Assert
        Assert.IsType<ExampleFlags>(result);
        Assert.Equal(ExampleFlags.A | ExampleFlags.B | ExampleFlags.C, result);
    }

    [Fact]
    public void Parse_BitwiseOperatorAnd_On_3EnumFlags()
    {
        // Arrange
        var expression = "@0 & @1 & @2";
#if NET48
        var expected = "Convert(((Convert(A) & Convert(B)) & Convert(C)))";
#else
        var expected = "Convert(((Convert(A, Int32) & Convert(B, Int32)) & Convert(C, Int32)), ExampleFlags)";
#endif
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, [ExampleFlags.A, ExampleFlags.B, ExampleFlags.C], null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(expected);

        // Arrange
        var query = new[] { 0 }.AsQueryable();

        // Act
        var result = query.Select(expression, ExampleFlags.A, ExampleFlags.B, ExampleFlags.C).First();

        // Assert
        Assert.IsType<ExampleFlags>(result);
        Assert.Equal(ExampleFlags.A & ExampleFlags.B & ExampleFlags.C, result);
    }

    [Fact]
    public void Parse_ParseBinaryInteger()
    {
        // Arrange
        var expression = "0b1100000011101";
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be("6173");
    }

    [Fact]
    public void Parse_ParseHexadecimalInteger()
    {
        // Arrange
        var expression = "0xFF";
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be("255");
    }

    [Theory]
    [InlineData("it == 1", "(x == 1)")]
    [InlineData("it eq 1", "(x == 1)")]
    [InlineData("it equal 1", "(x == 1)")]
    [InlineData("it != 1", "(x != 1)")]
    [InlineData("it ne 1", "(x != 1)")]
    [InlineData("it neq 1", "(x != 1)")]
    [InlineData("it notequal 1", "(x != 1)")]
    [InlineData("it lt 1", "(x < 1)")]
    [InlineData("it LessThan 1", "(x < 1)")]
    [InlineData("it le 1", "(x <= 1)")]
    [InlineData("it LessThanEqual 1", "(x <= 1)")]
    [InlineData("it gt 1", "(x > 1)")]
    [InlineData("it GreaterThan 1", "(x > 1)")]
    [InlineData("it ge 1", "(x >= 1)")]
    [InlineData("it GreaterThanEqual 1", "(x >= 1)")]
    public void Parse_ParseComparisonOperator(string expression, string result)
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(int), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Theory]
    [InlineData("it || true", "(x OrElse True)")]
    [InlineData("it or true", "(x OrElse True)")]
    [InlineData("it OrElse true", "(x OrElse True)")]
    public void Parse_ParseOrOperator(string expression, string result)
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(bool), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Theory]
    [InlineData("it && true", "(x AndAlso True)")]
    [InlineData("it and true", "(x AndAlso True)")]
    [InlineData("it AndAlso true", "(x AndAlso True)")]
    public void Parse_ParseAndOperator(string expression, string result)
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(bool), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Fact]
    public void Parse_ParseMultipleInOperators()
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "x")];
        var values = new object?[] { new List<int> { 42, 43 }, new List<int> { 100, 100 + 1 } };
        var sut = new ExpressionParser(parameters, "MainCompanyId in (1, 2) and Name in (\"A\", \"B\") && 'y' in Name && \"z\" in Name and MainCompanyId in @0 and MainCompanyId in @1", values, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        Assert.Equal("(((((new [] {1, 2}.Contains(x.MainCompanyId) AndAlso new [] {\"A\", \"B\"}.Contains(x.Name)) AndAlso x.Name.Contains(\"y\")) AndAlso x.Name.Contains(\"z\")) AndAlso new [] {42, 43}.Contains(x.MainCompanyId)) AndAlso new [] {100, 101}.Contains(x.MainCompanyId))", parsedExpression);
    }

    [Fact]
    public void Parse_ParseMultipleInAndNotInOperators()
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "x")];
        var sut = new ExpressionParser(parameters, "MainCompanyId in (1, 2) and Name not in (\"A\", \"B\") && 'y' in Name && \"z\" not in Name", null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        Assert.Equal("(((new [] {1, 2}.Contains(x.MainCompanyId) AndAlso Not(new [] {\"A\", \"B\"}.Contains(x.Name))) AndAlso x.Name.Contains(\"y\")) AndAlso Not(x.Name.Contains(\"z\")))", parsedExpression);
    }

    [Fact]
    public void Parse_In_FallsBackTo_OrElse_When_ContainsCannotBeUsed()
    {
        // Arrange
        var values = new[] { new SnowflakeId(1), new SnowflakeId(100), new SnowflakeId(5) }.AsQueryable();

        // Act
        var query = values.Where("it in (100, 5UL)");
        var expressionText = query.Expression.ToString();
        var result = query.ToArray();

        // Assert
        Assert.Contains("OrElse", expressionText);
        Assert.DoesNotContain(".Contains(", expressionText);
        Assert.Equal([new SnowflakeId(100), new SnowflakeId(5)], result);
    }

    [Fact]
    public void Parse_ParseMultipleInAndNotInAndNot_InOperators()
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "x")];
        var sut = new ExpressionParser(parameters, "MainCompanyId in (1, 2) and MainCompanyId not in (3, 4) and Name not_in (\"A\", \"B\") && 'y' in Name && \"z\" not in Name && 's' not_in Name", null, null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        Assert.Equal("(((((new [] {1, 2}.Contains(x.MainCompanyId) AndAlso Not(new [] {3, 4}.Contains(x.MainCompanyId))) AndAlso Not(new [] {\"A\", \"B\"}.Contains(x.Name))) AndAlso x.Name.Contains(\"y\")) AndAlso Not(x.Name.Contains(\"z\"))) AndAlso Not(x.Name.Contains(\"s\")))", parsedExpression);
    }

    [Fact]
    public void Parse_ParseInWrappedInParenthesis()
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "x")];
        var sut = new ExpressionParser(parameters, "(MainCompanyId in @0)", [new long?[] { 1, (long) int.MaxValue + 1 }], null);

        // Act
        var parsedExpression = sut.Parse(null).ToString();

        // Assert
        parsedExpression.Should().Be("new [] {1, 2147483648}.Contains(x.MainCompanyId)");
    }

    [Fact]
    public void Parse_CastActingOnIt()
    {
        // Arrange
        var parameters = new[] { ParameterExpressionHelper.CreateParameterExpression(typeof(System.Linq.Dynamic.Core.Tests.Entities.User), "u") };
        var sut = new ExpressionParser(parameters, "DisplayName.Any(int(it) > 109)", null, null);

        // Act
        var result = sut.Parse(null);

        // Assert
        result.Should().NotBeNull();
    }

    [Theory]
    [InlineData("string(\"\")", "")]
    [InlineData("string(\"a\")", "a")]
    [InlineData("int(42)", 42)]
    public void Parse_CastStringIntShouldReturnConstantExpression(string expression, object result)
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(bool), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var constantExpression = (ConstantExpression)sut.Parse(null);

        // Assert
        constantExpression.Value.Should().Be(result);
    }

    [Theory]
#if NET48
    [InlineData("int?(5)", typeof(int?), "Convert(5)")]
    [InlineData("int?(null)", typeof(int?), "Convert(null)")]
    [InlineData("string(null)", typeof(string), "Convert(null)")]
#else
    [InlineData("int?(5)", typeof(int?), "Convert(5, Nullable`1)")]
    [InlineData("int?(null)", typeof(int?), "Convert(null, Nullable`1)")]
    [InlineData("string(null)", typeof(string), "Convert(null, String)")]
#endif
    public void Parse_NullableShouldReturnNullable(string expression, object resultType, object result)
    {
        // Arrange
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(bool), "x")];
        var sut = new ExpressionParser(parameters, expression, null, null);

        // Act
        var unaryExpression = (UnaryExpression)sut.Parse(null);

        // Assert
        unaryExpression.Type.Should().Be((Type)resultType);
        unaryExpression.ToString().Should().Be((string)result);
    }

    [Theory]
    [InlineData("it.MainCompany.Name != null", "(company.MainCompany.Name != null)")]
    [InlineData("@MainCompany.Companies.Count() > 0", "(company.MainCompany.Companies.Count() > 0)")]
    [InlineData("Company.Equals(null, null)", "Equals(null, null)")]
    [InlineData("Equals(null)", "company.Equals(null)")]
    [InlineData("MainCompany.Name", "company.MainCompany.Name")]
    [InlineData("Name", "company.Name")]
    [InlineData("company.Name", "company.Name")]
    [InlineData("DateTime", "company.DateTime")]
    public void Parse_When_PrioritizePropertyOrFieldOverTheType_IsTrue(string expression, string result)
    {
        // Arrange
        var config = new ParsingConfig
        {
            IsCaseSensitive = true,
            CustomTypeProvider = _dynamicTypeProviderMock.Object,
            AllowEqualsAndToStringMethodsOnObject = true
        };
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "company")];
        var sut = new ExpressionParser(parameters, expression, null, config);

        // Act
        string parsedExpression;
        try
        {
            parsedExpression = sut.Parse(null).ToString();
        }
        catch (ParseException e)
        {
            parsedExpression = e.Message;
        }

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Theory]
    [InlineData("it.MainCompany.Name != null", "(company.MainCompany.Name != null)")]
    [InlineData("@MainCompany.Companies.Count() > 0", "(company.MainCompany.Companies.Count() > 0)")]
    [InlineData("Company.Equals(null, null)", "No applicable method 'Equals' exists in type 'Company'")] // Exception
    [InlineData("MainCompany.Name", "company.MainCompany.Name")]
    [InlineData("Name", "company.Name")]
    [InlineData("it.DateTime", "company.DateTime")]
    [InlineData("DateTime", "'.' or '(' or string literal expected")] // Exception
    public void Parse_When_PrioritizePropertyOrFieldOverTheType_IsFalse(string expression, string result)
    {
        // Arrange
        var config = new ParsingConfig
        {
            PrioritizePropertyOrFieldOverTheType = false
        };
        ParameterExpression[] parameters = [ParameterExpressionHelper.CreateParameterExpression(typeof(Company), "company")
        ];

        // Act
        string parsedExpression;
        try
        {
            var sut = new ExpressionParser(parameters, expression, null, config);
            parsedExpression = sut.Parse(null).ToString();
        }
        catch (Exception e)
        {
            parsedExpression = e.Message;
        }

        // Assert
        parsedExpression.Should().StartWith(result);
    }

    [Theory]
    [InlineData("99 & \"txt\"", "Concat(Convert(99, Object), Convert(\"txt\", Object))")]
    [InlineData("\"txt\" & 99", "Concat(Convert(\"txt\", Object), Convert(99, Object))")]
    [InlineData("\"txt\" & \"abc\"", "Concat(\"txt\", \"abc\")")]
    [InlineData("99 + \"txt\"", "Concat(Convert(99, Object), Convert(\"txt\", Object))")]
    [InlineData("\"txt\" + 99", "Concat(Convert(\"txt\", Object), Convert(99, Object))")]
    [InlineData("\"txt\" + \"abc\"", "Concat(\"txt\", \"abc\")")]
    public void Parse_StringConcat(string expression, string result)
    {
        // Arrange
        var parameters = new[] { Expression.Parameter(typeof(int), "VarA") };
        var parser = new ExpressionParser(parameters, expression, [], new ParsingConfig { ConvertObjectToSupportComparison = true });

        // Act
        var parsedExpression = parser.Parse(typeof(string)).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Fact]
    public void Parse_StringConcat3Strings()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(string), "x"),
            Expression.Parameter(typeof(string), "y")
        };

        var parser = new ExpressionParser(
            parameters,
            "string.Concat(x, \" - \", y)",
            values: null,
            parsingConfig: null);

        // Act
        var expression = parser.Parse(typeof(string));

        // Assert
        expression.ToString().Should().Be("Concat(x, \" - \", y)");

        // Compile and invoke
        var lambda = Expression.Lambda<Func<string, string, string>>(expression, parameters);
        var compiled = lambda.Compile();
        var result = compiled("hello", "world");

        // Assert
        result.Should().Be("hello - world");
    }

    [Fact]
    public void Parse_StringConcat4Strings()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(string), "x"),
            Expression.Parameter(typeof(string), "y"),
            Expression.Parameter(typeof(string), "z")
        };

        var parser = new ExpressionParser(
            parameters,
            "string.Concat(x, \" - \", y, z)",
            values: null,
            parsingConfig: null);

        // Act
        var expression = parser.Parse(typeof(string));

        // Assert
        expression.ToString().Should().Be("Concat(x, \" - \", y, z)");

        // Compile and invoke
        var lambda = Expression.Lambda<Func<string, string, string, string>>(expression, parameters);
        var compiled = lambda.Compile();
        var result = compiled("hello", "earth", "moon");

        // Assert
        result.Should().Be("hello - earthmoon");
    }

    [Fact]
    public void Parse_InvalidExpressionShouldThrowArgumentException()
    {
        // Arrange & Act
        Action act = () => DynamicExpressionParser.ParseLambda<MyView, bool>(ParsingConfig.Default, false, "Properties[\"foo\"] > 2", []);

        // Assert
        act.Should().Throw<ArgumentException>().WithMessage("Method 'Compare' not found on type 'System.String' or 'System.Int32'");
    }
    
    [Theory]
    [InlineData("List.MAX(x => x)", false, "List.Max(Param_0 => Param_0)")]
    [InlineData("List.min(x => x)", false, "List.Min(Param_0 => Param_0)")]
    [InlineData("List.Min(x => x)", false, "List.Min(Param_0 => Param_0)")]
    [InlineData("List.Min(x => x)", true, "List.Min(Param_0 => Param_0)")]
    [InlineData("List.WHERE(x => x.Ticks >= 100000).max()", false, "List.Where(Param_0 => (Param_0.Ticks >= 100000)).Max()")]
    public void Parse_LinqMethodsRespectCasing(string expression, bool caseSensitive, string result)
    {
        // Arrange
        var parameters = new[] { Expression.Parameter(typeof(DateTime[]), "List") };
        
        var parser = new ExpressionParser(
            parameters,
            expression, 
            [],
            new ParsingConfig
            {
                IsCaseSensitive = caseSensitive
            });

        // Act
        var parsedExpression = parser.Parse(typeof(DateTime)).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    [Fact]
    public void Parse_InvalidCasingShouldThrowInvalidOperationException()
    {
        // Arrange & Act
        var parameters = new[] { Expression.Parameter(typeof(DateTime[]), "List") };
        
        Action act = () => new ExpressionParser(
            parameters,
            "List.MAX(x => x)", 
            [],
            new ParsingConfig
            {
                IsCaseSensitive = true
            })
            .Parse(typeof(DateTime));
        
        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("No generic method 'MAX' on type 'System.Linq.Enumerable' is compatible with the supplied type arguments and arguments. No type arguments should be provided if the method is non-generic.*");
    }

    [Theory]
    [InlineData("List.max(x => x.max)", "List.Max(Param_0 => Param_0.max)")]
    [InlineData("List.MAX(x => x.max)", "List.Max(Param_0 => Param_0.max)")]
    [InlineData("List[0].MAX", "List[0].max")]
    [InlineData("List.select(max => max.MAX).max()", "List.Select(Param_0 => Param_0.max).Max()")]
    [InlineData("List.max(max)", "List.Max(Param_0 => Param_0.max)")]
    public void Parse_LinqMethodsRespectCasingFromModel(string expression, string result)
    {
        // Arrange
        var parameters = new[] { Expression.Parameter(typeof(Model[]), "List") };
        
        var parser = new ExpressionParser(
            parameters,
            expression, 
            [],
            new ParsingConfig
            {
                IsCaseSensitive = false
            });

        // Act
        var parsedExpression = parser.Parse(typeof(DateTime)).ToString();

        // Assert
        parsedExpression.Should().Be(result);
    }

    private class Model
    {
        public DateTime max { get; set; }
    }
}