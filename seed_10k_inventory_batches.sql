-- ============================================================================
-- OPTIONAL Companion Script: Sync `inventory_batch` for Seeded `product` Rows
-- Run this AFTER seed_10k_products.sql if you want all 10,000 new products
-- to be immediately sellable in POS and display matching Stock + Expiry Date
-- in CabreraPharmacy (which computes saleable stock from `inventory_batch`).
-- ============================================================================

START TRANSACTION;

INSERT INTO `inventory_batch`
  (`product_ID`, `batch_no`, `expiry_date`, `quantity_received`, `quantity_remaining`, `date_received`, `supplier_ID`)
SELECT
  p.`product_ID`,
  CONCAT('CP26-', LPAD(p.`product_ID`, 6, '0')) AS `batch_no`,
  DATE_ADD('2027-03-01', INTERVAL (p.`product_ID` % 730) DAY) AS `expiry_date`,
  p.`stock_quantity` AS `quantity_received`,
  p.`stock_quantity` AS `quantity_remaining`,
  DATE(p.`date_added`) AS `date_received`,
  p.`supplier_ID`
FROM `product` p
WHERE NOT EXISTS (
  SELECT 1 FROM `inventory_batch` ib WHERE ib.`product_ID` = p.`product_ID`
);

COMMIT;

SELECT COUNT(*) AS total_batches, COALESCE(SUM(quantity_remaining), 0) AS total_units
FROM `inventory_batch`;
