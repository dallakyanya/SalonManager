using SalonManager.Helpers;

namespace SalonManager.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Verify_ReturnsTrue_ForCorrectPassword()
    {
        var hash = PasswordHasher.Hash("qwerty123");

        Assert.True(PasswordHasher.Verify("qwerty123", hash));
    }

    [Fact]
    public void Verify_ReturnsFalse_ForWrongPassword()
    {
        var hash = PasswordHasher.Hash("qwerty123");

        Assert.False(PasswordHasher.Verify("qwerty124", hash));
    }

    [Fact]
    public void Hash_GivesDifferentResults_ForSamePassword()
    {
        // соль случайная, поэтому одинаковые пароли дают разные хеши
        Assert.NotEqual(PasswordHasher.Hash("admin"), PasswordHasher.Hash("admin"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1.2")]
    public void Verify_ReturnsFalse_ForBrokenHash(string stored)
    {
        Assert.False(PasswordHasher.Verify("admin", stored));
    }
}
