# Loan Shark (P2P Lending App)

A 'BTB' (Better Than Best) standard cross-platform P2P lending application built on the modern Microsoft ecosystem. It includes a backend API, robust financial transactions, and a Blazor-based frontend ready to be packaged for desktop and mobile natively via .NET MAUI.

## 🚀 Features
* **Authentication:** Secure JWT-based registration and login.
* **Loan Marketplace:** Borrowers can submit loan requests; Lenders can review and fully or partially fund active loans.
* **Responsible matching preview:** Borrowers publish a stated region and purpose; lenders publish a separate offer and can preview up to five compatible requests with explicit reason codes. Matches are not approval or a funding action.
* **Wallet & Ledger:** Integrated internal wallet for each user to track exact deposits, withdrawals, and robust loan funding movement using Entity Framework Core.
* **Telemetry & Orchestration:** Fully integrated with .NET Aspire for instant local dev provisioning and cloud-ready telemetry.

---

## 🛠️ Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* SQL Server LocalDB on Windows, or an existing SQL Server instance. The Aspire AppHost uses a connection string and does not start Docker containers.
* [Aspire CLI](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling) (installed via \dotnet tool install -g Aspire.Cli\)

---

## 🏃 Running the Application

### Option A: Using Aspire (Recommended)
This is the easiest way to run the full stack (API, UI, and Database) natively with automatic orchestration and dashboarding.

1. Navigate to the AppHost directory:
   \\\ash
   cd src/LoanShark.AppHost
   \\\
2. Ensure the `MSSQLLocalDB` instance is installed (`sqllocaldb info`), then start the orchestration:
   \\\ash
   aspire start --isolated --non-interactive
   \\\
3. Open the **Aspire Dashboard** URL provided in the console to monitor logs, traces, and securely click into the Web UI.

### Option B: Manual Execution
If Aspire has permission issues or you'd prefer to test the services independently:

1. **Start the API:**
   \\\ash
   cd src/LoanShark.Api
   dotnet run
   \\\
   *Note: Schema updates use EF Core migrations. The Aspire AppHost opts into applying migrations at startup against the configured local database. To use another SQL Server, set the AppHost user secret `ConnectionStrings:sqldata` before starting Aspire. GitHub Actions generates an idempotent SQL migration artifact for review; production should apply it only through a protected, single-instance release step, not automatically from every API replica.*

2. **Start the Web UI:**
   \\\ash
   cd src/LoanShark.Web
   dotnet run
   \\\
3. **Access the Web App:** Open the URL printed by the Web project (usually \https://localhost:7082\).

---

## 🧪 Running Tests
The project features a dedicated \xUnit\ suite for testing API integration and backend resilience.
\\\ash
dotnet test src/LoanShark.Api.Tests/LoanShark.Api.Tests.csproj
\\\

## Community matching boundaries

Loan requests and lending offers are separate records. The product is designed to help community members discover each other's stated requests and offers directly, with minimal friction; this does not assert that the service removes any legally defined intermediary role or compliance obligations. A match preview compares stated amount, annual rate, maximum term, region, and purpose; the API returns stable reason codes and a deterministic ranking. The preview does not contact either party, verify or reserve funds, assess affordability, approve a loan, create a contract, transfer money, or determine repayment. Funding remains an explicit action through the existing loan detail flow and wallet/ledger path.

The current 20% maximum stated annual rate is a temporary product guardrail, not a legal-rate determination or legal advice. Older requests without region and purpose are retained but are not matchable until those criteria are provided. The marketplace page includes English and isiZulu text; all isiZulu wording requires native-speaker review before launch.

---

## 📱 Future: Mobile App Stores (.NET MAUI)
Because the core UI is built via **Blazor** in the \LoanShark.SharedUI\ project, migrating to iOS and Android is seamless. 

**To package for mobile (Early Adopters):**
1. Add a `.NET MAUI Blazor Hybrid` project to the solution.
2. Add a project reference to `LoanShark.SharedUI`.
3. Drop the `<App />` or specific routing component directly into the MAUI `MainPage.xaml`.
4. Deploy directly to Apple App Store or Google Play Store.

---

## 🏛️ Architecture Decision Records (ADR) & The BTB Approach

We follow the **Better Than Best (BTB)** approach. We believe that what was considered the "best practice" yesterday can always be improved upon today. We maintain an open, infinite loop of betterment, continually optimizing our architecture even into production.

Our critical architectural choices, including lessons learned from cloud deployments and framework gotchas, are documented in our ADRs:
- [ADR 0001: Adopt the "Better Than Best" (BTB) Approach](docs/adr/0001-adopt-better-than-best-btb-approach.md)
- [ADR 0002: Use Azure SQL Entra ID (Managed Identities) Authentication](docs/adr/0002-use-azure-sql-entra-id-managed-identities.md)
- [ADR 0003: Disable Blazor Prerendering for Auth-Dependent JSInterop](docs/adr/0003-disable-blazor-prerendering-for-auth-interop.md)
- [ADR 0004: Standardize FluentUI Event Bindings](docs/adr/0004-standardize-fluentui-event-bindings.md)
- [ADR 0005: Manage Environment-Specific EF Core Migrations](docs/adr/0005-manage-environment-specific-ef-core-migrations.md)

