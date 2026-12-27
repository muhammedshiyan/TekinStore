using System.ComponentModel.DataAnnotations;

namespace TekinStore.Models;

public static class Patterns
{
    public const string Phone = @"^(\+?91[\s-]?)?[6-9]\d{4}[\s-]?\d{5}$";
    public const string PhoneError = "Enter a 10-digit Indian mobile number.";

    /// <summary>Keeps the last ten digits, so "+91 94476 79166" and "9447679166" match.</summary>
    public static string NormalisePhone(string? raw)
    {
        var digits = new string((raw ?? "").Where(char.IsAsciiDigit).ToArray());
        return digits.Length > 10 ? digits[^10..] : digits;
    }
}

public class CheckoutForm
{
    [Required(ErrorMessage = "Enter your name."), MaxLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = Patterns.PhoneError), RegularExpression(Patterns.Phone, ErrorMessage = Patterns.PhoneError)] public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Check the email address."), MaxLength(200)] public string? Email { get; set; }
    [Required(ErrorMessage = "Enter your house or shop, street and area."), MaxLength(200)] public string Address { get; set; } = "";
    [Required(ErrorMessage = "Enter your town or city."), MaxLength(80)] public string City { get; set; } = "";
    [Required(ErrorMessage = "Choose your state."), MaxLength(60)] public string State { get; set; } = "Kerala";
    [Required(ErrorMessage = "Enter a 6-digit pincode."), RegularExpression(@"^[1-9]\d{5}$", ErrorMessage = "Enter a 6-digit pincode.")] public string Pincode { get; set; } = "";
    [RegularExpression(@"^\d{2}[A-Za-z]{5}\d{4}[A-Za-z][A-Za-z\d]Z[A-Za-z\d]$", ErrorMessage = "A GSTIN has 15 characters, for example 32ABCDE1234F1Z5.")] public string? Gstin { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public PaymentMethod Payment { get; set; }
}

public class EnquiryForm
{
    public EnquiryKind Kind { get; set; }
    [Required(ErrorMessage = "Enter your name."), MaxLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = Patterns.PhoneError), RegularExpression(Patterns.Phone, ErrorMessage = Patterns.PhoneError)] public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Check the email address."), MaxLength(200)] public string? Email { get; set; }
    [MaxLength(120)] public string? Business { get; set; }
    [MaxLength(60)] public string? BusinessType { get; set; }
    [MaxLength(60)] public string? Quantity { get; set; }
    [MaxLength(20)] public string? OrderNumber { get; set; }
    [Required(ErrorMessage = "Tell us what you need."), MaxLength(2000)] public string Message { get; set; } = "";
    /// <summary>Hidden from people. Bots fill it in.</summary>
    public string? Website { get; set; }
}

public class ReviewForm
{
    [Required(ErrorMessage = "Enter your name."), MaxLength(80)] public string Name { get; set; } = "";
    [Range(1, 5, ErrorMessage = "Choose a rating.")] public int Rating { get; set; }
    [Required(ErrorMessage = "Write a few words."), MaxLength(1000)] public string Body { get; set; } = "";
    [MaxLength(20)] public string? OrderNumber { get; set; }
    [MaxLength(20)] public string? Phone { get; set; }
    public string? Website { get; set; }
}

public class LoginForm
{
    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Check the email address.")] public string Email { get; set; } = "";
    [Required(ErrorMessage = "Enter your password."), DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ReturnUrl { get; set; }
}

public class RegisterForm
{
    [Required(ErrorMessage = "Enter your name."), MaxLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Check the email address."), MaxLength(200)] public string Email { get; set; } = "";
    [RegularExpression(Patterns.Phone, ErrorMessage = Patterns.PhoneError)] public string? Phone { get; set; }
    [Required(ErrorMessage = "Choose a password."), MinLength(8, ErrorMessage = "Use at least 8 characters."), DataType(DataType.Password)] public string Password { get; set; } = "";
}

public class TrackForm
{
    [Required(ErrorMessage = "Enter your order number.")] public string Number { get; set; } = "";
    [Required(ErrorMessage = Patterns.PhoneError), RegularExpression(Patterns.Phone, ErrorMessage = Patterns.PhoneError)] public string Phone { get; set; } = "";
}
