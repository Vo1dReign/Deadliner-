using System.Text;
using ClosedXML.Excel;
using Deadliner.API.Data;
using Deadliner.API.Models;
using Deadliner.API.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Deadliner.Tests;

public class ExcelDataReaderTests
{
    [Fact]
    public async Task CanParseGrafikExcelFileWithService()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string path = "/home/voidreign/.gemini/antigravity/brain/fc7c48ff-f989-411a-9daa-939b22aeedb6/.user_uploaded/media_1795258427489_630b2477.xlsx";

        if (!File.Exists(path)) return;

        var options = new DbContextOptionsBuilder<DeadlinerContext>()
            .UseInMemoryDatabase(databaseName: "ExcelTestDb_" + Guid.NewGuid())
            .Options;

        using var db = new DeadlinerContext(options);
        var service = new Excel1CImportService(db);

        using var stream = File.OpenRead(path);

        var preview = await service.ParseExcelPreviewAsync(stream);

        Assert.NotNull(preview);
        Assert.NotEmpty(preview);

        var first = preview.First();
        Assert.False(string.IsNullOrWhiteSpace(first.ClientName));

        var withStages = preview.FirstOrDefault(i => i.RequiredStages.Count > 0);
        Assert.NotNull(withStages);
        Assert.NotEmpty(withStages.RequiredStages);
        Assert.Contains(withStages.RequiredStages, s => s == "КД" || s == "Раскрой");

        Assert.Contains(preview, i => !string.IsNullOrEmpty(i.DocNumber));

        Assert.Contains(preview, i => !string.IsNullOrEmpty(i.Address));
    }

    [Fact]
    public async Task CanExportOrdersScheduleToExcel()
    {
        var options = new DbContextOptionsBuilder<DeadlinerContext>()
            .UseInMemoryDatabase(databaseName: "ExportTestDb_" + Guid.NewGuid())
            .Options;

        using var db = new DeadlinerContext(options);

        var klient = new Klient { FioNazvanie = "ООО Мебель-Тест", Telefon = "+375291112233", AdresObekta = "Минск, ул. Заводская, 10" };
        var sotrudnik = new Sotrudnik { Fio = "Иванов И.И.", Login = "ivanov", Parol = "123", IdRoli = 1 };
        db.Klienty.Add(klient);
        db.Sotrudniki.Add(sotrudnik);
        await db.SaveChangesAsync();

        var stageKd = new EtapProizvodstva { Nazvanie = "КД", PoryadkovyNomer = 1 };
        var stageCut = new EtapProizvodstva { Nazvanie = "Раскрой", PoryadkovyNomer = 2 };
        db.EtapYProizvodstva.AddRange(stageKd, stageCut);
        await db.SaveChangesAsync();

        var zakaz = new Zakaz
        {
            IdKlienta = klient.Id,
            IdMenedzhera = sotrudnik.Id,
            DataPriema = new DateOnly(2026, 11, 1),
            PlanDataOtgruzki = new DateOnly(2026, 11, 20),
            SummaPredoplaty = 3500,
            Status = "в работе"
        };
        db.Zakazy.Add(zakaz);
        await db.SaveChangesAsync();

        db.Izdeliya.Add(new Izdelie { ZakazId = zakaz.Id, IdZakaza = zakaz.Id, Naimenovanie = "Стол переговорный 'Лофт'", Kolichestvo = 2, Harakteristiki = "Договор №124" });
        db.EtapyZakazov.Add(new EtapZakaza { ZakazId = zakaz.Id, IdZakaza = zakaz.Id, EtapId = stageKd.Id, IdEtapa = stageKd.Id, Status = "завершён", PlanData = new DateOnly(2026, 11, 5) });
        db.EtapyZakazov.Add(new EtapZakaza { ZakazId = zakaz.Id, IdZakaza = zakaz.Id, EtapId = stageCut.Id, IdEtapa = stageCut.Id, Status = "в работе", PlanData = new DateOnly(2026, 11, 10) });
        await db.SaveChangesAsync();

        var exportService = new ExcelExportService(db);
        var bytes = await exportService.ExportOrdersScheduleAsync();

        Assert.NotNull(bytes);
        Assert.True(bytes.Length > 0);

        using var ms = new MemoryStream(bytes);
        using var wb = new XLWorkbook(ms);
        var wsGrafik = wb.Worksheet("ГРАФИК");
        Assert.NotNull(wsGrafik);
        var ws = wb.Worksheet("График производства");
        Assert.NotNull(ws);

        bool foundClient = false;
        for (int r = 3; r <= wsGrafik.LastRowUsed()!.RowNumber(); r++)
        {
            if (wsGrafik.Cell(r, 5).GetString().Contains("ООО Мебель-Тест"))
            {
                foundClient = true;
                Assert.Equal("+", wsGrafik.Cell(r, 8).GetString());
                Assert.Equal("вр", wsGrafik.Cell(r, 9).GetString());
            }
        }
        Assert.True(foundClient);
    }
}
