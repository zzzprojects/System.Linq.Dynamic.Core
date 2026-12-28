using System.Linq.Dynamic.Core.Tests.Helpers.Models;
using Xunit;

using FluentAssertions;
namespace System.Linq.Dynamic.Core.Tests
{
    public partial class QueryableTests
    {
        [Fact]
        public void DefaultIfEmpty()
        {
            // Arrange
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var result = queryable.DefaultIfEmpty();
            var expected = queryable.DefaultIfEmpty();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_Dynamic()
        {
            // Arrange
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var expected = queryable.Select(u => u.Roles.Where(r => r.Name == "Admin").DefaultIfEmpty().FirstOrDefault()).ToDynamicArray<object>();
            var result = queryable.Select("it.Roles.Where(r => r.Name == \"Admin\").DefaultIfEmpty().FirstOrDefault()").ToDynamicArray<object>();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_Empty()
        {
            // Arrange
            var queryable = User.GenerateSampleModels(1).Where(u => u.Income == -5).AsQueryable();

            // Act
            var result = queryable.DefaultIfEmpty();
            var expected = queryable.DefaultIfEmpty();

            // Assert
            result.Should().NotBeNull();
            expected.Should().NotBeNull();
        }

        [Fact]
        public void DefaultIfEmpty_Empty_Dynamic()
        {
            // Arrange
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var expected = queryable.Select(u => u.Roles.Where(r => r.Name == "a").DefaultIfEmpty().FirstOrDefault()).ToDynamicArray<object>();
            var result = queryable.Select("it.Roles.Where(r => r.Name == \"a\").DefaultIfEmpty().FirstOrDefault()").ToDynamicArray<object>();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_WithDefaultValue()
        {
            // Arrange
            var user = new User();
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var result = queryable.DefaultIfEmpty(user);
            var expected = queryable.DefaultIfEmpty(user);

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_WithDefaultValue_Dynamic()
        {
            // Arrange
            var role = new Role { Name = "?" };
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var expected = queryable.Select(u => u.Roles.Where(r => r.Name == "Admin").DefaultIfEmpty(role).FirstOrDefault()).ToDynamicArray<object>();
            var result = queryable.Select("it.Roles.Where(r => r.Name == \"Admin\").DefaultIfEmpty(@0).FirstOrDefault()", role).ToDynamicArray<object>();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_Empty_WithDefaultValue()
        {
            // Arrange
            var user = new User { Income = 42 };
            var queryable = User.GenerateSampleModels(1).Where(u => u.Income == -5).AsQueryable();

            // Act
            var result = queryable.DefaultIfEmpty(user);
            var expected = queryable.DefaultIfEmpty(user);

            // Assert
            result.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public void DefaultIfEmpty_Empty_WithDefaultValue_Dynamic()
        {
            // Arrange
            var role = new Role { Name = "?" };
            var queryable = User.GenerateSampleModels(1).AsQueryable();

            // Act
            var expected = queryable.Select(u => u.Roles.Where(r => r.Name == "a").DefaultIfEmpty(role).FirstOrDefault()).ToDynamicArray<object>();
            var result = queryable.Select("it.Roles.Where(r => r.Name == \"a\").DefaultIfEmpty(@0).FirstOrDefault()", role).ToDynamicArray<object>();

            // Assert
            result.Should().BeEquivalentTo(expected);
        }
    }
}