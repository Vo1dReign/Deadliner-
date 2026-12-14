using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Models;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PorogiSrochnostiController : ControllerBase
{
    private readonly DeadlinerContext _context;

    public PorogiSrochnostiController(DeadlinerContext context)
    {
        _context = context;
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PorogSrochnosti>>> GetAll()
    {
        return await _context.PorogiSrochnosti.ToListAsync();
    }

    [HttpPut]
    public async Task<IActionResult> SaveRanges(int redDays, int yellowTo)
    {
        if (redDays < 0 || yellowTo <= redDays || yellowTo >= 999)
            return BadRequest(new { message = "Проверьте границы диапазонов" });
        var rows = await _context.PorogiSrochnosti.ToListAsync();
        foreach (var row in rows)
        {
            switch (row.Cvet.ToLowerInvariant().Replace('ё', 'е'))
            {
                case "красный": row.DneyOt = -999; row.DneyDo = redDays; break;
                case "желтый": row.DneyOt = redDays + 1; row.DneyDo = yellowTo; break;
                case "зеленый": row.DneyOt = yellowTo + 1; row.DneyDo = 999; break;
            }
        }
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, PorogSrochnosti porog)
    {
        if (id != porog.Id)
            return BadRequest();

        var existing = await _context.PorogiSrochnosti.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.DneyOt = porog.DneyOt;
        existing.DneyDo = porog.DneyDo;

        await _context.SaveChangesAsync();
        return NoContent();
    }
}