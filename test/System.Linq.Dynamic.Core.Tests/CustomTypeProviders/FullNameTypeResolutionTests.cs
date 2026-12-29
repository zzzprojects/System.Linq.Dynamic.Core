using System.Collections.Generic;
using System.Linq.Dynamic.Core.CustomTypeProviders;
using System.Linq.Dynamic.Core.Tests.TestClasses;
using System.Reflection;
using System.Reflection.Emit;
using FluentAssertions;
using Moq;
using Xunit;

namespace System.Linq.Dynamic.Core.Tests.CustomTypeProviders;

public class FullNameTypeResolutionTests
{
    [Fact]
    public void ResolveType_AnnotatedNonPublicType_ReturnsType()
    {
        // Arrange
        var provider = new TestProvider([]);
        var expected = typeof(TestClassWithDynamicLinqAttribute);

        // Act
        var result = provider.Resolve([expected.Assembly], expected.FullName!);

        // Assert
        result.Should().Be(expected);
    }

    [Fact]
    public void ResolveType_UnannotatedType_IsNotResolvedUnlessAdditional()
    {
        // Arrange
        var expected = typeof(FullNameTypeResolutionTests);
        var withoutAdditionalTypes = new TestProvider([]);
        var withAdditionalTypes = new TestProvider([expected]);

        // Act
        var notRegistered = withoutAdditionalTypes.Resolve([expected.Assembly], expected.FullName!);
        var registered = withAdditionalTypes.Resolve([expected.Assembly], expected.FullName!);

        // Assert
        notRegistered.Should().BeNull();
        registered.Should().Be(expected);
    }

    [Fact]
    public void ResolveType_AdditionalTypeWithSameFullName_DoesNotOverrideAnnotatedType()
    {
        // Arrange
        var expected = typeof(TestClassWithDynamicLinqAttribute);
        var additionalType = new NamedType(typeof(string), expected.FullName!);
        var provider = new TestProvider([additionalType]);

        // Act
        var result = provider.Resolve([expected.Assembly], expected.FullName!);

        // Assert
        result.Should().BeSameAs(expected);
    }

    [Fact]
    public void ResolveType_DuplicateFullNames_UsesFirstAssembly()
    {
        // Arrange
        var original = typeof(TestClassWithDynamicLinqAttribute);
        var firstAssembly = new Mock<Assembly>(MockBehavior.Strict);
        var secondAssembly = new Mock<Assembly>(MockBehavior.Strict);
        firstAssembly.SetupGet(a => a.IsDynamic).Returns(false);
        secondAssembly.SetupGet(a => a.IsDynamic).Returns(false);
        var firstType = new AssemblyType(original, firstAssembly.Object);
        var secondType = new AssemblyType(original, secondAssembly.Object);
        firstAssembly.Setup(a => a.GetType(original.FullName!)).Returns(firstType);
        secondAssembly.Setup(a => a.GetType(original.FullName!)).Returns(secondType);
        var provider = new TestProvider([]);

        // Act
        var firstResult = provider.Resolve([firstAssembly.Object, secondAssembly.Object], original.FullName!);
        var secondResult = provider.Resolve([secondAssembly.Object, firstAssembly.Object], original.FullName!);

        // Assert
        firstResult.Should().BeSameAs(firstType);
        secondResult.Should().BeSameAs(secondType);
    }

    [Fact]
    public void ResolveType_ForwardedType_IsNotAttributedToForwardingAssembly()
    {
        // Arrange
        var expected = typeof(TestClassWithDynamicLinqAttribute);
        var forwardingAssembly = new Mock<Assembly>(MockBehavior.Strict);
        forwardingAssembly.SetupGet(a => a.IsDynamic).Returns(false);
        forwardingAssembly.Setup(a => a.GetType(expected.FullName!)).Returns(expected);
        var provider = new TestProvider([]);

        // Act
        var result = provider.Resolve([forwardingAssembly.Object], expected.FullName!);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ResolveType_RequiresExactFullName()
    {
        // Arrange
        var expected = typeof(TestClassWithDynamicLinqAttribute);
        var provider = new TestProvider([expected]);

        // Act
        var lowerCase = provider.Resolve([expected.Assembly], expected.FullName!.ToLowerInvariant());
        var assemblyQualified = provider.Resolve([expected.Assembly], expected.AssemblyQualifiedName!);
        var unknown = provider.Resolve([expected.Assembly], "Not.A.Real.Type");

        // Assert
        lowerCase.Should().BeNull();
        assemblyQualified.Should().BeNull();
        unknown.Should().BeNull();
    }

    [Fact]
    public void ResolveType_DoesNotEnumerateAssemblyTypes()
    {
        // Arrange
        var assembly = new Mock<Assembly>(MockBehavior.Strict);
        assembly.SetupGet(a => a.IsDynamic).Returns(false);
        assembly.Setup(a => a.GetType("Missing.Type")).Returns((Type?)null);
        var provider = new TestProvider([]);

        // Act
        var result = provider.Resolve([assembly.Object], "Missing.Type");

        // Assert
        result.Should().BeNull();
        assembly.Verify(a => a.GetType("Missing.Type"), Times.Once);
        assembly.Verify(a => a.GetTypes(), Times.Never);
    }

    [Fact]
    public void ResolveType_ReflectionLoadFailure_ContinuesToNextAssembly()
    {
        // Arrange
        var failingAssembly = new Mock<Assembly>(MockBehavior.Strict);
        failingAssembly.SetupGet(a => a.IsDynamic).Returns(false);
        var expected = typeof(TestClassWithDynamicLinqAttribute);
        failingAssembly.Setup(a => a.GetType(expected.FullName!)).Throws<TypeLoadException>();
        var provider = new TestProvider([]);

        // Act
        var result = provider.Resolve([failingAssembly.Object, expected.Assembly], expected.FullName!);

        // Assert
        result.Should().Be(expected);
        failingAssembly.Verify(a => a.GetType(expected.FullName!), Times.Once);
    }

    [Fact]
    public void ResolveType_DynamicAssembly_IsSkipped()
    {
        // Arrange
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("DynamicTypeResolutionTest"), AssemblyBuilderAccess.Run);
        var module = assembly.DefineDynamicModule("Main");
        var builder = module.DefineType("DynamicTypeResolutionTest.Marked", TypeAttributes.Public);
        builder.SetCustomAttribute(new CustomAttributeBuilder(typeof(DynamicLinqTypeAttribute).GetConstructor(Type.EmptyTypes)!, []));
        var dynamicType = builder.CreateType()!;
        var provider = new TestProvider([]);

        // Act
        var result = provider.Resolve([assembly], dynamicType.FullName!);

        // Assert
        result.Should().BeNull();
    }

    private sealed class TestProvider(IList<Type> additionalTypes) : AbstractDynamicLinqCustomTypeProvider(additionalTypes)
    {
        public Type? Resolve(IEnumerable<Assembly> assemblies, string name) => ResolveType(assemblies, name);
    }

    private sealed class NamedType(Type type, string fullName) : TypeDelegator(type)
    {
        public override string FullName => fullName;
    }

    private sealed class AssemblyType(Type type, Assembly assembly) : TypeDelegator(type)
    {
        public override Assembly Assembly => assembly;
    }
}
