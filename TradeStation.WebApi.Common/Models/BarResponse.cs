using Newtonsoft.Json;
using System;

namespace TradeStation.WebApi.Client.Models
{
    public class BarResponse
    {
        private enum StatusBit
        {
            Bit0 = 0,
            Bit1 = 1,
            Bit2 = 2,
            Bit3 = 3,
            Bit4 = 4,
            Bit5 = 5,
            Bit6 = 6,
            Bit7 = 7,
            Bit8 = 8,
            Bit19 = 19,
            Bit23 = 23,
            Bit24 = 24,
            Bit25 = 25,
            Bit26 = 26,
            Bit27 = 27,
            Bit28 = 28,
            Bit29 = 29
        }

        private BarStatus _barStatus;
        private int _statusCode;
        private bool _statusChanged;

        public string Symbol { get; set; }

        [JsonProperty("Close")]
        public double Close { get; set; }
        
        [JsonProperty("Status")]
        public int StatusCode
        {
            get
            {
                return _statusCode;
            }
            set
            {
                _statusCode = value;
                _statusChanged = true;
            }
        }

        [JsonProperty("TimeStamp")]
        public DateTime? TimeStamp { get; set; }

        [JsonProperty("TotalVolume")]
        public long TotalVolume { get; set; }

        [JsonIgnore]
        public BarStatus Status
        {
            get
            {
                if (_barStatus is null || _statusChanged)
                {
                    var bitString = Convert.ToString(StatusCode, 2);
                    _barStatus = new BarStatus
                    {
                        New = BitStringToBool(bitString, StatusBit.Bit0),
                        RealTimeData = BitStringToBool(bitString, StatusBit.Bit1),
                        HistoricalData = BitStringToBool(bitString, StatusBit.Bit2),
                        StandardClose = BitStringToBool(bitString, StatusBit.Bit3),
                        EndOfSessionClose = BitStringToBool(bitString, StatusBit.Bit4),
                        CorporateActionUpdate = BitStringToBool(bitString, StatusBit.Bit5),
                        MarketCorrectionUpdate = BitStringToBool(bitString, StatusBit.Bit6),
                        AnalysisBar = BitStringToBool(bitString, StatusBit.Bit7),
                        ExtendedBar = BitStringToBool(bitString, StatusBit.Bit8),
                        PreviousDayCorrection = BitStringToBool(bitString, StatusBit.Bit19),
                        AfterMarketCorrection = BitStringToBool(bitString, StatusBit.Bit23),
                        PhantomBar = BitStringToBool(bitString, StatusBit.Bit24),
                        EmptyBar = BitStringToBool(bitString, StatusBit.Bit25),
                        BackFillData = BitStringToBool(bitString, StatusBit.Bit26),
                        ArchiveData = BitStringToBool(bitString, StatusBit.Bit27),
                        GhostBar = BitStringToBool(bitString, StatusBit.Bit28),
                        EndHistoryStream = BitStringToBool(bitString, StatusBit.Bit29)
                    };
                    _statusChanged = false;
                }
                return _barStatus;
            }
        }

        private bool BitStringToBool(string bitString, StatusBit bit)
        {
            if (bitString is null)
            {
                throw new ArgumentNullException(nameof(bitString));
            }

            if (bitString.Length > (int)bit)
            {
                return bitString[(int)bit] != '0';
            }
            return false;
        }
    }

    public class BarStatus
    {
        public bool New { get; set; }
        public bool RealTimeData { get; set; }
        public bool HistoricalData { get; set; }
        public bool StandardClose { get; set; }
        public bool EndOfSessionClose { get; set; }
        public bool CorporateActionUpdate { get; set; }
        public bool MarketCorrectionUpdate { get; set; }
        public bool AnalysisBar { get; set; }
        public bool ExtendedBar { get; set; }
        public bool PreviousDayCorrection { get; set; }
        public bool AfterMarketCorrection { get; set; }
        public bool PhantomBar { get; set; }
        public bool EmptyBar { get; set; }
        public bool BackFillData { get; set; }
        public bool ArchiveData { get; set; }
        public bool GhostBar { get; set; }
        public bool EndHistoryStream { get; set; }
    }
}
