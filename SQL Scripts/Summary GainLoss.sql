/* Summary GainLoss */

declare @Sym     as varchar(10) = 'ESM20'
--declare @Sym     as varchar(10) = 'ECM20'
--declare @Sym     as varchar(10) = 'GCQ20'
declare @Machine as varchar(10) = 'MV5'
declare @TopNum  as int = 20
declare @Round   as int = 6

SELECT 
	Machine,
	left(Sym, 8) as Sym,
	left(BarInterval, 10) as BarInterval,
	left(format(sum(RecCount), 'N0'),12) as TradeCount,
	round(sum(TotalGainLoss), @Round) as GainLoss,
	round(sum(TotalGainLoss)/sum(RecCount), @round) as GLperTrade
	FROM Summary
    where
		1=1
		and Sym = @Sym
		and Machine = @Machine
		and TotalGainLoss <> 0 
	group by Machine, Sym, BarInterval

SELECT TOP (@TopNum)
	Machine,
	left(Sym, 8) as Sym,
	left(BarInterval, 10) as BarInterval,
	left(DataSetIndex, 12) as DataSetIndex,
	left(format(RecCount, 'N0'), 12) as TradeCount,
	TotalGainLoss,
	round(TotalGainLoss/RecCount, @Round) as GLperTrade,
	StdDev
	FROM Summary
    where
		1=1
		and TotalGainLoss <> 0 
		and Machine = @Machine
		and Sym = @Sym
		order by Sym asc, TotalGainLoss desc

SELECT TOP (@TopNum)
	Machine,
	left(Sym, 8) as Sym,
	left(BarInterval, 10) as BarInterval,
	left(DataSetIndex, 12) as DataSetIndex,
	left(format(RecCount, 'N0'), 12) as TradeCount,
	TotalGainLoss,
	round(TotalGainLoss/RecCount, @Round) as GLperTrade,
	StdDev
	FROM Summary
    where
		1=1
		and TotalGainLoss <> 0 
		and Machine = @Machine
		and Sym = @Sym
		order by Sym asc, GLperTrade desc