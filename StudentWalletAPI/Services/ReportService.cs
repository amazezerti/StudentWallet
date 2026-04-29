using Microsoft.EntityFrameworkCore;
using StudentWalletAPI.Data;
using StudentWalletAPI.DTOs;
using StudentWalletAPI.Models;

namespace StudentWalletAPI.Services;

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StudentReportDto> GetStudentReportAsync(int walletId)
    {
        var wallet = await _db.Wallets
            .Include(w => w.Student)
            .FirstOrDefaultAsync(w => w.WalletId == walletId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        var allTransactions = await _db.Transactions
            .Include(t => t.SenderWallet).ThenInclude(w => w!.Student)
            .Include(t => t.ReceiverWallet).ThenInclude(w => w!.Student)
            .Where(t => t.SenderWalletId == walletId || t.ReceiverWalletId == walletId)
            .Where(t => t.Status == TransactionStatus.Completed)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();

        var deposits = allTransactions.Where(t => t.Type == TransactionType.Deposit && t.ReceiverWalletId == walletId);
        var payments = allTransactions.Where(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId);
        var transfersOut = allTransactions.Where(t => t.Type == TransactionType.Transfer && t.SenderWalletId == walletId);
        var transfersIn = allTransactions.Where(t => t.Type == TransactionType.TransferReceived && t.ReceiverWalletId == walletId);

        var recent = allTransactions.Take(10).Select(t =>
        {
            var isSender = t.SenderWalletId == walletId;
            var counterpart = isSender ? t.ReceiverWallet : t.SenderWallet;

            return new TransactionHistoryDto
            {
                ReferenceNumber = t.ReferenceNumber,
                Type = t.Type.ToString(),
                Status = t.Status.ToString(),
                Amount = t.Amount,
                BalanceBefore = t.BalanceBefore,
                BalanceAfter = t.BalanceAfter,
                Description = t.Description,
                ServiceName = t.ServiceName,
                CounterpartName = counterpart?.Student?.FullName,
                CounterpartWalletNumber = counterpart?.WalletNumber,
                CreatedAt = t.CreatedAt
            };
        }).ToList();

        return new StudentReportDto
        {
            StudentNumber = wallet.Student!.StudentNumber,
            FullName = wallet.Student.FullName,
            WalletNumber = wallet.WalletNumber,
            CurrentBalance = wallet.Balance,
            TotalDeposited = deposits.Sum(t => t.Amount),
            TotalSpent = payments.Sum(t => t.Amount),
            TotalTransferredOut = transfersOut.Sum(t => t.Amount),
            TotalTransferredIn = transfersIn.Sum(t => t.Amount),
            TransactionCount = allTransactions.Count,
            FirstTransaction = allTransactions.Any() ? allTransactions.Min(t => t.CreatedAt) : null,
            LastTransaction = allTransactions.Any() ? allTransactions.Max(t => t.CreatedAt) : null,
            RecentTransactions = recent
        };
    }

    public async Task<DailySummaryDto> GetDailySummaryAsync(int walletId, DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);

        var transactions = await _db.Transactions
            .Where(t => (t.SenderWalletId == walletId || t.ReceiverWalletId == walletId)
                     && t.CreatedAt >= start && t.CreatedAt < end
                     && t.Status == TransactionStatus.Completed)
            .ToListAsync();

        return new DailySummaryDto
        {
            Date = start,
            TotalTransactions = transactions.Count,
            TotalDeposits = transactions.Where(t => t.Type == TransactionType.Deposit && t.ReceiverWalletId == walletId).Sum(t => t.Amount),
            DepositCount = transactions.Count(t => t.Type == TransactionType.Deposit && t.ReceiverWalletId == walletId),
            TotalPayments = transactions.Where(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId).Sum(t => t.Amount),
            PaymentCount = transactions.Count(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId),
            TotalTransfersOut = transactions.Where(t => t.Type == TransactionType.Transfer && t.SenderWalletId == walletId).Sum(t => t.Amount),
            TransferOutCount = transactions.Count(t => t.Type == TransactionType.Transfer && t.SenderWalletId == walletId),
            TotalTransfersIn = transactions.Where(t => t.Type == TransactionType.TransferReceived && t.ReceiverWalletId == walletId).Sum(t => t.Amount),
            TransferInCount = transactions.Count(t => t.Type == TransactionType.TransferReceived && t.ReceiverWalletId == walletId)
        };
    }

    public async Task<DepositVsPaymentDto> GetDepositVsPaymentAsync(int walletId, DateTime? from, DateTime? to)
    {
        var query = _db.Transactions
            .Where(t => (t.SenderWalletId == walletId || t.ReceiverWalletId == walletId)
                     && t.Status == TransactionStatus.Completed)
            .AsQueryable();

        if (from.HasValue)
            query = query.Where(t => t.CreatedAt >= from.Value.Date);

        if (to.HasValue)
            query = query.Where(t => t.CreatedAt < to.Value.Date.AddDays(1));

        var transactions = await query.ToListAsync();

        var serviceBreakdown = transactions
            .Where(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId && t.ServiceName != null)
            .GroupBy(t => t.ServiceName!)
            .Select(g => new ServiceBreakdownDto
            {
                ServiceName = g.Key,
                TotalAmount = g.Sum(t => t.Amount),
                Count = g.Count()
            })
            .OrderByDescending(s => s.TotalAmount)
            .ToList();

        return new DepositVsPaymentDto
        {
            TotalDeposits = transactions.Where(t => t.Type == TransactionType.Deposit && t.ReceiverWalletId == walletId).Sum(t => t.Amount),
            TotalPayments = transactions.Where(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId).Sum(t => t.Amount),
            TotalTransfersOut = transactions.Where(t => t.Type == TransactionType.Transfer && t.SenderWalletId == walletId).Sum(t => t.Amount),
            DepositCount = transactions.Count(t => t.Type == TransactionType.Deposit && t.ReceiverWalletId == walletId),
            PaymentCount = transactions.Count(t => t.Type == TransactionType.Payment && t.SenderWalletId == walletId),
            TransferCount = transactions.Count(t => t.Type == TransactionType.Transfer && t.SenderWalletId == walletId),
            FromDate = from,
            ToDate = to,
            ServiceBreakdown = serviceBreakdown
        };
    }
}
