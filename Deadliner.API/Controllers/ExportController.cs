using Microsoft.AspNetCore.Mvc;
using Deadliner.API.Services;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExportController : ControllerBase
{
    private readonly ExcelExportService _exportService;

    public ExportController(ExcelExportService exportService)
    {
        _exportService = exportService;
    }

    [HttpGet("schedule")]
    public Task<IActionResult> ExportSchedule([FromQuery] string? status = null, [FromQuery] string? search = null)
        => GenerateSchedule(status, search, null);

    [HttpPost("schedule")]
    public Task<IActionResult> ExportSelected([FromBody] int[] ids)
    {
        if (ids.Length == 0 || ids.Any(id => id <= 0))
            return Task.FromResult<IActionResult>(BadRequest(new { message = "Выберите заказы для выгрузки." }));
        return GenerateSchedule(null, null, ids.Distinct().ToArray());
    }

    private async Task<IActionResult> GenerateSchedule(string? status, string? search, int[]? ids)
    {
        try
        {
            var fileBytes = await _exportService.ExportOrdersScheduleAsync(status, search, ids);
            string fileName = $"График_производства_{DateTime.Now:yyyy-MM-dd}.xlsx";

            return File(
                fileBytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName
            );
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка формирования отчёта Excel: {ex.Message}" });
        }
    }
}
