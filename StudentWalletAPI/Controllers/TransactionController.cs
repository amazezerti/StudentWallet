using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentWalletAPI.DTOs;
using StudentWalletAPI.Helpers;
using StudentWalletAPI.Services;

namespace StudentWalletAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TransactionController : ControllerBase
{
    private readonly ITransactionService _transactionService;

    public TransactionController(ITransactionService transactionService)
    {
        _transactionService = transactionService;
    }

    /// <summary>Deposit money into wallet</summary>
    [HttpPost("deposit")]
    public async Task<IActionResult> Deposit([FromBody] DepositDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var walletId = JwtHelper.GetWalletId(User);
            var result = await _transactionService.DepositAsync(walletId, dto);
            return Ok(new { success = true, data = result });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Pay for a campus service (cafeteria, printing, transport, etc.)</summary>
    [HttpPost("pay-service")]
    public async Task<IActionResult> PayService([FromBody] PayServiceDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var walletId = JwtHelper.GetWalletId(User);
            var result = await _transactionService.PayServiceAsync(walletId, dto);
            return Ok(new { success = true, data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Transfer money to another student by wallet number or student number</summary>
    [HttpPost("transfer")]
    public async Task<IActionResult> Transfer([FromBody] TransferDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, errors = ModelState.Values
                .SelectMany(v => v.Errors).Select(e => e.ErrorMessage) });

        try
        {
            var walletId = JwtHelper.GetWalletId(User);
            var result = await _transactionService.TransferAsync(walletId, dto);
            return Ok(new { success = true, data = result });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Get transaction history (paginated)</summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        try
        {
            var walletId = JwtHelper.GetWalletId(User);
            var history = await _transactionService.GetHistoryAsync(walletId, page, pageSize);
            return Ok(new { success = true, page, pageSize, count = history.Count, data = history });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>List all available campus services</summary>
    [HttpGet("services")]
    public async Task<IActionResult> GetServices()
    {
        var services = await _transactionService.GetServicesAsync();
        return Ok(new { success = true, data = services });
    }
}
