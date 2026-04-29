using StudentWalletAPI.DTOs;

namespace StudentWalletAPI.Services;

public interface IWalletService
{
    Task<WalletProfileDto> GetProfileAsync(int walletId);
    Task<BalanceResponseDto> GetBalanceAsync(int walletId);
}
