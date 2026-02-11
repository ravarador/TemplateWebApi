# Template Web API (.NET 8)

Production-ready ASP.NET Core Web API with SQL Server, EF Core, JWT authentication with refresh tokens, Users and Roles CRUD, pagination, global exception handling, logging, and validation.

## Structure

- **Domain** – Entities (User, Role, RefreshToken, UserRole), repository interfaces
- **Application** – DTOs, service interfaces, FluentValidation validators, common models (Result, PagedResult)
- **Infrastructure** – EF Core DbContext, repositories, JWT TokenService, Auth/User/Role services
- **WebAPI** – Controllers, exception middleware, validation filter, JWT and DI configuration

## Setup

1. **Connection string**: Update `appsettings.json` (or use User Secrets in development) with your SQL Server connection string. Default uses LocalDB: `(localdb)\\mssqllocaldb`.

2. **JWT secret**: In production, set `JwtSettings:Secret` to a secure key (min 32 characters). Do not commit secrets to source control.

3. **Run migrations** (optional; app applies migrations on startup):
   ```bash
   dotnet ef database update --project src/Infrastructure --startup-project src/WebAPI
   ```

4. **Run the API**:
   ```bash
   dotnet run --project src/WebAPI
   ```

## API Endpoints

### Auth (no JWT required)
- `POST /api/auth/register` – Register (body: Email, UserName, Password, FirstName?, LastName?)
- `POST /api/auth/login` – Login (body: Email, Password)
- `POST /api/auth/refresh` – Refresh tokens (body: AccessToken, RefreshToken)
- `POST /api/auth/revoke` – Revoke refresh token (requires JWT; body: Token)

### Users (JWT required; Admin for create/update/delete)
- `GET /api/users?pageNumber=1&pageSize=10` – Paginated list
- `GET /api/users/{id}` – Get by id
- `POST /api/users` – Create (Admin)
- `PUT /api/users/{id}` – Update (Admin)
- `DELETE /api/users/{id}` – Delete (Admin)

### Roles (JWT required; Admin for create/update/delete)
- `GET /api/roles?pageNumber=1&pageSize=10` – Paginated list
- `GET /api/roles/all` – All roles (e.g. for dropdowns)
- `GET /api/roles/{id}` – Get by id
- `POST /api/roles` – Create (Admin)
- `PUT /api/roles/{id}` – Update (Admin)
- `DELETE /api/roles/{id}` – Delete (Admin)

## Seed Data

On first run, the database is seeded with **Admin** and **User** roles. Create the first user via `POST /api/auth/register`, then assign the Admin role to that user via the Users API (or by adding a seed user with Admin role in code).

## Swagger

In Development, Swagger UI is at `/swagger`. Use "Authorize" with a Bearer token from login/register/refresh.
