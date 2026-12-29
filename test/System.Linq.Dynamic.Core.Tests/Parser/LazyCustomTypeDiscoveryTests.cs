using System.Collections.Generic;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Parser;
using System.Linq.Dynamic.Core.Parser.SupportedMethods;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using Xunit;

namespace System.Linq.Dynamic.Core.Tests.Parser;

public class LazyCustomTypeDiscoveryTests
{
    [Theory]
    [InlineData("true")]
    [InlineData("it")]
    [InlineData("int")]
    [InlineData("String")]
    public void KeywordsHelper_KnownValue_DoesNotDiscoverCustomTypes(string text)
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        var helper = new KeywordsHelper(new ParsingConfig { CustomTypeProvider = provider.Object });

        // Act
        var found = helper.TryGetValue(text, out _);

        // Assert
        found.Should().BeTrue();
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void KeywordsHelper_CustomTypes_AreLoadedOnceOnFirstFallback()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetCustomTypes()).Returns(new HashSet<Type> { typeof(Utils) });
        var helper = new KeywordsHelper(new ParsingConfig { CustomTypeProvider = provider.Object });
        provider.Verify(p => p.GetCustomTypes(), Times.Never);

        // Act
        var shortNameFound = helper.TryGetValue(nameof(Utils), out var shortName);
        var fullNameFound = helper.TryGetValue(typeof(Utils).FullName!, out var fullName);
        var wrongCaseFound = helper.TryGetValue("utils", out _);
        var unknownFound = helper.TryGetValue("NotARegisteredType", out _);

        // Assert
        shortNameFound.Should().BeTrue();
        fullNameFound.Should().BeTrue();
        shortName.Third.Should().Be(typeof(Utils));
        fullName.Third.Should().Be(typeof(Utils));
        wrongCaseFound.Should().BeFalse();
        unknownFound.Should().BeFalse();
        provider.Verify(p => p.GetCustomTypes(), Times.Once);
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void KeywordsHelper_FailedDiscovery_CanBeRetried()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.SetupSequence(p => p.GetCustomTypes())
            .Throws<InvalidOperationException>()
            .Returns(new HashSet<Type> { typeof(Utils) });
        var helper = new KeywordsHelper(new ParsingConfig { CustomTypeProvider = provider.Object });

        // Act
        Action firstLookup = () => helper.TryGetValue(nameof(Utils), out _);
        firstLookup.Should().Throw<InvalidOperationException>();
        var found = helper.TryGetValue(nameof(Utils), out var result);

        // Assert
        found.Should().BeTrue();
        result.Third.Should().Be(typeof(Utils));
        provider.Verify(p => p.GetCustomTypes(), Times.Exactly(2));
    }

    [Fact]
    public void ParseLambda_LiteralAndPredefinedMethod_DoNotDiscoverCustomTypes()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };

        // Act
        var literal = DynamicExpressionParser.ParseLambda<int, bool>(config, false, "true").Compile()(3);
        var method = DynamicExpressionParser.ParseLambda<string, bool>(config, false, "it.StartsWith(\"a\")").Compile()("abc");

        // Assert
        literal.Should().BeTrue();
        method.Should().BeTrue();
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void ParseLambda_AllowedObjectMethod_DoesNotDiscoverCustomTypes()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        var config = new ParsingConfig { CustomTypeProvider = provider.Object, AllowEqualsAndToStringMethodsOnObject = true };

        // Act
        var result = DynamicExpressionParser.ParseLambda<object, bool>(config, false, "it.Equals(null)").Compile()(new object());

        // Assert
        result.Should().BeFalse();
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void ParseLambda_DisallowedObjectMethod_RemainsInaccessible()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetCustomTypes()).Returns(new HashSet<Type>());
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };

        // Act
        Action parse = () => DynamicExpressionParser.ParseLambda<object, bool>(config, false, "it.Equals(null)");

        // Assert
        parse.Should().Throw<Exceptions.ParseException>();
        provider.Verify(p => p.GetCustomTypes(), Times.Once);
    }

    [Fact]
    public void ParseLambda_CustomType_StillResolvesAndExecutes()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetCustomTypes()).Returns(new HashSet<Type> { typeof(Utils) });
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };

        // Act
        var result = DynamicExpressionParser.ParseLambda<int, int>(config, false, "Utils.IncrementMe(it)").Compile()(4);

        // Assert
        result.Should().Be(5);
        provider.Verify(p => p.GetCustomTypes(), Times.AtLeastOnce);
    }

    [Fact]
    public void MethodFinder_ExtensionFallback_LoadsMethodsOnceForAllBaseTypes()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetExtensionMethods()).Returns(new Dictionary<Type, List<MethodInfo>>());
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };
        var finder = new MethodFinder(config, new ExpressionHelper(config));
        Expression? instance = Expression.Constant("abc");
        Expression[] args = [];

        // Act
        var count = finder.FindMethod(typeof(string), "NotAnExistingMethod", false, ref instance, ref args, out var method);

        // Assert
        count.Should().Be(0);
        method.Should().BeNull();
        provider.Verify(p => p.GetExtensionMethods(), Times.Once);
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void MethodFinder_NullReceiverType_DoesNotDiscoverExtensionMethods()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };
        var finder = new MethodFinder(config, new ExpressionHelper(config));
        Expression? instance = Expression.Constant("abc");
        Expression[] args = [];

        // Act
        var count = finder.FindMethod(null, "NotAnExistingMethod", false, ref instance, ref args, out var method);

        // Assert
        count.Should().Be(0);
        method.Should().BeNull();
        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public void ParseLambda_CustomExtensionMethod_StillResolvesAndExecutes()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetCustomTypes()).Returns(new HashSet<Type> { typeof(Utils) });
        provider.Setup(p => p.GetExtensionMethods()).Returns(new Dictionary<Type, List<MethodInfo>>
        {
            [typeof(int)] = [typeof(Utils).GetMethod(nameof(Utils.IncrementMe), [typeof(int)])!]
        });
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };

        // Act
        var result = DynamicExpressionParser.ParseLambda<int, int>(config, false, "it.IncrementMe()").Compile()(4);

        // Assert
        result.Should().Be(5);
        provider.Verify(p => p.GetExtensionMethods(), Times.Once);
    }

    [Fact]
    public void IsPredefinedType_CustomTypeFallback_LoadsTypesOnlyOnce()
    {
        // Arrange
        var provider = new Mock<IDynamicLinqCustomTypeProvider>(MockBehavior.Strict);
        provider.Setup(p => p.GetCustomTypes()).Returns(new HashSet<Type>());
        var config = new ParsingConfig { CustomTypeProvider = provider.Object };

        // Act
        var result = PredefinedTypesHelper.IsPredefinedType(config, typeof(Utils));

        // Assert
        result.Should().BeFalse();
        provider.Verify(p => p.GetCustomTypes(), Times.Once);
        provider.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExtensionMethodCache_RespectsCacheSetting(bool cacheCustomTypes)
    {
        // Arrange
        var provider = new CountingTypeProvider(cacheCustomTypes);

        // Act
        var first = provider.GetExtensionMethods();
        var second = provider.GetExtensionMethods();

        // Assert
        first[typeof(int)].Should().Contain(typeof(Utils).GetMethod(nameof(Utils.IncrementMe), [typeof(int)])!);
        if (cacheCustomTypes)
        {
            second.Should().BeSameAs(first);
            provider.Calls.Should().Be(1);
        }
        else
        {
            second.Should().NotBeSameAs(first);
            provider.Calls.Should().Be(2);
        }
    }

    [Fact]
    public void ExtensionMethodCache_ConcurrentCallers_ShareOneResult()
    {
        // Arrange
        var provider = new CountingTypeProvider(true);
        var results = new Dictionary<Type, List<MethodInfo>>[32];

        // Act
        Parallel.For(0, results.Length, i => results[i] = provider.GetExtensionMethods());

        // Assert
        results.Should().OnlyContain(result => ReferenceEquals(result, results[0]));
        results[0][typeof(int)].Should().Contain(typeof(Utils).GetMethod(nameof(Utils.IncrementMe), [typeof(int)])!);
        provider.Calls.Should().Be(1);
    }

    private sealed class CountingTypeProvider(bool cacheCustomTypes)
        : DefaultDynamicLinqCustomTypeProvider(new ParsingConfig(), cacheCustomTypes)
    {
        private int _calls;

        public int Calls => _calls;

        public override HashSet<Type> GetCustomTypes()
        {
            Interlocked.Increment(ref _calls);
            return [typeof(Utils)];
        }
    }
}