namespace DataImporter.Importer
{
    public class BarChartImportResult
    {
        public bool IsError { get; set; }
        public int ErrorRow { get; set; }
        public string ErrorMessage { get; set; }
        public int BarChartCount { get; set; }
        public int ImportedRecordCount { get; set; }
        public int DuplicateRecordCount => BarChartCount - ImportedRecordCount;
    }
}