/* TrSettings before after comparison */

drop table if exists #Temp01
drop table if exists #Temp02

select 
	'T' as X,  * 
	into #Temp01
from TrSettings s
	where BarInterval = '01 day' and tKey = 'Live'
union 
SELECT '-' as X
	, ' ' as [Idx]
      ,[Symbol] as [Symbol]
      ,' ' as [BarInterval]
      ,' ' as [tKey]
      ,' ' as [SliceSize]
      ,' ' as [LookBack]
      ,' ' as [LookAhead]
      ,' ' as [Prcentile]
      ,' ' as [DeltaThreshold]
      ,' ' as [BailFactor]
      ,' ' as [ExitFactor]
      ,' ' as [MaxPositions]
      ,' ' as [LossPause]
      ,' ' as [BlockConsecutive]
      ,' ' as [AfterLossPause]
      ,' ' as [RatioBuySel]
      ,' ' as [LastUpdated] from TrSettings
	where BarInterval = '01 day' and tKey = 'Live'
union
select 'C' as X,  * 
	from _TrSettings_Copy
	where BarInterval = '01 day' and tKey = 'Live'
	order by Symbol, X desc

select 
	c.Symbol, c.Active
	into #Temp02
	from TradeCoordinator c
--	where c.Active = 1 
--	where c.Active = 0
union
select s.Symbol, s.Active
	from TradeCoordinator_Sim s
--	where s.Active = 1 
--	where s.Active = 0

select 
	X
	,[Idx]
      ,t.[Symbol]
      ,[BarInterval]
      ,[tKey]
      ,[SliceSize]
      ,[LookBack]
      ,[LookAhead]
      ,[Prcentile]
      ,[DeltaThreshold]
      ,[BailFactor]
      ,[ExitFactor]
      ,[MaxPositions]
      ,[LossPause]
      ,[BlockConsecutive]
      ,[AfterLossPause]
      ,[RatioBuySel]
      ,t.[LastUpdated]
from #Temp01 t
join
#Temp02 c
on t.Symbol = c.Symbol
where c.Active = 0
order by t.Symbol, t.X desc
