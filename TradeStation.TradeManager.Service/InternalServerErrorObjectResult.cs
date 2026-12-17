using Microsoft.AspNetCore.Mvc;

namespace TradeStation.TradeManager.Service
{
    public class InternalServerErrorObjectResult : ObjectResult
    {
        public InternalServerErrorObjectResult(object value)
            : base(value)
        {
            StatusCode = 500;
        }
    }
}
