using System.Data;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ExcelDataReader;
using Microsoft.EntityFrameworkCore;
using Deadliner.API.Data;
using Deadliner.API.Models;

namespace Deadliner.API.Services;

public class Excel1CImportService
{
    private readonly DeadlinerContext _context;

    public Excel1CImportService(DeadlinerContext context)
    {
        _context = context;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

        public async Task<List<Import1CPreviewItemDto>> ParseExcelPreviewAsync(
        Stream fileStream,
        int defaultProdDays = 14,
        string? password = null,
        string? targetSheet = null)
    {
        var previewList = new List<Import1CPreviewItemDto>();

        using var memoryStream = new MemoryStream();
        await fileStream.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        IExcelDataReader reader;
        try
        {
            reader = ExcelReaderFactory.CreateReader(memoryStream,
                new ExcelReaderConfiguration { Password = password });
        }
        catch (ExcelDataReader.Exceptions.InvalidPasswordException)
        {
            throw new InvalidOperationException("Файл защищён паролем. Пожалуйста, укажите правильный пароль к файлу.");
        }

        DataSet dataSet;
        using (reader)
        {
            dataSet = reader.AsDataSet();
        }

        if (dataSet.Tables.Count == 0)
            return previewList;

        DataTable table = dataSet.Tables[0];
        if (!string.IsNullOrWhiteSpace(targetSheet) && dataSet.Tables.Contains(targetSheet))
        {
            table = dataSet.Tables[targetSheet]!;
        }
        else if (dataSet.Tables.Contains("26"))
        {
            table = dataSet.Tables["26"]!;
        }
        else if (dataSet.Tables.Contains("ГРАФИК"))
        {
            table = dataSet.Tables["ГРАФИК"]!;
        }
        else if (dataSet.Tables.Contains("закрыто"))
        {
            table = dataSet.Tables["закрыто"]!;
        }
        else
        {
            int maxRows = -1;
            foreach (DataTable dt in dataSet.Tables)
            {
                if (dt.Rows.Count > maxRows)
                {
                    maxRows = dt.Rows.Count;
                    table = dt;
                }
            }
        }

        if (table.Rows.Count < 2)
            return previewList;

        int headerRowIndex = -1;
        int colDocNum = -1;
        int colPaymentDate = -1;
        int colProduct = -1;
        int colDate = -1;
        int colShipDate = -1;
        int colFactShipDate = -1;
        int colClient = -1;
        int colContract = -1;
        int colCurrency = -1;
        int colAmount = -1;
        int colPaid = -1;
        int colAuthor = -1;
        int colAddress = -1;
        int colPhone = -1;
        int colQty = -1;
        int colComment = -1;

        var stageColMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int r = 0; r < Math.Min(12, table.Rows.Count); r++)
        {
            var row = table.Rows[r];
            int matchedSignals = 0;

            for (int c = 0; c < table.Columns.Count; c++)
            {
                string text = row[c]?.ToString()?.Trim().ToLowerInvariant() ?? "";
                if (string.IsNullOrWhiteSpace(text)) continue;

                if (text.Contains("контрагент") || text.Contains("покупатель") || text.Contains("клиент") || text.Contains("заказчик"))
                {
                    colClient = c;
                    matchedSignals++;
                }

                if (text == "дата оплаты") colPaymentDate = c;
                if (text == "изделие") colProduct = c;
                if (text.Contains("факт отгрузки") || text.Contains("отг-ки") || text == "отгрузка" || text.Contains("дата факт"))
                {
                    colFactShipDate = c;
                    matchedSignals++;
                }
                else if (text.Contains("дата отгрузки") || text.Contains("срок отгрузки") || text.Contains("срок поставки") ||
                    text.Contains("дата готовности") || text.Contains("план отгрузки") || text.Contains("дедлайн") || text == "срок")
                {
                    colShipDate = c;
                    matchedSignals++;
                }
                else if (text.Contains("дата пдо") || text == "в пдо")
                {
                }
                else if (text == "дата" || text == "дата приёма" || text == "дата документа" || text == "дата заказа")
                {
                    if (colDate == -1)
                    {
                        colDate = c;
                        matchedSignals++;
                    }
                }

                if (text == "№" || text == "номер" || text == "номер заказа" || text == "№ заказа" || text.Contains("номер документа") || text.Contains("№ наряда") || text == "`")
                {
                    if (colDocNum == -1)
                    {
                        colDocNum = c;
                        matchedSignals++;
                    }
                }

                if (text == "заказ мик" || text.Contains("заказ мик"))
                {
                    colContract = c;
                    matchedSignals++;
                }
                else if (colContract == -1 && (text.Contains("договор") || text.Contains("спецификация") || text.Contains("основание")))
                {
                    colContract = c;
                    matchedSignals++;
                }

                if (text.Contains("валюта")) colCurrency = c;

                if (!text.Contains("предоплата") && (text == "изготовление" || text.Contains("изготовлено") || text.Contains("сумма всего") ||
                    text == "сумма" || text.Contains("сумма с ндс") || text.Contains("всего") || text.Contains("стоимость")))
                {
                    colAmount = c;
                    matchedSignals++;
                }

                if (text == "оплата" || text.Contains("оплачено") || text.Contains("предоплата"))
                {
                    if (c > 10 || colPaid == -1)
                    {
                        colPaid = c;
                    }
                }

                if (text.Contains("монтаж") || text.Contains("в сборе") || text.Contains("кол-во") || text.Contains("количество"))
                {
                    colQty = c;
                }

                if (text.Contains("автор") || text.Contains("менеджер") || text.Contains("ответственный")) colAuthor = c;
                if (text.Contains("адрес") || text.Contains("пункт доставки") || text.Contains("место сборки") || text.Contains("объект")) colAddress = c;
                if (text.Contains("телефон") || text.Contains("тел.") || text == "тел") colPhone = c;
                if (text.Contains("комментарий") || text.Contains("примечание")) colComment = c;

                MapStageColumn(text, c, stageColMap);
            }

            if ((colDocNum != -1 || colClient != -1) && (colShipDate != -1 || colDate != -1 || stageColMap.Count > 0))
            {
                headerRowIndex = r;
                break;
            }
        }

        if (headerRowIndex == -1)
        {
            headerRowIndex = 0;
            if (colDocNum == -1) colDocNum = 0;
        }

        bool isGrafikSheet = table.TableName.Equals("ГРАФИК", StringComparison.OrdinalIgnoreCase);

        if (isGrafikSheet && table.Columns.Count >= 35)
        {
            if (colDocNum == -1) colDocNum = 0;
            if (colDate == -1) colDate = 1;
            if (colContract == -1) colContract = 3;
            if (colClient == -1) colClient = 4;
            if (colQty == -1) colQty = 5;
            if (colShipDate == -1) colShipDate = 6;
            if (colAmount == -1) colAmount = 27;
            if (colPaid == -1) colPaid = 29;
            if (colAddress == -1) colAddress = 34;
            if (colPhone == -1) colPhone = 35;
            if (colAuthor == -1) colAuthor = 38;
        }
        else if (table.Columns.Count >= 30)
        {
            if (colDocNum == -1) colDocNum = 0;
            if (colDate == -1) colDate = 1;
            if (colContract == -1) colContract = 3;
            if (colClient == -1) colClient = 4;
            if (colQty == -1) colQty = 5;
            if (colShipDate == -1) colShipDate = 6;
            if (colAmount == -1) colAmount = 21;
            if (colPaid == -1) colPaid = 23;
            if (colFactShipDate == -1) colFactShipDate = 26;
            if (colAddress == -1) colAddress = 28;
            if (colPhone == -1) colPhone = 29;
        }

        var existingClients = await _context.Klienty.ToListAsync();
        var clientMap = new Dictionary<string, Klient>(StringComparer.OrdinalIgnoreCase);
        foreach (var k in existingClients)
        {
            if (!string.IsNullOrWhiteSpace(k.FioNazvanie) && !clientMap.ContainsKey(k.FioNazvanie.Trim()))
            {
                clientMap[k.FioNazvanie.Trim()] = k;
            }
        }

        int previewRowCounter = 1;
        for (int r = headerRowIndex + 1; r < table.Rows.Count; r++)
        {
            var row = table.Rows[r];

            string rawClient = colClient != -1 && colClient < table.Columns.Count ? row[colClient]?.ToString()?.Trim() ?? "" : "";
            string docNum = colDocNum != -1 && colDocNum < table.Columns.Count ? row[colDocNum]?.ToString()?.Trim() ?? "" : "";
            string contract = colContract != -1 && colContract < table.Columns.Count ? row[colContract]?.ToString()?.Trim() ?? "" : "";
            string currency = colCurrency != -1 && colCurrency < table.Columns.Count ? row[colCurrency]?.ToString()?.Trim() ?? "BYN" : "BYN";
            string author = colAuthor != -1 && colAuthor < table.Columns.Count ? row[colAuthor]?.ToString()?.Trim() ?? "" : "";
            string comment = colComment != -1 && colComment < table.Columns.Count ? row[colComment]?.ToString()?.Trim() ?? "" : "";
            string qtyStr = colQty != -1 && colQty < table.Columns.Count ? row[colQty]?.ToString()?.Trim() ?? "" : "";

            if (string.IsNullOrWhiteSpace(rawClient) && string.IsNullOrWhiteSpace(docNum))
                continue;

            string? address = null;
            if (colAddress != -1 && colAddress < table.Columns.Count && row[colAddress] != null)
            {
                string colAddr = row[colAddress]?.ToString()?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(colAddr)) address = colAddr;
            }

            string? phone = null;
            if (colPhone != -1 && colPhone < table.Columns.Count && row[colPhone] != null)
            {
                string colPh = row[colPhone]?.ToString()?.Trim() ?? "";
                if (!string.IsNullOrWhiteSpace(colPh)) phone = colPh;
            }

            var (cleanClientName, extractedProduct, isValidCustomer) = ExtractCustomerAndProduct(rawClient, docNum, address, phone);
            if (colProduct >= 0 && !string.IsNullOrWhiteSpace(docNum) && !string.IsNullOrWhiteSpace(rawClient)
                && !rawClient.StartsWith("итого", StringComparison.OrdinalIgnoreCase))
            {
                cleanClientName = rawClient;
                extractedProduct = null;
                isValidCustomer = true;
            }
            if (!isValidCustomer && !string.IsNullOrWhiteSpace(docNum) &&
                !string.IsNullOrWhiteSpace(rawClient) && docNum.Any(char.IsDigit) &&
                Regex.IsMatch(rawClient, @"^[А-ЯЁA-Z][а-яёa-z]+$") && !rawClient.Equals("Итого", StringComparison.OrdinalIgnoreCase))
            {
                cleanClientName = rawClient;
                isValidCustomer = true;
            }
            if (!isValidCustomer || string.IsNullOrWhiteSpace(cleanClientName))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(extractedProduct))
            {
                comment = string.IsNullOrWhiteSpace(comment) ? extractedProduct : $"{comment}; {extractedProduct}";
            }

            DateOnly? parsedOrderDate = null;
            if (colDate != -1 && colDate < table.Columns.Count && row[colDate] != null)
            {
                parsedOrderDate = TryParseDateOnly(row[colDate]);
            }
            DateOnly orderDate = parsedOrderDate ?? DateOnly.FromDateTime(DateTime.Today);

            DateOnly? explicitShipDate = null;
            if (colShipDate != -1 && colShipDate < table.Columns.Count && row[colShipDate] != null)
            {
                explicitShipDate = TryParseDateOnly(row[colShipDate]);
            }

            if (explicitShipDate == null && !string.IsNullOrWhiteSpace(comment))
            {
                explicitShipDate = TryExtractDateFromText(comment);
            }

            bool hasExplicitShipDate = explicitShipDate.HasValue;
            DateOnly planShipDate = explicitShipDate ?? orderDate.AddDays(Math.Clamp(defaultProdDays, 1, 180));

            DateOnly? factShipDate = null;
            if (colFactShipDate != -1 && colFactShipDate < table.Columns.Count && row[colFactShipDate] != null)
            {
                factShipDate = TryParseDateOnly(row[colFactShipDate]);
            }

            decimal amount = 0;
            if (colAmount != -1 && colAmount < table.Columns.Count && row[colAmount] != null)
            {
                amount = ParseDecimalAmount(row[colAmount]);
            }

            decimal paidAmount = 0;
            if (colPaid != -1 && colPaid < table.Columns.Count && row[colPaid] != null)
            {
                paidAmount = ParseDecimalAmount(row[colPaid]);
            }

            string? productName = (colProduct >= 0 ? row[colProduct]?.ToString()?.Trim() : null) ?? extractedProduct ?? ExtractProductName(contract, comment, cleanClientName);

            var requiredStages = new List<string>();
            var stageStatuses = new Dictionary<string, string>();
            foreach (var kvp in stageColMap)
            {
                int cIdx = kvp.Value;
                if (cIdx < table.Columns.Count && row[cIdx] != null)
                {
                    string rawStageVal = row[cIdx]?.ToString()?.Trim() ?? "";
                    string stageVal = rawStageVal.ToLowerInvariant();
                    if (!string.IsNullOrWhiteSpace(stageVal) && stageVal != "-" && stageVal != "0")
                    {
                        if (!requiredStages.Contains(kvp.Key))
                        {
                            requiredStages.Add(kvp.Key);
                        }
                        stageStatuses[kvp.Key] = rawStageVal;
                    }
                }
            }

            bool isExisting = clientMap.TryGetValue(cleanClientName, out var matchedClient);

            previewList.Add(new Import1CPreviewItemDto
            {
                RowIndex = previewRowCounter++,
                DocNumber = docNum,
                ClientName = cleanClientName,
                IsExistingClient = isExisting,
                ExistingClientId = matchedClient?.Id,
                OrderDate = orderDate,
                PaymentDate = colPaymentDate >= 0 ? TryParseDateOnly(row[colPaymentDate]) : null,
                PlanShipDate = planShipDate,
                FactShipDate = factShipDate,
                HasExplicitShipDate = hasExplicitShipDate,
                Amount = amount > 0 ? amount : paidAmount,
                PaidAmount = paidAmount,
                Currency = string.IsNullOrWhiteSpace(currency) ? "BYN" : currency.ToUpperInvariant(),
                Author = author,
                Address = address,
                Phone = phone,
                Comment = comment,
                Contract = contract,
                ProductName = productName,
                QuantityOrMount = qtyStr,
                RequiredStages = requiredStages,
                StageStatuses = stageStatuses,
                SheetName = table.TableName,
                Selected = true
            });
        }

        return previewList;
    }

        private static void MapStageColumn(string text, int colIdx, Dictionary<string, int> stageMap)
    {
        if (text == "кд")
        {
            if (!stageMap.ContainsKey("КД")) stageMap["КД"] = colIdx;
        }
        else if (text == "раскрой") stageMap["Раскрой"] = colIdx;
        else if (text == "фрез" || text.Contains("фрезеровк")) stageMap["Фрезеровка"] = colIdx;
        else if (text.Contains("r ок") || text.Contains("радиокл")) stageMap["R оклейка"] = colIdx;
        else if (text.Contains("пр. ок") || text.Contains("прямолин") || text == "пр ок") stageMap["Прямая оклейка"] = colIdx;
        else if (text == "присадка") stageMap["Присадка"] = colIdx;
        else if (text.Contains("стекло склейка")) stageMap["Стекло склейка"] = colIdx;
        else if (text.Contains("стекло") || text.Contains("склейка"))
        {
            if (!stageMap.ContainsKey("Стекло")) stageMap["Стекло"] = colIdx;
        }
        else if (text.Contains("мет заг")) stageMap["Металлозаготовка"] = colIdx;
        else if (text.Contains("мет свар") || text == "сварка") stageMap["Сварка металла"] = colIdx;
        else if (text == "металл")
        {
            if (!stageMap.ContainsKey("Металл")) stageMap["Металл"] = colIdx;
        }
        else if (text == "пп" || text.Contains("порошков")) stageMap["Порошковая покраска"] = colIdx;
        else if (text == "шв" || text.Contains("швей")) stageMap["Швейный цех"] = colIdx;
        else if (text.Contains("столярка")) stageMap["Столярка"] = colIdx;
        else if (text.Contains("шпон") || text.Contains("пластик")) stageMap["Шпон, пластик"] = colIdx;
        else if (text.Contains("краска")) stageMap["Покраска"] = colIdx;
        else if (text == "пф" || text.Contains("поролон")) stageMap["ПФ (поролон)"] = colIdx;
        else if (text == "обивка") stageMap["Обивка"] = colIdx;
        else if (text == "сборка 1" || text.Contains("сборка (камень")) stageMap["Сборка 1"] = colIdx;
        else if (text == "сборка2" || text == "сборка 2") stageMap["Сборка 2"] = colIdx;
        else if (text == "сборка")
        {
            if (!stageMap.ContainsKey("Сборка")) stageMap["Сборка"] = colIdx;
            else if (!stageMap.ContainsKey("Сборка 2")) stageMap["Сборка 2"] = colIdx;
        }
        else if (text.Contains("упаковк"))
        {
            if (!stageMap.ContainsKey("Упаковка")) stageMap["Упаковка"] = colIdx;
        }
    }

        public static (string? Client, string? Product, bool IsValidClient) ExtractCustomerAndProduct(
        string rawText,
        string orderNum,
        string? address,
        string? phone)
    {
        if (string.IsNullOrWhiteSpace(rawText))
            return (null, null, false);

        string raw = rawText.Trim();
        string low = raw.ToLowerInvariant();
        string orderNumLow = (orderNum ?? "").Trim().ToLowerInvariant();
        string addrLow = (address ?? "").Trim().ToLowerInvariant();
        bool hasPhone = !string.IsNullOrWhiteSpace(phone) && phone.Trim().Length > 4;

        if (low.StartsWith("итого") || low.StartsWith("всего") ||
            low.StartsWith("в среднем") || low.StartsWith("прогнозируемый") ||
            low.StartsWith("в работе") || low.StartsWith("плюс со склада") ||
            low.StartsWith("возможный") || low.StartsWith("рабочие") ||
            low.StartsWith("внутренние") || low == "магазин/склад")
        {
            return (null, null, false);
        }

        if (orderNumLow.StartsWith("с-") && !hasPhone)
        {
            return (null, null, false);
        }

        if (Regex.IsMatch(low, @"^\d+(\.\d+)+") && !hasPhone)
        {
            return (null, null, false);
        }

        var pureKeywords = new[]
        {
            "кровать", "диван", "стул", "металл к ", "опоры к ", "стеновые панели",
            "образец", "ремонт после испытания", "банкетка-клетка", "диван офисный образец",
            "испытания", "мягкий элемент"
        };

        foreach (var pk in pureKeywords)
        {
            if (low.StartsWith(pk) && !hasPhone && !ContainsOrgOrFio(raw))
            {
                return (null, null, false);
            }
        }

        if (Regex.IsMatch(low, @"^(?:др|кр|т|дк|да|дру)-\d+") && !hasPhone && !ContainsOrgOrFio(raw))
        {
            return (null, null, false);
        }

        var matchBracket = Regex.Match(raw, @"^([^(]+?)\s*\(([^)]+)\)$");
        if (matchBracket.Success)
        {
            string p1 = matchBracket.Groups[1].Value.Trim();
            string p2 = matchBracket.Groups[2].Value.Trim();
            string p1Low = p1.ToLowerInvariant();

            bool p1IsPure = pureKeywords.Any(pk => p1Low.StartsWith(pk)) || Regex.IsMatch(p1Low, @"^(?:др|кр|т|дк|да|дру)-\d+");
            if (p1IsPure && !hasPhone && !ContainsOrgOrFio(p1))
            {
                return (null, null, false);
            }

            return (p1, p2, true);
        }

        var matchFioInText = Regex.Match(raw, @"^([А-ЯЁ][а-яё]+\s+[А-ЯЁ]\.[А-ЯЁ]\.)");
        if (matchFioInText.Success)
        {
            string clientFio = matchFioInText.Groups[1].Value.Trim();
            string prod = raw.Replace(clientFio, "").Trim();
            return (clientFio, string.IsNullOrWhiteSpace(prod) ? null : prod, true);
        }

        if (Regex.IsMatch(raw, @"^[А-ЯЁ][а-яё]+\s+[А-ЯЁ]\.[А-ЯЁ]\."))
        {
            string cleanFio = Regex.Replace(raw, @"(?:\s+\+\d+|\s+ОТМЕНА)$", "").Trim();
            return (cleanFio, null, true);
        }

        if (ContainsOrgOrFio(raw) || Regex.IsMatch(raw, @"^[А-ЯЁA-Z][а-яёa-z-]+(?:\s+[А-ЯЁA-Z][а-яёa-z-]+){1,2}$"))
        {
            string cleanOrg = Regex.Replace(raw, @"(?:\s+\+\d+|\s+ОТМЕНА)$", "").Trim();
            return (cleanOrg, null, true);
        }

        if (hasPhone)
        {
            if (low.StartsWith("кушетка") && addrLow.Contains("сенница"))
            {
                return ("ТЦ Сенница", "кушетка", true);
            }

            return (raw, null, true);
        }

        return (null, null, false);
    }

    private static bool ContainsOrgOrFio(string text)
    {
        string low = text.ToLowerInvariant();
        if (low.Contains("сш ") || low.Contains("дс ") || low.Contains("гимназия") ||
            low.Contains("комаровка") || low.Contains("супрамебель") ||
            low.Contains("ооо ") || low.Contains("зао ") || low.Contains("оао ") ||
            low.Contains(" ип ") || low.StartsWith("ип ") ||
            low.Contains("тц ") || low.Contains("маг.") || low.Contains("маг №"))
        {
            return true;
        }

        if (Regex.IsMatch(text, @"[А-ЯЁ][а-яё]+\s+[А-ЯЁ]\.[А-ЯЁ]\."))
        {
            return true;
        }

        return false;
    }

        private static (string Client, string Note) SeparateClientAndNote(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return ("", "");

        var match = Regex.Match(raw, @"^([^(]+)\s*\(([^)]+)\)");
        if (match.Success)
        {
            return (match.Groups[1].Value.Trim(), match.Groups[2].Value.Trim());
        }

        return (raw.Trim(), "");
    }

        public async Task<Import1CResultDto> ImportConfirmedOrdersAsync(List<Import1CPreviewItemDto> items, int? defaultManagerId = null)
    {
        var selectedItems = items.Where(i => i.Selected).ToList();
        if (selectedItems.Count == 0)
        {
            return new Import1CResultDto
            {
                Success = false,
                Message = "Не выбрано ни одной строки для импорта."
            };
        }

        await using var transaction = _context.Database.IsRelational()
            ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
            : null;
        var numbers = selectedItems.Select(i => i.DocNumber?.Trim())
            .Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
        if (numbers.Distinct(StringComparer.OrdinalIgnoreCase).Count() != numbers.Count)
            throw new InvalidOperationException("В выбранных строках повторяются номера заказов.");
        var existingNumber = await _context.Zakazy.Where(z => numbers.Contains(z.NomerZakaza))
            .Select(z => z.NomerZakaza).FirstOrDefaultAsync();
        if (existingNumber != null)
            throw new InvalidOperationException($"Заказ {existingNumber} уже существует. Снимите отметку с повторной строки.");
        foreach (var row in selectedItems)
        {
            if (string.IsNullOrWhiteSpace(row.ClientName) || row.OrderDate == default ||
                row.PlanShipDate < row.OrderDate || row.FactShipDate < row.OrderDate || row.PaidAmount < 0)
                throw new InvalidOperationException($"Заказ {row.DocNumber}: проверьте клиента, даты и аванс.");
        }

        int targetManagerId = defaultManagerId ?? 1;
        var allStaff = await _context.Sotrudniki.ToListAsync();

        if (!allStaff.Any(s => s.Id == targetManagerId))
            throw new InvalidOperationException("Выберите ответственного сотрудника.");

        var catalogStages = await _context.EtapYProizvodstva
            .OrderBy(e => e.PoryadkovyNomer)
            .ToListAsync();

        if (catalogStages.Count == 0)
        {
            DbSeeder.Seed(_context);
            catalogStages = await _context.EtapYProizvodstva
                .OrderBy(e => e.PoryadkovyNomer)
                .ToListAsync();
        }

        int createdOrdersCount = 0;
        int newClientsCount = 0;
        var createdOrderIds = new List<int>();

        foreach (var item in selectedItems)
        {
            Klient? klient = null;
            if (item.ExistingClientId.HasValue)
            {
                klient = await _context.Klienty.FindAsync(item.ExistingClientId.Value);
            }

            if (klient == null)
            {
                klient = await _context.Klienty
                    .FirstOrDefaultAsync(k => k.FioNazvanie.ToLower() == item.ClientName.ToLower());
            }

            if (klient == null)
            {
                klient = new Klient
                {
                    FioNazvanie = item.ClientName.Trim(),
                    Telefon = item.Phone,
                    AdresObekta = !string.IsNullOrWhiteSpace(item.Address) ? item.Address : null
                };
                _context.Klienty.Add(klient);
                await _context.SaveChangesAsync();
                newClientsCount++;
            }
            else
            {
                bool needUpdate = false;
                if (string.IsNullOrWhiteSpace(klient.AdresObekta) && !string.IsNullOrWhiteSpace(item.Address))
                {
                    klient.AdresObekta = item.Address;
                    needUpdate = true;
                }
                if (string.IsNullOrWhiteSpace(klient.Telefon) && !string.IsNullOrWhiteSpace(item.Phone))
                {
                    klient.Telefon = item.Phone;
                    needUpdate = true;
                }
                if (needUpdate)
                {
                    await _context.SaveChangesAsync();
                }
            }

            int orderManagerId = targetManagerId;
            if (!string.IsNullOrWhiteSpace(item.Author))
            {
                var matchedManager = allStaff.FirstOrDefault(s =>
                    s.Fio.Contains(item.Author, StringComparison.OrdinalIgnoreCase) ||
                    item.Author.Contains(s.Fio, StringComparison.OrdinalIgnoreCase));
                if (matchedManager != null)
                {
                    orderManagerId = matchedManager.Id;
                }
            }

            decimal prepayment = item.PaidAmount;
            var zakaz = new Zakaz
            {
                NomerZakaza = !string.IsNullOrWhiteSpace(item.DocNumber) ? item.DocNumber.Trim() : null,
                NomerDogovora = !string.IsNullOrWhiteSpace(item.Contract) ? item.Contract : null,
                MontazhSbor = !string.IsNullOrWhiteSpace(item.QuantityOrMount) ? item.QuantityOrMount : null,
                IdKlienta = klient.Id,
                IdMenedzhera = orderManagerId,
                DataPriema = item.OrderDate,
                DataOplaty = item.PaymentDate,
                PlanDataOtgruzki = item.PlanShipDate,
                FactDataOtgruzki = item.FactShipDate,
                SummaPredoplaty = prepayment,
                Status = item.FactShipDate.HasValue ? "отгружен" : "в работе"
            };

            _context.Zakazy.Add(zakaz);
            await _context.SaveChangesAsync();
            if (string.IsNullOrWhiteSpace(zakaz.NomerZakaza))
            {
                zakaz.NomerZakaza = zakaz.Id.ToString();
                await _context.SaveChangesAsync();
            }
            createdOrderIds.Add(zakaz.Id);
            createdOrdersCount++;

            string itemName = !string.IsNullOrWhiteSpace(item.ProductName)
                ? item.ProductName
                : (!string.IsNullOrWhiteSpace(item.DocNumber)
                    ? $"Наряд-заказ №{item.DocNumber}"
                    : $"Мебельный заказ от {item.OrderDate:dd.MM.yyyy}");

            string details = "";
            if (!string.IsNullOrWhiteSpace(item.DocNumber))
            {
                details = $"Наряд: {item.DocNumber}";
            }
            if (!string.IsNullOrWhiteSpace(item.Contract))
            {
                details = string.IsNullOrWhiteSpace(details) ? $"Договор: {item.Contract}" : $"{details}; Договор: {item.Contract}";
            }
            if (item.Amount > 0)
            {
                details = string.IsNullOrWhiteSpace(details) ? $"Стоимость: {item.Amount}" : $"{details}; Стоимость: {item.Amount}";
            }
            if (item.PaidAmount > 0)
            {
                details = string.IsNullOrWhiteSpace(details) ? $"Оплачено: {item.PaidAmount}" : $"{details}; Оплачено: {item.PaidAmount}";
            }
            if (!string.IsNullOrWhiteSpace(item.Comment))
            {
                details = string.IsNullOrWhiteSpace(details) ? item.Comment : $"{details}; {item.Comment}";
            }
            if (!string.IsNullOrWhiteSpace(item.QuantityOrMount))
            {
                details = string.IsNullOrWhiteSpace(details) ? item.QuantityOrMount : $"{details}; {item.QuantityOrMount}";
            }

            int qty = 1;
            if (!string.IsNullOrWhiteSpace(item.QuantityOrMount))
            {
                var qtyMatch = Regex.Match(item.QuantityOrMount, @"(\d+)\s*(?:шт|к-т|компл|$)");
                if (qtyMatch.Success && int.TryParse(qtyMatch.Groups[1].Value, out int qVal))
                {
                    qty = Math.Max(1, qVal);
                }
            }

            var izdelie = new Izdelie
            {
                IdZakaza = zakaz.Id,
                ZakazId = zakaz.Id,
                Zakaz = zakaz,
                Naimenovanie = itemName.Length > 150 ? itemName.Substring(0, 150) : itemName,
                Kolichestvo = qty,
                Harakteristiki = string.IsNullOrWhiteSpace(details) ? "Мебельные изделия по графику производства" : details
            };
            _context.Izdeliya.Add(izdelie);

            List<EtapProizvodstva> stagesForOrder;
            if (item.RequiredStages != null && item.RequiredStages.Count > 0)
            {
                stagesForOrder = catalogStages
                    .Where(cs => item.RequiredStages.Any(rs =>
                        cs.Nazvanie.Equals(rs, StringComparison.OrdinalIgnoreCase) ||
                        cs.Nazvanie.Contains(rs, StringComparison.OrdinalIgnoreCase) ||
                        rs.Contains(cs.Nazvanie, StringComparison.OrdinalIgnoreCase)))
                    .OrderBy(cs => cs.PoryadkovyNomer)
                    .ToList();

                if (stagesForOrder.Count == 0)
                    throw new InvalidOperationException($"Для заказа {item.DocNumber} нет соответствующих операций в справочнике.");
            }
            else
            {
                stagesForOrder = catalogStages;
            }

            if (stagesForOrder.Count > 0)
            {
                int totalDays = Math.Max(0, zakaz.PlanDataOtgruzki.DayNumber - zakaz.DataPriema.DayNumber);
                double step = (double)totalDays / stagesForOrder.Count;

                for (int s = 0; s < stagesForOrder.Count; s++)
                {
                    int addDays = (int)Math.Max(1, Math.Round((s + 1) * step));
                    if (addDays > totalDays) addDays = totalDays;

                    var st = stagesForOrder[s];
                    string stageStatus = "не начат";
                    if (item.StageStatuses != null)
                    {
                        var kv = item.StageStatuses.FirstOrDefault(x =>
                            x.Key.Equals(st.Nazvanie, StringComparison.OrdinalIgnoreCase) ||
                            x.Key.Contains(st.Nazvanie, StringComparison.OrdinalIgnoreCase) ||
                            st.Nazvanie.Contains(x.Key, StringComparison.OrdinalIgnoreCase));

                        if (!string.IsNullOrWhiteSpace(kv.Value))
                        {
                            string rawV = kv.Value.Trim().ToLowerInvariant();
                            if (rawV is "вр" or "в работе")
                            {
                                stageStatus = "в работе";
                            }
                            else if (rawV is "+" or "завершён" or "готово" || rawV.Contains("со склада"))
                            {
                                stageStatus = "завершён";
                            }
                        }
                    }

                    _context.EtapyZakazov.Add(new EtapZakaza
                    {
                        IdZakaza = zakaz.Id,
                        ZakazId = zakaz.Id,
                        Zakaz = zakaz,
                        IdEtapa = st.Id,
                        EtapId = st.Id,
                        Etap = st,
                        PlanData = zakaz.DataPriema.AddDays(addDays),
                        Status = stageStatus
                    });
                }
            }

            if (!zakaz.FactDataOtgruzki.HasValue && zakaz.EtapyZakaza.Count > 0 &&
                zakaz.EtapyZakaza.All(stage => stage.Status == "завершён"))
                zakaz.Status = "готов к отгрузке";

            string docInfo = !string.IsNullOrWhiteSpace(item.DocNumber) ? $" наряд №{item.DocNumber}." : "";
            string addrInfo = !string.IsNullOrWhiteSpace(item.Address) ? $" Адрес: {item.Address}." : "";
            string phoneInfo = !string.IsNullOrWhiteSpace(item.Phone) ? $" Тел: {item.Phone}." : "";
            string stagesInfo = item.RequiredStages != null && item.RequiredStages.Count > 0 ? $" Этапов цеха: {stagesForOrder.Count}." : "";

            _context.ZhurnalIzmenenii.Add(new ZhurnalIzmenenii
            {
                IdZakaza = zakaz.Id,
                IdSotrudnika = orderManagerId,
                DataIzmenenia = DateTime.Now,
                OpisanieIzmenenia = $"Заказ импортирован из производственного графика:{docInfo} Контрагент «{klient.FioNazvanie}», сумма {item.Amount:N2} {item.Currency}.{stagesInfo}{addrInfo}{phoneInfo}"
            });

            await _context.SaveChangesAsync();
        }

        if (transaction != null) await transaction.CommitAsync();
        return new Import1CResultDto
        {
            Success = true,
            TotalImported = createdOrdersCount,
            NewClientsCreated = newClientsCount,
            CreatedOrderIds = createdOrderIds,
            Message = $"Успешно импортировано {createdOrdersCount} заказов. Создано новых контрагентов в базе: {newClientsCount}."
        };
    }

        private static DateOnly? TryParseDateOnly(object val)
    {
        if (val == null) return null;
        if (val is DateTime dt) return DateOnly.FromDateTime(dt);

        string s = val.ToString()?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(s)) return null;

        var matchShort = Regex.Match(s, @"(\d{1,2})[\.\/](\d{1,2})(?:[\.\/](\d{2,4}))?");
        if (matchShort.Success)
        {
            int d = int.Parse(matchShort.Groups[1].Value);
            int m = int.Parse(matchShort.Groups[2].Value);
            int y = matchShort.Groups[3].Success ? int.Parse(matchShort.Groups[3].Value) : DateTime.Today.Year;
            if (y < 100) y += 2000;
            if (m >= 1 && m <= 12 && d >= 1 && d <= DateTime.DaysInMonth(y, m))
            {
                return new DateOnly(y, m, d);
            }
        }

        var formats = new[] { "dd.MM.yyyy", "dd.MM.yyyy HH:mm:ss", "yyyy-MM-dd", "d.M.yyyy", "dd/MM/yyyy", "d/M/yyyy" };
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            return DateOnly.FromDateTime(parsed);
        }

        if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out var parsedRu))
        {
            return DateOnly.FromDateTime(parsedRu);
        }

        return null;
    }

        private static DateOnly? TryExtractDateFromText(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;

        var match = Regex.Match(text, @"(?:до|отгрузк[а-я]*|срок|готовност[а-я]*|дедлайн)[\s\:]+(\d{1,2}[\.\/]\d{1,2}(?:[\.\/]\d{2,4})?)", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            return TryParseDateOnly(match.Groups[1].Value);
        }

        return null;
    }

        private static decimal ParseDecimalAmount(object val)
    {
        if (val is decimal dec) return dec;
        if (val is double d) return Convert.ToDecimal(d);
        if (val is int i) return Convert.ToDecimal(i);
        if (val is long l) return Convert.ToDecimal(l);

        string s = val.ToString()?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(s)) return 0;

        s = s.Replace("\u00A0", "").Replace("\u202F", "").Replace(" ", "");
        s = s.Replace(',', '.');
        s = Regex.Replace(s, @"[^\d\.\-]", "");

        if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        return 0;
    }

        private static string? ExtractProductName(string? contract, string? comment, string? clientName)
    {
        if (!string.IsNullOrWhiteSpace(contract))
        {
            var match = Regex.Match(contract, @"\(([^)]+)\)");
            if (match.Success && match.Groups[1].Value.Trim().Length > 2)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            var match = Regex.Match(comment, @"\(([^)]+)\)");
            if (match.Success && match.Groups[1].Value.Trim().Length > 2)
            {
                return match.Groups[1].Value.Trim();
            }
        }

        if (!string.IsNullOrWhiteSpace(clientName) && Regex.IsMatch(clientName, @"(стол|стул|шкаф|диван|кровать|кушетка|банкетка|арфа|лофт|панел|полка|тумба)", RegexOptions.IgnoreCase))
        {
            return clientName.Trim();
        }

        return null;
    }
}
