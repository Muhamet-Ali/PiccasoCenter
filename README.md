# Picasso Salon Management System

A web application for running a barber shop / beauty salon: appointments, open bills (service sessions), payments, VAT-inclusive invoices and business reports. Built with **ASP.NET Core 8 MVC** using **Clean Architecture**, with full **English / Arabic (RTL)** support.

## Features

**Admin panel**
- Dashboard with daily revenue, latest invoices and top employees
- Employee, service category and service management (English and Arabic names)
- Appointment calendar with conflict checks, so one barber cannot be double-booked
- Invoices with VAT breakdown (VAT-inclusive pricing) and configurable tax rates
- Reports: revenue by period, busy hours, employee performance, service analysis

**Barber panel**
- Personal appointment list with a badge for new appointments
- Open a bill for a customer, add or remove services, take partial payments (cash or card)
- Complete the bill, which creates the payment and invoice in one step

## Technical highlights

- **Clean Architecture:** `Domain` → `Application` (DTOs, interfaces) → `Infrastructure` (EF Core, repositories, services) → `PicassoSystem` (MVC web app)
- **Repository and service layers** registered through dependency injection
- **Concurrency control:** serializable transactions and SQL application locks keep billing and reports consistent when several requests arrive at the same time
- **Idempotent operations:** repeating a "complete bill" or "add item" request does not create a duplicate payment or invoice
- **Money rules:** a bill cannot be overpaid, and services cannot be removed below the amount already paid
- **Security:** ASP.NET Core Identity with Admin and Barber roles, account lockout, rate-limited login (HTTP 429) and HttpOnly secure cookies
- **Localization:** resource-based translations, culture stored in a cookie, right-to-left layout for Arabic
- **Testable time:** `TimeProvider` is injected, so date-based logic can be tested

## Tech stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8 MVC |
| Data | Entity Framework Core, SQL Server |
| Auth | ASP.NET Core Identity, role-based authorization |
| UI | Razor views, Bootstrap, Areas (Admin / Berber) |
| Localization | IStringLocalizer, .resx resources (en, ar-AE) |
| Tests | xUnit |

## Project structure

```
PiccasoCenter/
├── Domain/                     # Entities: Appointment, Employee, Service, ServiceSession, Payment, Invoice...
├── Application/                # DTOs and repository/service interfaces
├── Infrastructure/             # AppDbContext, migrations, repositories, services
├── PicassoSystem/              # MVC web app (Areas: Admin, Berber), localization resources
└── Tests/ReportIntegrity.Tests # xUnit tests: billing, VAT, reports, authorization
```

## Getting started

**Requirements:** .NET 8 SDK and SQL Server (Express or LocalDB)

1. Clone the repository
   ```bash
   git clone https://github.com/Muhamet-Ali/PiccasoCenter.git
   cd PiccasoCenter
   ```
2. Set the connection string in `PicassoSystem/appsettings.json` (`ConnectionStrings:DefaultConnection`).
3. Set the default accounts with User Secrets (they are created on first run):
   ```bash
   cd PicassoSystem
   dotnet user-secrets init
   dotnet user-secrets set "DefaultUsers:Admin:Email" "admin@example.com"
   dotnet user-secrets set "DefaultUsers:Admin:Password" "<your-password>"
   dotnet user-secrets set "DefaultUsers:Berber:UserName" "barber1"
   dotnet user-secrets set "DefaultUsers:Berber:Password" "<your-password>"
   ```
4. Create the database and run the app
   ```bash
   dotnet ef database update --project ../Infrastructure --startup-project .
   dotnet run
   ```

## Running tests

```bash
dotnet test
```

The test project covers VAT calculations, partial payments, overpayment rejection, repeated requests and role-based access. SQL integration tests are skipped automatically when no SQL Server instance is available.

## Author

**Muhammet Ali Abdul Celil** · [GitHub](https://github.com/Muhamet-Ali) · [LinkedIn](https://www.linkedin.com/in/muhamet-ali-abdul-jalil-b83519372)
