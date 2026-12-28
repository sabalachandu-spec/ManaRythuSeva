# Mana Rythu Seva API

The API uses Entity Framework Core with PostgreSQL. Apply `database/create_core_tables.sql` to the configured database before starting the API.

## Local configuration

Set the database connection string and a base64-encoded JWT signing key (at least 32 decoded bytes) with .NET user secrets:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mana_rythu_seva;Username=postgres;Password=<your-password>"
dotnet user-secrets set "Authentication:Jwt:Key" "<base64-encoded-random-key>"
```

The issuer, audience, and token lifetime are configured in `appsettings.json`. Do not put database passwords or signing keys in checked-in configuration.
Add the deployed web application's origin to `Cors:AllowedOrigins`; the checked-in value allows the local Angular development server.

Run the API from the repository root:

```powershell
dotnet run --project backend/ManaRythuSeva.Api
```

## Authentication and roles

Register with `POST /api/auth/register` using a `farmer` or `buyer` role, then send the returned access token as `Authorization: Bearer <token>`. Registration creates the corresponding profile. Admin accounts cannot self-register; provision them through a trusted operator process.

Role restrictions:

- Farmers manage their profiles and listings, decide offers for their listings, and advance their orders.
- Buyers manage their profiles, submit offers, view their orders, and cancel pending orders.
- Admins manage commodities and can access administrative listing, offer, and order actions.

## Main routes

- `POST /api/auth/register`, `POST /api/auth/login`
- `/api/farmers`, `/api/buyers`
- `/api/commodities`
- `/api/listings`
- `GET /api/listings/mine` (farmer-owned listings)
- `/api/offers`
- `/api/orders`
- `GET /db/health`
