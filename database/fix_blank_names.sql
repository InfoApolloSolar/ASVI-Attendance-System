-- Apollo Solar Ventures Inc. - OPTIONAL fix, Dec 2026
-- Problem: an employee with no middle name shows a BLANK name in the Employee list and search,
--          because Lastname + ', ' + Firstname + ' ' + NULL gives NULL in SQL Server.
-- Fix:     the same two procedures, with the middle name made optional. Only how names are
--          displayed changes. No table or saved data is changed.
-- Run in SQL Server Management Studio on NUTECH_EMPLOYEE_DB (after a backup).
USE NUTECH_EMPLOYEE_DB
GO

ALTER PROC [dbo].[RETRIEVE_EMPLOYEEINFO]

AS

BEGIN
	SELECT TOP 1000 [Employee_ID]
	  ,[Position]
      ,[Department]
      ,CASE WHEN [NameExtension] IS NULL
	  THEN [Lastname] + ', ' + [Firstname] + ISNULL(' ' + [Middlename], '')
	  ELSE [Lastname] + ' ' + [NameExtension] +', ' + [Firstname] + ISNULL(' ' + [Middlename], '')
	  END AS [FullName],
	  Employee_Status
  FROM [dbo].[TBL_EMPLOYEE_INFORMATION]
END
GO

ALTER PROC [dbo].[SEARCH_EMPLOYEE_INFORMATION]

@Search as varchar(255)

AS

BEGIN

SELECT [Employee_ID]
	  ,[Position]
      ,[Department]
      ,CASE WHEN [NameExtension] IS NULL
	  THEN [Lastname] + ', ' + [Firstname] + ISNULL(' ' + [Middlename], '')
	  ELSE [Lastname] + ' ' + [NameExtension] +', ' + [Firstname] + ISNULL(' ' + [Middlename], '')
	  END AS [FullName]
  FROM [dbo].[TBL_EMPLOYEE_INFORMATION]
  WHERE Employee_ID LIKE '%'+@Search+'%' OR RFID_Code LIKE '%'+@Search+'%' OR Firstname LIKE '%'+@Search+'%' OR Lastname LIKE '%'+@Search+'%'OR Firstname+' '+Lastname LIKE '%'+@Search+'%'
END
GO
