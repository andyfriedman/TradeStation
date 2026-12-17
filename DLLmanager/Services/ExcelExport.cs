using System;
using System.Data;
using System.Windows.Forms;
using System.IO;
using NPOI.XSSF.UserModel;
using NPOI.SS.UserModel;

namespace Optimization.Services
{
    class ExcelExport
    {
        public void DataTable2Excel(DataTable dt, string xlPath)
        {
            XSSFWorkbook workbook = new XSSFWorkbook();
            ISheet sheet = workbook.CreateSheet("DataTable");
            IRow headerRow = sheet.CreateRow(0);

            /* create header row */
            for (int i = 0; i < dt.Columns.Count; i++)
            {
                ICell cell = headerRow.CreateCell(i);
                cell.SetCellValue(dt.Columns[i].ColumnName);
            }

            /* iterate thru columns and rows */
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                int rowIndex = i + 1;
                IRow row = sheet.CreateRow(rowIndex);

                for (int j = 0; j < dt.Columns.Count; j++)
                {
                    ICell cell = row.CreateCell(j);
                    DataRow o = dt.Rows[i];

                    Type t = (o.ItemArray[j].GetType());

                    if (t == typeof(bool))
                    { cell.SetCellValue(o.ItemArray[j].ToString()); }

                    if (t == typeof(string))
                    { cell.SetCellValue(o.ItemArray[j].ToString()); }

                    if (t == typeof(double))
                    { cell.SetCellValue(Convert.ToDouble(o.ItemArray[j])); }

                    if (t == typeof(int))
                    { cell.SetCellValue(Convert.ToInt32(o.ItemArray[j])); }

                    if (t == typeof(long))
                    { cell.SetCellValue(Convert.ToInt64(o.ItemArray[j])); }

                    if (t == typeof(DateTime))
                    {
                        cell.SetCellValue(Convert.ToDateTime(o.ItemArray[j]));

                        var newDataFormat = workbook.CreateDataFormat();
                        var style = workbook.CreateCellStyle();
                        style.DataFormat = newDataFormat.GetFormat("MM/dd/yyyy HH:mm:ss");
                        cell.CellStyle = style;
                    }
                }
            }

            /* autosize all columns */
            foreach (DataColumn column in dt.Columns)
            {
                sheet.AutoSizeColumn(column.Ordinal);
            }

            /* write to file on disk */
            try
            {
                using FileStream stream = new FileStream(xlPath, FileMode.Create, FileAccess.Write);
                workbook.Write(stream);
            }
            catch (Exception e)
            {
                MessageBox.Show(e.ToString(), "Error - failure to create Excel file", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
