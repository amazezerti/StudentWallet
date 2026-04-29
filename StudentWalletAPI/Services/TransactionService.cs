using Microsoft.EntityFrameworkCore;
using StudentWalletAPI.Data;
using StudentWalletAPI.DTOs;
using StudentWalletAPI.Helpers;
using StudentWalletAPI.Models;

namespace StudentWalletAPI.Services;

public class TransactionService : ITransactionService
{
    private readonly AppDbContext _db;

    public TransactionService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TransactionResponseDto> DepositAsync(int walletId, DepositDto dto)
    {
        using var txn = await _db.Database.BeginTransactionAsync();
        try
        {
            var wallet = await _db.Wallets.FindAsync(walletId)
                ?? throw new KeyNotFoundException("Wallet not found.");

            var balanceBefore = wallet.Balance;
            wallet.Balance += dto.Amount;
            wallet.UpdatedAt = DateTime.UtcNow;

            var transaction = new Transaction
            {
                ReferenceNumber = JwtHelper.GenerateReferenceNumber("DEP"),
                Type = TransactionType.Deposit,
                Status = TransactionStatus.Completed,
                Amount = dto.Amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = wallet.Balance,
                Description = dto.Description ?? "Wallet top-up",
                ReceiverWalletId = walletId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync();
            await txn.CommitAsync();

            return new TransactionResponseDto
            {
                ReferenceNumber = transaction.ReferenceNumber,
                Type = "Deposit",
                Status = "Completed",
                Amount = dto.Amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = wallet.Balance,
                Description = transaction.Description,
                CreatedAt = transaction.CreatedAt,
                Message = $"Deposit of RWF {dto.Amount:N2} successful. New balance: RWF {wallet.Balance:N2}"
            };
        }
        catch
        {
            await txn.RollbackAsync();
            throw;
        }
    }

    public async Task<TransactionResponseDto> PayServiceAsync(int walletId, PayServiceDto dto)
    {
        using var txn = await _db.Database.BeginTransactionAsync();
        try
        {
            var wallet = await _db.Wallets.FindAsync(walletId)
                ?? throw new KeyNotFoundException("Wallet not found.");

            var service = await _db.Services.FindAsync(dto.ServiceId)
                ?? throw new KeyNotFoundException($"Service with ID {dto.ServiceId} not found.");

            if (!service.IsActive)
                throw new InvalidOperationException($"Service '{service.ServiceName}' is currently unavailable.");

            var amount = dto.CustomAmount.HasValue && dto.CustomAmount.Value > 0
                ? dto.CustomAmount.Value
                : service.DefaultAmount;

            if (wallet.Balance < amount)
                throw new InvalidOperationException(
                    $"Insufficient balance. Required: RWF {amount:N2}, Available: RWF {wallet.Balance:N2}");

            var balanceBefore = wallet.Balance;
            wallet.Balance -= amount;
            wallet.UpdatedAt = DateTime.UtcNow;

            var transaction = new Transaction
            {
                ReferenceNumber = JwtHelper.GenerateReferenceNumber("PAY"),
                Type = TransactionType.Payment,
                Status = TransactionStatus.Completed,
                Amount = amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = wallet.Balance,
                Description = dto.Description ?? $"Payment for {service.ServiceName}",
                ServiceName = service.ServiceName,
                SenderWalletId = walletId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Transactions.Add(transaction);
            await _db.SaveChangesAsync();
            await txn.CommitAsync();

            return new TransactionResponseDto
            {
                ReferenceNumber = transaction.ReferenceNumber,
                Type = "Payment",
                Status = "Completed",
                Amount = amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = wallet.Balance,
                Description = transaction.Description,
                ServiceName = service.ServiceName,
                CreatedAt = transaction.CreatedAt,
                Message = $"Payment of RWF {amount:N2} to {service.ServiceName} successful. Remaining: RWF {wallet.Balance:N2}"
            };
        }
        catch
        {
            await txn.RollbackAsync();
            throw;
        }
    }

    public async Task<TransactionResponseDto> TransferAsync(int senderWalletId, TransferDto dto)
    {
        using var txn = await _db.Database.BeginTransactionAsync();
        try
        {
            var senderWallet = await _db.Wallets
                .Include(w => w.Student)
                .FirstOrDefaultAsync(w => w.WalletId == senderWalletId)
                ?? throw new KeyNotFoundException("Sender wallet not found.");

            // Find receiver by wallet number OR student number
            var receiverWallet = await _db.Wallets
                .Include(w => w.Student)
                .FirstOrDefaultAsync(w =>
                    w.WalletNumber == dto.ReceiverIdentifier ||
                    w.Student!.StudentNumber == dto.ReceiverIdentifier);

            if (receiverWallet == null)
                throw new KeyNotFoundException(
                    $"Receiver '{dto.ReceiverIdentifier}' not found. Use wallet number or student number.");

            if (receiverWallet.WalletId == senderWalletId)
                throw new InvalidOperationException("Cannot transfer money to your own wallet.");

            if (senderWallet.Balance < dto.Amount)
                throw new InvalidOperationException(
                    $"Insufficient balance. Required: RWF {dto.Amount:N2}, Available: RWF {senderWallet.Balance:N2}");

            if (!receiverWallet.Student!.IsActive)
                throw new InvalidOperationException("Receiver account is inactive.");

            var senderBalanceBefore = senderWallet.Balance;
            var receiverBalanceBefore = receiverWallet.Balance;

            senderWallet.Balance -= dto.Amount;
            senderWallet.UpdatedAt = DateTime.UtcNow;

            receiverWallet.Balance += dto.Amount;
            receiverWallet.UpdatedAt = DateTime.UtcNow;

            var refNumber = JwtHelper.GenerateReferenceNumber("TRF");

            var sentTransaction = new Transaction
            {
                ReferenceNumber = refNumber,
                Type = TransactionType.Transfer,
                Status = TransactionStatus.Completed,
                Amount = dto.Amount,
                BalanceBefore = senderBalanceBefore,
                BalanceAfter = senderWallet.Balance,
                Description = dto.Description ?? $"Transfer to {receiverWallet.Student.FullName}",
                SenderWalletId = senderWalletId,
                ReceiverWalletId = receiverWallet.WalletId,
                CreatedAt = DateTime.UtcNow
            };

            var receivedTransaction = new Transaction
            {
                ReferenceNumber = refNumber + "R",
                Type = TransactionType.TransferReceived,
                Status = TransactionStatus.Completed,
                Amount = dto.Amount,
                BalanceBefore = receiverBalanceBefore,
                BalanceAfter = receiverWallet.Balance,
                Description = $"Transfer from {senderWallet.Student!.FullName}",
                SenderWalletId = senderWalletId,
                ReceiverWalletId = receiverWallet.WalletId,
                CreatedAt = DateTime.UtcNow
            };

            _db.Transactions.AddRange(sentTransaction, receivedTransaction);
            await _db.SaveChangesAsync();
            await txn.CommitAsync();

            return new TransactionResponseDto
            {
                ReferenceNumber = sentTransaction.ReferenceNumber,
                Type = "Transfer",
                Status = "Completed",
                Amount = dto.Amount,
                BalanceBefore = senderBalanceBefore,
                BalanceAfter = senderWallet.Balance,
                Description = sentTransaction.Description,
                SenderWalletNumber = senderWallet.WalletNumber,
                ReceiverWalletNumber = receiverWallet.WalletNumber,
                SenderName = senderWallet.Student.FullName,
                ReceiverName = receiverWallet.Student.FullName,
                CreatedAt = sentTransaction.CreatedAt,
                Message = $"Transfer of RWF {dto.Amount:N2} to {receiverWallet.Student.FullName} successful. Remaining: RWF {senderWallet.Balance:N2}"
            };
        }
        catch
        {
            await txn.RollbackAsync();
            throw;
        }
    }

    public async Task<List<TransactionHistoryDto>> GetHistoryAsync(int walletId, int page, int pageSize)
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var transactions = await _db.Transactions
            .Include(t => t.SenderWallet).ThenInclude(w => w!.Student)
            .Include(t => t.ReceiverWallet).ThenInclude(w => w!.Student)
            .Where(t => t.SenderWalletId == walletId || t.ReceiverWalletId == walletId)
            .OrderByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return transactions.Select(t =>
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
    }

    public async Task<List<ServiceDto>> GetServicesAsync()
    {
        return await _db.Services
            .Where(s => s.IsActive)
            .Select(s => new ServiceDto
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName,
                Description = s.Description,
                DefaultAmount = s.DefaultAmount
            })
            .ToListAsync();
    }
}
