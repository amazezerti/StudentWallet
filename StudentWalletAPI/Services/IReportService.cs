using StudentWalletAPI.DTOs;

namespace StudentWalletAPI.Services;

public interface IReportService
{
    Task<StudentReportDto> GetStudentReportAsync(int walletId);
    Task<DailySummaryDto> GetDailySummaryAsync(int walletId, DateTime date);
    Task<DepositVsPaymentDto> GetDepositVsPaymentAsync(int walletId, DateTime? from, DateTime? to);
}
