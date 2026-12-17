/* TsChart - unique Sym, RecCount */

SELECT 
      Sym, 
	  BarInterval,
	  left(format(count(*), 'N0'), 12) as RecCount,
	  min(cast(Dt as DATETIME) + cast(Tim as DATETIME)) as Earliest,
	  REPLICATE(' ', 3),
	  max(cast(Dt as DATETIME) + cast(Tim as DATETIME)) as Latest,
	  REPLICATE(' ', 3),
	  min(Clos) as [Low Close],
	  max(Clos) as [Hi Close]
  FROM TSchart
  group by Sym, BarInterval
  order by Sym, BarInterval


  