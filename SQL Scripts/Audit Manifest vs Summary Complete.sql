/* Audit Manifest vs Summary Complete  */


select distinct
	m.Sym as Mani
	,s.Sym as Summ
from Manifest m
left join
Summary s
on m.Sym = s.Sym

select 
	s.Sym,
	count(*) as Rex
from Summary s
group by s.Sym
--order by s.Sym
order by Rex desc