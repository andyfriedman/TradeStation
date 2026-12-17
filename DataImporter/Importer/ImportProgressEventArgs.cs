using System;

namespace DataImporter.Importer
{
    public enum ImportStateType
    {
        Download,
        DbBulkCopy
    }

    public class ImportProgressEventArgs : EventArgs
    {
        public ImportProgressEventArgs(ImportStateType importState, int totalRows, int currentRow)
        {
            ImportState = importState;
            ProgressPercent = currentRow / (double) totalRows * 100;
        }

        public double ProgressPercent { get; }
        public ImportStateType ImportState { get; set; }
    }
}