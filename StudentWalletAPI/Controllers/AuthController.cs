using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentWalletAPI.DTOs;
using StudentWalletAPI.Helpers;
using StudentWalletAPI.Services;

namespace StudentWalletAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Register a new student wallet account</summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterStudentDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var result = await _authService.RegisterStudentAsync(dto);
            return Ok(new { success = true, message = result });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Login with student number and PIN</summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var result = await _authService.LoginAsync(dto);
            return Ok(new { success = true, data = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Change PIN (requires authentication)</summary>
    [HttpPut("change-pin")]
    [Authorize]
    public async Task<IActionResult> ChangePin([FromBody] ChangePinDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var studentId = JwtHelper.GetStudentId(User);
            var result = await _authService.ChangePinAsync(studentId, dto);
            return Ok(new { success = true, message = result });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { success = false, message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Unlock a locked student account (admin action)</summary>
    [HttpPost("unlock-account")]
    public async Task<IActionResult> UnlockAccount([FromBody] UnlockAccountDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var result = await _authService.UnlockAccountAsync(dto.StudentNumber);
            return Ok(new { success = true, message = result });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }
}
