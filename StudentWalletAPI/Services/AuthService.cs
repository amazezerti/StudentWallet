using Microsoft.EntityFrameworkCore;
using StudentWalletAPI.Data;
using StudentWalletAPI.DTOs;
using StudentWalletAPI.Helpers;
using StudentWalletAPI.Models;

namespace StudentWalletAPI.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly JwtHelper _jwt;
    private const int MaxFailedAttempts = 3;

    public AuthService(AppDbContext db, JwtHelper jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginDto dto)
    {
        var student = await _db.Students
            .Include(s => s.Wallet)
            .FirstOrDefaultAsync(s => s.StudentNumber == dto.StudentNumber);

        if (student == null)
            throw new UnauthorizedAccessException("Invalid student number or PIN.");

        if (!student.IsActive)
            throw new UnauthorizedAccessException("Account is deactivated. Contact admin.");

        if (student.IsLocked)
            throw new UnauthorizedAccessException(
                $"Account is locked after {MaxFailedAttempts} failed attempts. Contact admin to unlock.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Pin, student.PinHash))
        {
            student.FailedLoginAttempts++;

            if (student.FailedLoginAttempts >= MaxFailedAttempts)
            {
                student.IsLocked = true;
                student.LockedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                throw new UnauthorizedAccessException(
                    $"Account locked after {MaxFailedAttempts} failed attempts. Contact admin.");
            }

            await _db.SaveChangesAsync();
            var remaining = MaxFailedAttempts - student.FailedLoginAttempts;
            throw new UnauthorizedAccessException(
                $"Invalid PIN. {remaining} attempt(s) remaining before lock.");
        }

        // Successful login: reset failed attempts
        student.FailedLoginAttempts = 0;
        await _db.SaveChangesAsync();

        var expiry = DateTime.UtcNow.AddHours(8);
        var token = _jwt.GenerateToken(student, student.Wallet!);

        return new LoginResponseDto
        {
            Token = token,
            StudentNumber = student.StudentNumber,
            FullName = student.FullName,
            WalletNumber = student.Wallet!.WalletNumber,
            Balance = student.Wallet.Balance,
            ExpiresAt = expiry,
            Message = $"Welcome back, {student.FullName}!"
        };
    }

    public async Task<string> RegisterStudentAsync(RegisterStudentDto dto)
    {
        if (await _db.Students.AnyAsync(s => s.StudentNumber == dto.StudentNumber))
            throw new InvalidOperationException($"Student number '{dto.StudentNumber}' is already registered.");

        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var student = new Student
            {
                StudentNumber = dto.StudentNumber.Trim().ToUpper(),
                FullName = dto.FullName.Trim(),
                Department = dto.Department.Trim(),
                Year = dto.Year.Trim(),
                PinHash = BCrypt.Net.BCrypt.HashPassword(dto.Pin),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _db.Students.Add(student);
            await _db.SaveChangesAsync();

            var walletNumber = JwtHelper.GenerateWalletNumber(student.StudentNumber);
            while (await _db.Wallets.AnyAsync(w => w.WalletNumber == walletNumber))
                walletNumber = JwtHelper.GenerateWalletNumber(student.StudentNumber);

            var wallet = new Wallet
            {
                WalletNumber = walletNumber,
                Balance = 0m,
                StudentId = student.StudentId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Wallets.Add(wallet);
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return $"Student registered successfully. Wallet number: {walletNumber}";
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<string> ChangePinAsync(int studentId, ChangePinDto dto)
    {
        var student = await _db.Students.FindAsync(studentId)
            ?? throw new KeyNotFoundException("Student not found.");

        if (!BCrypt.Net.BCrypt.Verify(dto.CurrentPin, student.PinHash))
            throw new UnauthorizedAccessException("Current PIN is incorrect.");

        if (BCrypt.Net.BCrypt.Verify(dto.NewPin, student.PinHash))
            throw new InvalidOperationException("New PIN cannot be the same as current PIN.");

        student.PinHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPin);
        await _db.SaveChangesAsync();

        return "PIN changed successfully.";
    }

    public async Task<string> UnlockAccountAsync(string studentNumber)
    {
        var student = await _db.Students
            .FirstOrDefaultAsync(s => s.StudentNumber == studentNumber)
            ?? throw new KeyNotFoundException($"Student '{studentNumber}' not found.");

        if (!student.IsLocked)
            return "Account is not locked.";

        student.IsLocked = false;
        student.FailedLoginAttempts = 0;
        student.LockedAt = null;
        await _db.SaveChangesAsync();

        return $"Account for '{student.FullName}' has been unlocked.";
    }
}
