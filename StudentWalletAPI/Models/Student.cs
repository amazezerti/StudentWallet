using System.ComponentModel.DataAnnotations;

namespace StudentWalletAPI.Models;

public class Student
{
    [Key]
    public int StudentId { get; set; }

    [Required, MaxLength(20)]
    public string StudentNumber { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string Department { get; set; } = string.Empty;

    [Required, MaxLength(20)]
    public string Year { get; set; } = string.Empty;

    [Required]
    public string PinHash { get; set; } = string.Empty;

    public int FailedLoginAttempts { get; set; } = 0;
    public bool IsLocked { get; set; } = false;
    public DateTime? LockedAt { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Wallet? Wallet { get; set; }
}
