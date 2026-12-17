using System;
using System.Data;
using System.Windows.Forms;
//using Excel = Microsoft.Office.Interop.Excel;

namespace DataImporter
{
    class ExcelExporter
    {
        // see this about slowness https://stackoverflow.com/questions/3989122/microsoft-office-interop-excel-really-slow

        public void DemoDataTableToExcel() 
        {

            DataTable MyDemo = new DataTable();
            MyDemo.Columns.Add("Type", typeof(string));
            DataRow dr = MyDemo.NewRow();
            dr["Type"] = "Hello World";
            MyDemo.Rows.Add(dr);

            string filePath = $@"c:\@temp\scrat_xl";
            ExportDataTableToExcel(MyDemo, filePath);
        }


        public static bool ExportDataTableToExcel(DataTable dt, string filePath)
        {
            /* this code is deprecated due to errors with excel interop dll  01/15/2021 */

            //source  https://stackoverflow.com/questions/9478351/how-to-export-excel-from-dataset-or-datatable-in-c

            //Excel.Application oXL;
            //Excel.Workbook oWB;
            //Excel.Worksheet oSheet;

            //try
            //{
            //    // Start Excel and get Application object. 
            //    oXL = new Excel.Application();

            //    // Set some properties 
            //    oXL.Visible = true;
            //    oXL.DisplayAlerts = false;

            //    // Get a new workbook. 
            //    //oWB = oXL.Workbooks.Add(Missing.Value);
            //    oWB = oXL.Workbooks.Add();

            //    // Get the Active sheet 
            //    oSheet = (Excel.Worksheet)oWB.ActiveSheet;
            //    oSheet.Name = "Data";

            //    int rowCount = 1;
            //    foreach (DataRow dr in dt.Rows)
            //    {
            //        rowCount += 1;
            //        for (int i = 1; i < dt.Columns.Count + 1; i++)
            //        {
            //            // Add the header the first time through 
            //            if (rowCount == 2)
            //            {
            //                oSheet.Cells[1, i] = dt.Columns[i - 1].ColumnName;
            //            }
            //            oSheet.Cells[rowCount, i] = dr[i - 1].ToString();
            //        }
            //    }

            //    // Save the sheet and close 
            //    oSheet = null;
            //    oWB.SaveAs(filePath, Excel.XlFileFormat.xlWorkbookNormal);

            //    oWB.Close();
            //    oWB = null;
            //    oXL.Quit();
            //}
            //catch(Exception e)
            //{
            //    MessageBox.Show(e.ToString(), "ERROR") ;
            //    throw;
            //}
            //finally
            //{
            //    // Clean up 
            //    // NOTE: When in release mode, this does the trick 
            //    GC.WaitForPendingFinalizers();
            //    GC.Collect();
            //    GC.WaitForPendingFinalizers();
            //    GC.Collect();
            //}

            return true;
        }

    }
}
