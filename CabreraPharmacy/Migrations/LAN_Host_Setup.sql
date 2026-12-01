-- ============================================================================
-- CabreraPharmacy — 3-Device LAN Host MySQL Setup Script
-- Run this ONCE on PC #1 (the Host PC running XAMPP / MySQL) as 'root'.
-- ============================================================================
-- Replace 'ChangeThisStrongLanPassword!' with your pharmacy's own strong password.
-- For tighter security, replace '%' with your LAN subnet, e.g. '192.168.1.%'.

CREATE USER IF NOT EXISTS 'cabrera_pos'@'%' IDENTIFIED BY 'ChangeThisStrongLanPassword!';
ALTER USER 'cabrera_pos'@'%' IDENTIFIED BY 'ChangeThisStrongLanPassword!';

-- Also allow local host PC connections with the same credentials
CREATE USER IF NOT EXISTS 'cabrera_pos'@'localhost' IDENTIFIED BY 'ChangeThisStrongLanPassword!';
ALTER USER 'cabrera_pos'@'localhost' IDENTIFIED BY 'ChangeThisStrongLanPassword!';

-- Grant least-privilege runtime permissions on cabreradb (no DROP/ALTER required on LAN clients)
GRANT SELECT, INSERT, UPDATE, DELETE, LOCK TABLES, EXECUTE ON cabreradb.* TO 'cabrera_pos'@'%';
GRANT SELECT, INSERT, UPDATE, DELETE, LOCK TABLES, EXECUTE ON cabreradb.* TO 'cabrera_pos'@'localhost';

FLUSH PRIVILEGES;

-- ============================================================================
-- Read-Only Verification Checks (verify InnoDB + V001 before connecting 3 PCs)
-- ============================================================================
SELECT USER, HOST, PLUGIN FROM mysql.user WHERE USER = 'cabrera_pos';

SELECT TABLE_NAME, ENGINE
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'cabreradb'
ORDER BY TABLE_NAME;

SELECT migration_version, applied_at
FROM cabreradb.pharmacy_feature_migrations
WHERE migration_version = 'V001';
