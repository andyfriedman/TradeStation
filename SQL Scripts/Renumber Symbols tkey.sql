/* Renumber Symbols tkey */


SELECT
	tKey,
	Sym,
	left(ROW_NUMBER() Over (order by tkey), 4) As RowNum, 
	cast(ROW_NUMBER() Over (order by tkey) as int) As RowNum_Int, 
	left(FORMAT(cast(ROW_NUMBER() Over (order by tkey) as int), 'd3'), 3) As RowNum_Padded 
FROM Symbols
order by tKey

SELECT
	tKey,
	Sym,
	left(ROW_NUMBER() Over (order by Sym), 4) As RowNum, 
	cast(ROW_NUMBER() Over (order by Sym) as int) As RowNum_Int, 
	left(FORMAT(cast(ROW_NUMBER() Over (order by Sym) as int), 'd3'), 3) As RowNum_Padded 
FROM Symbols
order by Sym

drop table if exists #Temp01

SELECT
	Sym,
	left(FORMAT(cast(ROW_NUMBER() Over (order by Sym) as int), 'd3'), 3) As RowNum_Padded 
into #Temp01
FROM Symbols
order by Sym

select 
	s.Sym,
	s.Tkey,
	t.RowNum_Padded as TkeyNew
from Symbols s
join #Temp01 t
	on s.Sym = t.Sym
order by s.Sym

update 
	Symbols 
set 
	Tkey = RowNum_Padded 
from 
	Symbols join #Temp01 
	on Symbols.Sym = #Temp01.Sym

