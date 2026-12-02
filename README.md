# KINETIC: xUnit Demo for Software Verification & Validation

SVV course project: **Learn & Demo a Testing Tool**.
Tool: **xUnit** (.NET unit and integration testing framework).
System under test (SUT): **KINETIC**, an accessories web store built with ASP.NET Core MVC (.NET 10) and EF Core.

Team: Yahia, Ramy, Seif, Mark

## Quick start (about 10 minutes)

You need: **.NET 10 SDK** and **Git**. You do **not** need SQL Server, because the tests use an in-memory database and a fake email service.

```
git clone https://github.com/yayaass/KINETIC-TestingDemo.git
cd KINETIC-TestingDemo
dotnet test
```

Expected result: `total: 246, failed: 0, succeeded: 246`.

To run only the course-technique tests:

```
dotnet test --filter CouponBoundaryTests
```

## What is the SUT?

KINETIC is a small but real store: cart, checkout, coupons, orders, stock, admin panel and security rules.
The demo focuses on one part with clear business rules: **coupon validation** (`CouponService.Validate` in `AccessoriesStore/Data/Services/Implementations/CouponService.cs`).

A coupon is accepted only if it passes these checks, in this order:

1. it exists
2. it is active
3. it is not expired (a coupon that expires today still works)
4. its usage limit is not reached
5. the order total is at least the minimum order amount

## Link to course techniques

The file `AccessoriesStore.Tests/CouponBoundaryTests.cs` applies:

| Technique | Test | Values |
|---|---|---|
| BVA | `Minimum_Order_Boundary` | 0, 1999.99, 2000, 2000.01, 5000 (limit = 2000) |
| BVA | `Usage_Limit_Boundary` | used 0, 4, 5, 6 (limit = 5) |
| BVA | `Expiry_Date_Boundary` | yesterday, today, tomorrow |
| Decision table | `Error_Priority_Decision_Table` | 6 rules for which error message is shown first |

The data-driven tests use xUnit `[Theory]` with `[InlineData]` and `[MemberData]`.

## Demo: a failing test (seeded bug)

The branch `seeded-bug` contains **one deliberate defect** (added by us for the demo):
the minimum order check uses `<=` instead of `<`, so a customer who spends *exactly* the minimum is refused.

```
git checkout seeded-bug
dotnet test
```

Expected result: **1 failed**. Look for:

```
Minimum_Order_Boundary(subtotal: 2000, shouldBeAccepted: True) [FAIL]
Expected: null
Actual:   "This coupon needs a minimum order of 2000 EGP."
```

How to read it: the test name and data tell you which case failed, `Expected` / `Actual` show the difference, and the stack trace gives the test file line.
The older coupon tests still pass with this bug (they use 1000 against a minimum of 2000), and only the boundary test catches it.

Go back to the correct code:

```
git checkout master
dotnet test
```

## Repository layout

- `AccessoriesStore/` : the SUT (ASP.NET Core MVC website)
- `AccessoriesStore.Tests/` : all tests (xUnit, in-memory database, fake email)
- `AccessoriesStore.Tests/CouponBoundaryTests.cs` : new tests written for this course demo

## AI use disclosure

- The KINETIC website code and its original 228 automated tests were built step by step with the help of an AI assistant (Claude by Anthropic), and reviewed and tested by the author.
- `CouponBoundaryTests.cs` (the EP/BVA/decision table tests) and the seeded-bug demo were created with AI assistance. The author can explain every line.
- The `<=` defect is **deliberate** and exists only on the `seeded-bug` branch.

## Sources

- xUnit documentation: https://xunit.net/docs/getting-started/v3/getting-started
- Microsoft docs, integration tests in ASP.NET Core: https://learn.microsoft.com/aspnet/core/test/integration-tests

## Notes

The `master` branch must always show 246 passing tests. Secrets and the live hosting settings are not part of this repository.