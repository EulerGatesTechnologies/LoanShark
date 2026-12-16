# LoanShark

LoanShark is a single P2P lending product with a cross-platform .NET MAUI client, Fluent UI marketplace, and English/isiZulu language support. The active app uses the former PeerToPeerLending marketplace experience and keeps its encrypted local cache and pending changes available when SQL Server or the network is unavailable.

## Product features

- **Fluent UI marketplace:** Dark-and-gold design with English (default) and isiZulu language selection.
- **Offline-first workflow:** Profiles, requests, offers, and queued changes are stored in an encrypted device cache; matching can run locally and sync resumes when an API is reachable.
- **Optional marketplace API:** A separate file-backed API supports development synchronization without depending on the LoanShark SQL database; Azure Tables can be configured for hosted use.
- **LoanShark web/API:** The existing SQL-backed wallet and ledger remain available in the same repository and AppHost, but are not a prerequisite for the native marketplace client.
- **Aspire orchestration:** One AppHost and one canonical solution include the app, services, and tests.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- MAUI workloads for the target platform
- [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/fundamentals/setup-tooling)
- Docker Desktop for the local SQL container (optional for the offline marketplace; required for SQL-backed LoanShark features)

## Run the application

Start the consolidated backend services from the repository root:

```powershell
aspire start --isolated
```

The P2P marketplace API uses local file storage by default and does not wait for SQL. The LoanShark API/web resources also start without a database readiness gate, but SQL-backed operations require SQL to be available. The MAUI client is launched from Visual Studio by selecting `src/PeerToPeerLending.Client/PeerToPeerLending.Client.csproj` and a target device. It can be used without starting Aspire or connecting to SQL.

In Debug builds, the client tries the local marketplace API at port 5244 by default; local changes remain available if it is unreachable. Set `EntraSettings.ApiBaseUrl` to an API endpoint to enable synchronization. Release builds accept only an HTTPS endpoint; leaving it empty keeps the app in offline-only mode.

## Solution and tests

`LoanShark.slnx` is the canonical solution and includes the MAUI client, Fluent UI, offline/core services, both APIs, and their tests. Build the Windows MAUI target from Visual Studio or run:

```powershell
dotnet build src\PeerToPeerLending.Client\PeerToPeerLending.Client.csproj -f net10.0-windows10.0.19041.0
dotnet test tests\PeerToPeerLending.Tests\PeerToPeerLending.Tests.csproj
dotnet test tests\LoanShark.Api.Tests\LoanShark.Api.Tests.csproj
```

App Store submission is not implied by a successful build: iOS releases still require Apple signing and a Mac build environment, plus production API/authentication configuration and review of the isiZulu translations.

## Community matching boundaries

Loan requests and lending offers are separate records. The product is designed to help community members discover each other's stated requests and offers directly, with minimal friction; this does not assert that the service removes any legally defined intermediary role or compliance obligations. A match preview compares stated amount, annual rate, maximum term, region, and purpose; the API returns stable reason codes and a deterministic ranking. The preview does not contact either party, verify or reserve funds, assess affordability, approve a loan, create a contract, transfer money, or determine repayment. Funding remains an explicit action through the existing loan detail flow and wallet/ledger path.

The current 20% maximum stated annual rate is a temporary product guardrail, not a legal-rate determination or legal advice. Older requests without region and purpose are retained but are not matchable until those criteria are provided. The marketplace page includes English and isiZulu text; all isiZulu wording requires native-speaker review before launch.

---

## Platform release notes

The MAUI client is part of the canonical solution and uses the offline-first marketplace as its primary UI. Store submission still needs a publisher-approved production application ID, configured production API and Entra settings, platform signing, and review of the isiZulu translations. iOS builds and signing require macOS and Apple tooling.

---

## 🏛️ Architecture Decision Records (ADR) & The BTB Approach

We follow the **Better Than Best (BTB)** approach. We believe that what was considered the "best practice" yesterday can always be improved upon today. We maintain an open, infinite loop of betterment, continually optimizing our architecture even into production.

Our critical architectural choices, including lessons learned from cloud deployments and framework gotchas, are documented in our ADRs:
- [ADR 0001: Adopt the "Better Than Best" (BTB) Approach](docs/adr/0001-adopt-better-than-best-btb-approach.md)
- [ADR 0002: Use Azure SQL Entra ID (Managed Identities) Authentication](docs/adr/0002-use-azure-sql-entra-id-managed-identities.md)
- [ADR 0003: Disable Blazor Prerendering for Auth-Dependent JSInterop](docs/adr/0003-disable-blazor-prerendering-for-auth-interop.md)
- [ADR 0004: Standardize FluentUI Event Bindings](docs/adr/0004-standardize-fluentui-event-bindings.md)
- [ADR 0005: Manage Environment-Specific EF Core Migrations](docs/adr/0005-manage-environment-specific-ef-core-migrations.md)

