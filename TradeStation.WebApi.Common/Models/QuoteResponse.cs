using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;

namespace TradeStation.WebApi.Client.Models
{
    public enum SymbolAssetType
    {
        INDEX,
        STOCK,
        STOCKOPTION,
        FUTURE,
        FOREX,
        UNKNOWN
    }

    public enum DisplayType
    {
        Automatic = 0,
        DecimalsZero = 1,
        DecimalsOne = 2,
        DecimalsTwo = 3,
        DecimalsThree = 4,
        DecimalsFour = 5,
        DecimalsFive = 6,
        SimplestFraction = 7,
        Halves = 8,
        Fourths = 9,
        Eighths = 10,
        Sixteenths = 11,
        ThirtySeconds = 12,
        SixtyFourths = 13,
        OneTwentyEigths = 14,
        TwoFiftySixths = 15,
        TenthsAndQuarters = 16,
        ThirtySecondsAndHalves = 17,
        ThirtySecondsAndQuarters = 18,
        ThirtySecondsAndEights = 19,
        ThirtySecondsAndTenths = 20,
        SixtyFourthsAndHalves = 21,
        SixtyFourthsAndTenths = 22,
        DecimalsSix = 23
    }

    public class QuoteResponse
    {
        [JsonProperty("Symbol")]
        public string Symbol { get; set; }

        [JsonProperty("SymbolRoot")]
        public string SymbolRoot { get; set; }

        [JsonProperty("Underlying")]
        public string Underlying { get; set; }

        [JsonProperty("Description")]
        public string Description { get; set; }

        [JsonProperty("AssetType")]
        [JsonConverter(typeof(StringEnumConverter))]
        public SymbolAssetType AssetType { get; set; }

        [JsonProperty("Exchange")]
        public string Exchange { get; set; }

        [JsonProperty("ExpirationDate")]
        public DateTime? ExpirationDate { get; set; }

        [JsonProperty("FractionalDisplay")]
        public bool FractionalDisplay { get; set; }

        [JsonProperty("DisplayType")]
        public DisplayType DisplayType { get; set; }

        [JsonProperty("Open")]
        public double Open { get; set; }

        [JsonProperty("OpenPriceDisplay")]
        public string OpenPriceDisplay { get; set; }

        [JsonProperty("High")]
        public double High { get; set; }

        [JsonProperty("HighPriceDisplay")]
        public string HighPriceDisplay { get; set; }

        [JsonProperty("Low")]
        public double Low { get; set; }

        [JsonProperty("LowPriceDisplay")]
        public string LowPriceDisplay { get; set; }

        [JsonProperty("PreviousClose")]
        public double PreviousClose { get; set; }

        [JsonProperty("PreviousClosePriceDisplay")]
        public string PreviousClosePriceDisplay { get; set; }

        [JsonProperty("Last")]
        public double Last { get; set; }

        [JsonProperty("LastPriceDisplay")]
        public string LastPriceDisplay { get; set; }

        [JsonProperty("Ask")]
        public double Ask { get; set; }

        [JsonProperty("AskPriceDisplay")]
        public string AskPriceDisplay { get; set; }

        [JsonProperty("AskSize")]
        public long AskSize { get; set; }

        [JsonProperty("Bid")]
        public double Bid { get; set; }

        [JsonProperty("BidPriceDisplay")]
        public string BidPriceDisplay { get; set; }

        [JsonProperty("BidSize")]
        public long BidSize { get; set; }

        [JsonProperty("NetChange")]
        public double NetChange { get; set; }

        [JsonProperty("NetChangePct")]
        public double NetChangePct { get; set; }

        [JsonProperty("High52Week")]
        public double High52Week { get; set; }

        [JsonProperty("High52WeekTimeStamp")]
        public DateTime? High52WeekTimeStamp { get; set; }

        [JsonProperty("High52WeekPriceDisplay")]
        public string High52WeekPriceDisplay { get; set; }

        [JsonProperty("Low52Week")]
        public double Low52Week { get; set; }

        [JsonProperty("Low52WeekTimeStamp")]
        public DateTime? Low52WeekTimeStamp { get; set; }

        [JsonProperty("Low52WeekPriceDisplay")]
        public string Low52WeekPriceDisplay { get; set; }

        [JsonProperty("Volume")]
        public long Volume { get; set; }

        [JsonProperty("PreviousVolume")]
        public long PreviousVolume { get; set; }

        [JsonProperty("Currency")]
        public string Currency { get; set; }

        [JsonProperty("CountryCode")]
        public string CountryCode { get; set; }

        [JsonProperty("StrikePrice")]
        public double StrikePrice { get; set; }

        [JsonProperty("StrikePriceDisplay")]
        public string StrikePriceDisplay { get; set; }

        [JsonProperty("NameExt")]
        public string NameExt { get; set; }

        [JsonProperty("MinMove")]
        public double MinMove { get; set; }

        [JsonProperty("TickSizeTier")]
        public int TickSizeTier { get; set; }

        [JsonProperty("PointValue")]
        public int PointValue { get; set; }

        [JsonProperty("Close")]
        public double Close { get; set; }

        [JsonProperty("ClosePriceDisplay")]
        public string ClosePriceDisplay { get; set; }

        [JsonProperty("Error")]
        public string Error { get; set; }

        [JsonProperty("DailyOpenInterest")]
        public double DailyOpenInterest { get; set; }

        [JsonProperty("IsDelayed")]
        public bool IsDelayed { get; set; }

        [JsonProperty("DataFeed")]
        public string DataFeed { get; set; }

        [JsonProperty("Restrictions")]
        public string[] Restrictions { get; set; }

        [JsonProperty("MinPrice")]
        public double MinPrice { get; set; }

        [JsonProperty("MinPriceDisplay")]
        public string MinPriceDisplay { get; set; }

        [JsonProperty("MaxPrice")]
        public double MaxPrice { get; set; }

        [JsonProperty("MaxPriceDisplay")]
        public string MaxPriceDisplay { get; set; }

        [JsonProperty("FirstNoticeDate")]
        public DateTime? FirstNoticeDate { get; set; }

        [JsonProperty("LastTradingDate")]
        public DateTime? LastTradingDate { get; set; }

        [JsonProperty("Halted")]
        public bool Halted { get; set; }

        [JsonProperty("TradeTime")]
        public DateTime? TradeTime { get; set; }
    }
}
