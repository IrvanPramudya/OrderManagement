# Order Management API

A RESTful API built with ASP.NET Core 9 and Entity Framework Core for managing customer orders, order items, and product inventory.

## Features

- Create orders with multiple items.
- Retrieve all orders with pagination.
- Retrieve order details by ID.
- Filter orders by status, customer, and date range.
- Sort orders by supported fields.
- Update order status.
- Idempotency handling for order creation and cancellation.
- Optimistic concurrency control using RowVersion.
- Product stock management.
- Swagger API documentation.
- Unit and integration tests.

## Technologies

- C#
- ASP.NET Core 9
- Entity Framework Core
- SQL Server LocalDB
- xUnit
- Swagger / OpenAPI

## Project Structure

```text
OrderManagement/
├── OrderManagement.Api/
│   ├── Controllers/
│   ├── Data/
│   ├── DTOs/
│   ├── Entities/
│   ├── Exceptions/
│   ├── Middleware/
│   ├── Migrations/
│   ├── Services/
│   ├── Utilities/
│   ├── Program.cs
│   └── appsettings.json
├── OrderManagement.Tests/
│   ├── Integration/
│   └── Unit/
├── SQL/
│   └── Query1.sql
├── OrderManagemen.sln
└── README.md
```

## Requirements

- .NET 9 SDK
- SQL Server LocalDB
- Entity Framework Core CLI

Install EF Core CLI if it is not already installed:

```bash
dotnet tool install --global dotnet-ef
```

## Database Configuration

The default connection string is configured in:

`OrderManagement.Api/appsettings.json`

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=OrderManagementDb;Integrated Security=True;Connect Timeout=30;Encrypt=False;"
  }
}
```

Update the connection string if you use a different SQL Server instance.

## Installation and Setup

Clone the repository:

```bash
git clone <repository-url>
cd OrderManagement
```

Restore dependencies:

```bash
dotnet restore
```

Apply database migrations:

```bash
dotnet ef database update --project OrderManagement.Api
```

## Run the Application

```bash
dotnet run --project OrderManagement.Api
```

Open Swagger UI using the HTTPS URL displayed in the terminal:

```text
https://localhost:<port>/swagger
```

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/Orders` | Create a new order |
| GET | `/api/Orders` | Retrieve orders with filtering and pagination |
| GET | `/api/Orders/{orderId}` | Retrieve an order by ID |
| PATCH | `/api/Orders/{id}/status` | Update order status |

## Testing

Run all tests:

```bash
dotnet test
```

Build the solution:

```bash
dotnet build
```

## Test Results

The project has been tested with the following results:

- Build: Successful
- Unit and integration tests: 15 passed
- Failed tests: 0
- Build warnings: 0

## Order Status

| Value | Status |
|---|---|
| 1 | Pending |
| 2 | Confirmed |
| 3 | Cancelled |
| 4 | Shipping |
| 5 | Delivered |