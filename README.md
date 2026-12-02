# KINETIC

An accessories store built with ASP.NET Core MVC (.NET 10), EF Core, SQL Server and Identity.
Portfolio demo: orders are not real. Cash on delivery only.

## Features
- Shop with filters, live search, product pages with options, reviews, wishlist
- Cart in a side panel, suggestions ("You may also like"), coupons, checkout
- Order tracking timeline and status emails (received, confirmed, shipped, delivered, cancelled)
- Admin panel: products, photos, categories, orders, coupons, shipping, reviews
- Light and dark theme, mobile friendly

## Security
Admin-only pages, anti-forgery token on every POST, owner-only orders, login lockout,
password rules, upload checks (real file type, size, count), rate limiting, security headers.

## Tests
228 automated tests (xUnit, in-memory database, no real emails): `dotnet test`

## Run it
1. Add User Secrets to the AccessoriesStore project:
```json
{
  "ConnectionStrings": { "conString": "Server=.\\SQLEXPRESS;Database=Kinetic;Integrated Security=True;TrustServerCertificate=True;" },
  "EmailSettings": { "UserName": "", "Password": "" },
  "Seed": { "AdminEmail": "admin@example.com", "AdminPassword": "choose-a-strong-password-1" }
}
```
2. `dotnet run --project AccessoriesStore` (the database is created and filled on first start)

## Screenshots
[add 3 or 4 screenshots later: home, product, cart panel, admin]