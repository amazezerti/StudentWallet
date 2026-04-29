using System.ComponentModel.DataAnnotations;

namespace StudentWalletAPI.DTOs;

public class DepositDto
{
    [Required(ErrorMessage = "Amount is required")]
    [Range(100, 1000000, ErrorMessage = "Deposit amount must be between RWF 100 and RWF 1,000,000")]
    public decimal Amount { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}

public class PayServiceDto
{
    [Required(ErrorMessage = "Service ID is required")]
    public int ServiceId { get; set; }

    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than 0")]
    public decimal? CustomAmount { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}

public class TransferDto
{
    [Required(ErrorMessage = "Receiver wallet number or student number is required")]
    public string ReceiverIdentifier { get; set; } = string.Empty;

    [Required(ErrorMessage = "Amount is required")]
    [Range(100, 500000, ErrorMessage = "Transfer amount must be between RWF 100 and RWF 500,000")]
    public decimal Amount { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}

public class TransactionResponseDto
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Description { get; set; }
    public string? ServiceName { get; set; }
    public string? SenderWalletNumber { get; set; }
    public string? ReceiverWalletNumber { get; set; }
    public string? SenderName { get; set; }
    public string? ReceiverName { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class TransactionHistoryDto
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BalanceBefore { get; set; }
    public decimal BalanceAfter { get; set; }
    public string? Description { get; set; }
    public string? ServiceName { get; set; }
    public string? CounterpartName { get; set; }
    public string? CounterpartWalletNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ServiceDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal DefaultAmount { get; set; }
}
