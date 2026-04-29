using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using StudentWalletAPI.Models;

namespace StudentWalletAPI.Helpers;

public class JwtHelper
{
    private readonly IConfiguration _config;

    public JwtHelper(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(Student student, Wallet wallet)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiry = DateTime.UtcNow.AddHours(double.Parse(_config["Jwt:ExpiryHours"] ?? "8"));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, student.StudentId.ToString()),
            new Claim("StudentNumber", student.StudentNumber),
            new Claim(ClaimTypes.Name, student.FullName),
            new Claim("WalletId", wallet.WalletId.ToString()),
            new Claim("WalletNumber", wallet.WalletNumber),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: expiry,
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public static int GetStudentId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return int.TryParse(claim, out var id) ? id : 0;
    }

    public static int GetWalletId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst("WalletId")?.Value;
        return int.TryParse(claim, out var id) ? id : 0;
    }

    public static string GetWalletNumber(ClaimsPrincipal user)
    {
        return user.FindFirst("WalletNumber")?.Value ?? string.Empty;
    }

    public static string GenerateWalletNumber(string studentNumber)
    {
        var random = new Random();
        var suffix = random.Next(10000, 99999);
        return $"WLT{studentNumber.PadLeft(6, '0').Substring(Math.Max(0, studentNumber.Length - 6))}{suffix}";
    }

    public static string GenerateReferenceNumber(string prefix)
    {
        return $"{prefix}{DateTime.UtcNow:yyyyMMddHHmmss}{new Random().Next(1000, 9999)}";
    }
}
