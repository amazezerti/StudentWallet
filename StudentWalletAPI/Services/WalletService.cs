using Microsoft.EntityFrameworkCore;
using StudentWalletAPI.Data;
using StudentWalletAPI.DTOs;

namespace StudentWalletAPI.Services;

public class WalletService : IWalletService
{
    private readonly AppDbContext _db;

    public WalletService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<WalletProfileDto> GetProfileAsync(int walletId)
    {
        var wallet = await _db.Wallets
            .Include(w => w.Student)
            .FirstOrDefaultAsync(w => w.WalletId == walletId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        return new WalletProfileDto
        {
            WalletId = wallet.WalletId,
            WalletNumber = wallet.WalletNumber,
            Balance = wallet.Balance,
            StudentNumber = wallet.Student!.StudentNumber,
            FullName = wallet.Student.FullName,
            Department = wallet.Student.Department,
            Year = wallet.Student.Year,
            AccountCreatedAt = wallet.CreatedAt
        };
    }

    public async Task<BalanceResponseDto> GetBalanceAsync(int walletId)
    {
        var wallet = await _db.Wallets.FindAsync(walletId)
            ?? throw new KeyNotFoundException("Wallet not found.");

        return new BalanceResponseDto
        {
            WalletNumber = wallet.WalletNumber,
            Balance = wallet.Balance,
            AsOf = DateTime.UtcNow
        };
    }
}
