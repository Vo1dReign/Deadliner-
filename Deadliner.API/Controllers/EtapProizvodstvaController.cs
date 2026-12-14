using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Models;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EtapProizvodstvaController : ControllerBase
{
    private readonly DeadlinerContext _context;

    public EtapProizvodstvaController(DeadlinerContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EtapProizvodstva>>> GetAll()
    {
        return await _context.EtapYProizvodstva
            .Include(e => e.RolOtvetstvennogo)
            .OrderBy(e => e.PoryadkovyNomer)
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<EtapProizvodstva>> Create(EtapProizvodstva etap)
    {
        if (string.IsNullOrWhiteSpace(etap.Nazvanie) || etap.PoryadkovyNomer < 1 ||
            (etap.IdRoliOtvetstvennogo.HasValue && !await _context.Roli.AnyAsync(r => r.Id == etap.IdRoliOtvetstvennogo)))
            return BadRequest(new { message = "Проверьте название, порядок и должность." });
        etap.RolOtvetstvennogo = null;
        _context.EtapYProizvodstva.Add(etap);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAll), new { id = etap.Id }, etap);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, EtapProizvodstva input)
    {
        var stage = await _context.EtapYProizvodstva.FindAsync(id);
        if (stage == null) return NotFound();
        if (string.IsNullOrWhiteSpace(input.Nazvanie) || input.PoryadkovyNomer < 1 ||
            input.TipEtapa is not ("базовый" or "промежуточный"))
            return BadRequest(new { message = "Проверьте название, тип и порядок операции" });
        if (input.IdRoliOtvetstvennogo.HasValue && !await _context.Roli.AnyAsync(r => r.Id == input.IdRoliOtvetstvennogo))
            return BadRequest(new { message = "Должность не найдена." });
        stage.Nazvanie = input.Nazvanie.Trim();
        stage.TipEtapa = input.TipEtapa;
        stage.PoryadkovyNomer = input.PoryadkovyNomer;
        stage.IdRoliOtvetstvennogo = input.IdRoliOtvetstvennogo;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var etap = await _context.EtapYProizvodstva.FindAsync(id);
        if (etap == null)
            return NotFound();

        if (await _context.EtapyZakazov.AnyAsync(e => e.EtapId == id || e.IdEtapa == id))
            return Conflict(new { message = "Операция используется в маршрутах заказов" });
        _context.EtapYProizvodstva.Remove(etap);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}