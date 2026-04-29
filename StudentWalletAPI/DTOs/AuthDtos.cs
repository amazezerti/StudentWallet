using System.ComponentModel.DataAnnotations;

namespace StudentWalletAPI.DTOs;

public class LoginDto
{
    [Required(ErrorMessage = "Student number is required")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "PIN is required")]
    [StringLength(6, MinimumLength = 4, ErrorMessage = "PIN must be between 4 and 6 digits")]
    [RegularExpression(@"^\d+$", ErrorMessage = "PIN must contain digits only")]
    public string Pin { get; set; } = string.Empty;
}

public class RegisterStudentDto
{
    [Required(ErrorMessage = "Student number is required")]
    [StringLength(20, MinimumLength = 5, ErrorMessage = "Student number must be 5-20 characters")]
    public string StudentNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be 3-100 characters")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department is required")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Department must be 2-50 characters")]
    public string Department { get; set; } = string.Empty;

    [Required(ErrorMessage = "Year is required")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "Year is required")]
    public string Year { get; set; } = string.Empty;

    [Required(ErrorMessage = "PIN is required")]
    [StringLength(6, MinimumLength = 4, ErrorMessage = "PIN must be between 4 and 6 digits")]
    [RegularExpression(@"^\d+$", ErrorMessage = "PIN must contain digits only")]
    public string Pin { get; set; } = string.Empty;

    [Required(ErrorMessage = "PIN confirmation is required")]
    [Compare("Pin", ErrorMessage = "PINs do not match")]
    public string ConfirmPin { get; set; } = string.Empty;
}

public class ChangePinDto
{
    [Required(ErrorMessage = "Current PIN is required")]
    public string CurrentPin { get; set; } = string.Empty;

    [Required(ErrorMessage = "New PIN is required")]
    [StringLength(6, MinimumLength = 4, ErrorMessage = "PIN must be between 4 and 6 digits")]
    [RegularExpression(@"^\d+$", ErrorMessage = "PIN must contain digits only")]
    public string NewPin { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm new PIN is required")]
    [Compare("NewPin", ErrorMessage = "New PINs do not match")]
    public string ConfirmNewPin { get; set; } = string.Empty;
}

public class LoginResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string WalletNumber { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public DateTime ExpiresAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class UnlockAccountDto
{
    [Required]
    public string StudentNumber { get; set; } = string.Empty;
}
