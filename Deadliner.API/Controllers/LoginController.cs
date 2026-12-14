using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Services;

namespace Deadliner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoginController : ControllerBase
{
    private readonly DeadlinerContext _db;
    private readonly PasswordHasherService _hasher;
    private readonly PhoneVerificationService _phoneService;

    public LoginController(
        DeadlinerContext db,
        PasswordHasherService hasher,
        PhoneVerificationService phoneService)
    {
        _db = db;
        _hasher = hasher;
        _phoneService = phoneService;
    }

    [Microsoft.AspNetCore.Authorization.AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        if (req == null || string.IsNullOrWhiteSpace(req.Login) || string.IsNullOrWhiteSpace(req.Parol))
        {
            return BadRequest(new { message = "Введите логин и пароль" });
        }

        var loginInput = req.Login.Trim();
        var parolInput = req.Parol.Trim();

        var normalizedPhone = _phoneService.NormalizePhone(loginInput);
        var cleanDigits = new string(loginInput.Where(char.IsDigit).ToArray());

        var sotrudnik = await _db.Sotrudniki
            .Include(s => s.Rol)
            .FirstOrDefaultAsync(s =>
                s.Login.ToLower() == loginInput.ToLower() ||
                (normalizedPhone != null && s.Telefon != null && s.Telefon == normalizedPhone) ||
                (s.Telefon != null && s.Telefon == loginInput) ||
                (!string.IsNullOrEmpty(cleanDigits) && cleanDigits.Length >= 7 && s.Telefon != null && s.Telefon.Contains(cleanDigits)));

        if (sotrudnik == null)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        var (isValid, needsRehash) = _hasher.VerifyPassword(parolInput, sotrudnik.Parol);
        if (!isValid)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        if (needsRehash)
        {
            sotrudnik.Parol = _hasher.HashPassword(parolInput);
            await _db.SaveChangesAsync();
        }

        if (HttpContext != null)
        {
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Name, sotrudnik.Id.ToString()),
                new Claim(ClaimTypes.Role, sotrudnik.Rol?.Nazvanie ?? "Сотрудник")
            }, "Deadliner");
            await HttpContext.SignInAsync("Deadliner", new ClaimsPrincipal(identity));
        }

        return Ok(new
        {
            id = sotrudnik.Id,
            fio = sotrudnik.Fio,
            rol = sotrudnik.Rol?.Nazvanie ?? "Сотрудник",
            login = sotrudnik.Login,
            telefon = sotrudnik.Telefon,
            idRoli = sotrudnik.IdRoli,
            foto = sotrudnik.Foto
        });
    }
}

public class LoginRequest
{
    public string Login { get; set; } = string.Empty;
    public string Parol { get; set; } = string.Empty;
}
