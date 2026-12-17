/* Row count by table in Database Trading */

USE Trading
GO

SELECT 
	left(t.name, 32) AS table_name
	, REPLICATE(' ', 20-LEN(replace(convert(varchar,convert(Money, i.rows),1),'.00',''))) + 
		replace(convert(varchar,convert(Money, i.rows),1),'.00','') as RecordCount
FROM sys.tables AS t 
	INNER JOIN sys.sysindexes AS i 
	ON t.object_id = i.id AND i.indid < 2
ORDER BY t.name

SELECT 
	OBJECT_NAME(OBJECT_ID)TableName  , 
	st.row_count
FROM sys.dm_db_partition_stats st
WHERE index_id < 2
ORDER BY st.row_count DESC
GO

--SELECT 
--	'[' + SCHEMA_NAME(t.schema_id) + '].[' + t.name + ']' AS fulltable_name
--	, SCHEMA_NAME(t.schema_id) AS schema_name
--	, t.name AS table_name
--	, i.rows
--FROM sys.tables AS t 
--	INNER JOIN sys.sysindexes AS i 
--	ON t.object_id = i.id AND i.indid < 2
--ORDER BY t.name

--SELECT 
--	'[' + SCHEMA_NAME(t.schema_id) + '].[' + t.name + ']' AS fulltable_name
--	, SCHEMA_NAME(t.schema_id) AS schema_name
--	, t.name AS table_name
--	, replace(convert(varchar,convert(Money, i.rows),1),'.00','')
--FROM sys.tables AS t 
--	INNER JOIN sys.sysindexes AS i 
--	ON t.object_id = i.id AND i.indid < 2
--ORDER BY t.name

