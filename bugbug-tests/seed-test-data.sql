-- =====================================================================
-- KINETIC BugBug demo: test data
-- Run this ONCE on a fresh LOCAL database (KineticTesting), after the
-- site has started one time (so the tables and the 4 starter products exist).
-- It creates the products and coupons the BugBug tests expect.
--
-- The tests open product pages by id:
--   /Shop/Details/2 = Gold Signet Ring (size 7 has 5 in stock)  <- starter product
--   /Shop/Details/5 = BVA Item 999
--   /Shop/Details/6 = BVA Item 1000
--   /Shop/Details/7 = BVA Item 1001
-- NEVER run this on the live database.
-- =====================================================================
USE KineticTesting;
SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM Products WHERE Id IN (5, 6, 7))
BEGIN
    RAISERROR('Products 5, 6 or 7 already exist. Use a fresh database (see README).', 16, 1);
    RETURN;
END

DECLARE @cat INT = (SELECT TOP 1 Id FROM Categories WHERE Name = 'Keychains');

-- ---------- 3 products for the boundary tests (one variant each, stock 1000) ----------
SET IDENTITY_INSERT Products ON;
INSERT INTO Products (Id, Name, Description, Material, Price, SalePrice, IsBestSeller, IsNewArrival, IsActive, CreatedAt, CategoryId)
VALUES (5, 'BVA Item 999',  'Test product for boundary tests', 'Test',  999, NULL, 0, 0, 1, GETDATE(), @cat),
       (6, 'BVA Item 1000', 'Test product for boundary tests', 'Test', 1000, NULL, 0, 0, 1, GETDATE(), @cat),
       (7, 'BVA Item 1001', 'Test product for boundary tests', 'Test', 1001, NULL, 0, 0, 1, GETDATE(), @cat);
SET IDENTITY_INSERT Products OFF;

INSERT INTO ProductVariants (Size, Color, StockQuantity, ProductId)
VALUES (NULL, NULL, 1000, 5), (NULL, NULL, 1000, 6), (NULL, NULL, 1000, 7);

-- ---------- 6 coupons ----------
-- MIN1000  : fixed 50, minimum order 1000          (BVA tests 01-03)
-- VALID10  : 10 %, no minimum                       (decision table "all rules OK", Ramy, Mark)
-- FIXED100 : fixed 100                              (Ramy)
-- OFF10    : turned off                             (decision table "not active")
-- OLD10    : active but expired yesterday           (decision table "expired")
-- FULL10   : usage limit 1, already used once       (decision table "usage limit reached")
INSERT INTO Coupons (Code, IsPercentage, DiscountValue, MinimumOrderAmount, ExpiryDate, UsageLimit, TimesUsed, IsActive)
VALUES ('MIN1000',  0,  50, 1000, '2027-12-31', 1000, 0, 1),
       ('VALID10',  1,  10,    0, '2027-12-31', 1000, 0, 1),
       ('FIXED100', 0, 100,    0, '2027-12-31', 1000, 0, 1),
       ('OFF10',    1,  10,    0, '2027-12-31', 1000, 0, 0),
       ('OLD10',    1,  10,    0, DATEADD(DAY, -1, CAST(GETDATE() AS DATE)), 1000, 0, 1),
       ('FULL10',   1,  10,    0, '2027-12-31',    1, 1, 1);

PRINT 'Test data created: 3 products and 6 coupons.';
