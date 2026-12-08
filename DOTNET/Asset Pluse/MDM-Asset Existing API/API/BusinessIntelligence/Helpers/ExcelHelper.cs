using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace BusinessIntelligence.Helpers
{
    internal class ExcelHelper : IExcelHelper
    {
        private ExcelPackage _excelPackage;
        private ExcelWorksheet _worksheet;

        public ExcelPackage ExcelPackage => _excelPackage;

        public ExcelWorksheet ExcelWorksheet => _worksheet;

        public ExcelRange this[int row, int col] => _worksheet.Cells[row, col];

        public int ColumnCount()
        {
            return _worksheet.Dimension.Columns;
        }

        public bool LoadDocument(Stream file)
        {
            try
            {
                _excelPackage = new ExcelPackage(file);
                _worksheet = _excelPackage.Workbook.Worksheets[0];
                return true;
            }
            catch
            {
                return false;
            }
        }

        public int RowCount()
        {
            return _worksheet.Dimension.End.Row;
        }

        public void AddNewRow()
        {
            _worksheet.InsertRow(_worksheet.Dimension.End.Row, 1);
        }

        public Stream SaveDocument()
        {
            _worksheet.Protection.IsProtected = true;
            var stream = new MemoryStream();
            _excelPackage.Save(); // for local drive
            stream.Seek(0, SeekOrigin.Begin);
            _excelPackage = null;
            _worksheet = null;
            return stream;
        }

        public void AddAdditionalColumns(string path)
        {
            List<string> columns = new List<string> { "Category", "Detail" };
            _worksheet.InsertColumn((_worksheet.Dimension.End.Column + 1), columns.Count());
            foreach (var column in columns)
            {
                _worksheet.Cells[1, (_worksheet.Dimension.End.Column + 1)].Value = column;
            }
            FileInfo excelFile = new FileInfo(path);
            _worksheet.Protection.IsProtected = false;
            _excelPackage.SaveAs(excelFile);
        }

        public Dictionary<string, int> GetSpreadsheetColumns(string path)
        {
            var columnsMap = new Dictionary<string, int>();
            for (var colIndex = 1; colIndex <= ColumnCount(); colIndex++)
            {
                var columnName = _worksheet.Cells[1, colIndex].Text;
                if (string.IsNullOrEmpty(columnName))
                {
                    // Skip columns without a value heading cell.
                    continue;
                }
                columnsMap.Add(columnName, colIndex);
            }

            return columnsMap;
        }

        public string CreateExcel(List<string> columns, string filepath)
        {
            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("Sheet1");
                for (var colIndex = 1; colIndex <= columns.Count; colIndex++)
                {
                    sheet.Cells[1, colIndex].Value = columns[colIndex - 1];
                }
                package.SaveAs(new FileInfo(filepath));
                return "";
            }
        }

        public MemoryStream CreateExcelFile(List<string> columns)
        {
            MemoryStream dataStream;
            using (var package = new ExcelPackage())
            {
                var sheet = package.Workbook.Worksheets.Add("Sheet1");
                for (var colIndex = 1; colIndex <= columns.Count; colIndex++)
                {
                    sheet.Cells[1, colIndex].Value = columns[colIndex - 1];
                }
                dataStream = new MemoryStream(package.GetAsByteArray());
            }
            return dataStream;
        }

        public DataTable ConvertSpreadsheetToDataTable(IExcelHelper spreadsheet)
        {
            var data = new DataTable();
            var columns = spreadsheet.ColumnCount();

            var indexStarter = 1;
            var startRow = 2;

            // Map the name of the DataTable column with the index of the column in the spreadsheet.
            var columnsMap = new Dictionary<string, int>();


            for (var colIndex = indexStarter; colIndex <= columns; colIndex++)
            {
                var columnName = spreadsheet[1, colIndex].Text;
                if (string.IsNullOrEmpty(columnName))
                {
                    // Skip columns without a language heading cell.
                    continue;
                }

                data.Columns.Add(columnName);
                columnsMap.Add(columnName, colIndex);
            }

            // Fill in rows
            var rows = spreadsheet.RowCount();
            for (var rowIndex = startRow; rowIndex <= rows; rowIndex++)
            {
                var row = data.NewRow();

                foreach (var columnMap in columnsMap)
                {
                    row[columnMap.Key] = spreadsheet[rowIndex, columnMap.Value].Text;
                }

                data.Rows.Add(row);
            }

            return data;
        }
    }
}