namespace StudentWalletAPI.DTOs;

public class DailySummaryDto
{
    public DateTime Date { get; set; }
    public int TotalTransactions { get; set; }
    public decimal TotalDeposits { get; set; }
    public int DepositCount { get; set; }
    public decimal TotalPayments { get; set; }
    public int PaymentCount { get; set; }
    public decimal TotalTransfersOut { get; set; }
    public int TransferOutCount { get; set; }
    public decimal TotalTransfersIn { get; set; }
    public int TransferInCount { get; set; }
    public decimal NetFlow => TotalDeposits + TotalTransfersIn - TotalPayments - TotalTransfersOut;
}

public class StudentReportDto
{
    public string StudentNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string WalletNumber { get; set; } = string.Empty;
    public decimal CurrentBalance { get; set; }
    public decimal TotalDeposited { get; set; }
    public decimal TotalSpent { get; set; }
    public decimal TotalTransferredOut { get; set; }
    public decimal TotalTransferredIn { get; set; }
    public int TransactionCount { get; set; }
    public DateTime? FirstTransaction { get; set; }
    public DateTime? LastTransaction { get; set; }
    public List<TransactionHistoryDto> RecentTransactions { get; set; } = new();
}

public class DepositVsPaymentDto
{
    public decimal TotalDeposits { get; set; }
    public decimal TotalPayments { get; set; }
    public decimal TotalTransfersOut { get; set; }
    public decimal Difference => TotalDeposits - TotalPayments - TotalTransfersOut;
    public int DepositCount { get; set; }
    public int PaymentCount { get; set; }
    public int TransferCount { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public List<ServiceBreakdownDto> ServiceBreakdown { get; set; } = new();
}

public class ServiceBreakdownDto
{
    public string ServiceName { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int Count { get; set; }
}
