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
- Open a Pull Request into the `develop` branch.
- Do not push directly to `main` or `develop`.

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

### 3. Demo Rollback Evidence

Rollback was tested manually by temporarily throwing an exception before `CommitAsync()`.

```csharp
// Temporary rollback test only
throw new Exception("Demo rollback");
```

Payment rollback test:

1. Use a `CONFIRMED` sales order.
2. Record current payment list and `PaymentStatus`.
3. Call `POST /api/sales-orders/{id}/payments`.
4. Throw the demo exception before `CommitAsync()`.
5. Check the database again.

Expected rollback result:

- No payment record is inserted.
- Sales order `PaymentStatus` is unchanged.

Commit verification after removing the exception:

- Payment record is inserted.
- Sales order `PaymentStatus` is updated to `PARTIAL` or `PAID`.

Sales order confirm rollback was also verified:

- Sales order status remains `DRAFT`.
- `ConfirmedAt` remains `null`.
- Inventory quantity is unchanged.
- No stock transaction is created.

### 4. Why Transaction Is Needed

Without transaction, one step could succeed while a later step fails, leaving the database in an inconsistent state.

Example risk:

- Inventory deducted successfully.
- Payment inserted successfully.
- Order status update fails.

With transaction, all steps are committed together or rolled back together.

## Authentication and Roles Assignment

When a new user registers, the system does not assign any default role automatically.

The user can still log in and receive a JWT access token, but the token will not contain role claims until an administrator assigns roles to that user.

APIs protected by role-based policies such as `AdminOnly`, `CanManageInventory`, `CanCreateSalesOrder`, and `CanViewAccounting` require appropriate roles. A newly registered user without roles will not be able to access those APIs and will receive `403 Forbidden`.

Roles should be assigned by an administrator through the role management APIs.

### Seeded Admin Account

The database seed creates the default roles and one administrator account for testing role-based authorization.

Seeded roles:

- `ADMIN`
- `MANAGER`
- `STAFF`
- `ACCOUNTANT`

Default admin login:

```json
{
  "email": "admin@gmail.com",
  "password": "12345678"
}
```

The seeded admin account is assigned the `ADMIN` role automatically, so it can call admin-only APIs such as:

```http
POST /api/users/{id}/roles
PUT /api/users/{id}/roles
DELETE /api/users/{id}/roles
```

Use `POST` to add one role, `PUT` to replace all current roles with one new role, and `DELETE` to remove a role from the user.

Role assignment request uses an enum value, so Swagger shows a fixed role selection instead of free text:

```json
{
  "roleName": "STAFF"
}
```

Role list API is available for authenticated users with one of the seeded roles:

```http
GET /api/roles
```

After logging in as the seeded admin, copy the JWT access token from the login response and use it in Swagger with the Bearer authorization scheme.

### Role Policy Mapping

Role-based policies are mapped as follows:

| Policy | Allowed roles | Main APIs |
| --- | --- | --- |
| `AdminOnly` | `ADMIN` | Role assignment APIs |
| `CanCreateSalesOrder` | `ADMIN`, `STAFF` | `POST /api/sales-orders` |
| `CanManageInventory` | `ADMIN`, `STAFF` | `POST /api/inventory/import`, `POST /api/inventory/export`, `POST /api/purchase-orders` |
| `CanViewInventory` | `ADMIN`, `STAFF` | `GET /api/inventory/products/{productId}`, `GET /api/inventory/transactions` |
| `CanApproveOrders` | `ADMIN`, `MANAGER` | Sales order and purchase order confirm/cancel APIs |
| `CanViewAccounting` | `ADMIN`, `ACCOUNTANT` | Sales order payment APIs and accounting/reporting APIs |
| `CanViewRoles` | `ADMIN`, `MANAGER`, `STAFF`, `ACCOUNTANT` | `GET /api/roles` |

### Role-based Authorization Test Cases

Use the seeded admin account to assign roles to test users, then log in as each user and verify the following role-based access rules.

| Role | Test action | Expected result |
| --- | --- | --- |
| `ADMIN` | Call role assignment APIs: `POST /api/users/{id}/roles`, `PUT /api/users/{id}/roles`, `DELETE /api/users/{id}/roles` | Success because `ADMIN` has full role management permission |
| `ADMIN` | Create sales order, import/export inventory, confirm/cancel orders, and access payment APIs | Success because `ADMIN` is allowed by all main role-based policies |
| `MANAGER` | Confirm or cancel sales orders: `POST /api/sales-orders/{id}/confirm`, `POST /api/sales-orders/{id}/cancel` | Success because `MANAGER` is allowed by `CanApproveOrders` |
| `MANAGER` | Confirm or cancel purchase orders: `POST /api/purchase-orders/{id}/confirm`, `POST /api/purchase-orders/{id}/cancel` | Success because `MANAGER` is allowed by `CanApproveOrders` |
| `MANAGER` | Call role assignment APIs | `403 Forbidden` because `MANAGER` is not allowed by `AdminOnly` |
| `STAFF` | Create a sales order: `POST /api/sales-orders` | Success because `STAFF` is allowed by `CanCreateSalesOrder` |
| `STAFF` | Import inventory: `POST /api/inventory/import` | Success because `STAFF` is allowed by `CanManageInventory` |
| `STAFF` | Export inventory: `POST /api/inventory/export` | Success because `STAFF` is allowed by `CanManageInventory` |
| `STAFF` | View inventory: `GET /api/inventory/products/{productId}`, `GET /api/inventory/transactions` | Success because `STAFF` is allowed by `CanViewInventory` |
| `STAFF` | Confirm or cancel sales orders and purchase orders | `403 Forbidden` because `STAFF` is not allowed by `CanApproveOrders` |
| `ACCOUNTANT` | View sales order payments: `GET /api/sales-orders/{id}/payments` | Success because `ACCOUNTANT` is allowed by `CanViewAccounting` |
| `ACCOUNTANT` | Create sales order payments: `POST /api/sales-orders/{id}/payments` | Success because current payment APIs use `CanViewAccounting` |
| `ACCOUNTANT` | Create sales orders or manage inventory | `403 Forbidden` because `ACCOUNTANT` is not allowed by `CanCreateSalesOrder` or `CanManageInventory` |
| User without role | Call any API protected by a role-based policy | `403 Forbidden` because the access token does not contain any role claim |

## Purchase Order Cancellation Rule

A purchase order can only be cancelled while it is still in `DRAFT` status.

Once a purchase order is confirmed, the system imports the ordered quantities into inventory and creates stock transaction records. Therefore, cancelling a confirmed purchase order is blocked to prevent inventory inconsistency.

Attempting to cancel a confirmed purchase order returns `400 Bad Request` with the message:

`Confirmed purchase order cannot be cancelled.`

If business requirements later allow cancelling confirmed purchase orders, the system must implement inventory reversal and corresponding stock transaction logs inside a database transaction.

## Sales Order Cancellation Rule

A sales order can only be cancelled while it is still in `DRAFT` status.

Once a sales order is confirmed, the system deducts the ordered quantities from inventory and creates stock transaction records. Therefore, cancelling a confirmed sales order is blocked by design because the current business rule does not support automatic inventory reversal for confirmed sales orders.

Attempting to cancel a confirmed sales order returns `400 Bad Request` with the message:

```text
Confirmed sales order cannot be cancelled.
```

## Challenge 11: Report, Export and Background Job

Challenge 11 adds basic administration reports, sales report export, and a daily summary background job.

### Report APIs

Available report endpoints:

```http
GET /api/reports/revenue?fromDate=&toDate=
GET /api/reports/inventory-low-stock
GET /api/reports/sales/export
POST /api/jobs/daily-summary/run
```

Revenue report calculates total confirmed sales orders, total revenue, and average order value for the optional date range.

Low-stock report returns products where current inventory quantity is less than or equal to the product minimum stock level.

Sales export generates an Excel report from `Template_Report/Sales_Report_Template.xlsx` and returns it as a downloadable file.

### Daily Summary Background Job

The application includes a daily background job for generating summary data.

The job is implemented with ASP.NET Core `BackgroundService` in `BackgroundJobs/DailySummaryBackgroundJob.cs` and registered in `Program.cs` using `AddHostedService`.

The job runs automatically every day at **16:40 Vietnam time** using the `SE Asia Standard Time` time zone.

Automatic execution flow:

1. The application starts.
2. `DailySummaryBackgroundJob` starts with the ASP.NET Core host.
3. The job calculates the delay until 16:40 Vietnam time.
4. The job waits using `Task.Delay`.
5. A scoped `IDailySummaryService` is resolved.
6. The service generates the daily summary for the current date.
7. Existing summary data for the same date is skipped to avoid duplicate records.
8. The result is logged.

Manual execution is available through:

```http
POST /api/jobs/daily-summary/run
```

### Summary Data

The `DailySummaries` table stores:

- `SummaryDate`
- `TotalOrders`
- `TotalRevenue`
- `PaidOrders`
- `UnpaidOrders`
- `PartiallyPaidOrders`
- `LowStockProducts`
- `ExecutedAt`
- `Status`
- `ErrorMessage`

### Logging

The background job logs startup, next scheduled delay, successful execution results, and unexpected errors. When an exception occurs, the job logs the error through `ILogger` and continues waiting for the next scheduled execution.
