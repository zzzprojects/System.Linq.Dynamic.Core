using System.Linq.Dynamic.Core.Tests.Helpers.Models;
using Xunit;

using FluentAssertions;
namespace System.Linq.Dynamic.Core.Tests
{
    public partial class QueryableTests
    {
        [Fact]
        public void ExpressionOptimizerIsNull()
        {
            ExtensibilityPoint.QueryOptimizer = null;

            //Arrange
            var testListQry = User.GenerateSampleModels(10).AsQueryable();

            //Act
            var result = testListQry.Select<User>("it").ToArray();

            //Assert
            result.Should().NotBeNull();

            ExtensibilityPoint.QueryOptimizer = x => x;
        }
    }
}