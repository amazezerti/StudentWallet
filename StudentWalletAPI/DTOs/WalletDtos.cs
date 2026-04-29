namespace StudentWalletAPI.DTOs;

public class WalletProfileDto
{
    public int WalletId { get; set; }
    public string WalletNumber { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public DateTime AccountCreatedAt { get; set; }
}

public class BalanceResponseDto
{
    public string WalletNumber { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string FormattedBalance => $"RWF {Balance:N2}";
    public DateTime AsOf { get; set; } = DateTime.UtcNow;
}
