using Microsoft.EntityFrameworkCore;
using Deadliner.API.Models;

namespace Deadliner.API.Data;

public static class DbSeeder
{
    public static void Seed(DeadlinerContext db)
    {
        if (!db.Roli.Any())
        {
            db.Database.ExecuteSqlRaw(@"
                SET IDENTITY_INSERT Roli ON;
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1) INSERT INTO Roli (Id, Nazvanie) VALUES (1, N'Администратор');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 3) INSERT INTO Roli (Id, Nazvanie) VALUES (3, N'Бухгалтер');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1002) INSERT INTO Roli (Id, Nazvanie) VALUES (1002, N'Дизайнер');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1003) INSERT INTO Roli (Id, Nazvanie) VALUES (1003, N'Конструктор');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1004) INSERT INTO Roli (Id, Nazvanie) VALUES (1004, N'Сотрудник цеха');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1005) INSERT INTO Roli (Id, Nazvanie) VALUES (1005, N'Логист');
                IF NOT EXISTS (SELECT 1 FROM Roli WHERE Id = 1006) INSERT INTO Roli (Id, Nazvanie) VALUES (1006, N'Начальник производства');
                SET IDENTITY_INSERT Roli OFF;
            ");
        }

        if (!db.PorogiSrochnosti.Any())
        {
            db.Database.ExecuteSqlRaw(@"
                SET IDENTITY_INSERT PorogiSrochnosti ON;
                IF NOT EXISTS (SELECT 1 FROM PorogiSrochnosti WHERE Id = 1) INSERT INTO PorogiSrochnosti (Id, Cvet, DneyOt, DneyDo) VALUES (1, N'зелёный', 8, 999);
                IF NOT EXISTS (SELECT 1 FROM PorogiSrochnosti WHERE Id = 2) INSERT INTO PorogiSrochnosti (Id, Cvet, DneyOt, DneyDo) VALUES (2, N'жёлтый', 3, 7);
                IF NOT EXISTS (SELECT 1 FROM PorogiSrochnosti WHERE Id = 3) INSERT INTO PorogiSrochnosti (Id, Cvet, DneyOt, DneyDo) VALUES (3, N'красный', 0, 2);
                SET IDENTITY_INSERT PorogiSrochnosti OFF;
            ");
        }

        var designerRoleId = db.Roli.Where(r => r.Nazvanie == "Конструктор")
            .Select(r => (int?)r.Id).SingleOrDefault();
        if (!db.EtapYProizvodstva.Any())
        {
            var standardStages = new[]
            {
                new EtapProizvodstva { Nazvanie = "КД", PoryadkovyNomer = 1, TipEtapa = "базовый", IdRoliOtvetstvennogo = designerRoleId },
                new EtapProizvodstva { Nazvanie = "Раскрой", PoryadkovyNomer = 2, TipEtapa = "базовый" },
                new EtapProizvodstva { Nazvanie = "Фрезеровка", PoryadkovyNomer = 3, TipEtapa = "базовый" },
                new EtapProizvodstva { Nazvanie = "R оклейка", PoryadkovyNomer = 4, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Прямая оклейка", PoryadkovyNomer = 5, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Присадка", PoryadkovyNomer = 6, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Стекло", PoryadkovyNomer = 7, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Металлозаготовка", PoryadkovyNomer = 8, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Сварка металла", PoryadkovyNomer = 9, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Порошковая покраска", PoryadkovyNomer = 10, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Швейный цех", PoryadkovyNomer = 11, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Сборка 1", PoryadkovyNomer = 12, TipEtapa = "базовый" },
                new EtapProizvodstva { Nazvanie = "ПФ (поролон)", PoryadkovyNomer = 13, TipEtapa = "промежуточный" },
                new EtapProizvodstva { Nazvanie = "Сборка 2", PoryadkovyNomer = 14, TipEtapa = "базовый" },
                new EtapProizvodstva { Nazvanie = "Упаковка", PoryadkovyNomer = 15, TipEtapa = "базовый" }
            };

            db.EtapYProizvodstva.AddRange(standardStages);
            db.SaveChanges();
        }
        else
        {
            var kdStage = db.EtapYProizvodstva.FirstOrDefault(e => e.Nazvanie == "КД");
            if (designerRoleId.HasValue && kdStage != null && kdStage.IdRoliOtvetstvennogo == null)
            {
                kdStage.IdRoliOtvetstvennogo = designerRoleId;
                db.SaveChanges();
            }
        }

        if (!db.Sotrudniki.Any())
        {
            var password = Environment.GetEnvironmentVariable("DEADLINER_ADMIN_PASSWORD");
            if (string.IsNullOrWhiteSpace(password) || password.Trim().Length < 12)
                throw new InvalidOperationException("Для первой установки задайте DEADLINER_ADMIN_PASSWORD (от 12 символов).");
            db.Sotrudniki.Add(new Sotrudnik
            {
                Login = "admin", Fio = "Администратор", IdRoli = 1,
                Parol = new Services.PasswordHasherService().HashPassword(password.Trim())
            });
            db.SaveChanges();
        }
    }
}
