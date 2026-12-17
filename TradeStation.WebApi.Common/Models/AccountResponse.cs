using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Runtime.Serialization;

namespace TradeStation.WebApi.Client.Models
{
    public enum AccountType
    {
        [EnumMember(Value = "C")]
        Cash, 
        [EnumMember(Value = "M")]
        Margin,
        [EnumMember(Value = "F")]
        Futures, 
        [EnumMember(Value = "D")]
        DVP, 
        [EnumMember(Value = "X")]
        Forex 
    }

    public enum AccountStatusType
    {
        [EnumMember(Value = "A")]
        Active,  // Active
        [EnumMember(Value = "X")]
        Close,   // Closed
        [EnumMember(Value = "C")]
        Closing, // Closing Transaction Only
        [EnumMember(Value = "F")]
        MarginCall,  // Margin Call - Closing Transactions Only
        [EnumMember(Value = "I")]
        Inactive,    // Inactive
        [EnumMember(Value = "L")]
        Liquidating, // Liquidating Transactions Only
        [EnumMember(Value = "R")]
        Restricted,  // Restricted
        [EnumMember(Value = "D")]
        NinetyDayRestriction  // 90-Day Restriction-Closing Transaction Only
    }

    public class AccountResponse
    {
        [JsonProperty("Alias")]
        public string Alias { get; set; }

        [JsonProperty("AltId")]
        public object AltId { get; set; }

        [JsonProperty("CanDayTrade")]
        public bool CanDayTrade { get; set; }

        [JsonProperty("ClearingID")]
        public long ClearingId { get; set; }

        [JsonProperty("Currency")]
        public string Currency { get; set; }

        [JsonProperty("DayTradingQualified")]
        public bool DayTradingQualified { get; set; }

        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; }

        [JsonProperty("IsStockLocateEligible")]
        public bool IsStockLocateEligible { get; set; }

        [JsonProperty("Key")]
        public long Key { get; set; }

        [JsonProperty("Name")]
        public string Name { get; set; }

        [JsonProperty("OptionApprovalLevel")]
        public int OptionApprovalLevel { get; set; }

        [JsonProperty("PatternDayTrader")]
        public bool PatternDayTrader { get; set; }

        [JsonProperty("Settings")]
        public Settings Settings { get; set; }

        [JsonProperty("Status")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AccountStatusType Status { get; set; }

        [JsonProperty("StatusDescription")]
        public string StatusDescription { get; set; }

        [JsonProperty("Type")]
        [JsonConverter(typeof(StringEnumConverter))]
        public AccountType Type { get; set; }

        [JsonProperty("TypeDescription")]
        public string TypeDescription { get; set; }
    }

    public class Settings
    {
        [JsonProperty("CryptoEnabled")]
        public bool CryptoEnabled { get; set; }

        [JsonProperty("EnrolledInRegTProgram")]
        public bool EnrolledInRegTProgram { get; set; }

        [JsonProperty("RequiresBuyingPowerWarning")]
        public bool RequiresBuyingPowerWarning { get; set; }
    }
}
