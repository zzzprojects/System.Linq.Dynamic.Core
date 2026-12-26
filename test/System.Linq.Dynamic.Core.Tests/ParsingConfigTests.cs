using Xunit;

namespace System.Linq.Dynamic.Core.Tests;

public class ParsingConfigTests
{
    [Fact]
    public void ParsingConfig_SingleQuotedStrings()
    {
        var config = new ParsingConfig { UseSingleQuotesForStrings = true };
        var expression = DynamicExpressionParser.ParseLambda<DateTime, bool>(config, false, "it <= '2024-03-29T16:10:02.400Z'");

        Assert.True(expression.Compile()(new DateTime(2024, 3, 28)));
    }

    [Fact]
    public void ParsingConfig_SingleQuotesDefaultToCharacters()
    {
        var expression = DynamicExpressionParser.ParseLambda<char, bool>(new ParsingConfig(), false, "it == 'a'");

        Assert.True(expression.Compile()('a'));
    }

    class TestQueryableAnalyzer : IQueryableAnalyzer
    {
        public bool SupportsLinqToObjects(IQueryable query, IQueryProvider? provider = null)
        {
            return true;
        }
    }

    [Fact]
    public void ParsingConfig_QueryableAnalyzer_Set_Null()
    {
        // Assign
        var config = ParsingConfig.Default;

        // Assert
        Assert.NotNull(config.QueryableAnalyzer);
    }

    [Fact]
    public void ParsingConfig_QueryableAnalyzer_Set_Custom()
    {
        // Assign
        var config = ParsingConfig.Default;
        var analyzer = new TestQueryableAnalyzer();

        // Act
        config.QueryableAnalyzer = analyzer;

        // Assert
        Assert.Equal(analyzer, config.QueryableAnalyzer);
    }
}