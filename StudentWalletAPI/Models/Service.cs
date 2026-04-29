using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentWalletAPI.Models;

public class Service
{
    [Key]
    public int ServiceId { get; set; }

    [Required, MaxLength(50)]
    public string ServiceName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DefaultAmount { get; set; }

    public bool IsActive { get; set; } = true;
}
