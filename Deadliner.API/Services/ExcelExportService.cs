using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Models;

namespace Deadliner.API.Services;

public class ExcelExportService
{
    private readonly DeadlinerContext _context;

    public ExcelExportService(DeadlinerContext context)
    {
        _context = context;
    }

    public async Task<byte[]> ExportOrdersScheduleAsync(string? status = null, string? search = null, int[]? orderIds = null)
    {
        var query = _context.Zakazy
            .Include(z => z.Klient)
            .Include(z => z.Menedzher)
            .Include(z => z.Izdeliya)
            .Include(z => z.EtapyZakaza)
                .ThenInclude(ez => ez.Etap)
            .AsQueryable();

        if (orderIds != null)
            query = query.Where(z => orderIds.Contains(z.Id));

        if (!string.IsNullOrWhiteSpace(status) && status != "all")
        {
            query = query.Where(z => z.Status.ToLower() == status.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            string s = search.Trim().ToLower();
            query = query.Where(z =>
                z.Id.ToString().Contains(s) ||
                (z.NomerZakaza != null && z.NomerZakaza.ToLower().Contains(s)) ||
                (z.NomerDogovora != null && z.NomerDogovora.ToLower().Contains(s)) ||
                (z.Klient != null && z.Klient.FioNazvanie.ToLower().Contains(s)) ||
                (z.Klient != null && z.Klient.AdresObekta != null && z.Klient.AdresObekta.ToLower().Contains(s)) ||
                z.Izdeliya.Any(i => i.Naimenovanie.ToLower().Contains(s) || (i.Harakteristiki != null && i.Harakteristiki.ToLower().Contains(s))));
        }

        var orders = await query
            .OrderBy(z => z.DataPriema)
            .ThenBy(z => z.Id)
            .ToListAsync();

        using var workbook = new XLWorkbook();

        var wsGrafik = workbook.Worksheets.Add("ГРАФИК");
        FillSheetGrafik(wsGrafik, orders);

        var wsSchedule = workbook.Worksheets.Add("График производства");
        FillSheetGrafik(wsSchedule, orders);

        var ws26 = workbook.Worksheets.Add("26");
        FillSheetExact26(ws26, orders);

        using var memoryStream = new MemoryStream();
        workbook.SaveAs(memoryStream);
        return memoryStream.ToArray();
    }

        private static void FillSheetGrafik(IXLWorksheet ws, List<Zakaz> orders)
    {
        ws.Row(1).Height = 24;

        ws.Range("I1:N1").Merge().SetValue("ЦЕХ 1");
        ws.Range("I1:N1").Style.Fill.BackgroundColor = XLColor.FromHtml("#DBEAFE");
        ws.Range("I1:N1").Style.Font.Bold = true;
        ws.Range("I1:N1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("I1:N1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        ws.Range("O1:S1").Merge().SetValue("ЦЕХ 2");
        ws.Range("O1:S1").Style.Fill.BackgroundColor = XLColor.FromHtml("#DCFCE7");
        ws.Range("O1:S1").Style.Font.Bold = true;
        ws.Range("O1:S1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("O1:S1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        ws.Range("T1:W1").Merge().SetValue("ЦЕХ 4");
        ws.Range("T1:W1").Style.Fill.BackgroundColor = XLColor.FromHtml("#F3E8FF");
        ws.Range("T1:W1").Style.Font.Bold = true;
        ws.Range("T1:W1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("T1:W1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        ws.Range("X1:Y1").Merge().SetValue("ЦЕХ 3");
        ws.Range("X1:Y1").Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");
        ws.Range("X1:Y1").Style.Font.Bold = true;
        ws.Range("X1:Y1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Range("X1:Y1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        ws.Row(2).Height = 26;

        ws.Cell("A2").SetValue("`");
        ws.Cell("B2").SetValue("дата");
        ws.Cell("C2").SetValue("дата пдо");
        ws.Cell("D2").SetValue("оплата");
        ws.Cell("E2").SetValue("Заказчик");
        ws.Cell("F2").SetValue("монтаж/ в сборе");
        ws.Cell("G2").SetValue("срок");
        ws.Cell("H2").SetValue("КД");
        ws.Cell("I2").SetValue("раскрой");
        ws.Cell("J2").SetValue("фрез");
        ws.Cell("K2").SetValue("R ок.");
        ws.Cell("L2").SetValue("пр. ок.");
        ws.Cell("M2").SetValue("присадка");
        ws.Cell("N2").SetValue("стекло склейка");
        ws.Cell("O2").SetValue("столярка (дерево)");
        ws.Cell("P2").SetValue("шпон, пластик");
        ws.Cell("Q2").SetValue("краска");
        ws.Cell("R2").SetValue("сборка (камень, гнутые)");
        ws.Cell("S2").SetValue("упаковка");
        ws.Cell("T2").SetValue("ШВ");
        ws.Cell("U2").SetValue("сборка ");
        ws.Cell("V2").SetValue("ПФ");
        ws.Cell("W2").SetValue("обивка");
        ws.Cell("X2").SetValue("сборка");
        ws.Cell("Y2").SetValue("упаковка");
        ws.Cell("Z2").SetValue("стекло");
        ws.Cell("AA2").SetValue("металл");
        ws.Cell("AB2").SetValue("изготовление");
        ws.Cell("AC2").SetValue("сумма со склада");
        ws.Cell("AD2").SetValue("оплата");
        ws.Cell("AE2").SetValue(" Остаток ");
        ws.Cell("AF2").SetValue("заказ Мик");
        ws.Cell("AG2").SetValue("дата отг-ки");
        ws.Cell("AH2").SetValue("опо");
        ws.Cell("AI2").SetValue("адрес");
        ws.Cell("AJ2").SetValue("телефон");
        ws.Cell("AK2").SetValue(" ");
        ws.Cell("AL2").SetValue("");
        ws.Cell("AM2").SetValue("менеджер");
        ws.Cell("AN2").SetValue("в пдо");
        ws.Cell("AO2").SetValue("кд");

        var headerRange = ws.Range("A2:AO2");
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontSize = 10;
        headerRange.Style.Font.FontName = "Calibri";
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        ws.Cell("H2").Style.Fill.BackgroundColor = XLColor.FromHtml("#E0E7FF");
        ws.Range("AB2:AE2").Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");

        int rowIdx = 3;
        foreach (var order in orders)
        {
            var firstItem = order.Izdeliya.FirstOrDefault();
            string details = firstItem?.Harakteristiki ?? "";

            string docNum = !string.IsNullOrWhiteSpace(order.NomerZakaza) ? order.NomerZakaza : order.Id.ToString();
            if (docNum == order.Id.ToString())
            {
                var docMatch = Regex.Match(details, @"Наряд:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                if (docMatch.Success)
                {
                    docNum = docMatch.Groups[1].Value.Trim();
                }
                else
                {
                    var docMatch2 = Regex.Match(firstItem?.Naimenovanie ?? "", @"№\s*([^\s\,\;]+)", RegexOptions.IgnoreCase);
                    if (docMatch2.Success) docNum = docMatch2.Groups[1].Value.Trim();
                }
            }

            string contract = !string.IsNullOrWhiteSpace(order.NomerDogovora) ? order.NomerDogovora : "";
            if (string.IsNullOrWhiteSpace(contract))
            {
                var contractMatch = Regex.Match(details, @"Договор:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                if (contractMatch.Success)
                {
                    contract = contractMatch.Groups[1].Value.Trim();
                }
                else
                {
                    var baseMatch = Regex.Match(details, @"Основание:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                    if (baseMatch.Success) contract = baseMatch.Groups[1].Value.Trim();
                }
            }

            string qtyOrMount = !string.IsNullOrWhiteSpace(order.MontazhSbor) ? order.MontazhSbor : "";
            if (string.IsNullOrWhiteSpace(qtyOrMount))
            {
                if (firstItem != null && firstItem.Kolichestvo > 1)
                {
                    qtyOrMount = $"{firstItem.Kolichestvo} шт";
                }
                else if (details.Contains("монтаж", StringComparison.OrdinalIgnoreCase))
                {
                    qtyOrMount = "монтаж";
                }
            }

            string clientName = order.Klient?.FioNazvanie ?? "";
            string itemName = firstItem?.Naimenovanie ?? "";
            string itemOrClient = clientName;
            if (!string.IsNullOrWhiteSpace(itemName) && !itemName.StartsWith("Наряд") && !itemName.StartsWith("Заказ"))
            {
                if (!string.IsNullOrWhiteSpace(clientName))
                {
                    itemOrClient = clientName.Contains(itemName, StringComparison.OrdinalIgnoreCase)
                        ? clientName
                        : $"{clientName} ({itemName})";
                }
                else
                {
                    itemOrClient = itemName;
                }
            }

            ws.Row(rowIdx).Height = 20;

            ws.Cell(rowIdx, 1).SetValue(docNum).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var dtPriema = order.DataPriema.ToDateTime(TimeOnly.MinValue);
            ws.Cell(rowIdx, 2).SetValue(dtPriema).Style.DateFormat.SetFormat("yyyy-MM-dd");
            ws.Cell(rowIdx, 2).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            ws.Cell(rowIdx, 3).SetValue("");

            ws.Cell(rowIdx, 4).SetValue(contract);

            ws.Cell(rowIdx, 5).SetValue(itemOrClient);

            ws.Cell(rowIdx, 6).SetValue(qtyOrMount).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var dtSrok = order.PlanDataOtgruzki.ToDateTime(TimeOnly.MinValue);
            ws.Cell(rowIdx, 7).SetValue(dtSrok).Style.DateFormat.SetFormat("yyyy-MM-dd");
            ws.Cell(rowIdx, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var orderStages = order.EtapyZakaza.ToList();

            SetStageCellValue(ws.Cell(rowIdx, 8), orderStages, "кд");

            SetStageCellValue(ws.Cell(rowIdx, 9), orderStages, "раскрой");
            SetStageCellValue(ws.Cell(rowIdx, 10), orderStages, "фрез");
            SetStageCellValue(ws.Cell(rowIdx, 11), orderStages, "r ок");
            SetStageCellValue(ws.Cell(rowIdx, 12), orderStages, "пр. ок", "прямая оклейка");
            SetStageCellValue(ws.Cell(rowIdx, 13), orderStages, "присадка");
            SetStageCellValue(ws.Cell(rowIdx, 14), orderStages, "стекло склейка");

            SetStageCellValue(ws.Cell(rowIdx, 15), orderStages, "столярка");
            SetStageCellValue(ws.Cell(rowIdx, 16), orderStages, "шпон", "пластик");
            SetStageCellValue(ws.Cell(rowIdx, 17), orderStages, "краска", "покраска");
            SetStageCellValue(ws.Cell(rowIdx, 18), orderStages, "камень", "гнутые");
            SetStageCellValue(ws.Cell(rowIdx, 19), orderStages, "упаковка");

            SetStageCellValue(ws.Cell(rowIdx, 20), orderStages, "шв", "швейный");
            SetStageCellValue(ws.Cell(rowIdx, 21), orderStages, "сборка 1", "сборка ");
            SetStageCellValue(ws.Cell(rowIdx, 22), orderStages, "пф", "поролон");
            SetStageCellValue(ws.Cell(rowIdx, 23), orderStages, "обивка");

            SetStageCellValue(ws.Cell(rowIdx, 24), orderStages, "сборка 2", "сборка");
            SetStageCellValue(ws.Cell(rowIdx, 25), orderStages, "упаковка");

            SetStageCellValue(ws.Cell(rowIdx, 26), orderStages, "стекло");
            SetStageCellValue(ws.Cell(rowIdx, 27), orderStages, "металл", "мет заг", "мет свар");

            decimal amount = order.SummaPredoplaty;
            decimal paid = order.SummaPredoplaty;

            var amountMatch = Regex.Match(details, @"Стоимость:\s*([\d\.\,]+)");
            if (amountMatch.Success && decimal.TryParse(amountMatch.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal aVal))
            {
                amount = aVal;
            }

            var paidMatch = Regex.Match(details, @"Оплачено:\s*([\d\.\,]+)");
            if (paidMatch.Success && decimal.TryParse(paidMatch.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal pVal))
            {
                paid = pVal;
            }

            decimal balance = Math.Max(0, amount - paid);

            if (amount > 0)
                ws.Cell(rowIdx, 28).SetValue((double)amount).Style.NumberFormat.SetFormat("#,##0.00");
            else
                ws.Cell(rowIdx, 28).SetValue("");

            ws.Cell(rowIdx, 29).SetValue("");

            if (paid > 0)
                ws.Cell(rowIdx, 30).SetValue((double)paid).Style.NumberFormat.SetFormat("#,##0.00");
            else
                ws.Cell(rowIdx, 30).SetValue("");

            if (balance > 0)
                ws.Cell(rowIdx, 31).SetValue((double)balance).Style.NumberFormat.SetFormat("#,##0.00");
            else
                ws.Cell(rowIdx, 31).SetValue("");

            ws.Cell(rowIdx, 32).SetValue(contract);

            if (order.FactDataOtgruzki.HasValue)
            {
                ws.Cell(rowIdx, 33).SetValue(order.FactDataOtgruzki.Value.ToString("yyyy-MM-dd"));
            }
            else if (order.Status == "завершён")
            {
                ws.Cell(rowIdx, 33).SetValue("готов");
            }
            else
            {
                ws.Cell(rowIdx, 33).SetValue("");
            }
            ws.Cell(rowIdx, 33).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            ws.Cell(rowIdx, 34).SetValue("");

            ws.Cell(rowIdx, 35).SetValue(order.Klient?.AdresObekta ?? "");

            ws.Cell(rowIdx, 36).SetValue(order.Klient?.Telefon ?? "");

            ws.Cell(rowIdx, 37).SetValue("мм");

            ws.Cell(rowIdx, 38).SetValue("");

            ws.Cell(rowIdx, 39).SetValue(order.Menedzher?.Fio ?? "");

            ws.Cell(rowIdx, 40).SetValue("");

            ws.Cell(rowIdx, 41).SetValue("");

            rowIdx++;
        }

        var fullRange = ws.Range(1, 1, rowIdx - 1, 41);
        fullRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        fullRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        fullRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        fullRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");

        ws.Column(1).Width = 12;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 10;
        ws.Column(4).Width = 12;
        ws.Column(5).Width = 36;
        ws.Column(6).Width = 16;
        ws.Column(7).Width = 14;
        ws.Column(8).Width = 8;
        for (int c = 9; c <= 27; c++) ws.Column(c).Width = 10;
        ws.Column(28).Width = 14;
        ws.Column(29).Width = 14;
        ws.Column(30).Width = 14;
        ws.Column(31).Width = 14;
        ws.Column(32).Width = 12;
        ws.Column(33).Width = 14;
        ws.Column(34).Width = 8;
        ws.Column(35).Width = 36;
        ws.Column(36).Width = 26;
        ws.Column(37).Width = 6;
        ws.Column(38).Width = 12;
        ws.Column(39).Width = 20;
        ws.Column(40).Width = 10;
        ws.Column(41).Width = 10;

        ws.Range(2, 1, rowIdx - 1, 41).SetAutoFilter();
    }

    private static void FillSheetExact26(IXLWorksheet ws, List<Zakaz> orders)
    {
        ws.Row(1).Height = 26;

        ws.Cell("A1").SetValue("№");
        ws.Cell("B1").SetValue("дата");
        ws.Cell("C1").SetValue("Дата оплаты");
        ws.Cell("D1").SetValue("договор");
        ws.Cell("E1").SetValue("Заказчик");
        ws.Cell("F1").SetValue("монтаж/ в сборе");
        ws.Cell("G1").SetValue("срок");
        ws.Cell("H1").SetValue("КД");
        ws.Cell("I1").SetValue("раскрой");
        ws.Cell("J1").SetValue("фрез");
        ws.Cell("K1").SetValue("R ок.");
        ws.Cell("L1").SetValue("пр. ок.");
        ws.Cell("M1").SetValue("стекло");
        ws.Cell("N1").SetValue("мет заг");
        ws.Cell("O1").SetValue("мет свар");
        ws.Cell("P1").SetValue("ПП");
        ws.Cell("Q1").SetValue("ШВ");
        ws.Cell("R1").SetValue("сборка 1");
        ws.Cell("S1").SetValue("ПФ");
        ws.Cell("T1").SetValue("сборка2");
        ws.Cell("U1").SetValue("упаковка");
        ws.Cell("V1").SetValue("изготовлено ");
        ws.Cell("W1").SetValue("отгружено со склада");
        ws.Cell("X1").SetValue("оплачено");
        ws.Cell("Y1").SetValue(" Остаток ");
        ws.Cell("Z1").SetValue("Изделие");
        ws.Cell("AA1").SetValue("дата отг-ки");
        ws.Cell("AB1").SetValue("напр-ние");
        ws.Cell("AC1").SetValue("адрес");
        ws.Cell("AD1").SetValue("телефон");
        ws.Cell("AE1").SetValue("к");

        var headerRange = ws.Range("A1:AE1");
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Font.FontSize = 10;
        headerRange.Style.Font.FontName = "Calibri";
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

        ws.Range("H1:U1").Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");
        ws.Range("V1:Y1").Style.Fill.BackgroundColor = XLColor.FromHtml("#FEF3C7");

        int rowIdx = 2;
        foreach (var order in orders)
        {
            var firstItem = order.Izdeliya.FirstOrDefault();
            string details = firstItem?.Harakteristiki ?? "";

            string docNum = !string.IsNullOrWhiteSpace(order.NomerZakaza) ? order.NomerZakaza : order.Id.ToString();
            if (docNum == order.Id.ToString())
            {
                var docMatch = Regex.Match(details, @"Наряд:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                if (docMatch.Success)
                {
                    docNum = docMatch.Groups[1].Value.Trim();
                }
                else
                {
                    var docMatch2 = Regex.Match(firstItem?.Naimenovanie ?? "", @"№\s*([^\s\,\;]+)", RegexOptions.IgnoreCase);
                    if (docMatch2.Success)
                    {
                        docNum = docMatch2.Groups[1].Value.Trim();
                    }
                }
            }

            string contract = !string.IsNullOrWhiteSpace(order.NomerDogovora) ? order.NomerDogovora : "";
            if (string.IsNullOrWhiteSpace(contract))
            {
                var contractMatch = Regex.Match(details, @"Договор:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                if (contractMatch.Success)
                {
                    contract = contractMatch.Groups[1].Value.Trim();
                }
                else
                {
                    var baseMatch = Regex.Match(details, @"Основание:\s*([^\;\,\.]+)", RegexOptions.IgnoreCase);
                    if (baseMatch.Success) contract = baseMatch.Groups[1].Value.Trim();
                }
            }

            string qtyOrMount = !string.IsNullOrWhiteSpace(order.MontazhSbor) ? order.MontazhSbor : "";
            if (string.IsNullOrWhiteSpace(qtyOrMount))
            {
                if (firstItem != null && firstItem.Kolichestvo > 1)
                {
                    qtyOrMount = $"{firstItem.Kolichestvo} шт";
                }
                else if (details.Contains("монтаж", StringComparison.OrdinalIgnoreCase))
                {
                    qtyOrMount = "монтаж";
                }
            }

            string clientStr = order.Klient?.FioNazvanie ?? "";
            if (string.IsNullOrWhiteSpace(clientStr) && firstItem != null)
            {
                clientStr = firstItem.Naimenovanie;
            }

            ws.Row(rowIdx).Height = 20;

            ws.Cell(rowIdx, 1).SetValue(docNum).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var dtPriema = order.DataPriema.ToDateTime(TimeOnly.MinValue);
            ws.Cell(rowIdx, 2).SetValue(dtPriema).Style.DateFormat.SetFormat("yyyy-MM-dd");
            ws.Cell(rowIdx, 2).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            if (order.DataOplaty.HasValue)
                ws.Cell(rowIdx, 3).SetValue(order.DataOplaty.Value.ToDateTime(TimeOnly.MinValue))
                    .Style.DateFormat.SetFormat("dd.MM.yyyy");

            ws.Cell(rowIdx, 4).SetValue(contract).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            ws.Cell(rowIdx, 5).SetValue(clientStr);

            ws.Cell(rowIdx, 6).SetValue(qtyOrMount).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var dtSrok = order.PlanDataOtgruzki.ToDateTime(TimeOnly.MinValue);
            ws.Cell(rowIdx, 7).SetValue(dtSrok).Style.DateFormat.SetFormat("yyyy-MM-dd");
            ws.Cell(rowIdx, 7).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            var orderStages = order.EtapyZakaza.ToList();

            SetStageCellValue(ws.Cell(rowIdx, 8), orderStages, "кд");
            SetStageCellValue(ws.Cell(rowIdx, 9), orderStages, "раскрой");
            SetStageCellValue(ws.Cell(rowIdx, 10), orderStages, "фрез");
            SetStageCellValue(ws.Cell(rowIdx, 11), orderStages, "r ок");
            SetStageCellValue(ws.Cell(rowIdx, 12), orderStages, "пр. ок", "прямая оклейка");
            SetStageCellValue(ws.Cell(rowIdx, 13), orderStages, "стекло");
            SetStageCellValue(ws.Cell(rowIdx, 14), orderStages, "мет заг", "металлозаготовка");
            SetStageCellValue(ws.Cell(rowIdx, 15), orderStages, "мет свар", "сварка");
            SetStageCellValue(ws.Cell(rowIdx, 16), orderStages, "пп", "покраска");
            SetStageCellValue(ws.Cell(rowIdx, 17), orderStages, "шв", "швейный");
            SetStageCellValue(ws.Cell(rowIdx, 18), orderStages, "сборка 1");
            SetStageCellValue(ws.Cell(rowIdx, 19), orderStages, "пф", "поролон");
            SetStageCellValue(ws.Cell(rowIdx, 20), orderStages, "сборка2", "сборка 2");
            SetStageCellValue(ws.Cell(rowIdx, 21), orderStages, "упаковка");

            decimal amount = order.SummaPredoplaty;
            decimal paid = order.SummaPredoplaty;

            var amountMatch = Regex.Match(details, @"Стоимость:\s*([\d\.\,]+)");
            if (amountMatch.Success && decimal.TryParse(amountMatch.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal aVal))
            {
                amount = aVal;
            }

            var paidMatch = Regex.Match(details, @"Оплачено:\s*([\d\.\,]+)");
            if (paidMatch.Success && decimal.TryParse(paidMatch.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal pVal))
            {
                paid = pVal;
            }

            decimal balance = Math.Max(0, amount - paid);

            ws.Cell(rowIdx, 22).SetValue((double)amount).Style.NumberFormat.SetFormat("#,##0.00");

            if (order.FactDataOtgruzki.HasValue || order.Status == "завершён")
            {
                ws.Cell(rowIdx, 23).SetValue((double)amount).Style.NumberFormat.SetFormat("#,##0.00");
            }
            else
            {
                ws.Cell(rowIdx, 23).SetValue("");
            }

            ws.Cell(rowIdx, 24).SetValue((double)paid).Style.NumberFormat.SetFormat("#,##0.00");

            if (balance > 0)
            {
                ws.Cell(rowIdx, 25).SetValue((double)balance).Style.NumberFormat.SetFormat("#,##0.00");
            }
            else
            {
                ws.Cell(rowIdx, 25).SetValue(0).Style.NumberFormat.SetFormat("#,##0.00");
            }

            ws.Cell(rowIdx, 26).SetValue(firstItem?.Naimenovanie ?? "");

            if (order.FactDataOtgruzki.HasValue)
            {
                ws.Cell(rowIdx, 27).SetValue(order.FactDataOtgruzki.Value.ToString("dd.MM"));
            }
            else
            {
                ws.Cell(rowIdx, 27).SetValue("");
            }
            ws.Cell(rowIdx, 27).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

            ws.Cell(rowIdx, 28).SetValue("");

            ws.Cell(rowIdx, 29).SetValue(order.Klient?.AdresObekta ?? "");

            ws.Cell(rowIdx, 30).SetValue(order.Klient?.Telefon ?? "");

            ws.Cell(rowIdx, 31).SetValue("мм");

            rowIdx++;
        }

        var fullRange = ws.Range(1, 1, rowIdx - 1, 31);
        fullRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        fullRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        fullRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        fullRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#94A3B8");

        ws.Column(1).Width = 12;
        ws.Column(2).Width = 14;
        ws.Column(3).Width = 16;
        ws.Column(4).Width = 14;
        ws.Column(5).Width = 32;
        ws.Column(6).Width = 16;
        ws.Column(7).Width = 14;
        for (int c = 8; c <= 21; c++) ws.Column(c).Width = 10;
        ws.Column(22).Width = 14;
        ws.Column(23).Width = 15;
        ws.Column(24).Width = 14;
        ws.Column(25).Width = 12;
        ws.Column(26).Width = 36;
        ws.Column(27).Width = 13;
        ws.Column(28).Width = 10;
        ws.Column(29).Width = 34;
        ws.Column(30).Width = 24;
        ws.Column(31).Width = 6;

        ws.Range(1, 1, rowIdx - 1, 31).SetAutoFilter();
    }

    private static void SetStageCellValue(IXLCell cell, List<EtapZakaza> orderStages, params string[] stageKeywords)
    {
        cell.Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var match = orderStages.FirstOrDefault(ez =>
            ez.Etap != null && stageKeywords.Any(kw =>
                ez.Etap.Nazvanie.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                kw.Contains(ez.Etap.Nazvanie, StringComparison.OrdinalIgnoreCase)));

        if (match != null)
        {
            if (match.Status == "завершён")
            {
                cell.SetValue("+");
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#059669");
            }
            else if (match.Status == "в работе")
            {
                cell.SetValue("вр");
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.FromHtml("#D97706");
            }
            else
            {
                cell.SetValue("план");
                cell.Style.Font.FontColor = XLColor.FromHtml("#475569");
            }
        }
        else
        {
            cell.SetValue("-");
            cell.Style.Font.FontColor = XLColor.FromHtml("#CBD5E1");
        }
    }
}
