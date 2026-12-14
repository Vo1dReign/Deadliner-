using Microsoft.AspNetCore.Mvc;
using Deadliner.API.Models;
using Deadliner.API.Services;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class Import1CController : ControllerBase
{
    private readonly Excel1CImportService _importService;

    public Import1CController(Excel1CImportService importService)
    {
        _importService = importService;
    }

        [HttpPost("preview")]
    public async Task<ActionResult<List<Import1CPreviewItemDto>>> Preview(
        [FromForm] IFormFile? file,
        [FromQuery] int defaultProdDays = 14,
        [FromQuery] string? password = null,
        [FromQuery] string? sheetName = null)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { message = "Файл Excel не выбран или пуст." });
        }

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".xls" && ext != ".xlsx")
        {
            return BadRequest(new { message = "Поддерживаются только файлы таблиц Excel (.xls, .xlsx)." });
        }

        try
        {
            using var stream = file.OpenReadStream();
            var preview = await _importService.ParseExcelPreviewAsync(stream, defaultProdDays, Request.Form["filePassword"].FirstOrDefault() ?? password, sheetName);
            return Ok(preview);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка обработки файла: {ex.Message}" });
        }
    }

        [HttpPost("confirm")]
    public async Task<ActionResult<Import1CResultDto>> Confirm([FromBody] Import1CConfirmRequest req)
    {
        if (req == null || req.Items == null || req.Items.Count == 0)
        {
            return BadRequest(new { message = "Нет данных для импорта." });
        }

        try
        {
            var result = await _importService.ImportConfirmedOrdersAsync(req.Items, int.Parse(User.Identity!.Name!));
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка импорта заказов: {ex.Message}" });
        }
    }
}
