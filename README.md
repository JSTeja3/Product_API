# Product API

A layered ASP.NET Core Web API for product and basic order management.
The Product API supports product creation, retrieval, search, filtering,
pagination, and partial updates, with product version and
lifecycle-state fields.

------------------------------------------------------------------------

## 🛠️ Tech Stack

-   **ASP.NET Core Web API (.NET 10)**
-   **C#**
-   **Swagger / OpenAPI**
-   **Entity Framework Core 10**
-   **SQL Server**
-   **DotNetEnv** for loading local environment variables
-   **xUnit** for automated tests
-   **Moq** for mocking dependencies in unit tests
-   **Microsoft.AspNetCore.Mvc.Testing** for API integration-test
    support
-   **Visual Studio Code**

------------------------------------------------------------------------

## 🧠 Key Concepts Applied

-   Layered Architecture (Controller → Service → Repository)
-   SOLID Principles
-   Repository Pattern
-   Dependency Injection
-   Async / Await
-   EF Core (`AsNoTracking`, `Include`, migrations, entity
    configuration)
-   DTOs for API requests and responses
-   Middleware Pipeline
-   Centralized Exception Handling
-   JWT Bearer Authentication and Authorization
-   Product Versioning and Lifecycle States
-   Pagination and Filtering
-   Structured Logging
-   Unit Testing and Integration Testing

------------------------------------------------------------------------

## 📘 Features

### 📦 Product Management

-   Create products using a request DTO.
-   Generate a business `ProductId` in the `YYYY-NNNN` format (for
    example, `2026-0001`).
-   Retrieve a product by its business `ProductId`.
-   Search products by name.
-   Retrieve products with pagination and optional category filtering.
-   Partially update a product's name, category, and/or quantity using
    `PATCH`.
-   Restrict updates to products in the `Draft` state.
-   Delete a product using its database ID.

### 🔄 Product Versioning and Lifecycle

Each product record includes a version and a lifecycle state.

Available states:

-   `Draft` (`10`)
-   `Designed` (`20`)
-   `Approved` (`30`)
-   `Archived` (`120`)
-   `Inactive` (`130`)

The database enforces a unique combination of `ProductId` and `Version`,
allowing a business product identifier to be associated with multiple
versions.

> The current implementation creates products at version `1` in the
> `Draft` state. The lifecycle states are defined in the model; complete
> state-transition workflows and creation of subsequent versions are not
> yet implemented.

### 🧾 Order Management

-   Retrieve orders.
-   Create an order through the order endpoint.
-   Includes an endpoint for simulating concurrent order requests.

> Order-related code remains in the project. The current `OrderService`
> does not perform the earlier stock-validation workflow, so stock
> availability and overselling prevention should not be considered
> implemented features.

### 🔐 Authentication & Authorization

-   JWT Bearer authentication is configured in the API.
-   Tokens are validated using the signing key, issuer, audience, and
    token lifetime.
-   Endpoints decorated with `[Authorize]` require an authenticated
    request.
-   Role-based authorization is used on selected endpoints.

The Product API validates JWTs; token creation and refresh-token
management are not implemented in this API.

### 🗄️ Database Integration

-   SQL Server is configured as the active EF Core database provider.
-   `AppDbContext` manages the `Products` and `Orders` entities.
-   Entity configuration is separated into the `Data/Configurations`
    folder.
-   EF Core migrations are included in the project.
-   Read queries use `AsNoTracking()` where appropriate.

The InMemory EF Core package is still referenced in the project file,
but the application is configured to use SQL Server.

### ⚠️ Centralized Exception Handling

Custom exceptions are mapped to HTTP responses by `ExceptionMiddleware`:

-   `BadRequestException` → `400 Bad Request`
-   `NotFoundException` → `404 Not Found`
-   `ConflictException` → `409 Conflict`
-   Other exceptions → `500 Internal Server Error`

The error response includes a message, timestamp, and request path.
Unexpected errors return a generic message rather than exposing
exception details.

### 📝 Logging

-   Request method and path are logged by `LoggingMiddleware`.
-   Response status code and elapsed request time are logged.
-   Application services use `ILogger` for business-operation logging.

### ⚡ Caching

A basic in-memory `ProductCacheService` using a dictionary is registered
with dependency injection. Product retrieval currently goes directly
through the repository, so a cache-aside read flow and cache
invalidation are not active in the current implementation.

------------------------------------------------------------------------

## 🏗️ Architecture

Current layered architecture:

**Controller → Service → Repository → EF Core → SQL Server**

Responsibilities:

-   **Controllers:** Handle HTTP requests and responses.
-   **Services:** Apply business rules and map entities to response
    DTOs.
-   **Repositories:** Perform data access through EF Core.
-   **AppDbContext:** Provides access to the SQL Server database.
-   **Middlewares:** Handle request logging and centralized exception
    responses.

------------------------------------------------------------------------

## 📂 Project Structure

``` text
Product_API
│
├── Controllers
│   ├── ProductController.cs
│   └── OrderController.cs
│
├── DTOs
│   ├── Requests
│   │   ├── CreateProductRequest.cs
│   │   └── UpdateProductRequest.cs
│   └── Responses
│       ├── CreateProductResponse.cs
│       └── GetProductResponse.cs
│
├── Data
│   ├── Configurations
│   │   └── ProductConfiguration.cs
│   └── AppDbContext.cs
│
├── Exceptions
│   ├── BadRequestException.cs
│   ├── ConflictException.cs
│   └── NotFoundException.cs
│
├── Interfaces
│   ├── Repositories
│   │   ├── IOrderRepository.cs
│   │   └── IProductRepository.cs
│   └── Services
│       ├── IOrderService.cs
│       ├── IProductCacheService.cs
│       └── IProductService.cs
│
├── Middlewares
│   ├── ExceptionMiddleware.cs
│   └── LoggingMiddleware.cs
│
├── Migrations
│   ├── InitialProductSchema
│   ├── UpdateStateColumnName
│   ├── ChangeQuantityToInt
│   └── AppDbContextModelSnapshot.cs
│
├── Models
│   ├── BaseEntity.cs
│   ├── Order.cs
│   ├── PagedResponse.cs
│   ├── Product.cs
│   └── ProductState.cs
│
├── Repository
│   ├── OrderRepository.cs
│   └── ProductRepository.cs
│
├── Services
│   ├── OrderService.cs
│   ├── ProductCacheService.cs
│   └── ProductService.cs
│
├── Product_API.UnitTests
│   ├── IntegrationTests
│   │   ├── ProductApiFactory.cs
│   │   └── ProductApiTests.cs
│   └── Services
│       └── ProductServiceTests.cs
│
├── Program.cs
├── Product_API.csproj
├── Product_API.sln
├── appsettings.json
├── appsettings.Development.json
├── .env
└── README.md
```

------------------------------------------------------------------------

## Implemented endpoints

The Product controller uses the `api/product` route prefix.

### ✅ Products

-   `GET /api/product` --- Retrieve all products.
-   `POST /api/product` --- Create a product.
-   `GET /api/product/{productId}` --- Retrieve the latest version for a
    business ProductId.
-   `PATCH /api/product/{productId}` --- Partially update a product.
-   `GET /api/product/search?name={value}` --- Search products by name.
-   `DELETE /api/product/{id}` --- Delete a product by its database ID.
-   `GET /api/product/filters?pageNumber={value}&pageSize={value}&category={value}`
    --- Retrieve a paginated, optionally category-filtered product list.

### ✅ Orders

-   `GET /orders` --- Retrieve orders.
-   `POST /orders?productId={value}&quantity={value}` --- Create an
    order.
-   `POST /orders/simulate-concurrent-orders` --- Run the
    concurrent-order simulation endpoint.

------------------------------------------------------------------------

## 🧪 Testing

The solution includes a separate `Product_API.UnitTests` project
targeting .NET 10.

### Unit Tests

-   **xUnit** is used as the test framework.
-   **Moq** is used to mock repository, cache-service, and logger
    dependencies.
-   `ProductServiceTests` covers service behavior such as product
    retrieval, product creation and ID generation, partial updates,
    validation exceptions, search, pagination, and deletion.

### Integration Tests

The project contains `ProductApiFactory.cs` and `ProductApiTests.cs`
under the `IntegrationTests` folder and references
`Microsoft.AspNetCore.Mvc.Testing` for hosting the API during
integration tests.

Run the test project from the solution directory:

``` bash
dotnet test Product_API.UnitTests/Product_API.UnitTests.csproj
```

------------------------------------------------------------------------

## 🚀 Local Setup

### Prerequisites

-   .NET 10 SDK
-   SQL Server (a local SQL Server instance or a Docker container)
-   EF Core CLI tools

### Configure the database and JWT settings

The application loads environment variables through `DotNetEnv`.
Configure the following values in your local `.env` file or environment:

``` env
ConnectionStrings__DefaultConnection=Server=localhost,1433;Database=replikeaDB;User Id=sa;Password=<YOUR_PASSWORD>;TrustServerCertificate=True;
JWT_KEY=<YOUR_SECRET_KEY>
JWT_ISSUER=<YOUR_JWT_ISSUER>
JWT_AUDIENCE=<YOUR_JWT_AUDIENCE>
```

Use your own SQL Server credentials and a sufficiently long secret key.
Do not commit real credentials or signing keys to source control.

### Apply migrations

``` bash
dotnet ef database update
```

### Run the API

``` bash
dotnet run
```

Open the Swagger UI using the URL printed by the application when it
starts.

------------------------------------------------------------------------

## 🛣️ Roadmap

-   Complete product lifecycle state-transition workflows.
-   Implement creation and archival of subsequent product versions.
-   Complete document association and document-version management.
-   Revisit caching with a production-ready cache provider when needed.
-   Expand unit and integration test coverage.
