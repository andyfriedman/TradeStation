using System;

namespace TradeStation.WebApi.Data
{
    public class BulkImportColumn
    {
        public string ColumnName { get; set; }
        public Type ColumnType { get; set; }
        public int MaxLength { get; set; }
    }
}
