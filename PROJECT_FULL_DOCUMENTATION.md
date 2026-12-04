# ПОЛНАЯ ДОКУМЕНТАЦИЯ ПРОЕКТА DEADLINER MES

> **Проект:** DeadLiner MES (Manufacturing Execution System)  
> **Предприятие:** Мебельная фабрика ООО «МикМебель»  
> **Версия системы:** Альфа-версия v1.0  
> **Разработчик:** Ревенко Е.А. (`Vo1dReign`)  
> **Репозиторий:** `https://github.com/Vo1dReign/Deadliner-.git`  
> **Стек:** .NET 10.0 (`net10.0`), EF Core 10.0.12, MS SQL Server 2022 (Docker), ClosedXML 0.104.2, ExcelDataReader 3.9.0, Vanilla ES6+ / HTML5 / CSS3  
> **Актуальность документа:** Декабрь 2026 г.

---

## СОДЕРЖАНИЕ

1. [Назначение и предметная область](#1-назначение-и-предметная-область)
2. [Архитектура и технологический стек](#2-архитектура-и-технологический-стек)
3. [Ролевая модель и учётные записи по умолчанию](#3-ролевая-модель-и-учётные-записи-по-умолчанию)
4. [Бизнес-логика и ключевые процессы](#4-бизнес-логика-и-ключевые-процессы)
5. [Импорт и экспорт графиков производства (Excel / 1С)](#5-импорт-и-экспорт-графиков-производства-excel--1с)
6. [Модель данных и структура БД](#6-модель-данных-и-структура-бд)
7. [Справочник REST API контроллеров](#7-справочник-rest-api-контроллеров)
8. [Безопасность и защита данных](#8-безопасность-и-защита-данных)
9. [Полный каталог файлов проекта](#9-полный-каталог-файлов-проекта)
10. [Тестирование (`Deadliner.Tests`)](#10-тестирование-deadlinertests)
11. [Развёртывание и запуск (Docker Compose и локально)](#11-развёртывание-и-запуск-docker-compose-и-локально)
12. [История изменений и ключевые этапы развития](#12-история-изменений-и-ключевых-этапов-развития)

---

## 1. НАЗНАЧЕНИЕ И ПРЕДМЕТНАЯ ОБЛАСТЬ

**DeadLiner MES** — веб-система оперативного управления производством корпусной и мягкой/встроенной мебели на заказ для предприятия **ООО «МикМебель»**.

Основные задачи системы:
* Оперативный контроль производственных сроков (дедлайнов) по каждому заказу и технологическому этапу.
* Полноценный цикл работы с таблицами производственного графика фабрики (импорт с листов `26` / `ГРАФИК` / `закрыто`, фильтрация позиций без заказчика, обратный экспорт в многолистовой `.xlsx` через ClosedXML).
* Индивидуальное составление технологического маршрута каждого заказа без жёстко зашитых шаблонов (начиная с этапа **КД** — конструкторская документация).
* Цеховое информационное табло в режиме киоска (`workshop.html`) с цветовой и звуковой сигнализацией срыва сроков.
* Разделение доступа между офисными специалистами, мастерами цеха и администратором.

---

## 2. АРХИТЕКТУРА И ТЕХНОЛОГИЧЕСКИЙ СТЕК

| Слой | Технологии и библиотеки |
|---|---|
| **Backend / Web API** | ASP.NET Core Web API на `.NET 10.0` (`Deadliner.API`), встроенный сервер Kestrel |
| **ORM и миграции** | Entity Framework Core `10.0.12` (`Microsoft.EntityFrameworkCore.SqlServer`, `Design`, `Tools`) |
| **СУБД** | Microsoft SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`) в Docker |
| **Импорт Excel** | `ExcelDataReader` `3.9.0`, `ExcelDataReader.DataSet` `3.9.0`, `System.Text.Encoding.CodePages` `10.0.0` |
| **Экспорт Excel** | `ClosedXML` `0.104.2` |
| **Frontend** | Multi-Page Vanilla JavaScript (ES6+), HTML5, CSS3 Custom Properties (Dark/Light темы) |
| **Контейнеризация** | Multi-stage `Dockerfile` (`.NET 10.0 SDK` → `ASP.NET 10.0 Runtime`), `docker-compose.yml` |
| **Тестирование** | `xUnit` `2.9.3`, `Moq` `4.20.72`, `Microsoft.EntityFrameworkCore.InMemory` `10.0.12`, `coverlet.collector` `6.0.4` |

Особенности конфигурации в [`Deadliner.API/Program.cs`](Deadliner.API/Program.cs):
* Зарегистрирован резолвер `AssemblyLoadContext.Default.Resolving` для корректного перенаправления сборки `netstandard` в `.NET 10`.
* Включён `ReferenceHandler.IgnoreCycles` в JSON-сериализаторе для предотвращения зацикливания навигационных свойств EF Core.
* При старте приложения выполняется автоматический цикл подключения к SQL Server (до 10 попыток с паузой 3 секунды), накатываются миграции `Database.Migrate()` и вызывается `DbSeeder.Seed(context)`.

---

## 3. РОЛЕВАЯ МОДЕЛЬ И УЧЁТНЫЕ ЗАПИСИ ПО УМОЛЧАНИЮ

### 3.1. Роли в системе (`Roli`, инициализируются в `DbSeeder`)

| ID роли | Название (`Nazvanie`) | Область ответственности |
|---|---|---|
| **1** | `Администратор` | Полный доступ: управление сотрудниками, ролями, клиентами, заказами, маршрутами, порогами и журналом аудита |
| **3** | `Бухгалтер` | Контроль предоплаты и финансовых реквизитов заказов |
| **1002** | `Дизайнер` | Работа с заказами, дизайнерское сопровождение и маршрутизация |
| **1003** | `Конструктор` | Ответственный по умолчанию за этап **КД** (конструкторская документация), работа со спецификациями |
| **1004** | `Сотрудник цеха` | Выполнение цеховых производственных операций, просмотр табло цеха |
| **1005** | `Логист` | Контроль отгрузки, адресов доставки и статусов готовности |
| **1006** | `Начальник производства` | Сквозной контроль цеховых задач, переключение режима «Мои задачи / Весь цех» |

> Примечание: в `SotrudnikiController.GetRoles()` роль с `Id == 2` / `Менеджер` исключена из выдачи; роль менеджера заказа (`Zakaz.IdMenedzhera`) назначается на любого профильного офисного специалиста. Внутри контроллера `EtapyZakazaController` действует проверка, блокирующая назначение офисных сотрудников на цеховые станочные операции.

### 3.2. Базовые учётные записи (`DbSeeder.Seed`)

| Логин | ФИО | Телефон | Роль (ID) |
|---|---|---|---|
| `admin` | Ревенко Евгений | `+375296093512` | Администратор (`1`) |
| `Nesteruk22` | Нестерук Дмитрий Сергеевич | `+375445931852` | Конструктор (`1003`) |
| `Miron_Sander` | Александр А.А. | `+375 29 670 1488` | Дизайнер (`1002`) |
| `anna` | Иванова Анна | `+375298887766` | Бухгалтер (`3`) |

*(На странице `login.html` поддерживается вход по логину или по номеру телефона.)*

---

## 4. БИЗНЕС-ЛОГИКА И КЛЮЧЕВЫЕ ПРОЦЕССЫ

### 4.1. Реестр заказов (`index.html` и `app.js`)
Таблица производственных заказов приведена к компактному 10-колоночному представлению данных (+ колонка действий):
1. **№ Заказа** (`NomerZakaza`, при отсутствии — `#Id`)
2. **Дата принятия** (`DataPriema`)
3. **№ Договора** (`NomerDogovora`)
4. **Заказчик** (`Klient.FioNazvanie`)
5. **Монтаж в сборе (шт)** (`MontazhSbor`)
6. **Срок (дедлайн)** (`PlanDataOtgruzki`) с цветовой индикацией остатка дней
7. **Этапы** (индикаторы стадий из `EtapyZakaza`)
8. **Дата отгрузки** (`FactDataOtgruzki`)
9. **Адрес** (`Klient.AdresObekta`)
10. **Телефон** (`Klient.Telefon`)
11. **Действия** (переход к карточке, изделиям, маршруту, смене статуса, удалению)

Поддерживаются: серверная пагинация (`PagedResult<Zakaz>`), сортировка по колонкам, поиск с задержкой ввода, фильтрация по статусу, клиенту, зоне срочности и диапазону дат, а также экспорт в Excel и CSV. Кнопки печати нарядов из пользовательского интерфейса удалены.

### 4.2. Цветовые зоны срочности (`PorogiSrochnosti` и `DeadlineCalculatorService`)
Калькулятор [`DeadlinerCalculatorService`](Deadliner.API/Services/DeadlinerCalculatorService.cs) вычисляет остаток календарных дней до `PlanDataOtgruzki`:
* **Зелёный (`зелёный`)**: по умолчанию `8–999` дней до дедлайна (в графике).
* **Жёлтый (`жёлтый`)**: по умолчанию `3–7` дней до дедлайна (требует внимания).
* **Красный (`красный`)**: по умолчанию `0–2` дня либо просрочка `< 0` (критический).

Пороги настраиваются через `settings.html` (`PUT /api/porogisrochnosti/{id}`). Если фактическая дата отгрузки заполнена, `GetStatus` возвращает `отгружен`, при `Today > PlanDataOtgruzki` без отгрузки — `просрочен`, иначе — `в работе`.

### 4.3. Справочник производственных этапов (`EtapYProizvodstva`)
В `DbSeeder` предзагружаются 15 базовых технологических этапов фабрики в строгой последовательности (при этом для каждого конкретного заказа маршрут составляется вручную или заполняется при импорте из Excel):
1. `КД` — конструкторская документация (базовый, ответственная роль по умолчанию — `1003` Конструктор)
2. `Раскрой` (базовый)
3. `Фрезеровка` (базовый)
4. `R оклейка` (промежуточный)
5. `Прямая оклейка` (промежуточный)
6. `Присадка` (промежуточный)
7. `Стекло` (промежуточный)
8. `Металлозаготовка` (промежуточный)
9. `Сварка металла` (промежуточный)
10. `Порошковая покраска` (промежуточный)
11. `Швейный цех` (промежуточный)
12. `Сборка 1` (базовый)
13. `ПФ (поролон)` (промежуточный)
14. `Сборка 2` (базовый)
15. `Упаковка` (базовый)

### 4.4. Цеховое табло (`workshop.html` и `workshop.js`)
* Заблокировано в контрастной тёмной теме (`data-theme="dark"`).
* Отображает активные (не отгруженные и не завершённые) заказы с подсветкой по порогам срочности.
* Автоматически опрашивает `/api/zakazy` каждые **30 секунд**.
* Поддерживает полноэкранный режим, цифровые часы, автоскрытие курсора при простое и звуковой сигнал (Web Audio API) при наличии заказов в красной зоне.

### 4.5. Двухтемный дизайн и логотип
* По умолчанию активна тёмная тема (`theme.js`), переключение между тёмной и светлой темой сохраняется в `localStorage` (`deadliner_theme`).
* Фирменные логотипы [`logo.png`](Deadliner.API/wwwroot/logo.png) и [`logo_dark.png`](Deadliner.API/wwwroot/logo_dark.png) подготовлены в разрешении **892×288 px (RGBA)** с полностью прозрачным фоном и цветами, согласованными с палитрой CSS (`#f97316`, `#7c2d12`, `#f8fafc` для тёмной темы; `#f96a15`, `#431407`, `#0f172a` для светлой). Во всех страницах и стилях добавлена версия кэширования `?v=4.0.0`.

---

## 5. ИМПОРТ И ЭКСПОРТ ГРАФИКОВ ПРОИЗВОДСТВА (EXCEL / 1С)

### 5.1. Импорт (`Excel1CImportService` и `Import1CController`)
Сервис разбора `.xls` / `.xlsx` книг адаптирован под производственный график фабрики:
1. **Поддержка пароля:** если файл защищён паролем, сервис использует переданный пароль или автоматически пробует штатный пароль файла графика (`3573`).
2. **Приоритет выбора листа:** `targetSheet` (если задан) → `26` → `ГРАФИК` → `закрыто` → лист с максимальным числом строк.
3. **Фильтрация позиций (`ExtractCustomerAndProduct`):** отсеиваются служебные/итоговые строки («Итого», «Всего», «В среднем», «Магазин/склад»), внутренние складские/выставочные позиции и чистые наименования мебели без заказчика/телефона (`кровать`, `диван`, `стул`, `образец`, префиксы моделей `др-`, `кр-`, `т-`, `дк-` и т.п.). Для клиентских строк выделяются ФИО/организация заказчика и изделие/примечание.
4. **Нормализация дат на 2026 год:** даты из ячеек вида `18.2`, `29.5` и т.п. автоматически приводятся к 2026 году (года ниже 2026 корректируются на 2026).
5. **Распознавание этапов (`MapStageColumn`):** распознаются колонки цехов и стадий (`КД`, `раскрой`, `фрез`, `R ок.`, `пр. ок.`, `присадка`, `стекло`, `столярка`, `шпон/пластик`, `краска`, `ШВ`, `сборка`, `ПФ`, `обивка`, `упаковка`, `металл`) с учётом статусов ячеек (`+` — завершён, `вр` — в работе, `-` — не начат).
6. **Двухшаговый режим:** `POST /api/import1c/preview` формирует предпросмотр таблицы в модальном окне, `POST /api/import1c/confirm` создаёт недостающих клиентов, заказы, изделия и этапы маршрута в БД.

### 5.2. Экспорт (`ExcelExportService` и `ExportController`)
* Эндпоинт `GET /api/export/schedule` (с поддержкой фильтров `status` и `search`) формирует через **ClosedXML** книгу Excel `График_производства_YYYY-MM-DD.xlsx`.
* Книга содержит 3 листа: **`ГРАФИК`**, **`График производства`** и **`26`** (с цветовой группировкой шапок по цехам `ЦЕХ 1`, `ЦЕХ 2`, `ЦЕХ 4`, `ЦЕХ 3`, статусами этапов `+` / `вр` / `-`, номерами заказов, датами, сроками, адресами и телефонами).

---

## 6. МОДЕЛЬ ДАННЫХ И СТРУКТУРА БД

Контекст [`DeadlinerContext`](Deadliner.API/Data/DeadLinerContext.cs) включает 9 таблиц (`DbSet`):

1. **`Roli`** (`Rol`):
   * `Id` (`int`, PK), `Nazvanie` (`string`).
2. **`Sotrudniki`** (`Sotrudnik`):
   * `Id` (`int`, PK), `Fio`, `Telefon?`, `IdRoli` (`int`, FK → `Roli`), `Login`, `Parol` (`[JsonIgnore]`), `Foto?` (`nvarchar(max)`).
3. **`Klienty`** (`Klient`):
   * `Id` (`int`, PK), `FioNazvanie`, `Telefon?`, `AdresObekta?`.
4. **`Zakazy`** (`Zakaz`):
   * `Id` (`int`, PK), `NomerZakaza?`, `NomerDogovora?`, `MontazhSbor?`, `IdKlienta` (`int`, FK → `Klienty`), `IdMenedzhera` (`int`, FK → `Sotrudniki`), `DataPriema` (`DateOnly`), `SummaPredoplaty` (`decimal`), `PlanDataOtgruzki` (`DateOnly`), `FactDataOtgruzki` (`DateOnly?`), `Status` (по умолчанию `"в работе"`).
5. **`Izdeliya`** (`Izdelie`):
   * `Id` (`int`, PK), `IdZakaza`, `ZakazId` (FK → `Zakazy`), `Naimenovanie`, `Kolichestvo` (`int`), `Harakteristiki?`.
6. **`EtapYProizvodstva`** (`EtapProizvodstva`):
   * `Id` (`int`, PK), `Nazvanie`, `PoryadkovyNomer` (`int`), `TipEtapa` (`"базовый"` / `"промежуточный"` / `"ручной"`), `IdRoliOtvetstvennogo` (`int?`, FK → `Roli`).
7. **`EtapyZakazov`** (`EtapZakaza`):
   * `Id` (`int`, PK), `IdZakaza`, `ZakazId` (FK → `Zakazy`), `IdEtapa`, `EtapId` (FK → `EtapYProizvodstva`), `IdSotrudnika?`, `SotrudnikId?` (FK → `Sotrudniki`), `PlanData` (`DateOnly`), `FactData` (`DateOnly?`), `Status` (по умолчанию `"не начат"`).
8. **`PorogiSrochnosti`** (`PorogSrochnosti`):
   * `Id` (`int`, PK), `Cvet`, `DneyOt` (`int`), `DneyDo` (`int`).
9. **`ZhurnalIzmenenii`** (`ZhurnalIzmenenii`):
   * `Id` (`int`, PK), `IdZakaza` (FK → `Zakazy`, `OnDelete(Restrict)`), `IdSotrudnika` (FK → `Sotrudniki`, `OnDelete(Restrict)`), `DataIzmenenia` (`DateTime`), `OpisanieIzmenenia?`.

### Миграции EF Core (`Deadliner.API/Migrations/`)
* `20260928182607_InitialCreate.cs` — начальное создание всех таблиц и связей.
* `20261005135634_FixZakazForeignKeys.cs` — корректировка внешних ключей заказов.
* `20261005145802_FixSotrudnikForeignKey.cs` — корректировка внешнего ключа сотрудника и роли.
* `20261112071834_AddFotoToSotrudnik.cs` — добавление колонки `Foto` в таблицу `Sotrudniki`.
* `DeadlinerContextModelSnapshot.cs` — актуальный снимок модели.

---

## 7. СПРАВОЧНИК REST API КОНТРОЛЛЕРОВ

| Контроллер | Маршрут базы | Основные эндпоинты |
|---|---|---|
| [`LoginController`](Deadliner.API/Controllers/LoginController.cs) | `/api/login` | `POST /api/login` — вход по логину или телефону с проверкой PBKDF2 и автоперехэшированием legacy-паролей |
| [`AuthController`](Deadliner.API/Controllers/AuthController.cs) | `/api/auth` | `POST /api/auth/send-code`, `POST /api/auth/verify-code` — генерация и проверка 4-значных OTP-кодов |
| [`ZakazyController`](Deadliner.API/Controllers/ZakazyController.cs) | `/api/zakazy` | `GET` (фильтры, поиск, сортировка, пагинация), `GET /{id}`, `POST`, `PUT /{id}`, `PUT /{id}/status`, `DELETE /{id}`, `GET /stats`, `GET /history` |
| [`EtapyZakazaController`](Deadliner.API/Controllers/EtapyZakazaController.cs) | `/api/etapyzakaza` | `GET /zakaz/{zakazId}`, `POST`, `DELETE /{id}`, `GET /my/{sotrudnikId}`, `PUT /{id}`, `POST /{id}/complete` |
| [`EtapProizvodstvaController`](Deadliner.API/Controllers/EtapProizvodstvaController.cs) | `/api/etapproizvodstva` | `GET`, `POST`, `DELETE /{id}` — управление справочником операций |
| [`IzdeliyaController`](Deadliner.API/Controllers/IzdeliyaController.cs) | `/api/izdeliya` | `GET`, `POST`, `PUT /{id}`, `DELETE /{id}` — спецификации изделий заказа |
| [`KlientyController`](Deadliner.API/Controllers/KlientsController.cs) | `/api/klienty` | `GET`, `GET /{id}`, `POST`, `PUT /{id}`, `DELETE /{id}` (с защитой от удаления клиентов с заказами) |
| [`SotrudnikiController`](Deadliner.API/Controllers/SotrudnikiController.cs) | `/api/sotrudniki` | `GET`, `GET /{id}`, `POST` (с 2FA-подтверждением телефона), `GET /roli`, `PUT /{id}`, `PUT /{id}/foto`, `DELETE /{id}` (защита главного администратора `id == 1`) |
| [`Import1CController`](Deadliner.API/Controllers/Import1CController.cs) | `/api/import1c` | `POST /preview` (multipart `.xls`/`.xlsx`), `POST /confirm` |
| [`ExportController`](Deadliner.API/Controllers/ExportController.cs) | `/api/export` | `GET /schedule` — выгрузка графика `.xlsx` |
| [`PorogiSrochnostiController`](Deadliner.API/Controllers/PorogiSrochnostiController.cs) | `/api/porogisrochnosti` | `GET`, `PUT /{id}` |
| [`ZhurnalIzmeneniiController`](Deadliner.API/Controllers/ZhurnalIzmeneniiController.cs) | `/api/zhurnalizmenenii` | `GET` (последние 100 записей), `GET /zakaz/{zakazId}`, `POST` |

---

## 8. БЕЗОПАСНОСТЬ И ЗАЩИТА ДАННЫХ

1. **Хэширование паролей (`PasswordHasherService`):**
   * Алгоритм `PBKDF2-HMAC-SHA256`, соль `16` байт (`RandomNumberGenerator.GetBytes`), ключ `32` байта, `100 000` итераций (`PBKDF2$100000$salt$hash`).
   * Сравнение хэшей выполняется методом постоянного времени `CryptographicOperations.FixedTimeEquals`.
   * При входе с незахэшированным legacy-паролем происходит прозрачная миграция в PBKDF2.
   * Поле `Sotrudnik.Parol` скрыто от сериализации через `[JsonIgnore]`.
2. **Верификация телефонов РБ и 2FA (`PhoneVerificationService`):**
   * Приведение форматов `+375...`, `80...`, `9 цифр` к стандарту `+375XXXXXXXXX`.
   * Проверка валидности префиксов операторов РБ (`29`, `25`, `33`, `44`, `17`).
   * Хранение 4-значных OTP-кодов в `IMemoryCache` (TTL 3 минуты) с ограничением частоты повторной отправки (30 секунд).
3. **Заголовки HTTP-безопасности (`Program.cs`):**
   * `X-Content-Type-Options: nosniff`
   * `X-Frame-Options: SAMEORIGIN`
   * `X-XSS-Protection: 1; mode=block`
   * `Referrer-Policy: strict-origin-when-cross-origin`
   * `Strict-Transport-Security: max-age=31536000; includeSubDomains` (для HTTPS)

---

## 9. ПОЛНЫЙ КАТАЛОГ ФАЙЛОВ ПРОЕКТА

### 9.1. Корень решения и инфраструктура
* `Deadliner.slnx` — решение .NET (объединяет `Deadliner.API` и `Deadliner.Tests`).
* `Dockerfile` — многоэтапная сборка веб-сервера на базе `.NET 10.0 SDK` / `ASP.NET 10.0 Runtime` (генерирует dev-сертификат HTTPS `deadliner.pfx`, открывает порты `5216` и `7145`).
* `docker-compose.yml` — оркестрация контейнеров `deadliner-db` (SQL Server 2022, порт `1433`, том `deadliner_mssql_data`) и `deadliner-web` (порты `80:5216`, `5216:5216`, `7145:7145`).
* `.dockerignore`, `.gitignore` — правила исключения временных артефактов, сборок и резервных копий `.bak`.
* `PROJECT_CONTEXT.md` — краткий контекстный обзор ранних этапов разработки.
* `PROJECT_FULL_DOCUMENTATION.md` — настоящая полная документация проекта.

### 9.2. Серверная часть (`Deadliner.API/`)
* `Program.cs`, `Deadliner.API.csproj`, `appsettings.json`, `appsettings.Development.json`, `Deadliner.API.http`, `Properties/launchSettings.json`
* `Data/`: `DeadLinerContext.cs`, `DbSeeder.cs`
* `Migrations/`: 4 миграции + `DeadlinerContextModelSnapshot.cs`
* `Models/`: `Zakaz.cs`, `Sotrudnik.cs`, `Rol.cs`, `Klient.cs`, `Izdelie.cs`, `EtapZakaza.cs`, `EtapProizvodstva.cs`, `PorogSrochnosti.cs`, `ZhurnalIzmenenii.cs`, `PagedResult.cs`, `Import1CDtos.cs`
* `Services/`: `DeadlinerCalculatorService.cs`, `Excel1CImportService.cs`, `ExcelExportService.cs`, `PasswordHasherService.cs`, `PhoneVerificationService.cs`
* `Controllers/`: `AuthController.cs`, `EtapProizvodstvaController.cs`, `EtapyZakazaController.cs`, `ExportController.cs`, `Import1CController.cs`, `IzdeliyaController.cs`, `KlientsController.cs`, `LoginController.cs`, `PorogiSrochnostiController.cs`, `SotrudnikiController.cs`, `ZakazyController.cs`, `ZhurnalIzmeneniiController.cs`

### 9.3. Клиентский интерфейс (`Deadliner.API/wwwroot/`)
* **HTML-страницы (15):** `index.html` (главный реестр и импорт/экспорт), `login.html`, `register.html`, `order.html`, `stages.html`, `items.html`, `clients.html`, `catalog.html`, `reports.html`, `workshop.html`, `settings.html`, `profile.html`, `admin.html`, `audit.html`, `print-order.html` (резервный шаблон, кнопки перехода на печать отключены в UI).
* **JavaScript-модули (17):** `app.js`, `auth.js`, `theme.js`, `login.js`, `register.js`, `order.js`, `stages.js`, `items.js`, `clients.js`, `catalog.js`, `report.js`, `workshop.js`, `settings.js`, `profile.js`, `admin.js`, `audit.js`, `print-order.js`.
* **Стили и графика:** `style.css`, `logo.png` (`892×288` RGBA), `logo_dark.png` (`892×288` RGBA).

### 9.4. Тесты (`Deadliner.Tests/`)
* `Deadliner.Tests.csproj`
* `DeadlineCalculatorServiceTests.cs` (9 тестов)
* `EtapyZakazaControllerTests.cs` (4 теста)
* `ExcelDataReaderTests.cs` (2 теста)
* `LoginControllerTests.cs` (5 тестов)
* `SecurityAndAuthServiceTests.cs` (16 тестовых случаев, `[Fact]` и `[Theory]`)
* `ZakazyControllerTests.cs` (6 тестов)

---

## 10. ТЕСТИРОВАНИЕ (`Deadliner.Tests`)

Запуск всего тестового комплекса:
```bash
dotnet test Deadliner.Tests/Deadliner.Tests.csproj
```

Актуальное покрытие (**42 теста**):
* Расчёт остатка дней, пороговой подсветки и определения статусов заказа (`DeadlineCalculatorServiceTests`).
* Запрет автогенерации шаблонных этапов, ручное добавление/удаление этапов маршрута и ролевая валидация исполнителей (`EtapyZakazaControllerTests`).
* Разбор книги графика производства и формирование `.xlsx` выгрузки через ClosedXML (`ExcelDataReaderTests`).
* Аутентификация по логину/телефону, проверка неверного пароля, автоматический рехэш старых паролей в PBKDF2 (`LoginControllerTests`).
* Криптографическое хэширование PBKDF2, нормализация и проверка белорусских номеров, сценарий SMS/OTP-верификации (`SecurityAndAuthServiceTests`).
* Поиск, пагинация, фильтрация и создание/валидация заказов (`ZakazyControllerTests`).

---

## 11. РАЗВЁРТЫВАНИЕ И ЗАПУСК

### 11.1. Запуск через Docker Compose (рекомендуемый способ)
В корне репозитория (`project/`):
```bash
docker compose up -d --build
```
После сборки и запуска миграций веб-интерфейс доступен по адресам:
* `http://localhost:5216/login.html` (или `http://localhost/login.html`)
* `https://localhost:7145/login.html`

### 11.2. Локальный запуск для разработки (Linux / Windows)
1. Запустить контейнер БД:
   ```bash
   docker compose up -d deadliner-db
   ```
2. Запустить API из каталога `Deadliner.API`:
   ```bash
   dotnet run --project Deadliner.API --launch-profile "http"
   ```

---

## 12. ИСТОРИЯ ИЗМЕНЕНИЙ И КЛЮЧЕВЫХ ЭТАПОВ РАЗВИТИЯ

1. **Базовая архитектура и CRM/MES-контур (Дни 1–15):** модели EF Core, миграции SQL Server, контроллеры заказов/изделий/клиентов/сотрудников, аутентификация PBKDF2 + 2FA OTP, ролевая модель без выделенной роли «Менеджер».
2. **Фильтрация, аналитика, Kiosk Mode и тесты (Дни 16–20):** серверная пагинация и многокритериальная фильтрация, табло цеха `workshop.html`, покрытие 36+ тестами xUnit/InMemory.
3. **Ручные маршруты и отказ от шаблонов:** отключение принудительной автогенерации базовых этапов, полное ручное редактирование маршрута на `stages.html`.
4. **Контейнеризация и сидинг данных:** добавлены `Dockerfile`, `docker-compose.yml`, `.dockerignore`, автоматический `DbSeeder`, миграция `AddFotoToSotrudnik`.
5. **Адаптация под производственный график фабрики и экспорт Excel:**
   * Импорт переориентирован на структуру книги с приоритетом листов `26` и `ГРАФИК`, поддержкой пароля `3573`, этапом `КД` для конструктора (`1003`), приведением дат к 2026 году и фильтрацией внутренних мебельных позиций без заказчика.
   * Реализован обратный экспорт в `.xlsx` (`ExcelExportService` + `ExportController` на базе ClosedXML).
   * Таблица заказов в интерфейсе переведена на 10 целевых колонок графика, кнопки печати удалены из UI.
6. **Оптимизация кода и обновление брендинга:**
   * Удалены комментарии во всех исходных файлах `.cs`, `.js`, `.html`, `.css` и `Dockerfile`.
   * Логотипы [`logo.png`](Deadliner.API/wwwroot/logo.png) и [`logo_dark.png`](Deadliner.API/wwwroot/logo_dark.png) обновлены до формата `892×288` RGBA с прозрачным фоном и адаптацией цветов под светлую и тёмную темы.
