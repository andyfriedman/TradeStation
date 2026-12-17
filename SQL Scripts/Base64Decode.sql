
/******* Object:  Function [Base64Decode]   Script Date: 6/2/2020 7:34:59 PM *****

Examples:

SELECT dbo.Base64Decode('REDACTED')

SELECT [Orders] FROM 
(
  SELECT dbo.Base64Decode([OrderData]) AS [Orders] 
  FROM [dbo].[OrderHistory] 
  WHERE [UserId] = 'user1' 
  AND [FilledDate] >= CAST('2021-03-01' AS DATE)
) RESULT 
WHERE [Orders] LIKE '%"Symbol":"FDX%'

*/
CREATE FUNCTION [dbo].[Base64Decode]
(
    @BASE64_STRING NVARCHAR(MAX)
)
RETURNS NVARCHAR(MAX)
AS
BEGIN
  RETURN 
  (
    SELECT
      CONVERT
      (
        VARCHAR(MAX), 
        CAST('' AS XML).value('xs:base64Binary(sql:variable("@BASE64_STRING"))', 'VARBINARY(MAX)')
      ) 
  )
END