# KINETIC: BugBug Demo for Software Verification & Validation

SVV course project 12: **Learn & Demo a Testing Tool**.
Tool (assigned by the instructor): **BugBug** (https://bugbug.io), a low-code / no-code end-to-end test automation tool for web apps. You record tests in Chrome and BugBug replays them.
System under test (SUT): **KINETIC**, an accessories web store built with ASP.NET Core MVC (.NET 10), EF Core and SQL Server.

Team: Yahia, Ramy, Seif, Mark

---

## 1. What is in this repository

| Folder / file | What it is |
|---|---|
| `AccessoriesStore/` | The SUT: the KINETIC website (shop, cart, checkout, coupons, orders, stock, admin panel) |
| `bugbug-tests/project_kinetic.zip` | The BugBug project export (14 tests + 1 suite), ready to import into BugBug |
| `bugbug-tests/kinetic/tests/*.bugbug.yaml` | The same 14 tests as readable YAML files (one file per test) |
| `bugbug-tests/seed-test-data.sql` | Creates the test products and coupons the BugBug tests need |
| `AccessoriesStore.Tests/` | xUnit tests (code-level). We use them only to **compare** BugBug with a code-based tool |
| Branch `seeded-bug` | The same code with **one deliberate defect**, used to show a failing test |

---

## 2. Reproduce the demo (about 15 minutes)

### You need
- Windows with **.NET 10 SDK**, **Git** and **SQL Server Express** (`.\SQLEXPRESS`)
- **Google Chrome**
- A free **BugBug** account (sign up at bugbug.io) and the **BugBug Chrome extension**, with **"Allow in Incognito"** turned on (`chrome://extensions` → BugBug → Details)

### Step 1: run the website locally
```
git clone https://github.com/yayaass/KINETIC-TestingDemo.git
cd KINETIC-TestingDemo
dotnet run --project AccessoriesStore
```
Wait for `Now listening on: http://localhost:5148`. **Keep this window open** while testing.
The first run creates the local database `KineticTesting` and 4 starter products. Order emails are turned off locally (`appsettings.Development.json`).

### Step 2: create the test data (once)
In a second CMD window, in the repo folder:
```
sqlcmd -S .\SQLEXPRESS -E -i bugbug-tests\seed-test-data.sql
```
Expected: `Test data created: 3 products and 6 coupons.`
(No `sqlcmd`? Open the file in Visual Studio → SQL Server Object Explorer → `KineticTesting` → New Query, paste and run.)

The tests open product pages by id (`/Shop/Details/5`, `6`, `7` and `2`), so use a **fresh** database. To start again from zero, delete the `KineticTesting` database and repeat steps 1 and 2.

### Step 3: import the tests into BugBug
- Whole project: project list → **Actions menu** → **Import** → upload `bugbug-tests/project_kinetic.zip`.
- Or one test at a time: **Tests** → **Actions menu** → **Import test** → upload a `.bugbug.yaml` file.

### Step 4: run
Open a test and click **Run** (not "Run in cloud": BugBug's cloud servers cannot reach `localhost`).
Or open **Suites → All tests → Run** to run all 14 one after another. Expected: **14 passed**.

---

## 3. The tests

The rules under test live in `AccessoriesStore/Data/Services/Implementations/CouponService.cs` (`Validate`, `CalculateDiscount`) and `CartService.cs` (stock limit). A coupon is checked when the customer clicks **Place order**, in this order: exists → active → not expired → usage limit not reached → order total ≥ minimum.

| # | Test | Owner | Technique | Input | Expected result |
|---|---|---|---|---|---|
| 00 | First test - add to cart | Yahia | (getting started) | any product | product is in the cart |
| 01 | BVA - exactly 1000 - accepted | Yahia | **BVA** (on the boundary) | 1000 EGP cart + `MIN1000` | order placed |
| 02 | BVA - 999 - refused | Yahia | **BVA** (just below) | 999 EGP + `MIN1000` | "This coupon needs a minimum order of 1000.00 EGP." |
| 03 | BVA - 1001 - accepted | Yahia | **BVA** (just above) | 1001 EGP + `MIN1000` | order placed |
| 04 | DT - valid coupon | Yahia | **Decision table** | `VALID10` | order placed |
| 05 | DT - inactive | Yahia | **Decision table** | `OFF10` | "This coupon is not active." |
| 06 | DT - expired | Yahia | **Decision table** | `OLD10` | "This coupon has expired." |
| 07 | DT - usage limit reached | Yahia | **Decision table** | `FULL10` | "This coupon has reached its usage limit." |
| 08 | Ramy - percentage discount | Ramy | **EP** (percentage class) | 1001 EGP + `VALID10` (10 %) | Discount − 100.1 EGP |
| 09 | Ramy - fixed discount | Ramy | **EP** (fixed class) | 999 EGP + `FIXED100` | Discount − 100 EGP |
| 10 | Seif - quantity 5 accepted | Seif | **BVA** (stock = 5) | ring size 7, quantity 5 | "Your cart (5)" |
| 11 | Seif - quantity 6 refused | Seif | **BVA** (stock + 1) | ring size 7, quantity 6 | "Only 5 available in stock (you already have 0 in your cart)." |
| 12 | Mark - lowercase with spaces | Mark | **EP** (valid code typed differently) | `  valid10 ` | order placed |
| 13 | Mark - code does not exist | Mark | **EP** (invalid code) | `VALID11` | "This coupon code doesn't exist." |

BugBug has no built-in loop over a data table (for example a CSV file), so each boundary value or table row is its own small test.

---

## 4. Demo: a failing test (seeded bug)

The branch `seeded-bug` contains **one deliberate defect** (added by us for the demo) in `CouponService.Validate`:
```
if (subtotal <= coupon.MinimumOrderAmount)   // wrong: should be <
```
So a customer who spends **exactly** the minimum is refused.

```
(stop the site with Ctrl+C)
git checkout seeded-bug
dotnet run --project AccessoriesStore
```
Run test **01** in BugBug. Expected: **Failed** on the last step:

```
Assertion failed!
EXPECTED: Thank you! Your order is placed.
OBSERVED: Checkout
```
The screenshot of that step shows the checkout page with "This coupon needs a minimum order of 1000.00 EGP."

How to read it: the red step tells you **where** it failed, Expected/Observed tell you **what** is different, and the screenshot shows **why** (the coupon was refused for a 1000 EGP cart).
Tests 02 (999) and 03 (1001) still pass with the bug: only the test exactly **on** the boundary catches it.

Back to the correct code:
```
(Ctrl+C)
git checkout master
dotnet run --project AccessoriesStore
```
Test 01 passes again.

---

## 5. xUnit tests (for the comparison only)
```
dotnet test
```
Expected on `master`: `total: 265, failed: 0`. On `seeded-bug` the xUnit test `Minimum_Order_Boundary(subtotal: 2000, ...)` fails too. We show this in the report to compare a code-level (white-box) tool with BugBug (black-box, through the browser).

---

## 6. AI use disclosure

- The KINETIC website and its xUnit tests were built step by step with the help of an AI assistant (Claude by Anthropic), and were reviewed and run by the author.
- The BugBug tests were **recorded by our group** in BugBug. The test design (which values and rules to test), `seed-test-data.sql`, this README, the slides, the report, the demo script and the study notes were prepared with help from the same AI assistant. We checked every result by running the tests, and every member can explain their tests.
- The `<=` defect is **deliberate** and exists only on the `seeded-bug` branch.
- The product photos for the 4 starter products are copies of the store's own photos under the file names the seed data expects.

---

## 7. Sources

- BugBug documentation: https://docs.bugbug.io
- Setup and Chrome extension: https://docs.bugbug.io/quick-start/setup-bugbug
- Local runs: https://docs.bugbug.io/running-tests/test-in-your-browser
- Cloud runs and localhost (ngrok page): https://docs.bugbug.io/running-tests/test-your-local-build-or-protected-web-page-using-ngrok
- Assertions: https://docs.bugbug.io/editing-tests/assertions
- Export / import: https://docs.bugbug.io/export-import-and-backup/exporting and https://docs.bugbug.io/export-import-and-backup/importing
- Capabilities and limitations: https://docs.bugbug.io/plans-and-data/capabilities-and-limitations
- Pricing and plan limits: https://bugbug.io/pricing
- xUnit documentation: https://xunit.net

No tutorial or example project was copied. The SUT and the tests are our own.

## Notes
Never run these tests against the live site (https://kineticstore.runasp.net): accepted tests place real orders. Secrets (admin password, email settings) are not in this repository.
