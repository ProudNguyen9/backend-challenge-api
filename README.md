# Backend Challenge API

Backend Challenge API is an ASP.NET Core Web API project developed for the VietProDev Backend Challenge. The project is the foundation of a Mini ERP system that manages sales, purchasing, inventory, and internal administration.

## Technologies

- .NET 8
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- Swagger / OpenAPI

## Project Structure

```
BackendChallenge.Api
├── Controllers
├── Data
├── Program.cs
├── appsettings.json
└── README.md
```

## Prerequisites

Before running the project, make sure you have installed:

- .NET 8 SDK
- PostgreSQL
- Visual Studio 2022 or Visual Studio Code

## Database Configuration

This project uses PostgreSQL.

Configure the connection string using **User Secrets** or **Environment Variables** instead of storing sensitive information inside `appsettings.json`.

Example:

```text
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=backend_challenge_db;Username=postgres;Password=your_password
```

## Run the Project

Restore packages:

```bash
dotnet restore
```

Build project:

```bash
dotnet build
```

Run application:

```bash
dotnet run
```

## Swagger

After the application starts, open:

```
https://localhost:<port>/swagger
```

Swagger provides interactive API documentation.

## Health Check

Challenge 0 requires a Health Check endpoint.

Example:

```
GET /api/health
```

Expected Response:

```json
{
  "success": true,
  "message": "API is running"
}
```

## Git Workflow

- Create a feature branch for each challenge.
- Open a Pull Request into the `main` branch.
- Do not push directly to `main` .

Example branch:

```
feat/challenge_00_project_setup
```

## Transaction Flow

Challenge 8 uses EF Core transaction to keep sales order, inventory, and payment data consistent.

### 1. Confirm Sales Order

Endpoint:

```http
POST /api/sales-orders/{id}/confirm
```

Flow:

1. Load sales order by `id`.
2. Validate order status and stock availability.
3. Deduct inventory for each item.
4. Create stock transaction logs.
5. Update sales order status to `CONFIRMED`.
6. Save changes inside one EF Core transaction.
7. Commit if everything succeeds.
8. Roll back all changes if any step fails.

Rollback behavior:

- If an error happens after inventory is updated but before commit, EF Core rolls back the entire transaction.
- Inventory quantity stays unchanged.
- No stock transaction is persisted.
- Sales order status remains unchanged.

### 2. Create Payment

Endpoint:

```http
POST /api/sales-orders/{id}/payments
```

Flow:

1. Load the sales order and existing payments.
2. Validate payment amount is greater than 0.
3. Ensure total paid amount does not exceed `TotalAmount`.
4. Insert a new payment record.
5. Update sales order payment status:
   - `UNPAID`
   - `PARTIAL`
   - `PAID`
6. Save changes inside one EF Core transaction.
7. Commit if everything succeeds.
8. Roll back if any step fails.

### 3. Demo Rollback Case

To demonstrate rollback, temporarily throw an exception after inventory or payment has been changed but before `CommitAsync()`.

Example:

```csharp
throw new Exception("Demo rollback");
```

Expected result:

- Database changes are not saved.
- Inventory is not deducted.
- Payment is not inserted.
- Order/payment status is not updated.

### 4. Why Transaction Is Needed

Without transaction, one step could succeed while a later step fails, leaving the database in an inconsistent state.

Example risk:

- Inventory deducted successfully.
- Payment inserted successfully.
- Order status update fails.

With transaction, all steps are committed together or rolled back together.


# Daily Summary Background Job

The application includes a daily background job for generating summary data as part of Challenge 11.

The job is implemented using ASP.NET Core `BackgroundService` in `BackendChallenge.Api/BackgroundJobs/DailySummaryBackgroundJob.cs` and is registered in `Program.cs` using `AddHostedService`.

When the application starts, the ASP.NET Core Host automatically starts the `DailySummaryBackgroundJob`. The job runs continuously in the background, calculates the delay until the next scheduled execution, and generates the daily summary according to the configured schedule.

## Schedule

The job runs automatically every day at **16:40 (Vietnam Time)**.

**Timezone:**

`SE Asia Standard Time`

The scheduling process is as follows:

1. Get the current UTC time.
2. Convert UTC time to Vietnam time.
3. Create today's scheduled execution time at 16:40.
4. If the current time is already past 16:40, schedule the next execution for 16:40 on the following day.
5. Calculate the delay until the next scheduled run.
6. Wait using `Task.Delay`.
7. Once the delay has elapsed, execute the daily summary job.

## Automatic Execution Flow

The background job performs the following steps:

1. The application starts.
2. `Program.cs` registers `DailySummaryBackgroundJob` using `AddHostedService`.
3. The ASP.NET Core Host invokes `ExecuteAsync` in `DailySummaryBackgroundJob`.
4. The job logs that it has started.
5. The job calls `GetDelayUntilNextRun` to calculate the delay until 16:40 Vietnam time.
6. The job waits until the scheduled time.
7. A service scope is created using `IServiceScopeFactory`.
8. The job resolves `IDailySummaryService` from the dependency injection container.
9. The target summary date is determined.
10. The job calls `GenerateDailySummaryAsync`.
11. `DailySummaryService` checks whether a summary already exists for the specified date.
12. If a summary already exists, the job skips execution and returns the status **SKIPPED**.
13. Otherwise, the service retrieves all confirmed sales orders for that day.
14. The service counts products with low inventory.
15. The service calculates the total number of orders, total revenue, paid orders, unpaid orders, and partially paid orders.
16. A new `DailySummary` record is created.
17. The summary is saved to the database.
18. The job logs the execution result.
19. The job returns to the loop and waits for the next scheduled execution.

## Manual Execution via API

In addition to automatic execution, the job can also be triggered manually through the following endpoint:

`POST /api/jobs/daily-summary/run`

Execution flow:

1. The client sends a request to `POST /api/jobs/daily-summary/run`.
2. `JobsController` receives the request.
3. The controller determines the current date.
4. The controller calls `IDailySummaryService.GenerateDailySummaryAsync`.
5. `DailySummaryService` executes the same business logic used by the background job.
6. The service stores the generated summary in the `DailySummaries` table.
7. The API returns the execution result.

This endpoint allows administrators or testers to generate the daily summary immediately without waiting for the scheduled execution at 16:40.

## Summary Data

The job generates a `DailySummary` record for the current day.

The following information is aggregated:

* Total confirmed sales orders
* Total revenue
* Number of paid orders
* Number of unpaid orders
* Number of partially paid orders
* Number of low-stock products

Low-stock products are determined by comparing the current inventory quantity with the product's minimum stock level.

## Database Storage

The generated data is stored in the `DailySummaries` table.

The following fields are saved:

* SummaryDate
* TotalOrders
* TotalRevenue
* PaidOrders
* UnpaidOrders
* PartiallyPaidOrders
* LowStockProducts
* ExecutedAt
* Status
* ErrorMessage

## Logging

The background job records logs for the following events:

* Job started
* Waiting time until the next scheduled execution
* Successful execution
* Failed execution

If an unexpected exception occurs, the system logs the error using `ILogger` and continues waiting for the next scheduled execution.
