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
    public async Task<IActionResult> ExportSchedule([FromQuery] string? status = null, [FromQuery] string? search = null)
    {
        try
        {
            var fileBytes = await _exportService.ExportOrdersScheduleAsync(status, search);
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
