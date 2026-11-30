# VetDiagnostics (Diagnostics & ClientDiagnostics) 🐾🩺

[🇬🇧 English](#english) | [🇧🇾 Беларуская](#беларуская)

---

<a name="english"></a>
## 🇬🇧 English

A client-server veterinary laboratory information system with a built-in **Clinical Decision Support System (CDSS)**. The solution automates patient record management, laboratory test tracking, dynamic reference administration, audit logging, and automated diagnostic suggestions based on species-specific reference intervals.

### 🏗 Solution Architecture

The repository follows a clean, modular multi-project architecture:

- **`ClientDiagnostics`** — Desktop client built with **WPF** using the **MVVM** pattern (`CommunityToolkit.Mvvm`). Handles UI, client-side validation, stack-based navigation, JWT session lifecycle, and interactive trend charts (`ScottPlot`).
- **`Diagnostics`** — RESTful backend API built with **ASP.NET Core Web API** and **Entity Framework Core (SQLite)**. Implements Repository & **Unit of Work** patterns, role-based access control (RBAC), automated change auditing, and the diagnostic analysis engine.
- **`Diagnostics.Shared`** — Shared class library containing domain models, Data Transfer Objects (DTOs), and configuration contracts used across client and server.
- **`ClientDiagnostics.Tests` / Server Tests** — Automated unit test suites powered by **xUnit**, **Moq**, and **FluentAssertions**.

### ✨ Key Features

- **Role-Based Access Control (JWT + BCrypt):**
  - **Doctor (`Доктар`):** Create/edit patient cards, record lab results, view test history charts, and run diagnostic analysis.
  - **Head Doctor (`Галоўны ўрач`):** Full clinical access, patient deletion, clinic visit statistics, and audit log inspection.
  - **Administrator (`Адміністратар`):** Full access plus dynamic CRUD management of system dictionaries (`Species`, `Test`, `Diagnosis`, `State`, `TestInterpretation`, `TestNorm`).
- **Clinical Decision Support System (CDSS):**
  - Batch evaluation of lab results against species-specific norms (`Normal`, `High`, `Low`, `No Norm`) without `N+1` database overhead.
  - Automated inference of probable diagnoses via set intersection across pathological test deviations.
- **Interactive Data Visualization:**
  - Patient test result dynamics over time and clinic patient flow analytics built with **ScottPlot**.
- **Automated Audit Trail:**
  - Transparent interception of EF Core `ChangeTracker` events inside `UnitOfWork` to log `Added`, `Modified`, and `Deleted` actions with JSON snapshots (`OldValue` / `NewValue`) and user attribution.

### 🛠 Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Desktop Client** | C#, .NET, WPF, MVVM (`CommunityToolkit.Mvvm`), `Refit`, `ScottPlot` |
| **Backend API** | ASP.NET Core Web API, Entity Framework Core, SQLite |
| **Security** | JWT Bearer Authentication, `BCrypt.Net` |
| **Testing** | xUnit, Moq, FluentAssertions |

### 🚀 Getting Started

1. **Clone the repository:**
   ```bash
   git clone https://github.com/nirnaethalavara-max/DiagnosticsSol4
   ```
2. **Configure JWT settings:**
   In `Diagnostics/appsettings.json`, ensure the `JwtOptions` section contains a `SecretKey` (at least 32 characters), `Issuer`, `Audience`, and `ExpiryHours`.
3. **Run the Backend API:**
   Set `Diagnostics` as the startup project and run it (EF Core will use the `Diagnostics.db` SQLite database).
4. **Run the WPF Client:**
   Start `ClientDiagnostics` (or configure multiple startup projects in Visual Studio to launch both API and WPF client simultaneously).
5. **Run Unit Tests:**
   Open **Test Explorer** in Visual Studio or run:
   ```bash
   dotnet test
   ```

---

<a name="беларуская"></a>
## 🇧🇾 Беларуская

Кліент-серверная ветэрынарная лабараторная інфармацыйная сістэма з убудаванай **сістэмай падтрымкі прыняцця рашэнняў (СППР)**. Праект аўтаматызуе вядзенне картак пацыентаў, улік лабараторных аналізаў, кіраванне даведнікамі, часопіс аўдыту змяненняў і аўтаматычны падбор верагодных дыягназаў на аснове відавых нормаў.

### 🏗 Архітэктура рашэння

Праект пабудаваны па модульнай кліент-сервернай архітэктуры:

- **`ClientDiagnostics`** — дэсктопны кліент на **WPF** з выкарыстаннем патэрна **MVVM** (`CommunityToolkit.Mvvm`). Забяспечвае інтэрфейс, стэкавую навігацыю, працу з JWT-сесіяй і пабудову інтэрактыўных графікаў (`ScottPlot`).
- **`Diagnostics`** — серверны REST API на **ASP.NET Core Web API** і **Entity Framework Core (SQLite)**. Рэалізуе патэрны **Repository** і **Unit of Work**, ролевую мадэль доступу, аўтаматычны аўдыт змяненняў і алгарытм дыягностыкі.
- **`Diagnostics.Shared`** — агульная бібліятэка мадэляў дадзеных і DTO для тыпізаванага абмену паміж кліентам і серверам.
- **`ClientDiagnostics.Tests` / Серверныя тэсты** — набор юніт-тэстаў на базе **xUnit**, **Moq** і **FluentAssertions**.

### ✨ Асноўныя магчымасці

- **Ролевая мадэль бяспекі (JWT + BCrypt):**
  - **Доктар:** стварэнне і рэдагаванне картак пацыентаў, унясенне вынікаў аналізаў, прагляд графікаў дынамікі паказчыкаў і запуск аўтадыягностыкі.
  - **Галоўны ўрач:** поўны клінічны доступ, выдаленне картак пацыентаў, аналітыка наведвальнасці клінікі і прагляд часопіса аўдыту.
  - **Адміністратар:** поўны доступ + дынамічнае CRUD-кіраванне сістэмнымі даведнікамі (`Species`, `Test`, `Diagnosis`, `State`, `TestInterpretation`, `TestNorm`).
- **Сістэма падтрымкі прыняцця рашэнняў (СППР):**
  - Пакетная ацэнка вынікаў аналізаў адносна відавых нормаў (*Норма*, *Павышаны*, *Паніжаны*, *Няма нормы*) без праблемы `N+1` запытаў да БД.
  - Аўтаматычны пошук верагодных дыягназаў праз перасячэнне мностваў клінічных станаў па выяўленых адхіленнях.
- **Візуалізацыя дадзеных:**
  - Графікі змены лабараторных паказчыкаў пацыента ў часе і статыстыка візітаў клінікі на базе **ScottPlot**.
- **Аўтаматычны часопіс аўдыту:**
  - Перахоп змен у `UnitOfWork` праз EF Core `ChangeTracker` з захаваннем гісторыі (`Added`, `Modified`, `Deleted`), значэнняў да і пасля змены ў фармаце JSON і прывязкай да ўліковага запісу лекара.

### 🛠 Тэхналагічны стэк

| Узровень | Тэхналогіі |
| :--- | :--- |
| **Кліент (Desktop)** | C#, .NET, WPF, MVVM (`CommunityToolkit.Mvvm`), `Refit`, `ScottPlot` |
| **Сервер (Backend)** | ASP.NET Core Web API, Entity Framework Core, SQLite |
| **Бяспека** | JWT Bearer Authentication, `BCrypt.Net` |
| **Тэставанне** | xUnit, Moq, FluentAssertions |

### 🚀 Як запусціць праект

1. **Кланіруйце рэпазіторый:**
   ```bash
   git clone https://github.com/nirnaethalavara-max/DiagnosticsSol4
   ```
2. **Праверце налады JWT:**
   У файле `Diagnostics/appsettings.json` у секцыі `JwtOptions` павінен быць зададзены `SecretKey` (мінімум 32 сімвалы), `Issuer`, `Audience` і `ExpiryHours`.
3. **Запусціце серверную частку:**
   Усталюйце `Diagnostics` як стартавы праект (выкарыстоўваецца лакальная база дадзеных SQLite `Diagnostics.db`).
4. **Запусціце WPF-кліент:**
   Запусціце `ClientDiagnostics` (у Visual Studio можна наладзіць *Multiple startup projects*, каб адначасова запускаць і сервер, і кліент).
5. **Запуск юніт-тэстаў:**
   Адкрыйце **Test Explorer** у Visual Studio або выканайце ў тэрмінале:
   ```bash
   dotnet test
   ```
