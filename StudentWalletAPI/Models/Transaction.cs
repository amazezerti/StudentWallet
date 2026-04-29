using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StudentWalletAPI.Models;

public enum TransactionType
{
    Deposit,
    Payment,
    Transfer,
    TransferReceived
}

public enum TransactionStatus
{
    Pending,
    Completed,
    Failed
}

public class Transaction
{
    [Key]
    public int TransactionId { get; set; }

    [Required, MaxLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    public TransactionType Type { get; set; }
    public TransactionStatus Status { get; set; } = TransactionStatus.Completed;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BalanceBefore { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BalanceAfter { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? ServiceName { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey("SenderWallet")]
    public int? SenderWalletId { get; set; }
    public Wallet? SenderWallet { get; set; }

    [ForeignKey("ReceiverWallet")]
    public int? ReceiverWalletId { get; set; }
    public Wallet? ReceiverWallet { get; set; }
}
