using System.Globalization;
using System.Linq.Dynamic.Core.Exceptions;
using System.Linq.Dynamic.Core.Tokenizer;
using Xunit;

using FluentAssertions;
namespace System.Linq.Dynamic.Core.Tests.Tokenizer
{
    public class TextParserTests
    {
        private readonly ParsingConfig _config = new ParsingConfig();

        [Fact]
        public void TextParser_Parse_Bar()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " | ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.Bar);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("|");
        }

        [Fact]
        public void TextParser_Parse_Colon()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " : ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.Colon);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be(":");
        }

        [Fact]
        public void TextParser_Parse_Exclamation()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " !x");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.Exclamation);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("!");
        }

        [Fact]
        public void TextParser_Parse_ExclamationEqual()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " != 1");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.ExclamationEqual);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("!=");
        }

        [Fact]
        public void TextParser_Parse_GreaterThanEqual()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " >= ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.GreaterThanEqual);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be(">=");
        }

        [Fact]
        public void TextParser_Parse_HexadecimalIntegerLiteral()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 0x1234567890AbCdEfL ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.IntegerLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("0x1234567890AbCdEfL");

            Action act = () => new TextParser(_config, "0xz1234");
            act.Should().Throw<ParseException>();
        }

        [Fact]
        public void TextParser_Parse_LessGreater()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " <> ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.LessGreater);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("<>");
        }

        [Fact]
        public void TextParser_Parse_NullPropagation()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " ?. ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.NullPropagation);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("?.");
        }

        [Fact]
        public void TextParser_Parse_RealLiteral()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 1.0E25 ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("1.0E25");

            Action act = () => new TextParser(_config, "1.e25");
            act.Should().Throw<ParseException>();
        }

        [Fact]
        public void TextParser_Parse_RealLiteralDecimalQualifier()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 12.5m ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("12.5m");
        }

        [Fact]
        public void TextParser_Parse_RealLiteralDecimalQualifier_Other_NumberDecimalSeparator()
        {
            // Assign
            var config = new ParsingConfig
            {
                NumberParseCulture = CultureInfo.CreateSpecificCulture("de-DE")
            };

            // Act
            var textParser = new TextParser(config, " 12,5m ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("12,5m");
        }

        [Fact]
        public void TextParser_Parse_RealLiteralFloatQualifier()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 12.5f ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("12.5f");
        }

        [Fact]
        public void TextParser_Parse_RealLiteralMinus()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 1.0E-25 ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("1.0E-25");
        }

        [Fact]
        public void TextParser_Parse_RealLiteralPlus()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " 1.0E+25 ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.RealLiteral);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("1.0E+25");
        }

        [Fact]
        public void TextParser_Parse_Percent()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " % ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.Percent);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("%");
        }

        [Fact]
        public void TextParser_Parse_Slash()
        {
            // Assign + Act
            var textParser = new TextParser(_config, " / ");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.Slash);
            textParser.CurrentToken.Pos.Should().Be(1);
            textParser.CurrentToken.Text.Should().Be("/");
        }

        [Fact]
        public void TextParser_Parse_StringLiteral_WithSingleQuotes_Backslash()
        {
            // Assign + Act
            var textParser = new TextParser(_config, "'\\'");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.StringLiteral);
            textParser.CurrentToken.Pos.Should().Be(0);
            textParser.CurrentToken.Text[1].Should().Be('\\');
        }

        [Fact]
        public void TextParser_Parse_StringLiteral_WithSingleQuotes_DoubleQuote()
        {
            // Assign + Act
            var textParser = new TextParser(_config, "'\"'");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.StringLiteral);
            textParser.CurrentToken.Pos.Should().Be(0);
            textParser.CurrentToken.Text[1].Should().Be('"');
        }

        [Fact]
        public void TextParser_Parse_StringLiteral_WithSingleQuotes_SingleQuote()
        {
            // Assign + Act
            var textParser = new TextParser(_config, "'\''");

            // Assert
            textParser.CurrentToken.Id.Should().Be(TokenId.StringLiteral);
            textParser.CurrentToken.Pos.Should().Be(0);
            textParser.CurrentToken.Text[1].Should().Be('\'');
        }

        [Fact]
        public void TextParser_Parse_ThrowsException()
        {
            // Assign + Act + Assert
            //() => { new TextParser("ಬಾ"); }.Should().Throw<ParseException>();
            Action act = () => { new TextParser(_config, ";"); };
            act.Should().Throw<ParseException>();
        }
    }
}