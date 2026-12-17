/* Audit Tradecoordinator for active and zero ROI */


select * 
from TradeCoordinator
where active = 1 and ROIPercent = 0

select * 
from TradeCoordinator_Sim
where active = 1 and ROIPercent = 0