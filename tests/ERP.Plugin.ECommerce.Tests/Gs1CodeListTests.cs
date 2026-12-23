using ERP.Plugin.ECommerce;
using Xunit;

namespace ERP.Plugin.ECommerce.Tests;

/// <summary>
/// Built-in code-list tests (TDS v3.0 section 7.2, milestone M23):
/// the GS1 GTIN (8, 12, 13, 14 digit forms) and GLN (13 digits) key
/// validation through the public GS1 check-digit algorithm. Only the
/// public key structures are exercised: no licensed GS1 material.
/// </summary>
public class Gs1CodeListTests
{
    [Theory]
    [InlineData("5901234123457")]
    [InlineData("4006381333931")]
    [InlineData("6141419999968")]
    [InlineData("96385074")]
    [InlineData("12345678901231")]
    public void NormalizeGtin_AcceptsEveryGtinForm(string gtin)
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: every GTIN form with a valid check digit is
        // accepted and returned unchanged.
        Assert.Equal(gtin, service.NormalizeGtin(gtin));
    }

    [Theory]
    [InlineData("5450100000014")]
    [InlineData("5719876000100")]
    public void NormalizeGln_AcceptsValidGlns(string gln)
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert
        Assert.Equal(gln, service.NormalizeGln(gln));
    }

    [Fact]
    public void NormalizeGtin_TrimsSurroundingWhitespace()
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act
        var normalized = service.NormalizeGtin("  5901234123457 ");

        // Assert
        Assert.Equal("5901234123457", normalized);
    }

    [Theory]
    [InlineData("5901234123458")]
    [InlineData("4006381333932")]
    [InlineData("96385075")]
    public void NormalizeGtin_InvalidCheckDigit_ThrowsInvalidOperationException(string gtin)
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: a wrong last digit is a well-formed key with an
        // invalid check digit, refused naming the violated rule.
        var error = Assert.Throws<InvalidOperationException>(() => service.NormalizeGtin(gtin));
        Assert.Equal("The GTIN check digit is invalid.", error.Message);
    }

    [Fact]
    public void NormalizeGln_InvalidCheckDigit_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: a wrong last digit is a well-formed key with an
        // invalid check digit, refused naming the violated rule.
        var error = Assert.Throws<InvalidOperationException>(() => service.NormalizeGln("5450100000015"));
        Assert.Equal("The GLN check digit is invalid.", error.Message);
    }

    [Fact]
    public void NormalizeGln_WrongLength_ThrowsArgumentException()
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(() => service.NormalizeGln("545010000001"));
        Assert.Contains("The GLN length must be exactly 13 digits.", error.Message);
    }

    [Theory]
    [InlineData("59012341234")]
    [InlineData("59012341234571")]
    public void NormalizeGtin_WrongLength_ThrowsArgumentException(string gtin)
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(() => service.NormalizeGtin(gtin));
        Assert.Contains("The GTIN length must be 8, 12, 13 or 14 digits.", error.Message);
    }

    [Theory]
    [InlineData("59012341234X7")]
    [InlineData("9638507X")]
    public void NormalizeGtin_NonDigitCharacters_ThrowsArgumentException(string gtin)
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(() => service.NormalizeGtin(gtin));
        Assert.Contains("The GTIN must be digits only.", error.Message);
    }

    [Fact]
    public void NormalizeGln_NonDigitCharacters_ThrowsArgumentException()
    {
        // Arrange
        var service = new Gs1CodeListService();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(() => service.NormalizeGln("545010000001X"));
        Assert.Contains("The GLN must be digits only.", error.Message);
    }
}
