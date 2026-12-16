# Loan Shark (P2P Lending App)

A 'BTB' (Better Than Best) standard cross-platform P2P lending application built on the modern Microsoft ecosystem. It includes a backend API, robust financial transactions, and a Blazor-based frontend ready to be packaged for desktop and mobile natively via .NET MAUI.

## 🚀 Features
* **Authentication:** Secure JWT-based registration and login.
* **Loan Marketplace:** Borrowers can submit loan requests; Lenders can review and fully or partially fund active loans.
* **Responsible matching preview:** Borrowers publish a stated region and purpose; lenders publish a separate offer and can preview up to five compatible requests with explicit reason codes. Matches are not approval or a funding action.
* **Wallet & Ledger:** Integrated internal wallet for each user to track exact deposits, withdrawals, and robust loan funding movement using Entity Framework Core.
* **Fluent UI and languages:** English is the default; the marketplace and loan details also provide isiZulu.
* **Telemetry & Orchestration:** Fully integrated with .NET Aspire for local provisioning and cloud-ready telemetry.

---

## 🛠️ Prerequisites

* [.NET 10 SDK](https://dotnet.microsoft.com/download)
* SQL Server (LocalDB or Docker instance)
* [Aspire CLI](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/setup-tooling) (installed via \dotnet tool install -g Aspire.Cli\)

---

## Running the application

The single active Aspire AppHost coordinates the LoanShark API, Fluent UI web app, and local SQL Server database. From the repository root, run:

```powershell
aspire start --isolated
```

Open the Aspire Dashboard to inspect resources and launch the web app. The AppHost uses the API connection name `sqldata` and web service-discovery name `api`.

The marketplace defaults to English and provides an isiZulu toggle on the marketplace and loan-details pages.

## Consolidation scope

The active solution and AppHost contain one LoanShark API and web application. The older `PeerToPeerLending.*` prototype remains outside that runtime: its file/Azure Tables storage and Entra profile model do not share LoanShark's SQL wallet and ledger. LoanShark's existing offer matching and bilingual marketplace remain the product path; the two data/authentication models are not mixed.

## Running tests

```powershell
dotnet test tests/LoanShark.Api.Tests/LoanShark.Api.Tests.csproj
```

## Community matching boundaries

Loan requests and lending offers are separate records. The product is designed to help community members discover each other's stated requests and offers directly, with minimal friction; this does not assert that the service removes any legally defined intermediary role or compliance obligations. A match preview compares stated amount, annual rate, maximum term, region, and purpose; the API returns stable reason codes and a deterministic ranking. The preview does not contact either party, verify or reserve funds, assess affordability, approve a loan, create a contract, transfer money, or determine repayment. Funding remains an explicit action through the existing loan detail flow and wallet/ledger path.

The current 20% maximum stated annual rate is a temporary product guardrail, not a legal-rate determination or legal advice. Older requests without region and purpose are retained but are not matchable until those criteria are provided. The marketplace page includes English and isiZulu text; all isiZulu wording requires native-speaker review before launch.

---

## Optional .NET MAUI client

MAUI source remains available for platform-specific work but is not part of the active web AppHost or canonical solution. Native packaging requires its own project-reference cleanup, MAUI workloads, and platform tooling.

---

## 🏛️ Architecture Decision Records (ADR) & The BTB Approach

We follow the **Better Than Best (BTB)** approach. We believe that what was considered the "best practice" yesterday can always be improved upon today. We maintain an open, infinite loop of betterment, continually optimizing our architecture even into production.

Our critical architectural choices, including lessons learned from cloud deployments and framework gotchas, are documented in our ADRs:
- [ADR 0001: Adopt the "Better Than Best" (BTB) Approach](docs/adr/0001-adopt-better-than-best-btb-approach.md)
- [ADR 0002: Use Azure SQL Entra ID (Managed Identities) Authentication](docs/adr/0002-use-azure-sql-entra-id-managed-identities.md)
- [ADR 0003: Disable Blazor Prerendering for Auth-Dependent JSInterop](docs/adr/0003-disable-blazor-prerendering-for-auth-interop.md)
- [ADR 0004: Standardize FluentUI Event Bindings](docs/adr/0004-standardize-fluentui-event-bindings.md)
- [ADR 0005: Manage Environment-Specific EF Core Migrations](docs/adr/0005-manage-environment-specific-ef-core-migrations.md)

