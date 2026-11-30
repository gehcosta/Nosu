using Nosu.Modules.Identity.Domain;
using Nosu.Modules.Identity.Domain.Users;
using Shouldly;
using Xunit;

namespace Nosu.Modules.Identity.UnitTests.Domain;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData("Casa#Nosu2026")]
    [InlineData("Minha Casa # Nosu 2026")]
    [InlineData(" Cafe # Forte 2026 ")]
    [InlineData("Ab1!xxxx")]
    public void Evaluate_WhenPasswordMeetsAllRules_ReturnsEmpty(string password)
    {
        var errors = PasswordPolicy.Evaluate(password);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Evaluate_WhenPasswordHasExactMaximum128Characters_ReturnsEmpty()
    {
        var password = "Ab1#" + new string('a', 124);
        password.Length.ShouldBe(128);

        var errors = PasswordPolicy.Evaluate(password);

        errors.ShouldBeEmpty();
    }

    [Fact]
    public void Evaluate_WhenPasswordExceeds128Characters_ReturnsTooLong()
    {
        var password = "Ab1#" + new string('a', 125);
        password.Length.ShouldBe(129);

        var errors = PasswordPolicy.Evaluate(password);

        errors.ShouldContain(IdentityErrors.Password.TooLong);
    }

    [Fact]
    public void Evaluate_WhenPasswordHas7Characters_ReturnsTooShort()
    {
        var errors = PasswordPolicy.Evaluate("Ab1#xyz");

        errors.ShouldContain(IdentityErrors.Password.TooShort);
    }

    [Fact]
    public void Evaluate_WhenPasswordMissesUppercaseAndSpecialWithSpace_ReturnsBothErrors()
    {
        var errors = PasswordPolicy.Evaluate("casanosu 2026");

        errors.ShouldContain(IdentityErrors.Password.MissingUppercase);
        errors.ShouldContain(IdentityErrors.Password.MissingSpecialCharacter);
        errors.ShouldNotContain(IdentityErrors.Password.InvalidCharacters);
    }

    [Fact]
    public void Evaluate_WhenPasswordMissesLowercaseAndDigit_ReturnsBothErrors()
    {
        var errors = PasswordPolicy.Evaluate("CASANOSU#");

        errors.ShouldContain(IdentityErrors.Password.MissingLowercase);
        errors.ShouldContain(IdentityErrors.Password.MissingDigit);
    }

    [Theory]
    [InlineData("Casa#Nosu\t2026")]
    [InlineData("Casa#Nosu\n2026")]
    [InlineData("Casa#Nosu\r2026")]
    [InlineData("Casa#Nosu\u00A02026")]
    [InlineData("Casa#Nosu\02026")]
    public void Evaluate_WhenPasswordContainsControlOrNonSimpleWhitespace_ReturnsInvalidCharacters(string password)
    {
        var errors = PasswordPolicy.Evaluate(password);

        errors.ShouldContain(IdentityErrors.Password.InvalidCharacters);
    }
}

public sealed class EmailAndDisplayNameTests
{
    [Fact]
    public void EmailCreate_WhenValidWithSpacesAndMixedCase_PreservesDisplayAndNormalizes()
    {
        var result = Email.Create("  Ana.Silva@Exemplo.com  ");

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("Ana.Silva@Exemplo.com");
        result.Value.Normalized.ShouldBe("ANA.SILVA@EXEMPLO.COM");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sem-arroba.com")]
    [InlineData("ana@localhost")]
    [InlineData("ana@exemplo..com")]
    [InlineData("ana silva@exemplo.com")]
    public void EmailCreate_WhenInvalid_ReturnsInvalidEmailError(string? rawEmail)
    {
        var result = Email.Create(rawEmail);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.User.InvalidEmail);
    }

    [Fact]
    public void DisplayNameCreate_WhenValid_TrimsSurroundingSpaces()
    {
        var result = DisplayName.Create("  Ana Maria  ");

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("Ana Maria");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ana\nMaria")]
    public void DisplayNameCreate_WhenInvalid_ReturnsInvalidDisplayNameError(string? rawName)
    {
        var result = DisplayName.Create(rawName);

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(IdentityErrors.User.InvalidDisplayName);
    }
}
