using SalonManager.Helpers;

namespace SalonManager.Tests;

public class PhoneFormatterTests
{
    [Theory]
    [InlineData("+7 913 000-00-01")]
    [InlineData("8 (913) 000 00 01")]
    [InlineData("9130000001")]
    public void Normalize_DifferentFormats_GiveSameNumber(string input) =>
        Assert.Equal("+79130000001", PhoneFormatter.Normalize(input));

    [Theory]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("19130000001")]
    public void Normalize_WrongNumber_ReturnsNull(string input) =>
        Assert.Null(PhoneFormatter.Normalize(input));

    [Fact]
    public void Display_AddsBrackets() =>
        Assert.Equal("+7 (913) 000-00-01", PhoneFormatter.Display("+79130000001"));
}
