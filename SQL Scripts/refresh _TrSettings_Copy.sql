/* refresh _TrSettings_Copy */

--Delete
--  FROM [dbo].[_TrSettings_Copy]

--INSERT 
--INTO [dbo].[_TrSettings_Copy] 
--SELECT [Symbol]
--      ,[BarInterval]
--      ,[tKey]
--      ,[SliceSize]
--      ,[LookBack]
--      ,[LookAhead]
--      ,[Prcentile]
--      ,[DeltaThreshold]
--      ,[BailFactor]
--      ,[ExitFactor]
--      ,[MaxPositions]
--      ,[LossPause]
--      ,[BlockConsecutive]
--      ,[AfterLossPause]
--      ,[RatioBuySel]
--      ,[LastUpdated]
--FROM TrSettings;

SELECT *
  FROM [dbo].[_TrSettings_Copy]

SELECT *
  FROM [dbo].[TrSettings]