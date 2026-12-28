using System.Collections.Generic;
using System.Globalization;
using System.Linq.Dynamic.Core.Config;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Exceptions;
using System.Linq.Dynamic.Core.Parser;
using System.Linq.Dynamic.Core.Tests.Helpers;
using System.Linq.Dynamic.Core.Tests.Helpers.Models;
using System.Linq.Dynamic.Core.Tests.TestHelpers;
using System.Linq.Expressions;
using System.Reflection;
using FluentAssertions;
using Moq;
using Xunit;

namespace System.Linq.Dynamic.Core.Tests;

public class DynamicExpressionParserTests
{
    [DynamicLinqType]
    public class Z
    {
    }

    public class Foo
    {
        public Foo FooValue { get; set; }

        public string Zero() => string.Empty;

        public string One(int x) => string.Empty;

        public string Two(int x, int y) => string.Empty;
    }

    private class MyClass
    {
        public List<string> MyStrings { get; set; } = null!;

        public List<MyClass> MyClasses { get; set; } = null!;

        public int Foo()
        {
            return 42;
        }

        public void Bar()
        {
            Name = nameof(Foo);
        }

        public string? Name { get; set; }

        public string? Description { get; set; }

        public MyClass Child { get; set; } = null!;
    }

    private class MyClassCustomTypeProvider : DefaultDynamicLinqCustomTypeProvider
    {
        public MyClassCustomTypeProvider() : base(ParsingConfig.Default)
        {
        }

        public override HashSet<Type> GetCustomTypes()
        {
            var customTypes = base.GetCustomTypes();
            customTypes.Add(typeof(MyClass));
            return customTypes;
        }
    }

    private class ClassWithIndexers
    {
        public int this[int i1]
        {
            get => i1 + 1;
        }
        public string this[int i1, string i2]
        {
            get => i1 + "-" + i2;
        }
    }

    private class ComplexParseLambda1Result
    {
        public int? Age;
        public int TotalIncome;
        public string? Name;
    }

    [DynamicLinqType]
    public class ComplexParseLambda3Result
    {
        public int? Age { get; set; }
        public int TotalIncome { get; set; }
    }

    public class CustomClassWithMethod
    {
        public int GetAge(int x) => x;
    }

    [DynamicLinqType]
    public class CustomClassWithMethodWithDynamicLinqTypeAttribute
    {
        public int GetAge(int x) => x;
    }

    [DynamicLinqType]
    public interface ICustomInterfaceWithMethodWithDynamicLinqTypeAttribute
    {
        int GetAge(int x);
    }

    public class CustomClassImplementingInterface : ICustomInterfaceWithMethodWithDynamicLinqTypeAttribute
    {
        public int GetAge(int x) => x;
    }

    [DynamicLinqType]
    public class CustomClassWithStaticMethodWithDynamicLinqTypeAttribute
    {
        public static int GetAge(int x) => x;
    }

    public class CustomTextClass
    {
        public CustomTextClass(string origin)
        {
            Origin = origin;
        }

        public string Origin { get; }

        public static implicit operator string(CustomTextClass customTextValue)
        {
            return customTextValue.Origin;
        }

        public static implicit operator CustomTextClass(string origin)
        {
            return new CustomTextClass(origin);
        }

        public override string ToString()
        {
            return Origin;
        }
    }

    public class CustomClassWithOneWayImplicitConversion
    {
        public CustomClassWithOneWayImplicitConversion(string origin)
        {
            Origin = origin;
        }

        public string Origin { get; }

        public static implicit operator CustomClassWithOneWayImplicitConversion(string origin)
        {
            return new CustomClassWithOneWayImplicitConversion(origin);
        }

        public override string ToString()
        {
            return Origin;
        }
    }

    public class CustomClassWithReversedImplicitConversion
    {
        public CustomClassWithReversedImplicitConversion(string origin)
        {
            Origin = origin;
        }

        public string Origin { get; }

        public static implicit operator string(CustomClassWithReversedImplicitConversion origin)
        {
            return origin.ToString();
        }

        public override string ToString()
        {
            return Origin;
        }
    }

    public class CustomClassWithValueTypeImplicitConversion
    {
        public CustomClassWithValueTypeImplicitConversion(int origin)
        {
            Origin = origin;
        }

        public int Origin { get; }

        public static implicit operator CustomClassWithValueTypeImplicitConversion(int origin)
        {
            return new CustomClassWithValueTypeImplicitConversion(origin);
        }

        public override string ToString()
        {
            return Origin.ToString();
        }
    }

    public class CustomClassWithReversedValueTypeImplicitConversion
    {
        public CustomClassWithReversedValueTypeImplicitConversion(int origin)
        {
            Origin = origin;
        }

        public int Origin { get; }

        public static implicit operator int(CustomClassWithReversedValueTypeImplicitConversion origin)
        {
            return origin.Origin;
        }

        public override string ToString()
        {
            return Origin.ToString();
        }
    }

    public class TestImplicitConversionContainer
    {
        public TestImplicitConversionContainer(
            CustomClassWithOneWayImplicitConversion oneWay,
            CustomClassWithReversedImplicitConversion reversed,
            CustomClassWithValueTypeImplicitConversion valueType,
            CustomClassWithReversedValueTypeImplicitConversion reversedValueType)
        {
            OneWay = oneWay;
            Reversed = reversed;
            ValueType = valueType;
            ReversedValueType = reversedValueType;
        }

        public CustomClassWithOneWayImplicitConversion OneWay { get; }

        public CustomClassWithReversedImplicitConversion Reversed { get; }

        public CustomClassWithValueTypeImplicitConversion ValueType { get; }

        public CustomClassWithReversedValueTypeImplicitConversion ReversedValueType { get; }
    }

    public class TextHolder
    {
        public TextHolder(string name, CustomTextClass note)
        {
            Name = name;
            Note = note;
        }

        public string Name { get; }

        public CustomTextClass Note { get; }

        public override string ToString()
        {
            return Name + " (" + Note + ")";
        }
    }

    [DynamicLinqType]
    public static class MyMethodsWithImplicitOperatorSupport
    {
        public static string UsesMyStructWithImplicitOperator(MyStructWithImplicitOperator myStruct)
        {
            return myStruct.Value;
        }
    }

    public readonly struct MyStructWithImplicitOperator
    {
        private readonly string _value;

        public MyStructWithImplicitOperator(string value)
        {
            _value = value;
        }

        public static implicit operator MyStructWithImplicitOperator(string value)
        {
            return new MyStructWithImplicitOperator(value);
        }

        public static implicit operator string(MyStructWithImplicitOperator myStruct)
        {
            return myStruct._value;
        }

        public string Value => _value;
    }

    internal class TestClass794
    {
        public byte ByteValue { get; set; }
        public byte? NullableByteValue { get; set; }
        public int IntValue { get; set; }
        public int? NullableIntValue { get; set; }
    }

    [Theory]
    [InlineData("Average")]
    [InlineData("Max")]
    [InlineData("Min")]
    [InlineData("Sum")]
    public void DynamicExpressionParser_ParseLambda_Aggregate(string operation)
    {
        foreach (var propertyInfo in typeof(TestClass794).GetProperties())
        {
            var expression = $"{operation}({propertyInfo.Name})"; // e.g., "Sum(ByteValue)"

            // Act on IEnumerable
            DynamicExpressionParser.ParseLambda(itType: typeof(IEnumerable<TestClass794>), resultType: typeof(double?), expression: expression);

            // Act on IQueryable
            DynamicExpressionParser.ParseLambda(itType: typeof(IQueryable<TestClass794>), resultType: typeof(double?), expression: expression);
        }
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_UseParameterizedNamesInDynamicQuery_false_String()
    {
        // Assign
        var config = new ParsingConfig
        {
            UseParameterizedNamesInDynamicQuery = false
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<string, bool>(config, true, "s => s == \"x\"");

        // Assert
        ConstantExpression constantExpression = (ConstantExpression)((BinaryExpression)expression.Body).Right;
        var value = constantExpression.Value;

        value.Should().Be("x");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_UseParameterizedNamesInDynamicQuery_false_DateTime()
    {
        // Assign
        var config = new ParsingConfig
        {
            UseParameterizedNamesInDynamicQuery = false
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<Person, bool>(config, true, "D == \"2022-03-02\"");

        // Assert
        ConstantExpression constantExpression = (ConstantExpression)((BinaryExpression)expression.Body).Right;
        var value = constantExpression.Value;

        value.Should().Be(new DateTime(2022, 3, 2));
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_UseParameterizedNamesInDynamicQuery_true_Int()
    {
        // Assign
        var config = new ParsingConfig
        {
            UseParameterizedNamesInDynamicQuery = true
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<Person, bool>(config, false, "Id = 42");
        var expressionAsString = expression.ToString();

        // Assert
        expressionAsString.Should().Be("Param_0 => (Param_0.Id == value(System.Linq.Dynamic.Core.Parser.WrappedValue`1[System.Int32]).Value)");

        ConstantExpression constantExpression = (ConstantExpression)((MemberExpression)((BinaryExpression)expression.Body).Right).Expression!;
        var wrappedObj = constantExpression.Value!;

        PropertyInfo propertyInfo = wrappedObj.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public)!;
        var value = propertyInfo.GetValue(wrappedObj);

        value.Should().Be(42);
    }

    [Fact(Skip = "Issue 645")]
    public void DynamicExpressionParser_ParseLambda_UseParameterizedNamesInDynamicQuery_true_DateTime()
    {
        // Assign
        var config = new ParsingConfig
        {
            UseParameterizedNamesInDynamicQuery = true
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<Person, bool>(config, false, "D = \"2022-11-16\"");
        var expressionAsString = expression.ToString();

        // Assert
        expressionAsString.Should().Be("Param_0 => (Param_0.D == value(System.Linq.Dynamic.Core.Parser.WrappedValue`1[System.DateTime]).Value)");

        ConstantExpression constantExpression = (ConstantExpression)((MemberExpression)((BinaryExpression)expression.Body).Right).Expression;
        var wrappedObj = constantExpression!.Value;

        PropertyInfo propertyInfo = wrappedObj!.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public);
        object value = propertyInfo!.GetValue(wrappedObj);

        value.Should().Be(new DateTime(2022, 11, 16));
    }

    [Theory]
    [InlineData("NullableIntValue", "42")]
    [InlineData("NullableDoubleValue", "42.23")]
    public void DynamicExpressionParser_ParseLambda_UseParameterizedNamesInDynamicQuery_ForNullableProperty_true(string propName, string valueString)
    {
        // Assign
        var culture = CultureInfo.CreateSpecificCulture("en-US");
        var config = new ParsingConfig
        {
            UseParameterizedNamesInDynamicQuery = true,
            NumberParseCulture = culture
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<SimpleValuesModel, bool>(config, false, $"{propName} = {valueString}");
        var expressionAsString = expression.ToString();

        // Assert
        var queriedProp = typeof(SimpleValuesModel).GetProperty(propName, BindingFlags.Instance | BindingFlags.Public)!;
        var queriedPropType = queriedProp.PropertyType;
        var queriedPropUnderlyingType = Nullable.GetUnderlyingType(queriedPropType);

        expressionAsString.Should().StartWith($"Param_0 => (Param_0.{propName}").And.Contain($"System.Linq.Dynamic.Core.Parser.WrappedValue`1[{queriedPropUnderlyingType}])");
        dynamic constantExpression = (ConstantExpression)((MemberExpression)((UnaryExpression)((BinaryExpression)expression.Body).Right).Operand).Expression!;
        object wrapperObj = constantExpression.Value;

        var propertyInfo = wrapperObj.GetType().GetProperty("Value", BindingFlags.Instance | BindingFlags.Public)!;
        var value = propertyInfo.GetValue(wrapperObj);

        value.Should().Be(Convert.ChangeType(valueString, Nullable.GetUnderlyingType(queriedPropType) ?? queriedPropType, culture));
    }

    [Theory]
    [InlineData("Where(x => x.SnowflakeId == {0})")]
    [InlineData("Where(x => x.SnowflakeId = {0})")]
    public void DynamicExpressionParser_ParseLambda_WithStructWithEquality(string query)
    {
        // Assign
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        // Act
        var expectedX = (ulong)long.MaxValue + 3;

        query = string.Format(query, expectedX);
        var expression = DynamicExpressionParser.ParseLambda(qry.GetType(), null, query);
        var del = expression.Compile();
        var result = del.DynamicInvoke(qry) as IEnumerable<dynamic>;

        var expected = qry.Where(gg => gg.SnowflakeId == new SnowflakeId(expectedX)).ToList();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Count);
        ((object)result.ToArray()[0]).Should().BeEquivalentTo((object)expected[0], options => options.ExcludingMissingMembers());
    }

    // #626
    [Theory]
    [InlineData("BooleanVariable1 && Bool2", true)]
    [InlineData("BooleanVariable1 || Bool2", true)]
    [InlineData("BooleanVariable1 && Bool3", false)]
    [InlineData("BooleanVariable1 || Bool3", true)]
    [InlineData("BooleanVariable1 && BooleanVariable4", false)]
    [InlineData("BooleanVariable1 || BooleanVariable4", true)]
    public void DynamicExpressionParser_ParseLambda_WithStruct_UsingOperators(string query, bool expectedResult)
    {
        // Assign
        var model = new
        {
            BooleanVariable1 = new BooleanVariable(true),
            Bool2 = true,
            Bool3 = false,
            BooleanVariable4 = new BooleanVariable(false)
        };

        // Act
        var expr = DynamicExpressionParser.ParseLambda(model.GetType(), null, query);
        var compiled = expr.Compile();
        var result = compiled.DynamicInvoke(model);

        // Assert
        result.Should().Be(expectedResult);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ToList()
    {
        // Arrange
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        // Act
        var query = "OrderBy(gg => gg.Income).ToList()";
        var expression = DynamicExpressionParser.ParseLambda(qry.GetType(), null, query);
        var del = expression.Compile();
        var result = del.DynamicInvoke(qry) as IEnumerable<dynamic>;

        var expected = qry.OrderBy(gg => gg.Income).ToList();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Count);
        ((object)result.ToArray()[0]).Should().BeEquivalentTo((object)expected[0], options => options.ExcludingMissingMembers());
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Complex_1()
    {
        // Arrange
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        var externals = new Dictionary<string, object>
        {
            {"Users", qry}
        };

        // Act
        var query = "Users.GroupBy(x => new { x.Profile.Age }).OrderBy(gg => gg.Key.Age).Select(j => new (j.Key.Age, j.Sum(k => k.Income) As TotalIncome))";
        var expression = DynamicExpressionParser.ParseLambda(null, query, externals);
        var del = expression.Compile();
        var result = del.DynamicInvoke() as IEnumerable<dynamic>;

        var expected = qry.GroupBy(x => new { x.Profile.Age }).OrderBy(gg => gg.Key.Age)
            .Select(j => new { j.Key.Age, TotalIncome = j.Sum(k => k.Income) })
            .Select(c => new ComplexParseLambda1Result { Age = c.Age, TotalIncome = c.TotalIncome }).Cast<dynamic>()
            .ToArray();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Length);
        ((object)result.ToArray()[0]).Should().BeEquivalentTo((object)expected[0], options => options.ExcludingMissingMembers());
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Complex_2()
    {
        // Arrange
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        // Act
        var query = "GroupBy(x => new { x.Profile.Age }, it).OrderBy(gg => gg.Key.Age).Select(j => new (j.Key.Age, j.Sum(k => k.Income) As TotalIncome))";
        var expression = DynamicExpressionParser.ParseLambda(qry.GetType(), null, query);
        var del = expression.Compile();
        var result = del.DynamicInvoke(qry) as IEnumerable<dynamic>;

        var expected = qry.GroupBy(x => new { x.Profile.Age }, x => x).OrderBy(gg => gg.Key.Age)
            .Select(j => new { j.Key.Age, TotalIncome = j.Sum(k => k.Income) })
            .Select(c => new ComplexParseLambda1Result { Age = c.Age, TotalIncome = c.TotalIncome }).Cast<dynamic>()
            .ToArray();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Length);
        ((object)result.ToArray()[0]).Should().BeEquivalentTo((object)expected[0], options => options.ExcludingMissingMembers());
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Complex_3()
    {
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        // Arrange
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        var externals = new Dictionary<string, object>
        {
            {"Users", qry}
        };

        // Act
        var stringExpression =
            "Users.GroupBy(x => new { x.Profile.Age }).OrderBy(gg => gg.Key.Age).Select(j => new System.Linq.Dynamic.Core.Tests.DynamicExpressionParserTests+ComplexParseLambda3Result{j.Key.Age, j.Sum(k => k.Income) As TotalIncome})";
        var expression =
            DynamicExpressionParser.ParseLambda(config, null, stringExpression, externals);
        var del = expression.Compile();
        var result = del.DynamicInvoke() as IEnumerable<dynamic>;

        var expected = qry.GroupBy(x => new { x.Profile.Age }).OrderBy(gg => gg.Key.Age)
            .Select(j => new ComplexParseLambda3Result { Age = j.Key.Age, TotalIncome = j.Sum(k => k.Income) })
            .Cast<dynamic>().ToArray();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Length);
        ((object)result.ToArray()[0]).Should().BeEquivalentTo((object)expected[0], options => options.ExcludingMissingMembers());
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Select_1()
    {
        // Arrange
        var testList = User.GenerateSampleModels(51);
        var qry = testList.AsQueryable();

        var externals = new Dictionary<string, object>
        {
            {"Users", qry}
        };

        // Act
        var query = "Users.Select(j => new User(j.Income As Income))";
        var expression = DynamicExpressionParser.ParseLambda(null, query, externals);
        var del = expression.Compile();
        var result = del.DynamicInvoke();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Select_2()
    {
        // Arrange
        var testList = User.GenerateSampleModels(5);
        var qry = testList.AsQueryable();

        var externals = new Dictionary<string, object>
        {
            {"Users", qry}
        };

        // Act
        var query = "Users.Select(j => j)";
        var expression = DynamicExpressionParser.ParseLambda(null, query, externals);
        var del = expression.Compile();
        var result = del.DynamicInvoke();

        // Assert
        Assert.NotNull(result);
    }

    // #801
    [Fact]
    public void DynamicExpressionParser_ParseLambda_IQueryable()
    {
        // Assign
        var qry = new[]
        {
            new
            {
                MessageClassName = "mc"
            }
        }.AsQueryable();

        // Act
        var expression = DynamicExpressionParser.ParseLambda(qry.GetType(), null, "it.GroupBy(MessageClassName).Select(it.Key).Where(it != null).Distinct().OrderBy(it).Take(1000)");

        // Assert
        expression.ToDebugView().Should().Contain(".Call System.Linq.Queryable");
        expression.ToDebugView().Should().NotContain(".Call System.Linq.Enumerable");
    }

    // https://github.com/StefH/System.Linq.Dynamic.Core/issues/58
    [Fact]
    public void DynamicExpressionParser_ParseLambda_Issue58()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(MyClass)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expressionParams = new[]
        {
            Expression.Parameter(typeof(MyClass), "myObj")
        };

        var myClassInstance = new MyClass();
        var invokersMerge = new List<object> { myClassInstance };

        // Act
        var expression = DynamicExpressionParser.ParseLambda(config, false, expressionParams, null, "myObj.Foo()");
        var del = expression.Compile();
        var result = del.DynamicInvoke(invokersMerge.ToArray());

        // Assert
        result.Should().Be(42);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Indexer1D()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(ClassWithIndexers)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expressionParams = new[]
        {
            Expression.Parameter(typeof(ClassWithIndexers), "myObj")
        };

        var myClassInstance = new ClassWithIndexers();
        var invokersMerge = new List<object> { myClassInstance };

        // Act
        var expression = DynamicExpressionParser.ParseLambda(config, false, expressionParams, null, "myObj[3]");
        var del = expression.Compile();
        var result = del.DynamicInvoke(invokersMerge.ToArray());

        // Assert
        result.Should().Be(4);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Indexer2D()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(ClassWithIndexers)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expressionParams = new[]
        {
            Expression.Parameter(typeof(ClassWithIndexers), "myObj")
        };

        var myClassInstance = new ClassWithIndexers();
        var invokersMerge = new List<object> { myClassInstance };

        // Act
        var expression = DynamicExpressionParser.ParseLambda(config, false, expressionParams, null, "myObj[3,\"1\"]");
        var del = expression.Compile();
        var result = del.DynamicInvoke(invokersMerge.ToArray());

        // Assert
        result.Should().Be("3-1");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_IndexerParameterMismatch()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(ClassWithIndexers)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expressionParams = new[]
        {
            Expression.Parameter(typeof(ClassWithIndexers), "myObj")
        };

        Assert.Throws<ParseException>(() =>
            DynamicExpressionParser.ParseLambda(config, false, expressionParams, null, "myObj[3,\"1\",1]"));
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Int16_CaseSensitive_IsValid()
    {
        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(object), null, "Int16(5)");
        var result = lambda.Compile().DynamicInvoke("x");

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Int16_CaseInsensitive_Throws()
    {
        // Act
        Action act = () => DynamicExpressionParser.ParseLambda(typeof(object), null, "int16(5)");

        // Assert
        act.Should().Throw<ParseException>();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_DuplicateParameterNames_ThrowsException()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(int), "x"),
            Expression.Parameter(typeof(int), "x")
        };

        // Act and Assert
        Action act = () => DynamicExpressionParser.ParseLambda(parameters, typeof(bool), "it == 42");
        act.Should().Throw<ParseException>().WithMessage("The identifier 'x' was defined more than once");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_EmptyParameterList()
    {
        // Arrange
        var pEmpty = new ParameterExpression[] { };

        // Act
        var @delegate = DynamicExpressionParser.ParseLambda(pEmpty, null, "1+2").Compile();
        var result = @delegate.DynamicInvoke() as int?;

        // Assert
        result.Should().Be(3);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ParameterName()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(int), "x")
        };

        // Assert
        var expressionX = DynamicExpressionParser.ParseLambda(parameters, typeof(bool), "x == 42");
        var expressionIT = DynamicExpressionParser.ParseLambda(parameters, typeof(bool), "it == 42");

        // Assert
        Assert.Equal(typeof(bool), expressionX.Body.Type);
        Assert.Equal(typeof(bool), expressionIT.Body.Type);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ParameterName_Empty()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(int), "")
        };

        // Assert
        var expression = DynamicExpressionParser.ParseLambda(parameters, typeof(bool), "it == 42");

        // Assert
        Assert.Equal(typeof(bool), expression.Body.Type);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ParameterName_Null()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(int), null)
        };

        // Assert
        var expression = DynamicExpressionParser.ParseLambda(parameters, typeof(bool), "it == 42");

        // Assert
        Assert.Equal(typeof(bool), expression.Body.Type);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ParameterExpressionMethodCall_ReturnsIntExpression()
    {
        var expression = DynamicExpressionParser.ParseLambda(true,
            [Expression.Parameter(typeof(int), "x")],
            typeof(int),
            "x + 1");
        Assert.Equal(typeof(int), expression.Body.Type);
    }

    public static IEnumerable<object?[]> Decimals()
    {
        return
        [
            ["de-DE", "1m", 1f],
            ["de-DE", "-42,0m", -42m],
            ["de-DE", "3,215m", 3.215m],

            [null, "1m", 1f],
            [null, "-42.0m", -42m],
            [null, "3.215m", 3.215m]
        ];
    }
    [Theory]
    [MemberData(nameof(Decimals))]
    public void DynamicExpressionParser_ParseLambda_Decimal(string? culture, string expression, decimal expected)
    {
        // Arrange
        var config = new ParsingConfig();
        if (culture != null)
        {
            config.NumberParseCulture = CultureInfo.CreateSpecificCulture(culture);
        }

        var parameters = new ParameterExpression[0];

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(config, parameters, typeof(decimal), expression);
        var result = lambda.Compile().DynamicInvoke();

        // Assert
        result.Should().Be(expected);
    }

    public static IEnumerable<object?[]> Floats()
    {
        return
        [
            ["de-DE", "1F", 1f],
            ["de-DE", "1f", 1f],
            ["de-DE", "-42f", -42d],
            ["de-DE", "3,215f", 3.215d],

            [null, "1F", 1f],
            [null, "1f", 1f],
            [null, "-42f", -42d],
            [null, "3.215f", 3.215d],
        ];
    }
    [Theory]
    [MemberData(nameof(Floats))]
    public void DynamicExpressionParser_ParseLambda_Float(string? culture, string expression, float expected)
    {
        // Arrange
        var config = new ParsingConfig();
        if (culture != null)
        {
            config.NumberParseCulture = CultureInfo.CreateSpecificCulture(culture);
        }

        var parameters = new ParameterExpression[0];

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(config, parameters, typeof(float), expression);
        var result = lambda.Compile().DynamicInvoke();

        // Assert
        result.Should().Be(expected);
    }

    public static IEnumerable<object?[]> Doubles()
    {
        return
        [
            ["de-DE", "1D", 1d],
            ["de-DE", "1d", 1d],
            ["de-DE", "-42d", -42d],
            ["de-DE", "3,215d", 3.215d],
            ["de-DE", "1,2345E-4", 0.00012345d],
            ["de-DE", "1,2345E4", 12345d],

            [null, "1D", 1d],
            [null, "1d", 1d],
            [null, "-42d", -42d],
            [null, "3.215d", 3.215d],
            [null, "1.2345E-4", 0.00012345d],
            [null, "1.2345E4", 12345d]
        ];
    }

    [Theory]
    [MemberData(nameof(Doubles))]
    public void DynamicExpressionParser_ParseLambda_Double(string? culture, string expression, double expected)
    {
        // Arrange
        var config = new ParsingConfig();
        if (culture != null)
        {
            config.NumberParseCulture = CultureInfo.CreateSpecificCulture(culture);
        }

        var parameters = new ParameterExpression[0];

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(config, parameters, typeof(double), expression);
        var result = lambda.Compile().DynamicInvoke();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("0x0", 0)]
    [InlineData("0xa", 10)]
    [InlineData("0xA", 10)]
    [InlineData("0x10", 16)]
    public void DynamicExpressionParser_ParseLambda_HexToLong(string expression, long expected)
    {
        // Arrange
        var parameters = Array.Empty<ParameterExpression>();

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(parameters, typeof(long), expression);
        var result = lambda.Compile().DynamicInvoke();

        // Assert
        result.Should().Be(expected);
    }

    [Theory]
    [InlineData("0b0", 0)]
    [InlineData("0B0", 0)]
    [InlineData("0b1000", 8)]
    [InlineData("0b1001", 9)]
    public void DynamicExpressionParser_ParseLambda_BinaryToLong(string expression, long expected)
    {
        // Arrange
        var parameters = Array.Empty<ParameterExpression>();

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(parameters, typeof(long), expression);
        var result = lambda.Compile().DynamicInvoke();

        // Assert
        result.Should().Be(expected);
    }

    public class EntityDbo
    {
        public string Name { get; set; } = string.Empty;
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_WithADot_As_Arg()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(typeof(EntityDbo), typeof(bool), "Name == @0", "System.Int32");
        var del = expression.Compile();
        var result = del.DynamicInvoke(new EntityDbo { Name = "System.Int32" });

        // Assert
        result.Should().Be(true);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_WithADot_In_Expression()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(typeof(EntityDbo), typeof(bool), "Name == \"System.Int32\"");
        var del = expression.Compile();
        var result = del.DynamicInvoke(new EntityDbo { Name = "System.Int32" });

        // Assert
        result.Should().Be(true);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_ReturnsBooleanLambdaExpression()
    {
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")], typeof(bool), "Property1 == \"test\"");
        Assert.Equal(typeof(bool), expression.Body.Type);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteralEmpty_ReturnsBooleanLambdaExpression()
    {
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")], typeof(bool), "Property1 == \"\"");
        Assert.Equal(typeof(bool), expression.Body.Type);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteralEmbeddedQuote_ReturnsBooleanLambdaExpression()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("Property1 == {0}", "\"test \\\"string\""));

        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();
        Assert.Equal(typeof(bool), expression.Body.Type);
        Assert.Equal("\"test \"string\"", rightValue);
    }

    /// <summary>
    /// @see https://github.com/StefH/System.Linq.Dynamic.Core/issues/294
    /// </summary>
    [Fact(Skip = "Fails on EntityFramework.DynamicLinq.Tests with 'An unexpected exception occurred while binding a dynamic operation'")]
    public void DynamicExpressionParser_ParseLambda_MultipleLambdas()
    {
        var users = new[]
        {
            new { name = "Juan", age = 25 },
            new { name = "Juan", age = 25 },
            new { name = "David", age = 12 },
            new { name = "Juan", age = 25 },
            new { name = "Juan", age = 4 },
            new { name = "Pedro", age = 2 },
            new { name = "Juan", age = 25 }
        }.ToList();

        IQueryable query;

        // One lambda
        var res1 = "[{\"Key\":{\"name\":\"Juan\"},\"nativeAggregates\":{\"ageSum\":104},\"Grouping\":[{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":4},{\"name\":\"Juan\",\"age\":25}]},{\"Key\":{\"name\":\"David\"},\"nativeAggregates\":{\"ageSum\":12},\"Grouping\":[{\"name\":\"David\",\"age\":12}]},{\"Key\":{\"name\":\"Pedro\"},\"nativeAggregates\":{\"ageSum\":2},\"Grouping\":[{\"name\":\"Pedro\",\"age\":2}]}]";
        query = users.AsQueryable();
        query = query.GroupBy("new(name as name)", "it");
        query = query.Select("new (it.Key as Key, new(it.Sum(x => x.age) as ageSum) as nativeAggregates, it as Grouping)");
        Assert.Equal(res1, Newtonsoft.Json.JsonConvert.SerializeObject(query));

        // Multiple lambdas
        var res2 = "[{\"Key\":{\"name\":\"Juan\"},\"nativeAggregates\":{\"ageSum\":0,\"ageSum2\":104},\"Grouping\":[{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":25},{\"name\":\"Juan\",\"age\":4},{\"name\":\"Juan\",\"age\":25}]},{\"Key\":{\"name\":\"David\"},\"nativeAggregates\":{\"ageSum\":0,\"ageSum2\":12},\"Grouping\":[{\"name\":\"David\",\"age\":12}]},{\"Key\":{\"name\":\"Pedro\"},\"nativeAggregates\":{\"ageSum\":0,\"ageSum2\":2},\"Grouping\":[{\"name\":\"Pedro\",\"age\":2}]}]";
        query = users.AsQueryable();
        query = query.GroupBy("new(name as name)", "it");
        query = query.Select("new (it.Key as Key, new(it.Sum(x => x.age > 25 ? 1 : 0) as ageSum, it.Sum(x => x.age) as ageSum2) as nativeAggregates, it as Grouping)");
        Assert.Equal(res2, Newtonsoft.Json.JsonConvert.SerializeObject(query));
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteralStartEmbeddedQuote_ReturnsBooleanLambdaExpression()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("Property1 == {0}", "\"\\\"test\""));

        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();
        Assert.Equal(typeof(bool), expression.Body.Type);
        Assert.Equal("\"\"test\"", rightValue);
    }

    [Theory] // #786
    [InlineData("Escaped", "\"{\\\"PropertyA\\\":\\\"\\\"}\"")]
    [InlineData("Verbatim", @"""{\""PropertyA\"":\""\""}""")]
    // [InlineData("Raw", """"{\"PropertyA\":\"\"}"""")] // TODO : does not work ???
    public void DynamicExpressionParser_ParseLambda_StringLiteral_EscapedJson(string _, string expression)
    {
        // Act
        var result = DynamicExpressionParser
            .ParseLambda(typeof(object), expression)
            .Compile()
            .DynamicInvoke();

        result.Should().Be("{\"PropertyA\":\"\"}");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_MissingClosingQuote()
    {
        var expectedRightValue = "\"test\\\"";

        Assert.Throws<ParseException>(() => DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("Property1 == {0}", expectedRightValue)));
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteralEscapedBackslash_ReturnsBooleanLambdaExpression()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("Property1 == {0}", "\"test\\\\string\""));

        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();
        Assert.Equal(typeof(Boolean), expression.Body.Type);
        Assert.Equal("\"test\\string\"", rightValue);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteralEscapedNewline_ReturnsBooleanLambdaExpression()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("Property1 == {0}", "\"test\\\\new\""));

        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();
        Assert.Equal(typeof(Boolean), expression.Body.Type);
        Assert.Equal("\"test\\new\"", rightValue);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_Backslash()
    {
        // Assign
        var expectedRightValue = "0";

        //Act
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(Boolean),
            string.Format("{0} >= {1}", "Property1.IndexOf(\"\\\\\")", expectedRightValue));

        var leftValue = ((BinaryExpression)expression.Body).Left.ToString();
        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();

        // Assert
        Assert.Equal(typeof(Boolean), expression.Body.Type);
        Assert.Equal("Property1.IndexOf(\"\\\")", leftValue);
        Assert.Equal(expectedRightValue, rightValue);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringLiteral_QuotationMark()
    {
        var expectedRightValue = "0";
        var expression = DynamicExpressionParser.ParseLambda(
            [Expression.Parameter(typeof(string), "Property1")],
            typeof(bool),
            string.Format("{0} >= {1}", "Property1.IndexOf(\"\\\"\")", expectedRightValue));

        var leftValue = ((BinaryExpression)expression.Body).Left.ToString();
        var rightValue = ((BinaryExpression)expression.Body).Right.ToString();
        Assert.Equal(typeof(bool), expression.Body.Type);
        Assert.Equal("Property1.IndexOf(\"\"\")", leftValue);
        Assert.Equal(expectedRightValue, rightValue);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_TupleToStringMethodCall_ReturnsStringLambdaExpression()
    {
        // Arrange
        var config = new ParsingConfig
        {
            AllowEqualsAndToStringMethodsOnObject = true
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda(
            config,
            typeof(Tuple<int>),
            typeof(string),
            "it.ToString()");

        // Assert
        Assert.Equal(typeof(string), expression.ReturnType);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomStaticMethod_WhenClassIsReturnedByCustomTypeProvider_ShouldWorkCorrect()
    {
        // Assign
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var context = new CustomClassWithStaticMethod();
        var expression = $"{nameof(CustomClassWithStaticMethod)}.{nameof(CustomClassWithStaticMethod.GetAge)}(10)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(CustomClassWithStaticMethod), null, expression);
        var del = lambdaExpression.Compile();
        var result = (int?)del.DynamicInvoke(context);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomStaticMethod_WhenClassHasDynamicLinqTypeAttribute_ShouldWorkCorrect()
    {
        // Assign
        var context = new CustomClassWithStaticMethodWithDynamicLinqTypeAttribute();
        var expression = $"{nameof(CustomClassWithStaticMethodWithDynamicLinqTypeAttribute)}.{nameof(CustomClassWithStaticMethodWithDynamicLinqTypeAttribute.GetAge)}(10)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(typeof(CustomClassWithStaticMethodWithDynamicLinqTypeAttribute), null, expression);
        var del = lambdaExpression.Compile();
        var result = (int?)del.DynamicInvoke(context);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomMethod_WhenClassHasDynamicLinqTypeAttribute_ShouldWorkCorrect()
    {
        // Assign
        var context = new CustomClassWithMethodWithDynamicLinqTypeAttribute();
        var expression = $"{nameof(CustomClassWithMethodWithDynamicLinqTypeAttribute.GetAge)}(10)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(typeof(CustomClassWithMethodWithDynamicLinqTypeAttribute), null, expression);
        var del = lambdaExpression.Compile();
        var result = (int?)del.DynamicInvoke(context);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomInterface_WhenInterfaceHasDynamicLinqTypeAttribute_ShouldWorkCorrect()
    {
        // Arrange
        var context = new CustomClassImplementingInterface();
        var expression = $"{nameof(ICustomInterfaceWithMethodWithDynamicLinqTypeAttribute.GetAge)}(10)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(typeof(ICustomInterfaceWithMethodWithDynamicLinqTypeAttribute), null, expression);
        var del = lambdaExpression.Compile();
        var result = (int?)del.DynamicInvoke(context);

        // Assert
        result.Should().Be(10);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomMethod_WhenClassDoesNotHaveDynamicLinqTypeAttribute_ShouldThrowException()
    {
        // Assign
        var expression = $"{nameof(CustomClassWithMethod.GetAge)}(10)";

        // Act
        Action action = () => DynamicExpressionParser.ParseLambda(typeof(CustomClassWithMethod), null, expression);

        // Assert
        action.Should().Throw<ParseException>().WithMessage("Method 'GetAge' on type 'CustomClassWithMethod' is not accessible.");
    }

    // [Fact]
    public void DynamicExpressionParser_ParseLambda_With_InnerStringLiteral()
    {
        // Assign
        var originalTrueValue = "simple + \"quoted\"";
        var doubleQuotedTrueValue = "simple + \"\"quoted\"\"";
        var expressionText = $"iif(1>0, \"{doubleQuotedTrueValue}\", \"false\")";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(string), null, expressionText);
        var del = lambda.Compile();
        var result = del.DynamicInvoke(string.Empty);

        // Assert
        result.Should().Be(originalTrueValue);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Guid_Equals_Null()
    {
        // Arrange
        var user = new User();
        var guidEmpty = Guid.Empty;
        var someId = Guid.NewGuid();
        var expressionText = $"iif(@0.Id == null, @0.Id == Guid.Parse(\"{someId}\"), Id == Id)";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(User), null, expressionText, user);
        var boolLambda = lambda as Expression<Func<User, bool>>;
        Assert.NotNull(boolLambda);

        var del = lambda.Compile();
        var result = (bool)del.DynamicInvoke(user)!;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Null_Equals_Guid()
    {
        // Arrange
        var user = new User();
        var someId = Guid.NewGuid();
        var expressionText = $"iif(null == @0.Id, @0.Id == Guid.Parse(\"{someId}\"), Id == Id)";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(User), null, expressionText, user);
        var boolLambda = lambda as Expression<Func<User, bool>>;
        Assert.NotNull(boolLambda);

        var del = lambda.Compile();
        var result = (bool)del.DynamicInvoke(user)!;

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_DateTime_Equals_String()
    {
        // Arrange
        var someDateTime = "2022-03-02";
        var user = new Person
        {
            D = new DateTime(2022, 3, 2)
        };
        var expressionText = $"D == \"{someDateTime}\"";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(Person), null, expressionText, user);
        var dtLambda = lambda as Expression<Func<Person, bool>>;
        Assert.NotNull(dtLambda);

        var del = lambda.Compile();
        var result = (bool?)del.DynamicInvoke(user);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_DateTime_UtcNow_AddHours_ToString_Issue675()
    {
        // Arrange
        var expressionText = "DateTime.UtcNow.AddHours(2).ToString(\"o\")";
        var parameterExpression = Expression.Parameter(typeof(string));

        // Act
        var lambda = DynamicExpressionParser.ParseLambda([parameterExpression], typeof(object), expressionText);

        // Assert
        lambda.Should().NotBeNull();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Guid_Equals_String()
    {
        // Arrange
        var someId = Guid.NewGuid();
        var anotherId = Guid.NewGuid();
        var user = new User
        {
            Id = someId
        };
        var guidEmpty = Guid.Empty;
        var expressionText = $"iif(@0.Id == \"{someId}\", Guid.Parse(\"{guidEmpty}\"), Guid.Parse(\"{anotherId}\"))";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(typeof(User), null, expressionText, user);
        var guidLambda = lambda as Expression<Func<User, Guid>>;
        Assert.NotNull(guidLambda);

        var del = lambda.Compile();
        var result = (Guid?)del.DynamicInvoke(user);

        // Assert
        Assert.Equal(guidEmpty, result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Concat_String_CustomType()
    {
        // Arrange
        var name = "name1";
        var note = "note1";
        var textHolder = new TextHolder(name, note);
        var expressionText = "Name + \" (\" + Note + \")\"";

        // Act 1
        var lambda = DynamicExpressionParser.ParseLambda(typeof(TextHolder), null, expressionText, textHolder);
        var stringLambda = lambda as Expression<Func<TextHolder, string>>;

        // Assert 1
        Assert.NotNull(stringLambda);

        // Act 2
        var del = lambda.Compile();
        var result = (string?)del.DynamicInvoke(textHolder);

        // Assert 2
        Assert.Equal("name1 (note1)", result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Concat_CustomType_String()
    {
        // Arrange
        var name = "name1";
        var note = "note1";
        var textHolder = new TextHolder(name, note);
        var expressionText = "Note + \" (\" + Name + \")\"";

        // Act 1
        var lambda = DynamicExpressionParser.ParseLambda(typeof(TextHolder), null, expressionText, textHolder);
        var stringLambda = lambda as Expression<Func<TextHolder, string>>;

        // Assert 1
        Assert.NotNull(stringLambda);

        // Act 2
        var del = lambda.Compile();
        var result = (string?)del.DynamicInvoke(textHolder);

        // Assert 2
        Assert.Equal("note1 (name1)", result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_One_Way_Implicit_Conversions()
    {
        // Arrange
        var testString = "test";
        var testInt = 6;
        var container = new TestImplicitConversionContainer(testString, new CustomClassWithReversedImplicitConversion(testString), testInt, new CustomClassWithReversedValueTypeImplicitConversion(testInt));

        var expressionTextString = $"OneWay == \"{testString}\"";
        var expressionTextReversed = $"Reversed == \"{testString}\"";
        var expressionTextValueType = $"ValueType == {testInt}";
        var expressionTextReversedValueType = $"ReversedValueType == {testInt}";

        var invertedExpressionTextString = $"\"{testString}\" == OneWay";
        var invertedExpressionTextReversed = $"\"{testString}\" == Reversed";
        var invertedExpressionTextValueType = $"{testInt} == ValueType";
        var invertedExpressionTextReversedValueType = $"{testInt} == ReversedValueType";

        // Act 1
        var lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, expressionTextString);

        // Assert 1
        Assert.NotNull(lambda);

        // Act 2
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, expressionTextReversed);

        // Assert 2
        Assert.NotNull(lambda);

        // Act 3
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, expressionTextValueType);

        // Assert 3
        Assert.NotNull(lambda);

        // Act 4
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, expressionTextReversedValueType);

        // Assert 4
        Assert.NotNull(lambda);

        // Act 5
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, invertedExpressionTextString);

        // Assert 5
        Assert.NotNull(lambda);

        // Act 6
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, invertedExpressionTextReversed);

        // Assert 6
        Assert.NotNull(lambda);

        // Act 7
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, invertedExpressionTextValueType);

        // Assert 7
        Assert.NotNull(lambda);

        // Act 8
        lambda = DynamicExpressionParser.ParseLambda<TestImplicitConversionContainer, bool>(ParsingConfig.Default, false, invertedExpressionTextReversedValueType);

        // Assert 8
        Assert.NotNull(lambda);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_With_Implicit_Operator_In_Method_Argument()
    {
        // Arrange - Method takes a MyStructWithImplicitOperator but we pass a string literal
        var expression = $"{nameof(MyMethodsWithImplicitOperatorSupport)}.{nameof(MyMethodsWithImplicitOperatorSupport.UsesMyStructWithImplicitOperator)}(\"Foo\")";

        // Act
        var parser = new ExpressionParser(parameters: [], expression, values: [], ParsingConfig.Default);
        var parsedExpression = parser.Parse(typeof(string));
        var lambda = Expression.Lambda<Func<string>>(parsedExpression);
        var method = lambda.Compile();
        var result = method();

        // Assert
        Assert.Equal("Foo", result);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StaticClassWithStaticPropertyWithSameNameAsNormalProperty()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User
        {
            Id = new Guid("854f6ac8-71f9-4f79-8cd7-3ca46eaa02e6")
        };

        var expressionText = "Id == System.Linq.Dynamic.Core.Tests.Helpers.Models.UserInfo.Key";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText);
        var boolExpression = (Expression<Func<User, bool>>)lambdaExpression;

        var del = boolExpression.Compile();
        var result = (bool?)del.DynamicInvoke(user);

        // Assert
        result.Should().Be(false);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StaticClassWithStaticProperty()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User
        {
            Id = new Guid("854f6ac8-71f9-4f79-8cd7-3ca46eaa02e6")
        };

        var expressionText = "Id == StaticHelper.NewStaticGuid";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText);
        var boolExpression = (Expression<Func<User, bool>>)lambdaExpression;

        var del = boolExpression.Compile();
        var result = (bool?)del.DynamicInvoke(user);

        // Assert
        result.Should().Be(false);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NestedStaticClassWithStaticProperty()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User
        {
            Id = new Guid("854f6ac8-71f9-4f79-8cd7-3ca46eaa02e6")
        };

        var expressionText = "Id == StaticHelper.Nested.NewNestedStaticProperty";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText);
        var boolExpression = (Expression<Func<User, bool>>)lambdaExpression;

        var del = boolExpression.Compile();
        var result = (bool?)del.DynamicInvoke(user);

        // Assert
        result.Should().Be(false);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NestedStaticClassWithStaticMethod()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User
        {
            Id = new Guid("854f6ac8-71f9-4f79-8cd7-3ca46eaa02e6")
        };

        var expressionText = "Id == StaticHelper.Nested.NewNestedStaticMethod()";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText);
        var boolExpression = (Expression<Func<User, bool>>)lambdaExpression;

        var del = boolExpression.Compile();
        var result = (bool?)del.DynamicInvoke(user);

        // Assert
        result.Should().Be(false);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Operator_Less_Greater_With_Guids()
    {
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        // Arrange
        var someId = Guid.NewGuid();
        var anotherId = Guid.NewGuid();
        var user = new User
        {
            Id = someId
        };
        var guidEmpty = Guid.Empty;
        var expressionText = $"iif(@0.Id == StaticHelper.GetGuid(\"name\"), Guid.Parse(\"{guidEmpty}\"), Guid.Parse(\"{anotherId}\"))";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText, user);
        var guidLambda = (Expression<Func<User, Guid>>)lambda;

        var del = guidLambda.Compile();
        var result = (Guid?)del.DynamicInvoke(user);

        // Assert
        result.Should().Be(anotherId);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomType_Method_With_ExpressionString()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User();

        // Act : char
        var expressionTextChar = "StaticHelper.Filter(\"C == 'c'\")";
        var lambdaChar = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionTextChar, user);
        var funcChar = (Expression<Func<User, string>>)lambdaChar;

        var delegateChar = funcChar.Compile();
        var resultChar = (string?)delegateChar.DynamicInvoke(user);

        // Assert : int
        resultChar.Should().Be("C == 'c'");

        // Act : int
        var expressionTextIncome = "StaticHelper.Filter(\"Income == 5\")";
        var lambdaIncome = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionTextIncome, user);
        var funcIncome = (Expression<Func<User, string>>)lambdaIncome;

        var delegateIncome = funcIncome.Compile();
        var resultIncome = (string?)delegateIncome.DynamicInvoke(user);

        // Assert : int
        resultIncome.Should().Be("Income == 5");

        // Act : string
        // Replace  "   with \"
        // Replace \"   with \\\"
        StaticHelper.Filter("UserName == \"x\"");
        var expressionTextUserName = "StaticHelper.Filter(\"UserName == \\\"x\\\"\")";
        var lambdaUserName = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionTextUserName, user);
        var funcUserName = (Expression<Func<User, string>>)lambdaUserName;

        var delegateUserName = funcUserName.Compile();
        var resultUserName = (string?)delegateUserName.DynamicInvoke(user);

        // Assert : string
        resultUserName.Should().Be(@"UserName == ""x""");

        // Act : string
        // Replace  "   with \"
        // Replace \"   with \"\"
        var configNonDefault = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider(),
            StringLiteralParsing = StringLiteralParsingType.EscapeDoubleQuoteByTwoDoubleQuotes
        };
        expressionTextUserName = "StaticHelper.Filter(\"UserName == \"\"x\"\"\")";
        lambdaUserName = DynamicExpressionParser.ParseLambda(configNonDefault, typeof(User), null, expressionTextUserName, user);
        funcUserName = (Expression<Func<User, string>>)lambdaUserName;

        delegateUserName = funcUserName.Compile();
        resultUserName = (string?)delegateUserName.DynamicInvoke(user);

        // Assert : string
        resultUserName.Should().Be(@"UserName == ""x""");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_CustomType_Method_With_ComplexExpressionString()
    {
        // Arrange
        var config = new ParsingConfig
        {
            CustomTypeProvider = new TestCustomTypeProvider()
        };

        var user = new User();

        // Replace  "   with   \"
        // Replace \"   with \\\"
        var _ = StaticHelper.In(Guid.NewGuid(), StaticHelper.SubSelect("Identity", "LegalPerson", "StaticHelper.In(ParentId, StaticHelper.SubSelect(  \"LegalPersonId\",     \"PointSiteTD\",     \"Identity = 5\",   \"\"))     ", ""));
        var expressionText = "StaticHelper.In(Id,             StaticHelper.SubSelect(\"Identity\", \"LegalPerson\", \"StaticHelper.In(ParentId, StaticHelper.SubSelect(\\\"LegalPersonId\\\", \\\"PointSiteTD\\\", \\\"Identity = 5\\\", \\\"\\\"))\", \"\"))";

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(config, typeof(User), null, expressionText, user);
        var func = (Expression<Func<User, bool>>)lambda;

        var compile = func.Compile();
        var result = (bool?)compile.DynamicInvoke(user);

        // Assert
        result.Should().Be(false);
    }

    [Theory]
    [InlineData(true, "c => c.Age == 8", "c => (c.Age == ")]
    [InlineData(true, "c => c.Name == \"test\"", "c => (c.Name == \"test\")")]
    [InlineData(false, "c => c.Age == 8", "Param_0 => (Param_0.Age == ")]
    [InlineData(false, "c => c.Name == \"test\"", "Param_0 => (Param_0.Name == \"test\")")]
    public void DynamicExpressionParser_ParseLambda_RenameParameterExpression(bool renameParameterExpression, string expressionAsString, string expected)
    {
        // Arrange
        var config = new ParsingConfig
        {
            RenameParameterExpression = renameParameterExpression
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<ComplexParseLambda1Result, bool>(config, true, expressionAsString);
        var result = expression.ToString();

        // Assert
        result.Should().Contain(expected);
    }

    [Theory]
    [InlineData("c => c.Age == 8", "([a-z]{16}) =\\> \\(\\1\\.Age == .+")]
    [InlineData("c => c.Name == \"test\"", "([a-z]{16}) =\\> \\(\\1\\.Name == \"test\"\\)")]
    public void DynamicExpressionParser_ParseLambda_RenameEmptyParameterExpressionNames(string expressionAsString, string expected)
    {
        // Arrange
        var config = new ParsingConfig
        {
            RenameEmptyParameterExpressionNames = true
        };

        // Act
        var expression = DynamicExpressionParser.ParseLambda<ComplexParseLambda1Result, bool>(config, true, expressionAsString);
        var result = expression.ToString();

        // Assert
        result.Should().MatchRegex(expected);
    }

    [Theory]
    [InlineData(@"p0.Equals(""Testing"", 3)", "testinG", true)]
    [InlineData(@"p0.Equals(""Testing"", StringComparison.InvariantCultureIgnoreCase)", "testinG", true)]
    public void DynamicExpressionParser_ParseLambda_StringEquals(string expressionAsString, string testValue, bool expectedResult)
    {
        // Arrange
        var p0 = Expression.Parameter(typeof(string), "p0");

        // Act
        var expression = DynamicExpressionParser.ParseLambda([p0], typeof(bool), expressionAsString);
        var del = expression.Compile();
        var result = del.DynamicInvoke(testValue) as bool?;

        // Assert
        result.Should().Be(expectedResult);
    }

    // #799
    [Theory]
    [InlineData(@"UserName.Equals(""Testing"", 3) and Income > 0")]
    [InlineData(@"UserName.Equals(""Testing"", StringComparison.InvariantCultureIgnoreCase) and Income > 0")]
    [InlineData(@"Income > 0 && UserName.Equals(""Testing"", 3)")]
    [InlineData(@"Income > 0 && UserName.Equals(""Testing"", StringComparison.InvariantCultureIgnoreCase)")]
    public void DynamicExpressionParser_ParseLambda_StringEquals_WithCombinedCondition(string expressionAsString)
    {
        // Arrange
        var u = Expression.Parameter(typeof(User), "u");

        // Act
        var expression = DynamicExpressionParser.ParseLambda([u], typeof(bool), expressionAsString);
        var del = expression.Compile();
        var result = del.DynamicInvoke(new User { UserName = "testinG", Income = 10 }) as bool?;

        // Assert
        result.Should().Be(true);
    }

    // #803
    [Fact]
    public void DynamicExpressionParser_ParseLambda_Calling_Equals_On_ConstantString()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(MyClass), "myClass")
        };

        var invokerArguments = new object[]
        {
            new MyClass { Name = "Foo" }
        };

        // Act
        var expression = "Name == \"test\" || Name.ToLower() == \"abc\" or \"foo\".Equals(it.Name, StringComparison.OrdinalIgnoreCase)";
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameters, null, expression);
        var del = lambdaExpression.Compile();
        var result = del.DynamicInvoke(invokerArguments);

        // Assert
        result.Should().Be(true);
    }

    // #810
    [Fact]
    public void DynamicExpressionParser_ParseLambda_Calling_ToLower_On_String()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(MyClass), "myClass")
        };

        var invokerArguments = new object[]
        {
            new MyClass
            {
                Name = "Foo",
                Description = "Bar"
            }
        };

        // Act
        var expression = "(Name != null && Convert.ToString(Name).ToLower().Contains(\"foo\")) or (Description != null && Convert.ToString(Description).ToLower().Contains(\"bar\"))";
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameters, null, expression);
        var del = lambdaExpression.Compile();
        var result = del.DynamicInvoke(invokerArguments);

        // Assert
        result.Should().Be(true);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_StringEquals_WithMemberString()
    {
        // Arrange
        var parameters = new[]
        {
            Expression.Parameter(typeof(MyClass), "myClass")
        };

        var invokerArguments = new List<object>
        {
            new MyClass { Name = "Foo" }
        };

        // Act
        var expression = "Name == \"test\" || Name.Equals(\"foo\", StringComparison.OrdinalIgnoreCase)";
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameters, null, expression);
        var del = lambdaExpression.Compile();
        var result = del.DynamicInvoke(invokerArguments.ToArray());

        // Assert
        result.Should().Be(true);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NullPropagation_InstanceMethod_0_Arguments()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(Foo)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expression = "np(FooValue.Zero().Length)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(Foo), null, expression, new Foo());

        // Assert
#if NETCOREAPP3_1_OR_GREATER || NET6_0_OR_GREATER
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.Zero() != null)), Convert(Param_0.FooValue.Zero().Length, Nullable`1), null)");
#else
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.Zero() != null)), Convert(Param_0.FooValue.Zero().Length), null)");
#endif
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NullPropagation_InstanceMethod_1_Argument()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(Foo)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expression = "np(FooValue.One(1).Length)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(Foo), null, expression, new Foo());

        // Assert
#if NETCOREAPP3_1_OR_GREATER || NET6_0_OR_GREATER
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.One(1) != null)), Convert(Param_0.FooValue.One(1).Length, Nullable`1), null)");
#else
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.One(1) != null)), Convert(Param_0.FooValue.One(1).Length), null)");
#endif
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NullPropagation_InstanceMethod_2_Arguments()
    {
        // Arrange
        var customTypeProvider = new Mock<IDynamicLinqCustomTypeProvider>();
        customTypeProvider.Setup(c => c.GetCustomTypes()).Returns([typeof(Foo)]);
        var config = new ParsingConfig
        {
            CustomTypeProvider = customTypeProvider.Object
        };
        var expression = "np(FooValue.Two(1, 42).Length)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(config, typeof(Foo), null, expression, new Foo());

        // Assert
#if NETCOREAPP3_1_OR_GREATER || NET6_0_OR_GREATER
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.Two(1, 42) != null)), Convert(Param_0.FooValue.Two(1, 42).Length, Nullable`1), null)");
#else
        lambdaExpression.ToString().Should().Be("Param_0 => IIF((((Param_0 != null) AndAlso (Param_0.FooValue != null)) AndAlso (Param_0.FooValue.Two(1, 42) != null)), Convert(Param_0.FooValue.Two(1, 42).Length), null)");
#endif
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_NullPropagation_MethodCallExpression()
    {
        // Arrange
        var myClass = new MyClass();
        var dataSource = new { MyClasses = new[] { myClass, null } };

        var expressionText = "np(MyClasses.FirstOrDefault())";

        // Act
        var expression = DynamicExpressionParser.ParseLambda(ParsingConfig.Default, dataSource.GetType(), typeof(MyClass), expressionText);
        var del = expression.Compile();
        var result = del.DynamicInvoke(dataSource) as MyClass;

        // Assert
        result.Should().Be(myClass);
    }

    [Theory]
    [InlineData("np(MyClasses.FirstOrDefault().Name)")]
    [InlineData("np(MyClasses.FirstOrDefault(Name == \"a\").Name)")]
    public void DynamicExpressionParser_ParseLambda_NullPropagation_MethodCallExpression_With_Property(string expressionText)
    {
        // Arrange
        var dataSource = new MyClass();

        // Act
        var expression = DynamicExpressionParser.ParseLambda(ParsingConfig.Default, dataSource.GetType(), typeof(string), expressionText);
        var del = expression.Compile();
        var result = del.DynamicInvoke(dataSource) as string;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_ActionDelegate_VoidMethodCallExpression()
    {
        // Arrange
        var dataSource = new MyClass();
        var expressionText = "it.Bar()";
        var parsingConfig = new ParsingConfig { CustomTypeProvider = new MyClassCustomTypeProvider() };
        dataSource.Name.Should().BeNull();

        // Act
        var expression = DynamicExpressionParser.ParseLambda(typeof(Action<MyClass>), parsingConfig, dataSource.GetType(), null, expressionText);
        var del = expression.Compile();
        del.DynamicInvoke(dataSource);

        // Assert
        dataSource.Name.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_String_TrimEnd_0_Parameters()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda<string, bool>(new ParsingConfig(), false, "TrimEnd().EndsWith(@0)", "test");

        var @delegate = expression.Compile();

        var result = (bool)@delegate.DynamicInvoke("This is a test  ")!;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_String_TrimEnd_1_Parameter()
    {
        // Act
        var expression = DynamicExpressionParser.ParseLambda<string, bool>(new ParsingConfig(), false, "TrimEnd('.').EndsWith(@0)", "test");

        var @delegate = expression.Compile();

        var result = (bool)@delegate.DynamicInvoke("This is a test...")!;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_GenericExtensionMethod()
    {
        // Arrange
        var testList = User.GenerateSampleModels(51);
        var config = new ParsingConfig
        {
            CustomTypeProvider = new DefaultDynamicLinqCustomTypeProviderForGenericExtensionMethod(),
            PrioritizePropertyOrFieldOverTheType = true
        };

        // Act
        var query = "x => MethodsItemExtension.Functions.EfCoreCollate(x.UserName, \"tlh-KX\")==\"User4\" || MethodsItemExtension.Functions.EfCoreCollate(x.UserName, \"tlh-KX\")==\"User2\"";
        var expression = DynamicExpressionParser.ParseLambda<User, bool>(config, false, query);
        var del = expression.Compile();

        var result = Enumerable.Where(testList, del);

        var expected = testList.Where(x => new[] { "User4", "User2" }.Contains(x.UserName)).ToList();

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(expected.Count);
        result.Should().Equal(expected);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Action()
    {
        // Arrange
        var action = (Action<int>)DynamicExpressionParser.ParseLambda(typeof(Action<int>), [Expression.Parameter(typeof(int), "x")
        ], typeof(int), "x + 1").Compile();

        // Act
        action(3);
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_Func()
    {
        // Arrange
        var func = (Func<int, int>)DynamicExpressionParser.ParseLambda(
            typeof(Func<int, int>),
            [
                Expression.Parameter(typeof(int), "x")
            ],
            typeof(int),
            "x + 1"
        ).Compile();

        // Act
        var result = func(4);

        // Assert
        result.Should().Be(5);
    }

    [Theory]
    [InlineData("value", "value != null && value == 1", 1, true)]
    [InlineData("value", "value != null && value == 1", 5, false)]
    [InlineData("x", "value != null && value == 1", 1, true)]
    [InlineData("x", "value != null && value == 1", 5, false)]
    [InlineData(null, "value != null && value == 1", 1, true)]
    [InlineData(null, "value != null && value == 1", 5, false)]
    [InlineData("value", "value => value != null && value == 1", 1, true)]
    [InlineData("value", "value => value != null && value == 1", 5, false)]
    public void DynamicExpressionParser_ParseLambda_Func2(string? paramName, string test, int? input, bool expected)
    {
        // Arrange
        var nullableType = typeof(int?);
        var delegateType = typeof(Func<,>).MakeGenericType(nullableType, typeof(bool));
        var valueParameter = paramName is not null ? Expression.Parameter(nullableType, paramName) : Expression.Parameter(nullableType);

        // Act 1
        var expression = DynamicExpressionParser.ParseLambda(
            delegateType,
            new ParsingConfig(),
            [valueParameter],
            typeof(bool),
            test
        );

        // Act 2
        var compiledExpression = expression.Compile();
        var result = compiledExpression.DynamicInvoke(input);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void DynamicExpressionParser_ParseComparisonOperator_DynamicClass_For_String()
    {
        // Arrange
        var cc = "firstValue".ToCharArray();
        var field = new
        {
            Name = "firstName",
            Value = new string(cc)
        };

        var props = new DynamicProperty[]
        {
            new DynamicProperty(field.Name, typeof(string))
        };

        var type = DynamicClassFactory.CreateType(props);

        var dynamicClass = (DynamicClass)Activator.CreateInstance(type)!;
        dynamicClass.SetDynamicPropertyValue(field.Name, field.Value);

        // Act 1
        var parameters = new[] { Expression.Parameter(type, "x") };
        var expression = DynamicExpressionParser.ParseLambda(null, new ParsingConfig(), true, parameters, null, "firstName eq \"firstValue\"");

        var @delegate = expression.Compile();

        var result = (bool)@delegate.DynamicInvoke(dynamicClass)!;

        // Assert 1
        result.Should().BeTrue();

        // Arrange 2
        var array = new[] { field }.AsQueryable();

        // Act 2
        var isValid = array.Select("it").Any("Value eq \"firstValue\"");

        // Assert 2
        isValid.Should().BeTrue();
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_HandleStringArray_For_StringJoin()
    {
        // Arrange
        var strArray = new[] { "a", "b", "c" };
        var parameterExpressions = new List<ParameterExpression>
        {
            Expression.Parameter(strArray.GetType(), "strArray")
        };

        var expression = "string.Join(\",\", strArray)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameterExpressions.ToArray(), null, expression);
        var @delegate = lambdaExpression.Compile();
        var result = (string)@delegate.DynamicInvoke([strArray])!;

        // Assert
        result.Should().Be("a,b,c");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_HandleObjectArray_For_StringJoin()
    {
        // Arrange
        var objectArray = new object[] { 1, 2, 3 };
        var parameterExpressions = new List<ParameterExpression>
        {
            Expression.Parameter(objectArray.GetType(), "objectArray")
        };

        var expression = "string.Join(\",\", objectArray)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameterExpressions.ToArray(), null, expression);
        var @delegate = lambdaExpression.Compile();
        var result = (string?)@delegate.DynamicInvoke([objectArray]);

        // Assert
        result.Should().Be("1,2,3");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_HandleIntArray_For_StringJoin()
    {
        // Arrange
        var intArray = new[] { 1, 2, 3 };
        var parameterExpressions = new List<ParameterExpression>
        {
            Expression.Parameter(intArray.GetType(), "intArray")
        };

        var expression = "string.Join(\",\", intArray)";

        // Act
        var lambdaExpression = DynamicExpressionParser.ParseLambda(parameterExpressions.ToArray(), null, expression);
        var @delegate = lambdaExpression.Compile();
        var result = (string?)@delegate.DynamicInvoke(intArray);

        // Assert
        result.Should().Be("1,2,3");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_LambdaParameter_SameNameAsDynamicType()
    {
        // Act
        DynamicExpressionParser.ParseLambda<bool>(new ParsingConfig(), false, "new[]{1,2,3}.Any(z => z > 0)");
    }

    // https://github.com/zzzprojects/System.Linq.Dynamic.Core/issues/701
    [Fact]
    public void DynamicExpressionParser_ParseLambda_NestedObjectInitialization()
    {
        // Arrange
        var srcType = typeof(CustomerForNestedNewTest);

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(ParsingConfig.DefaultEFCore21, srcType, srcType, "new (new (3 as Id) as CurrentDepartment)");
        var @delegate = lambda.Compile();
        var result = (CustomerForNestedNewTest)@delegate.DynamicInvoke(new CustomerForNestedNewTest())!;

        // Assert
        result.Should().NotBeNull();
        result.CurrentDepartment.Should().NotBeNull();
        result.CurrentDepartment!.Id.Should().Be(3);
    }

    // https://github.com/zzzprojects/System.Linq.Dynamic.Core/issues/701
    [Fact]
    public void DynamicExpressionParser_ParseLambda_NestedObjectInitialization_ThreeLevelsDeep()
    {
        // Arrange — exercises the recursive TryRebuildMemberInitExpression path.
        // The parser propagates _resultType (CustomerForNestedNewTest) into all nested new
        // expressions. The middle "new (new (3 as Id) as Sub)" therefore builds a
        // MIE<Customer>{ Sub = MIE<Department>{Id=3} }.  When the outer new binds that to its own
        // "Sub" property (type DepartmentForNestedNewTest), TryRebuildMemberInitExpression is
        // called and encounters the inner MIE<Department>{Id=3} binding — a MemberInitExpression
        // itself — which triggers the recursive call to rebuild it for SubDepartmentForNestedNewTest.
        var srcType = typeof(CustomerForNestedNewTest);

        // Act
        var lambda = DynamicExpressionParser.ParseLambda(ParsingConfig.DefaultEFCore21, srcType, srcType,
            "new (new (new (3 as Id) as Sub) as Sub)");
        var @delegate = lambda.Compile();
        var result = (CustomerForNestedNewTest)@delegate.DynamicInvoke(new CustomerForNestedNewTest())!;

        // Assert
        result.Should().NotBeNull();
        result.Sub.Should().NotBeNull();
        result.Sub!.Sub.Should().NotBeNull();
        result.Sub.Sub!.Id.Should().Be(3);
    }

    public class CustomerForNestedNewTest
    {
        public int Id { get; set; }
        public DepartmentForNestedNewTest? CurrentDepartment { get; set; }
        public DepartmentForNestedNewTest? Sub { get; set; }
    }

    public class DepartmentForNestedNewTest
    {
        public int Id { get; set; }
        public SubDepartmentForNestedNewTest? Sub { get; set; }
    }

    public class SubDepartmentForNestedNewTest
    {
        public int Id { get; set; }
    }

    public class DefaultDynamicLinqCustomTypeProviderForGenericExtensionMethod : DefaultDynamicLinqCustomTypeProvider
    {
        public DefaultDynamicLinqCustomTypeProviderForGenericExtensionMethod() : base(ParsingConfig.Default)
        {
        }

        public override HashSet<Type> GetCustomTypes() =>
            [.. base.GetCustomTypes(), typeof(Methods), typeof(MethodsItemExtension)];
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_MaxExpressionDepthExceeded_ThrowsParseException()
    {
        // Arrange
        var config = new ParsingConfig { MaxExpressionDepth = 3 };
        var expression = new string('(', 4) + "1" + new string(')', 4);

        // Act
        Action action = () => DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, expression);

        // Assert
        action.Should().Throw<ParseException>().WithMessage("*maximum nesting depth*");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_MaxExpressionDepthNotExceeded()
    {
        var config = new ParsingConfig { MaxExpressionDepth = 3 };
        var expression = new string('(', 3) + "1" + new string(')', 3);

        var lambda = DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, expression);

        lambda.Body.Should().NotBeNull();
    }

    [Theory]
    [InlineData("int(int(int(1)))", "int(int(int(int(1))))")]
    [InlineData("new(new(new(1 as Value) as Value) as Value)", "new(new(new(new(1 as Value) as Value) as Value) as Value)")]
    [InlineData("true ? true ? true ? 1 : 2 : 3 : 4", "true ? true ? true ? true ? 1 : 2 : 3 : 4 : 5")]
    [InlineData("\"a\" ?? \"b\" ?? \"c\" ?? \"d\"", "\"a\" ?? \"b\" ?? \"c\" ?? \"d\" ?? \"e\"")]
    [InlineData("!!!true", "!!!!true")]
    [InlineData("---1", "----1")]
    [InlineData("!(!true)", "!(!(true))")]
    public void DynamicExpressionParser_ParseLambda_MaxExpressionDepth_TracksRecursiveConstructs(string atLimit, string overLimit)
    {
        var config = new ParsingConfig { MaxExpressionDepth = 3 };

        DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, atLimit).Body.Should().NotBeNull();
        Action action = () => DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, overLimit);
        action.Should().Throw<ParseException>().WithMessage("*maximum nesting depth of 3*");
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_MaxExpressionDepth_IsRestoredBetweenSiblingExpressions()
    {
        var config = new ParsingConfig { MaxExpressionDepth = 2 };

        var lambda = DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, "(!true) == (!false)");

        lambda.Body.Should().NotBeNull();
    }

    [Theory]
    [InlineData(1)]
    [InlineData(8)]
    public void DynamicExpressionParser_ParseLambda_DefaultMaxExpressionDepth_RejectsDeepExpressions(int stackSizeMb)
    {
        var expressions = new[]
        {
            new string('(', 2000) + "1" + new string(')', 2000),
            string.Concat(Enumerable.Repeat("int(", 2000)) + "1" + new string(')', 2000),
            new string('!', 2000) + "true",
            string.Concat(Enumerable.Repeat("true ? 1 : ", 2000)) + "1"
        };

        var exceptions = new Exception?[expressions.Length];
        var thread = new Threading.Thread(() =>
        {
            for (var i = 0; i < expressions.Length; i++)
            {
                var expression = expressions[i];
                exceptions[i] = Record.Exception(() => DynamicExpressionParser.ParseLambda(Array.Empty<ParameterExpression>(), null, expression));
            }
        }, stackSizeMb * 1024 * 1024);
        thread.Start();
        thread.Join();

        exceptions.Should().OnlyContain(exception => exception is ParseException &&
            (exception.Message.Contains("maximum nesting depth of 128") ||
             (stackSizeMb == 1 && exception.Message.Contains("available execution stack is insufficient"))));
    }

    [Fact]
    public void DynamicExpressionParser_ParseLambda_InsufficientExecutionStack_ThrowsParseException()
    {
        var config = new ParsingConfig { MaxExpressionDepth = 10000 };
        var expression = string.Concat(Enumerable.Repeat("int(", 2000)) + "1" + new string(')', 2000);
        Exception? exception = null;
        var thread = new System.Threading.Thread(() =>
        {
            exception = Record.Exception(() => DynamicExpressionParser.ParseLambda(config, Array.Empty<ParameterExpression>(), null, expression));
        }, 1024 * 1024);
        thread.Start();
        thread.Join();

        exception.Should().BeOfType<ParseException>().Which.Message.Should().Contain("available execution stack is insufficient");
    }
}