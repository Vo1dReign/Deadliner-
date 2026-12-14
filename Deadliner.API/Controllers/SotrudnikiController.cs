using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Models;
using Deadliner.API.Services;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SotrudnikiController : ControllerBase
{
    private readonly DeadlinerContext _context;
    private readonly PasswordHasherService _hasher;
    private readonly PhoneVerificationService _phoneService;

    public SotrudnikiController(
        DeadlinerContext context,
        PasswordHasherService hasher,
        PhoneVerificationService phoneService)
    {
        _context = context;
        _hasher = hasher;
        _phoneService = phoneService;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Sotrudnik>>> GetAll()
    {
        return await _context.Sotrudniki
            .Include(s => s.Rol)
            .ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Sotrudnik>> GetById(int id)
    {
        var sotrudnik = await _context.Sotrudniki
            .Include(s => s.Rol)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sotrudnik == null)
            return NotFound();

        return sotrudnik;
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Администратор")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSotrudnikDto dto)
    {
        if (dto == null)
            return BadRequest(new { message = "Данные не переданы" });

        if (string.IsNullOrWhiteSpace(dto.Fio))
            return BadRequest(new { message = "Укажите ФИО сотрудника" });

        if (string.IsNullOrWhiteSpace(dto.Login) || dto.Login.Trim().Length < 3)
            return BadRequest(new { message = "Логин должен содержать не менее 3 символов" });

        if (string.IsNullOrWhiteSpace(dto.Parol) || dto.Parol.Trim().Length < 6)
            return BadRequest(new { message = "Пароль должен содержать не менее 6 символов" });

        string? normalizedPhone = _phoneService.NormalizePhone(dto.Telefon);
        if (!string.IsNullOrEmpty(dto.Telefon) && !_phoneService.IsValidBelarusPhone(dto.Telefon))
        {
            return BadRequest(new { message = "Некорректный номер телефона. Формат: +375 (XX) XXX-XX-XX" });
        }

        if (!string.IsNullOrEmpty(normalizedPhone) && !User.IsInRole("Администратор"))
        {
            bool isAlreadyVerified = _phoneService.IsPhoneVerified(normalizedPhone);

            if (!isAlreadyVerified)
            {
                if (!string.IsNullOrEmpty(dto.VerificationCode))
                {
                    bool codeValid = _phoneService.VerifyCode(normalizedPhone, dto.VerificationCode);
                    if (!codeValid)
                    {
                        return BadRequest(new { message = "Неверный проверочный SMS-код или срок его действия истёк" });
                    }
                }
                else
                {
                    return BadRequest(new { message = "Номер телефона не подтверждён. Подтвердите номер SMS-кодом перед регистрацией." });
                }
            }
        }

        var cleanLogin = dto.Login.Trim().ToLower();

        bool loginExists = await _context.Sotrudniki.AnyAsync(s => s.Login.ToLower() == cleanLogin);
        if (loginExists)
        {
            return BadRequest(new { message = $"Пользователь с логином «{dto.Login.Trim()}» уже зарегистрирован" });
        }

        if (!string.IsNullOrEmpty(normalizedPhone))
        {
            bool phoneExists = await _context.Sotrudniki.AnyAsync(s => s.Telefon == normalizedPhone);
            if (phoneExists)
            {
                return BadRequest(new { message = $"Сотрудник с номером {normalizedPhone} уже зарегистрирован" });
            }
        }

        var roleId = dto.IdRoli > 0 ? dto.IdRoli : dto.RolId;
        if (!await _context.Roli.AnyAsync(r => r.Id == roleId))
            return BadRequest(new { message = "Выберите существующую должность." });

        var sotrudnik = new Sotrudnik
        {
            Fio = dto.Fio.Trim(),
            Telefon = normalizedPhone,
            IdRoli = roleId,
            Login = dto.Login.Trim(),
            Parol = _hasher.HashPassword(dto.Parol.Trim()),
            Foto = dto.Foto
        };

        _context.Sotrudniki.Add(sotrudnik);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = sotrudnik.Id }, sotrudnik);
    }

    [HttpGet("roli")]
    public async Task<ActionResult<IEnumerable<Rol>>> GetRoles()
    {
        return await _context.Roli
            .OrderBy(r => r.Nazvanie)
            .ToListAsync();
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSotrudnikDto updated)
    {
        if (!User.IsInRole("Администратор") && User.Identity?.Name != id.ToString())
            return Forbid();
        var existing = await _context.Sotrudniki.FindAsync(id);
        if (existing == null)
            return NotFound(new { message = "Сотрудник не найден" });

        if (!string.IsNullOrWhiteSpace(updated.Fio))
            existing.Fio = updated.Fio.Trim();

        if (!string.IsNullOrWhiteSpace(updated.Telefon))
        {
            string? norm = _phoneService.NormalizePhone(updated.Telefon);
            if (!_phoneService.IsValidBelarusPhone(norm))
            {
                return BadRequest(new { message = "Некорректный номер телефона" });
            }

            bool phoneConflict = await _context.Sotrudniki.AnyAsync(s => s.Id != id && s.Telefon == norm);
            if (phoneConflict)
            {
                return BadRequest(new { message = "Этот номер телефона уже используется другим сотрудником" });
            }

            existing.Telefon = norm;
        }

        if (updated.IdRoli > 0 && User.IsInRole("Администратор"))
        {
            if (updated.IdRoli != existing.IdRoli && User.Identity?.Name == id.ToString())
                return BadRequest(new { message = "Изменить вашу роль может другой администратор." });
            if (!await _context.Roli.AnyAsync(r => r.Id == updated.IdRoli))
                return BadRequest(new { message = "Указанная роль не найдена." });
            existing.IdRoli = updated.IdRoli;
        }

        if (!string.IsNullOrWhiteSpace(updated.Login))
        {
            var newLogin = updated.Login.Trim().ToLower();
            bool loginConflict = await _context.Sotrudniki.AnyAsync(s => s.Id != id && s.Login.ToLower() == newLogin);
            if (loginConflict)
            {
                return BadRequest(new { message = "Этот логин уже занят другим сотрудником" });
            }
            existing.Login = updated.Login.Trim();
        }

        if (!string.IsNullOrWhiteSpace(updated.Parol))
        {
            if (updated.Parol.Trim().Length < 6)
            {
                return BadRequest(new { message = "Пароль должен быть не менее 6 символов" });
            }
            existing.Parol = _hasher.HashPassword(updated.Parol.Trim());
        }

        if (updated.Foto != null)
        {
            existing.Foto = updated.Foto;
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("{id}/foto")]
    public async Task<IActionResult> UpdatePhoto(int id, [FromBody] PhotoDto dto)
    {
        if (!User.IsInRole("Администратор") && User.Identity?.Name != id.ToString())
            return Forbid();
        var existing = await _context.Sotrudniki.FindAsync(id);
        if (existing == null)
            return NotFound();

        existing.Foto = dto.Foto;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Администратор")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (User.Identity?.Name == id.ToString())
        {
            return BadRequest(new { message = "Нельзя удалить свою учётную запись" });
        }

        var sotrudnik = await _context.Sotrudniki.FindAsync(id);
        if (sotrudnik == null)
            return NotFound();

        if (await _context.Zakazy.AnyAsync(z => z.IdMenedzhera == id)
            || await _context.EtapyZakazov.AnyAsync(e => e.IdSotrudnika == id)
            || await _context.ZhurnalIzmenenii.AnyAsync(l => l.IdSotrudnika == id))
            return Conflict(new { message = "Сотрудник связан с заказами, этапами или историей изменений." });

        _context.Sotrudniki.Remove(sotrudnik);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

public class CreateSotrudnikDto
{
    public string Fio { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public int IdRoli { get; set; }
    public int RolId { get; set; }
    public string Login { get; set; } = string.Empty;
    public string Parol { get; set; } = string.Empty;
    public string? VerificationCode { get; set; }
    public string? Foto { get; set; }
}

public class UpdateSotrudnikDto
{
    public string? Fio { get; set; }
    public string? Telefon { get; set; }
    public int IdRoli { get; set; }
    public string? Login { get; set; }
    public string? Parol { get; set; }
    public string? Foto { get; set; }
}

public class PhotoDto
{
    public string? Foto { get; set; }
}
