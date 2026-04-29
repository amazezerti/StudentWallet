using StudentWalletAPI.DTOs;

namespace StudentWalletAPI.Services;

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginDto dto);
    Task<string> RegisterStudentAsync(RegisterStudentDto dto);
    Task<string> ChangePinAsync(int studentId, ChangePinDto dto);
    Task<string> UnlockAccountAsync(string studentNumber);
}
