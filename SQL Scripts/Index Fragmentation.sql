/* Index Fragmentation */
/*  https://www.se.com/ww/en/faqs/FA234246/  */

SELECT left(trim(dbschemas.[name]), 8) as 'Schema',
	left(trim(dbtables.[name]), 32) as 'Table',
	left(trim(dbindexes.[name]), 32) as 'Index',
	round(indexstats.avg_fragmentation_in_percent, 2) as 'Percent',
	indexstats.page_count
FROM 
	sys.dm_db_index_physical_stats (DB_ID(), NULL, NULL, NULL, NULL) AS indexstats
	INNER JOIN sys.tables dbtables on dbtables.[object_id] = indexstats.[object_id]
	INNER JOIN sys.schemas dbschemas on dbtables.[schema_id] = dbschemas.[schema_id]
	INNER JOIN sys.indexes AS dbindexes ON dbindexes.[object_id] = indexstats.[object_id]
		AND indexstats.index_id = dbindexes.index_id
WHERE 
	indexstats.database_id = DB_ID()
ORDER BY 
	indexstats.avg_fragmentation_in_percent desc

--ALTER INDEX PK__BarChartImport__3214EC7392C69F1A  
--  ON BarChartImport REBUILD

--ALTER INDEX PK__TSchart__3214EC7392C69F1A  
--  ON TSchart REBUILD 

