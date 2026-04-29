using StudentWalletAPI.DTOs;

namespace StudentWalletAPI.Services;

public interface ITransactionService
{
    Task<TransactionResponseDto> DepositAsync(int walletId, DepositDto dto);
    Task<TransactionResponseDto> PayServiceAsync(int walletId, PayServiceDto dto);
    Task<TransactionResponseDto> TransferAsync(int senderWalletId, TransferDto dto);
    Task<List<TransactionHistoryDto>> GetHistoryAsync(int walletId, int page, int pageSize);
    Task<List<ServiceDto>> GetServicesAsync();
}
