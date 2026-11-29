--! Reads the disposable test database configuration. No data changes or identifiers supplied by callers.
--! @p0 (bit): debug mode; prints the purpose instead of querying.
-- DEBUG in SSMS: DECLARE @p0 bit = 1;
SET NOCOUNT ON;
IF COALESCE(@p0, 0) = 1
    PRINT 'Read compatibility level, collation and SQL Server major version for the current database.';
ELSE
    SELECT d.compatibility_level, d.collation_name,
        CONVERT(int, SERVERPROPERTY('ProductMajorVersion')) AS ProductMajorVersion
    FROM sys.databases AS d
    WHERE d.name = DB_NAME();
