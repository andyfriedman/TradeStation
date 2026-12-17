/* see the free/used space in the data and log files:  */
/* https://dba.stackexchange.com/questions/174484/how-to-manage-log-file-size-in-large-heavy-use-database  */


SELECT 
	left(trim(DB_NAME()), 16) as dbname, 
	left(trim(type_desc), 16) as type_desc,
	left(trim(name), 16) as logical_name, 
    left(FORMAT(CONVERT(decimal(12,1), size/128.0), '###,###,###'), 16) as TotalMB,
    left(FORMAT(CONVERT(decimal(12,1), FILEPROPERTY(name,'SpaceUsed')/128.0), '###,###,###'), 16) as UsedMB,
    left(FORMAT(CONVERT(decimal(12,1), (size - FILEPROPERTY(name,'SpaceUsed'))/128.0), '###,###,###'), 16) as FreeMB,
    trim(physical_name) as physical_name
 FROM sys.database_files WITH (NOLOCK)
 ORDER BY type, file_id;