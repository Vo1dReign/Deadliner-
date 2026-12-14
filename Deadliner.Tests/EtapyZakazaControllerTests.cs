using Deadliner.API.Controllers;
using Deadliner.API.Data;
using Deadliner.API.Models;
using Deadliner.API.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Deadliner.Tests;

public class EtapyZakazaControllerTests
{
    private DeadlinerContext CreateInMemoryContext()
    {
        var options = new DbContextOptionsBuilder<DeadlinerContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new DeadlinerContext(options);

        context.Roli.Add(new Rol { Id = 1, Nazvanie = "Администратор" });
        context.Roli.Add(new Rol { Id = 3, Nazvanie = "Сотрудник цеха" });
        context.Roli.Add(new Rol { Id = 1002, Nazvanie = "Дизайнер" });

        context.Sotrudniki.Add(new Sotrudnik
        {
            Id = 1,
            Fio = "Ревенко Евгений",
            Login = "admin",
            Parol = "hash",
            IdRoli = 1
        });
        context.Sotrudniki.Add(new Sotrudnik
        {
            Id = 2,
            Fio = "Петров Станочник",
            Login = "petrov",
            Parol = "hash",
            IdRoli = 3
        });
        context.Sotrudniki.Add(new Sotrudnik
        {
            Id = 3,
            Fio = "Сидорова Дизайнер",
            Login = "sidorova",
            Parol = "hash",
            IdRoli = 1002
        });

        context.Klienty.Add(new Klient
        {
            Id = 1,
            FioNazvanie = "ОАО Заказчик",
            Telefon = "+375291234567"
        });

        context.Zakazy.Add(new Zakaz
        {
            Id = 10,
            IdKlienta = 1,
            IdMenedzhera = 1,
            DataPriema = DateOnly.FromDateTime(DateTime.Today),
            PlanDataOtgruzki = DateOnly.FromDateTime(DateTime.Today.AddDays(14)),
            Status = "в работе",
            SummaPredoplaty = 500
        });

        context.EtapYProizvodstva.Add(new EtapProizvodstva
        {
            Id = 101,
            Nazvanie = "Индивидуальный раскрой",
            PoryadkovyNomer = 1,
            TipEtapa = "базовый",
            IdRoliOtvetstvennogo = 3
        });
        context.EtapYProizvodstva.Add(new EtapProizvodstva
        {
            Id = 102,
            Nazvanie = "3D-Моделирование",
            PoryadkovyNomer = 2,
            TipEtapa = "промежуточный",
            IdRoliOtvetstvennogo = 1002
        });

        context.SaveChanges();
        return context;
    }

    private EtapyZakazaController CreateController(DeadlinerContext context)
    {
        var calculator = new DeadlineCalculatorService();
        return new EtapyZakazaController(context, calculator)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
                        new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "1") }, "Test"))
                }
            }
        };
    }

    [Fact]
    public async Task GetZakaz_DoesNotAutoGenerateStages_ReturnsEmptyList()
    {
        var db = CreateInMemoryContext();
        var controller = CreateController(db);

        var result = await controller.GetZakaz(10);
        var stages = result.Value;

        Assert.NotNull(stages);
        Assert.Empty(stages);
    }

    [Fact]
    public async Task AddEtapToOrder_Success_AddsNewStage()
    {
        var db = CreateInMemoryContext();
        var controller = CreateController(db);

        var dto = new CreateEtapZakazaDto
        {
            IdZakaza = 10,
            IdEtapa = 101,
            IdSotrudnika = 2,
            PlanData = DateOnly.FromDateTime(DateTime.Today.AddDays(5)),
            RequesterId = 1
        };

        var actionResult = await controller.AddEtapToOrder(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult);
        var stage = Assert.IsType<EtapZakaza>(createdResult.Value);

        Assert.Equal(10, stage.IdZakaza);
        Assert.Equal(101, stage.IdEtapa);
        Assert.Equal(2, stage.IdSotrudnika);
        Assert.Equal("не начат", stage.Status);

        var stages = await db.EtapyZakazov.Where(e => e.IdZakaza == 10).ToListAsync();
        Assert.Single(stages);
    }

    [Fact]
    public async Task AddEtapToOrder_WorkshopRoleValidation_BlocksOfficeWorker()
    {
        var db = CreateInMemoryContext();
        var controller = CreateController(db);

        var dto = new CreateEtapZakazaDto
        {
            IdZakaza = 10,
            IdEtapa = 101,
            IdSotrudnika = 3,
            RequesterId = 1
        };

        var actionResult = await controller.AddEtapToOrder(dto);
        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult);
        Assert.NotNull(badRequest.Value);
    }

    [Fact]
    public async Task DeleteEtap_Success_RemovesStageFromOrder()
    {
        var db = CreateInMemoryContext();
        var controller = CreateController(db);

        var stage = new EtapZakaza
        {
            Id = 55,
            IdZakaza = 10,
            ZakazId = 10,
            IdEtapa = 101,
            EtapId = 101,
            PlanData = DateOnly.FromDateTime(DateTime.Today.AddDays(3)),
            Status = "не начат"
        };
        db.EtapyZakazov.Add(stage);
        await db.SaveChangesAsync();

        var deleteResult = await controller.DeleteEtap(55, requesterId: 1);
        var okResult = Assert.IsType<OkObjectResult>(deleteResult);
        Assert.NotNull(okResult.Value);

        var exists = await db.EtapyZakazov.AnyAsync(e => e.Id == 55);
        Assert.False(exists);
    }

    [Fact]
    public async Task Complete_AdvancesRouteAndPreventsRepeatedCompletion()
    {
        using var db = CreateInMemoryContext();
        var controller = CreateController(db);
        foreach (var id in new[] { 101, 102 })
        {
            await controller.AddEtapToOrder(new CreateEtapZakazaDto
            {
                IdZakaza = 10, IdEtapa = id, PlanData = DateOnly.FromDateTime(DateTime.Today)
            });
        }
        var stages = await db.EtapyZakazov.OrderBy(e => e.EtapId).ToListAsync();
        Assert.Equal(2, stages.Count);
        Assert.IsType<OkObjectResult>(await controller.Complete(stages[0].Id));
        Assert.Equal("в работе", stages[1].Status);
        Assert.IsType<ConflictObjectResult>(await controller.Complete(stages[0].Id));
        Assert.IsType<OkObjectResult>(await controller.Complete(stages[1].Id));
        Assert.Equal("готов к отгрузке", stages[1].Zakaz.Status);
    }

    [Fact]
    public async Task CatalogRoleDeterminesLabelAndAssignee()
    {
        using var db = CreateInMemoryContext();
        db.ChangeTracker.Clear();
        var operation = await db.EtapYProizvodstva.Include(e => e.RolOtvetstvennogo)
            .SingleAsync(e => e.Id == 102);
        Assert.Equal("Дизайнер", operation.RolOtvetstvennogo?.Nazvanie);
        var controller = CreateController(db);
        var result = await controller.AddEtapToOrder(new CreateEtapZakazaDto
            { IdZakaza = 10, IdEtapa = 102, IdSotrudnika = 2, RequesterId = 1 });
        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Empty(db.EtapyZakazov);
    }
}
