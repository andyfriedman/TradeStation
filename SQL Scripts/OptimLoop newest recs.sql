/* OptimLoop newest records */

declare @Machine as varchar(08) = 'MV5'
declare @BeginDT as varchar(64) = '2020-05-31 09:00:00.000'
declare @PrecisT as varchar(64) = '2020-05-31 21:43:19.687' --> TrSetSaved
declare @Symbol  as varchar(10) = 'ESM20'
declare @IDnum1 as int = 1
declare @IDnum2 as int = -1
declare @IDnum3 as int = -1

/* newest relevent records from TrSetSaved to get timestamp values */
select 
	Machine, 
	TimeStamp,
	t.Symbol,
	s.Sym
from TrSetSaved as t 
left join Symbols as s 
on t.Symbol = s.tKey
where 1=1 
	and s.Sym = @Symbol
	and t.tKey = 'Start'
	and t.TimeStamp >= @BeginDT
order by t.TimeStamp

/* best gain/loss records from OptimLoop */
SELECT 
	[TimeStamp], Idx, Symbol, barInterval, sliceSize, lookBack, lookAhead, Prcentile, deltaThreshold, BailFactor, ExitFactor, MaxPositions
  FROM OptimLoop 
    where TimeStamp > @BeginDT
	and Idx in (@IDnum1, @IDnum2, @IDnum3)
	and Machine = @Machine
	and Symbol = @Symbol
  order by Idx, [TimeStamp]

/* iteration settings */
SELECT
	TrSetSaved.TimeStamp,
	s.Sym,
	Symbol, BarInterval, TrSetSaved.tKey, SliceSize, LookBack, LookAhead, Prcentile, DeltaThreshold, BailFactor, ExitFactor, MaxPositions
	FROM  TrSetSaved
	left join (select tKey, Sym from Symbols) as s
		on TrSetSaved.Symbol = s.tKey
	WHERE 1=1
		and (TrSetSaved.tKey IN ('Increment', 'Start', 'Target'))
		and TrSetSaved.TimeStamp = @PrecisT
	ORDER BY Idx

/* not used, records form TrSettings could have changed */
--SELECT
--	REPLICATE(' ', 23) as Spcr,
--	s.Sym,
--	Symbol, BarInterval, TrSettings.tKey, SliceSize, LookBack, LookAhead, Prcentile, DeltaThreshold, BailFactor, ExitFactor, MaxPositions
--	FROM  TrSettings
--	left join (select tKey, Sym from Symbols) as s
--		on TrSettings.Symbol = s.tKey
--	WHERE 1=1
--		and (TrSettings.tKey IN ('Increment', 'Start', 'Target'))
--	ORDER BY Idx

/* OptimLoop dump all */
SELECT *
  FROM OptimLoop
  where 1=1
	and TimeStamp > @BeginDT
	and Machine = @Machine
	and Symbol = @Symbol
  order by [TimeStamp]

/* delta time demo */
 select 
	-(05.0 / 24.0) + CURRENT_TIMESTAMP as Earlier
	,CURRENT_TIMESTAMP as [Now Date Time]
 

