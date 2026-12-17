using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using TradeStation.TradeLogic;
using System.Runtime.CompilerServices;
using Optimization;
using Optimization.Data_Management;
using Microsoft.Azure.Documents.SystemFunctions;
using System.Dynamic;

namespace OptimRanking
{
    class SuperOptimRanking
    {
		DataTable TriTable = new DataTable();

        public void SuperRank() 
        {
            Optimization.Data_Management.RankManagerForm.rankManagerForm.Label1text = "Last steps for Opportunity ranking....";
            /* Assemble data from Summary, OptimLoop, Correlation as linked to TrSettings */
            string sqlString = $@"
SELECT 
  t.[Symbol]
  ,o.Idx
  ,round(s.WinLossRatio, 3) as WinLossRatio
  ,round(s.ROIpct, 3) as ROIpct
  ,s.RecCount as Trades
  ,round(c.Correlation,3) as Correlation
FROM MetatechServer.[metatech-db].dbo.TrSettings as t
	left join OptimLoop as o
		on t.Symbol = o.Symbol
		and t.[barInterval] =o.[barInterval]
		and t.[sliceSize] = o.[sliceSize]
		and t.[lookBack] = o.[lookBack]
		and t.lookAhead = o.lookAhead
		and t.Prcentile = o.Prcentile
		and t.deltaThreshold = o.deltaThreshold
		and t.BailFactor = o.BailFactor
		and t.ExitFactor = o.ExitFactor
  join Summary as s
	on o.IDX = s.DataSetIndex
	and o.Symbol = s.Sym
join CorrelationCapture as c
	on t.symbol = c.Symbol
	where  t.BarInterval='01 day' and t.tKey='Live' 
	order by   t.Symbol
";

			using (var sqlConn = new SqlConnection(Optimization.Properties.Settings.Default.TradingConnectionString))
			using (var cmd = new SqlCommand(sqlString, sqlConn))
			{
				var myAdapter = new SqlDataAdapter(cmd);
                cmd.CommandTimeout = 15000;  /* 15 second timeout for query across multiple servers */
				myAdapter.Fill(TriTable);
			}

            TriTable.Columns.Add("WinLossRatio_Rank", typeof(double));
			TriTable.Columns.Add("ROIpct_Rank", typeof(double));
			TriTable.Columns.Add("Trades_Rank", typeof(double));
			TriTable.Columns.Add("Correlation_Rank", typeof(double));
			TriTable.Columns.Add("Sum_of_Ranks", typeof(double));
			TriTable.Columns.Add("Inverse_Rank", typeof(double));

			MakeRank(ref TriTable, "WinLossRatio", "asc");
            MakeRank(ref TriTable, "ROIpct", "asc");
            MakeRank(ref TriTable, "Trades", "asc");
            MakeRank(ref TriTable, "Correlation", "asc");
            
            Opportunity(ref TriTable);
        }

        void MakeRank(ref DataTable dt, string KolData, string Direction)
        {
            DataRow[] roArray = null;
            Optimization.Data_Management.RankManagerForm.rankManagerForm.Label1text = "Now ranking : " + KolData;

            /* create row array ascending or descending based on designate column Kol */
            switch (Direction)
            {
                case "asc":
                    roArray = (from r in dt.AsEnumerable()
                               orderby r[KolData] ascending
                               select r).ToArray();
                    break;

                case "desc":
                    roArray = (from r in dt.AsEnumerable()
                               orderby r[KolData] descending
                               select r).ToArray();
                    break;
            }

            /* iterate thru row array and write rank from 1 to end */
            string KolRank = KolData + "_Rank";
            for (int i = 1; i <= roArray.Length; i++)
            {
                roArray[i - 1][KolRank] = i;
            }
        }

        void Opportunity(ref DataTable TriTable)
        {
            # region Declarations
            bool OK;
            int Active;
            long OppNum;
            string Sym, tableName;
            string Continuous, Symbol;
            string connString = Optimization.Properties.Settings.Default.AzureConnString;
            string[] _TCtable = new string[3];
            string qryUpdate = "";
            SqlCommand cmdUpdate;
            SqlConnection conn = new SqlConnection(connString);
            SqlDataAdapter da;
            _TCtable[1] = "TradeCoordinator";
            _TCtable[2] = "TradeCoordinator_Sim";
            DataTable RankingFails = DataHelpers.FetchTable("RankingFails");
            # endregion 

            RankManagerForm.rankManagerForm.Label1text = "Now doing Opportunity values.";

            /* Compute Ranks, Sum */
            int WinLossRatio_Rank, ROIpct_Rank, Trades_Rank, Correlation_Rank, Sum_of_Ranks;
            int MaxVal = 0;
            foreach (DataRow dr in TriTable.Rows) 
            {
                WinLossRatio_Rank = Convert.ToInt32(dr["WinLossRatio_Rank"]);
                ROIpct_Rank = Convert.ToInt32(dr["ROIpct_Rank"]);
                Trades_Rank = Convert.ToInt32(dr["Trades_Rank"]);
                Correlation_Rank = Convert.ToInt32(dr["Correlation_Rank"]);

                Sum_of_Ranks =
                    WinLossRatio_Rank + ROIpct_Rank + Trades_Rank + Correlation_Rank;
                dr["Sum_of_Ranks"] = Sum_of_Ranks;
                MaxVal = Math.Max(MaxVal, Sum_of_Ranks);
            }

            /* Compute Inverse Rank */
            foreach (DataRow dr in TriTable.Rows)
            {
                dr["Inverse_Rank"] = MaxVal - Convert.ToInt32(dr["Sum_of_Ranks"]);
            }

            /* Make copy of TriTable for diagnostic purposes */
            DataTable TriDupe = TriTable.Copy();

            /* For futures @ continuous symbols add discrete contracts in new table rows */
            DataTable tblFuturesXref = DataHelpers.FetchTable("FuturesXref");
            foreach (DataRow dr in tblFuturesXref.Rows) 
            {
                Continuous = dr["Continuous"].ToString();
                Symbol = dr["Symbol"].ToString();
                Active = Convert.ToInt32(dr["Active"]);
                if (Active == 1) 
                {
                    DataRow[] OneRow = TriTable.Select($@"Symbol = '{Continuous}'");
                    if (OneRow.Length == 1) 
                    {
                        var desRow = TriTable.NewRow();
                        var sourceRow = OneRow[0];
                        desRow.ItemArray = sourceRow.ItemArray.Clone() as object[];
                        desRow["Symbol"] = Symbol;
                        TriTable.Rows.Add(desRow);
                    }
                }
            }

            /* Sort table by Invers_Rank */
            TriTable.DefaultView.Sort = "Inverse_Rank asc";
            DataView dv = TriTable.DefaultView;
            dv.Sort = "Inverse_Rank asc";
            DataTable OrderedTable = dv.ToTable();

            /* Update both TC and TC_Sim */
            Optimization.Data_Management.RankManagerForm.rankManagerForm.Label1text = "Now updating Azure tables.";
            for (int n = 1; n <= 2; n++) 
            {
                OppNum = 0;
                tableName = _TCtable[n];

                /* Set Opportunity values to an arbitrary large unique number as initialization */
                /* Large number remains if the record is not addressed in the Ranking process */
                qryUpdate =  $@"
WITH RowNbrs AS 
(
	SELECT  ID
    , ROW_NUMBER() OVER (ORDER BY ID) AS RowNbr
    FROM {tableName}
)
UPDATE  {tableName} 
SET 
    {tableName}.Opportunity = 10000 +  r.RowNbr,
    {tableName}.ROIpercent = 0 
FROM    {tableName} t
JOIN RowNbrs r ON t.ID = r.ID;
";
                conn.Open();
                cmdUpdate = new SqlCommand(qryUpdate, conn);
                da = new SqlDataAdapter(cmdUpdate);
                da.UpdateCommand = cmdUpdate;
                da.UpdateCommand.ExecuteNonQuery();
                qryUpdate = "";

                /* Update all records in TradeCoordinator with concatenated query */
                foreach (DataRow dr in OrderedTable.Rows)
                {
                    OK = true;
                    Sym = dr["Symbol"].ToString().Trim();

                    /* Skip update for Ranking Failure symbols */
                    foreach (DataRow drow in RankingFails.Rows ) 
                    {
                        string FailSym = drow["Symbol"].ToString(); ;
                        if (Sym.Trim() == FailSym.Trim()) { OK = false; }
                    }
                    
                    if (OK)
                    {
                        OppNum += 1;
                        Sum_of_Ranks = Convert.ToInt32(dr["Sum_of_Ranks"]);
                        qryUpdate += $@"
update {tableName} set 
Opportunity = {OppNum},
ROIPercent = {Sum_of_Ranks}
where Symbol = '{Sym}'; 
";
                    }
                }

                cmdUpdate = new SqlCommand(qryUpdate, conn);
                da = new SqlDataAdapter(cmdUpdate);
                da.UpdateCommand = cmdUpdate;
                da.UpdateCommand.ExecuteNonQuery();
                conn.Close();

            }

            RankManagerForm.rankManagerForm.Label1text = "SuperRank Done.";

        }
    }
}
