using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Runtime.Serialization;

namespace TradeStation.WebApi.Client.Models
{
    public enum AssetCategoryType
    {
        Stock,
        StockOption,
        Future,
        FutureOption,
        Forex,
        Index,
        IndexOption,
        MutualFund,
        MoneyMarketFund,
        CurrencyOption,
        Bond
    }
   
    public enum ExpirationType
    {
        Weekly,
        Monthly,
        Quarterly,
        [EnumMember(Value = "End of the month")]
        EndOfMonth,
        NotApplicable
    }    

    public enum OptionType
    {
        Call,
        Put,
        NA
    }

    public enum FutureType
    {
        None,
        PIT,
        Electronic,
        Combined
    }

    public class SymbolSearchResponse
    {
        [JsonProperty("Category")]
        public string Category { get; set; }

        [JsonProperty("Country")]
        public string Country { get; set; }

        [JsonProperty("Currency")]
        public string Currency { get; set; }

        [JsonProperty("Description")]
        public string Description { get; set; }

        [JsonProperty("DisplayType")]
        public DisplayType DisplayType { get; set; }

        [JsonProperty("Error")]
        public object Error { get; set; }

        [JsonProperty("Exchange")]
        public string Exchange { get; set; }

        [JsonProperty("ExchangeID")]
        public long ExchangeId { get; set; }

        [JsonProperty("ExpirationDate")]
        public DateTime ExpirationDate { get; set; }

        [JsonProperty("ExpirationType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public ExpirationType? ExpirationType { get; set; }

        [JsonProperty("FutureType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public FutureType? FutureType { get; set; }

        [JsonProperty("IndustryCode")]
        public string IndustryCode { get; set; }

        [JsonProperty("IndustryName")]
        public string IndustryName { get; set; }

        [JsonProperty("IsPreferredExchange")]
        public bool IsPreferredExchange { get; set; }

        [JsonProperty("LotSize")]
        public long LotSize { get; set; }

        [JsonProperty("MinMove")]
        public double MinMove { get; set; }

        [JsonProperty("Name")]
        public string Name { get; set; }

        [JsonProperty("OptionType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public OptionType OptionType { get; set; }

        [JsonProperty("PointValue")]
        public int PointValue { get; set; }

        [JsonProperty("Root")]
        public string Root { get; set; }

        [JsonProperty("SectionClassCode")]
        public string SectionClassCode { get; set; }

        [JsonProperty("SectionClassName")]
        public string SectionClassName { get; set; }

        [JsonProperty("SectorName")]
        public string SectorName { get; set; }

        [JsonProperty("StrikePrice")]
        public double StrikePrice { get; set; }

        [JsonProperty("Underlying")]
        public string Underlying { get; set; }
    }
}
