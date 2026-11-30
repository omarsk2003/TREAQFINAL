# TREAQ

TREAQ is a pharmacy delivery and management web application built with ASP.NET Core MVC. Customers can discover pharmacies and medicines, manage a cart, apply a promo code, place orders, and track them. Pharmacy owners and employees manage inventory and orders; administrators manage users and support.

## Features

- Customer registration, login, profile, addresses, and role based access
- Pharmacy discovery, medicine search, categories, and map views
- Cart, promo codes, checkout, pickup or delivery, and order tracking
- Pharmacy dashboard, inventory, employees, and order status management
- Admin dashboard and customer support conversations
- Development demo data covering all order statuses

## Technologies used

- C#, ASP.NET Core MVC, Razor Views, and .NET 8
- Entity Framework Core 8 and ASP.NET Core Identity
- SQLite for local development; SQL Server configuration for other environments
- HTML, CSS, JavaScript, Bootstrap, jQuery, jQuery Validation, and ApexCharts
- Leaflet and OpenStreetMap for map views
- xUnit, ASP.NET Core TestServer, and integration/API tests

## Run locally

Install the .NET 8 SDK or a newer compatible SDK. From the repository root:

```powershell
dotnet restore Traeq/Traeq.csproj
dotnet run --project Traeq/Traeq.csproj --launch-profile http
```

Open <http://localhost:5264>. The development profile creates `Traeq/.local/traeq.db` and local data protection keys automatically. The `.local` directory is ignored by Git. No SQL Server setup is needed for the local demo.

To connect to SQL Server, remove `ConnectionStrings:SqliteConnection` from `Traeq/appsettings.Development.json` and update `DefaultConnection`. The existing SQL Server migrations are in `Traeq/Migrations`.

## Demo accounts and data

Demo accounts and records are created only in Development mode. Restarting the app does not duplicate them.

| Role | Username | Password |
| --- | --- | --- |
| Customer | `demo.customer` | `Demo@1234` |
| Pharmacy owner | `demo.pharmacy` | `Demo@1234` |
| Second pharmacy owner | `demo.pharmacy2` | `Demo@1234` |
| Pharmacy employee | `demo.employee` | `Demo@1234` |
| Admin | `admin` | `Admin@123` |

The demo includes two pharmacies, five medicines, an address and cart, promo code `DEMO10`, and orders in Pending, Accepted, Ready, OutForDelivery, Completed, Rejected, and Canceled states.

To try a full order cycle, sign in as `demo.customer`, browse medicines, add an item to the cart, apply `DEMO10`, and check out. Sign in as `demo.pharmacy` to accept the order and advance its status. The employee account can access the pharmacy dashboard and inventory. The admin account can review users and support flows.

## Tests

The repository includes `UnitTests`, `IntegrationTests`, and `ApiTests` projects. Run them with `dotnet test` from the solution or each test project.

> Demo credentials are for local development only. Change the seeded admin password before deploying publicly.
