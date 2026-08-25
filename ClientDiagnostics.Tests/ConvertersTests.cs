using ClientDiagnostics;
using FluentAssertions;
using System.Windows.Media;
using Xunit;

namespace ClientDiagnostics.Tests
{
    public class ConvertersTests
    {
        [Fact]
        public void InverseBooleanConverter_ShouldInvertValue()
        {
            // Arrange
            var converter = new InverseBooleanConverter();

            // Act
            var resultTrue = converter.Convert(true, null, null, null);
            var resultFalse = converter.Convert(false, null, null, null);

            // Assert
            resultTrue.Should().Be(false);
            resultFalse.Should().Be(true);
        }

        [Fact]
        public void EditModeTitleConverter_ShouldReturnCorrectTitle()
        {
            // Arrange
            var converter = new EditModeTitleConverter();

            // Act
            var editTitle = converter.Convert(true, null, null, null);
            var addTitle = converter.Convert(false, null, null, null);

            // Assert
            editTitle.Should().Be("Рэдагаванне");
            addTitle.Should().Be("Дадаванне");
        }

        [Theory]
        [InlineData("заняты", "Red")]
        [InlineData("вольный", "Green")]
        [InlineData("простой текст", "Blue")]
        public void WarningColorConverter_ShouldReturnCorrectColor(string input, string expectedColorName)
        {
            // Arrange
            var converter = new WarningColorConverter();

            // Act
            var result = converter.Convert(input, null, null, null) as SolidColorBrush;

            // Assert
            result.Should().NotBeNull();
            result.Color.ToString().Should().Be(typeof(Colors).GetProperty(expectedColorName)?.GetValue(null)?.ToString());
        }

        [Theory]
        [InlineData(true, "✓")]
        [InlineData(false, "✗")]
        public void ValidToStatusConverter_ShouldReturnCheckOrCross(bool isValid, string expected)
        {
            // Arrange
            var converter = new ValidToStatusConverter();

            // Act
            var result = converter.Convert(isValid, null, null, null);

            // Assert
            result.Should().Be(expected);
        }
    }
}