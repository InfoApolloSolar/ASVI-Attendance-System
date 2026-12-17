-- NUTECH_EMPLOYEE_DB structure export (READ-ONLY: only SELECT statements, changes nothing)
-- Run with RUN_EXPORT.bat on the PC that hosts SQL Server.
SET NOCOUNT ON;

PRINT '=== 1. TABLES AND COLUMNS ===';
SELECT t.name AS table_name, c.column_id AS col_no, c.name AS column_name,
       ty.name AS data_type, c.max_length, c.is_nullable, c.is_identity
FROM sys.tables t
JOIN sys.columns c ON c.object_id = t.object_id
JOIN sys.types ty ON ty.user_type_id = c.user_type_id
ORDER BY t.name, c.column_id;

PRINT '=== 2. ROW COUNTS ===';
SELECT t.name AS table_name, SUM(p.rows) AS row_count
FROM sys.tables t
JOIN sys.partitions p ON p.object_id = t.object_id AND p.index_id IN (0,1)
GROUP BY t.name ORDER BY t.name;

PRINT '=== 3. PRIMARY KEYS AND UNIQUE KEYS ===';
SELECT t.name AS table_name, i.name AS key_name, i.is_primary_key, c.name AS column_name
FROM sys.indexes i
JOIN sys.tables t ON t.object_id = i.object_id
JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
WHERE i.is_primary_key = 1 OR i.is_unique = 1
ORDER BY t.name, i.name, ic.key_ordinal;

PRINT '=== 4. FOREIGN KEYS ===';
SELECT fk.name AS fk_name, OBJECT_NAME(fk.parent_object_id) AS from_table,
       cp.name AS from_column, OBJECT_NAME(fk.referenced_object_id) AS to_table, cr.name AS to_column
FROM sys.foreign_keys fk
JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
JOIN sys.columns cp ON cp.object_id = fkc.parent_object_id AND cp.column_id = fkc.parent_column_id
JOIN sys.columns cr ON cr.object_id = fkc.referenced_object_id AND cr.column_id = fkc.referenced_column_id;

PRINT '=== 5. STORED PROCEDURES, VIEWS, FUNCTIONS, TRIGGERS (full text) ===';
SELECT o.type_desc, o.name, m.definition
FROM sys.sql_modules m
JOIN sys.objects o ON o.object_id = m.object_id
ORDER BY o.type_desc, o.name;

PRINT '=== 6. LAST 15 ATTENDANCE ROWS (format check only) ===';
IF OBJECT_ID('dbo.TBL_ATTENDANCE_INFORMATION') IS NOT NULL
    EXEC('SELECT TOP 15 * FROM dbo.TBL_ATTENDANCE_INFORMATION ORDER BY 1 DESC');
ELSE
    PRINT 'TBL_ATTENDANCE_INFORMATION not found - see section 1 for the real attendance table name';

PRINT '=== END ===';
