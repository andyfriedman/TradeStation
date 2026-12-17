/*  BarCap for Excel  */

use Trading;

Declare @DataSetIndex as int =  0
Declare @MySym as varchar(8) = 'ESM20'
Declare @Machine as varchar(10) = 'MV5'

select 
	sum(b.GainOrLoss) as GainLoss,
	count(*) as Rex 
	FROM BarCapture as b
where 1=1
	and b.Sym = @MySym
	and b.Machine = @Machine
	and b.DataSetIndex = @DataSetIndex
	and b.GainOrLoss <> 0

SELECT 
	b.*
	FROM BarCapture as b
where 1=1
	and b.Sym = @MySym
	and b.Machine = @Machine
	and b.DataSetIndex = @DataSetIndex
order by b.Dat, b.TsTim