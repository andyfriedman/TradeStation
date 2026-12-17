using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;

namespace TradeStation.WebApi.Client.Models
{
    public enum PositionType
    {
        Long,
        Short
    }

    public class AccountPositionResponse
    {
        [JsonProperty("AccountID")]
        public string AccountId { get; set; }

        [JsonProperty("AccountMarketValue")]
        public double AccountMarketValue { get; set; }

        [JsonProperty("AccountOpenProfitLoss")]
        public double AccountOpenProfitLoss { get; set; }

        [JsonProperty("AccountTotalCost")]
        public double AccountTotalCost { get; set; }

        [JsonProperty("Alias")]
        public string Alias { get; set; }

        [JsonProperty("AskPrice")]
        public double AskPrice { get; set; }

        [JsonProperty("AskPriceDisplay")]
        public string AskPriceDisplay { get; set; }

        [JsonProperty("AssetType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AssetType AssetType { get; set; }

        [JsonProperty("AveragePrice")]
        public double AveragePrice { get; set; }

        [JsonProperty("AveragePriceDisplay")]
        public string AveragePriceDisplay { get; set; }

        [JsonProperty("BidPrice")]
        public double BidPrice { get; set; }

        [JsonProperty("BidPriceDisplay")]
        public string BidPriceDisplay { get; set; }

        [JsonProperty("BigPointValue")]
        public double BigPointValue { get; set; }

        [JsonProperty("ContractExpireDate")]
        public DateTime ContractExpireDate { get; set; }

        [JsonProperty("ConversionRate")]
        public double ConversionRate { get; set; }

        [JsonProperty("CostBasisCalculation")]
        public string CostBasisCalculation { get; set; }

        [JsonProperty("Country")]
        public string Country { get; set; }

        [JsonProperty("Currency")]
        public string Currency { get; set; }

        [JsonProperty("DayTradeMargin")]
        public double DayTradeMargin { get; set; }

        [JsonProperty("Description")]
        public string Description { get; set; }

        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; }

        [JsonProperty("InitialMargin")]
        public double InitialMargin { get; set; }

        [JsonProperty("Key")]
        public long Key { get; set; }

        [JsonProperty("LastPrice")]
        public double LastPrice { get; set; }

        [JsonProperty("LastPriceDisplay")]
        public string LastPriceDisplay { get; set; }

        [JsonProperty("LongShort")]
        [JsonConverter(typeof(StringEnumConverter))]
        public PositionType LongShort { get; set; }

        [JsonProperty("MaintenanceMargin")]
        public double MaintenanceMargin { get; set; }

        [JsonProperty("MarkToMarketPrice")]
        public double MarkToMarketPrice { get; set; }

        [JsonProperty("MarketValue")]
        public double MarketValue { get; set; }

        [JsonProperty("OpenProfitLoss")]
        public double OpenProfitLoss { get; set; }

        [JsonProperty("OpenProfitLossPercent")]
        public double OpenProfitLossPercent { get; set; }

        [JsonProperty("OpenProfitLossQty")]
        public double OpenProfitLossQty { get; set; }

        [JsonProperty("Quantity")]
        public long Quantity { get; set; }

        [JsonProperty("RequiredMargin")]
        public double RequiredMargin { get; set; }

        [JsonProperty("SettlePrice")]
        public double SettlePrice { get; set; }

        [JsonProperty("StrikePrice")]
        public double StrikePrice { get; set; }

        [JsonProperty("StrikePriceDisplay")]
        public string StrikePriceDisplay { get; set; }

        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("TimeStamp")]
        public DateTime TimeStamp { get; set; }

        [JsonProperty("TodaysProfitLoss")]
        public double TodaysProfitLoss { get; set; }

        [JsonProperty("TotalCost")]
        public double TotalCost { get; set; }
    }
}
