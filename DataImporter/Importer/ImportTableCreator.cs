using System.Data.SqlClient;
using Dapper;

namespace DataImporter.Importer
{
    public class ImportTableCreator
    {
        private const string DropTableSql =
          @"IF OBJECT_ID('dbo.BarChartImport', 'U') IS NOT NULL
            DROP TABLE [dbo].[BarChartImport]";

        private const string CreateTableSql =
          @"IF OBJECT_ID('dbo.BarChartImport', 'U') IS NULL 
            CREATE TABLE [dbo].[BarChartImport]( 
	        [Ix] [BIGINT] IDENTITY(1,1) NOT NULL,
	        [Sym] [NCHAR](16) NULL,
	        [BarInterval] [NCHAR](16) NULL,
	        [Dt] [DATE] NULL,
	        [Tim] [TIME](7) NULL,
	        [Ope] [FLOAT] NULL,
	        [Hi] [FLOAT] NULL,
	        [Lo] [FLOAT] NULL,
	        [Clos] [FLOAT] NULL,
	        [UpVal] [FLOAT] NULL,
	        [DownVal] [FLOAT] NULL,
	        [Vol] [FLOAT] NULL,
            CONSTRAINT [PK__BarChartImport__3214EC7392C69F1A] PRIMARY KEY CLUSTERED 
            (
	            [Ix] ASC
            )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
            ) ON [PRIMARY]";

        private readonly string connectionString;

        public ImportTableCreator(string connectionString)
        {
            this.connectionString = connectionString;
        }

        public void CreateImportTableIfNotExist()
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                connection.Execute(CreateTableSql);
            }
        }

        public void DropImportTable()
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                connection.Execute(DropTableSql);
            }
        }

        public void PurgeBarChartImportTable()
        {
            using (var connection = new SqlConnection(connectionString))
            {
                connection.Open();
                connection.Execute("TRUNCATE TABLE [dbo].[BarChartImport]");
            }
        }
    }
}