using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudentWalletAPI.Helpers;
using StudentWalletAPI.Services;

namespace StudentWalletAPI.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReportController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportController(IReportService reportService)
    {
        _reportService = reportService;
    }

    /// <summary>Get full report for the logged-in student</summary>
    [HttpGet("my-report")]
    public async Task<IActionResult> GetMyReport()
    {
        try
        {
            var walletId = JwtHelper.GetWalletId(User);
            var report = await _reportService.GetStudentReportAsync(walletId);
            return Ok(new { success = true, data = report });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { success = false, message = ex.Message });
        }
    }

    /// <summary>Get daily transaction summary for the logged-in student. Defaults to today.</summary>
    [HttpGet("daily-summary")]
    public async Task<IActionResult> GetDailySummary([FromQuery] string? date = null)
    {
        var walletId = JwtHelper.GetWalletId(User);

        DateTime targetDate;
        if (string.IsNullOrWhiteSpace(date))
        {
            targetDate = DateTime.UtcNow.Date;
        }
        else if (!DateTime.TryParse(date, out targetDate))
        {
            return BadRequest(new { success = false, message = "Invalid date format. Use YYYY-MM-DD." });
        }

        var summary = await _reportService.GetDailySummaryAsync(walletId, targetDate);
        return Ok(new { success = true, data = summary });
    }

    /// <summary>Compare deposits vs payments for the logged-in student in a date range</summary>
    [HttpGet("deposits-vs-payments")]
    public async Task<IActionResult> GetDepositsVsPayments(
        [FromQuery] string? from = null,
        [FromQuery] string? to = null)
    {
        var walletId = JwtHelper.GetWalletId(User);

        DateTime? fromDate = null;
        DateTime? toDate = null;

        if (!string.IsNullOrWhiteSpace(from) && !DateTime.TryParse(from, out var parsedFrom))
            return BadRequest(new { success = false, message = "Invalid 'from' date. Use YYYY-MM-DD." });
        else if (!string.IsNullOrWhiteSpace(from))
            fromDate = DateTime.Parse(from);

        if (!string.IsNullOrWhiteSpace(to) && !DateTime.TryParse(to, out var parsedTo))
            return BadRequest(new { success = false, message = "Invalid 'to' date. Use YYYY-MM-DD." });
        else if (!string.IsNullOrWhiteSpace(to))
            toDate = DateTime.Parse(to);

        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            return BadRequest(new { success = false, message = "'from' date cannot be after 'to' date." });

        var result = await _reportService.GetDepositVsPaymentAsync(walletId, fromDate, toDate);
        return Ok(new { success = true, data = result });
    }
}
