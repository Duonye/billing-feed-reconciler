-- Copy to runtime-user.private.sql and replace the password in that private file.
-- Run once, as the administrator, after EF migrations. Never log the SQL contents.
USE [master];
CREATE LOGIN [billing_runtime] WITH PASSWORD = 'REPLACE_PRIVATELY', CHECK_POLICY = ON;
GO
USE [Billing];
CREATE USER [billing_runtime] FOR LOGIN [billing_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.Batches TO [billing_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.Attempts TO [billing_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.Payments TO [billing_runtime];
GRANT SELECT, INSERT, UPDATE ON OBJECT::dbo.Findings TO [billing_runtime];
-- sp_getapplock uses the public database principal; no db_owner/DDL permission.
GO
