# CubaTees

Cuban-themed apparel e-commerce platform — monorepo with two projects:

- **app/server** — .NET 9 REST API (CubaTee.API). Merchandise CRUD, Stripe payments, Printful print-on-demand fulfillment.
- **app/client** — React 18 + Vite + TypeScript storefront. shadcn/ui + Tailwind. Currently hardcoded product data — does NOT connect to the API yet.

## Code Style

- C#: 4-space indentation, primary constructor DI throughout (e.g. `public class Foo(IDep dep)`)
- TypeScript: 2-space indentation, ES modules, functional components only
- Printful models use `System.Text.Json` with `JsonPropertyName` attributes; Stripe uses its own SDK types
- Enums `ShirtColor` and `ShirtSize` stored as strings in Postgres via EF Core conversion

## Workflow

```bash
# Start all services (PostgreSQL, API, UI)
bash scripts/start.sh

# Stop all services
bash scripts/stop.sh

# Database (Docker Compose — port 5434)
docker compose up -d postgres

# Backend
dotnet run --project app/server
dotnet build CubaTee.sln

# Frontend
cd app/client && npm install && npm run dev

# EF Core migrations
dotnet ef migrations add <Name> --project app/server
dotnet ef database update --project app/server

# Lint frontend
cd app/client && npm run lint
```

## Testing

No test projects exist yet.

## Key Integration Flow

Create merchandise → auto-syncs to Stripe (product + price) and Printful (sync product + variants) → customer checks out via Stripe → webhook at `/complete-stripe-checkout` triggers Printful order creation.

## Important Patterns

- `Result<T>` is the shared result wrapper (defined in CheckoutController.cs — IsSuccessful, Data, ErrorMessage)
- MerchandiseVariant SKUs auto-generated as `{productId}-{SIZE}-{COLOR}`
- ReconciliationService cross-references completed Stripe checkouts against Printful orders to find unfulfilled gaps

## Gotchas

- UI checkout is a mock — opens a fake Stripe URL. Real checkout goes through the API's `/start-stripe-checkout`.
- `HandleOrderConfirmation` in CheckoutController has an unused `mockSession` object — the real session comes from the webhook.
- No CORS configured on the API — required before UI can call backend.
- Logs write to `../../logs/` relative to the API project (app/server).
