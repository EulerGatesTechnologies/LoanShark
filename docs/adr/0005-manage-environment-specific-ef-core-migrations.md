# ADR 0005: Manage Environment-Specific EF Core Migrations

## Status
Accepted

## Context
When deploying the LoanShark API to Azure Container Apps, we encountered a 500 Internal Server Error upon registration. The root cause was that the Azure SQL database lacked the necessary tables. Our `db.Database.EnsureCreated()` (and subsequent migration execution logic) was guarded inside an `if (app.Environment.IsDevelopment())` block, meaning it never executed in the production cloud environment.

The current API startup path called `EnsureCreated()` unconditionally. That API does not apply or track EF Core migrations and can leave an existing database without later schema changes.

## Decision
Use EF Core migrations, not `EnsureCreated()`. The API applies migrations only when the explicit `ApplyMigrationsOnStartup` configuration flag is true. The Aspire AppHost enables this for its local database. Production deployments must apply migrations through a controlled release step or explicitly enable the flag for a single migration instance before serving traffic.

## Consequences
- **Positive:** Existing databases receive versioned schema changes, and local Aspire development initializes through the same migration history.
- **Negative:** Deployments must deliberately apply migrations. Enabling startup migrations on multiple live instances can cause locks or races; use a single release task where possible.