using System.Collections.Generic;
using Xunit;

using FluentAssertions;
namespace System.Linq.Dynamic.Core.Tests
{
    public class DynamicEnumerableExtensionsTests
    {
        [Fact]
        public void DynamicEnumerableExtensions_ToDynamicArray_int_to_int()
        {
            // Act
            var result = new List<int> { 0, 1 }.ToDynamicList(typeof(int));

            // Assert
            result.Should().Equal(0, 1);
        }

        [Fact]
        public void DynamicEnumerableExtensions_ToDynamicArray_dynamic_to_int()
        {
            // Act
            var result = new List<dynamic> { 0, 1 }.ToDynamicList(typeof(int));

            // Assert
            result.Should().Equal(0, 1);
        }

        [Fact]
        public void DynamicEnumerableExtensions_ToDynamicArray_object_to_int()
        {
            // Act
            var result = new List<object> { 0, 1 }.ToDynamicList(typeof(int));

            // Assert
            result.Should().Equal(0, 1);
        }
    }
}