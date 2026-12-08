using System.Collections.Generic;
using System.Data;
using System.IO;
using OfficeOpenXml;

namespace BusinessIntelligence.Helpers
{
    public interface IExcelHelper
    {
        ExcelPackage ExcelPackage { get; }
        ExcelWorksheet ExcelWorksheet { get; }
        ExcelRange this[int row, int col] { get; }
        int RowCount();
        void AddNewRow();
        int ColumnCount();
        bool LoadDocument(Stream file);
        Stream SaveDocument();
        void AddAdditionalColumns(string path);
        Dictionary<string, int> GetSpreadsheetColumns(string path);
        string CreateExcel(List<string> columns, string filepath);
        MemoryStream CreateExcelFile(List<string> columns);
        DataTable ConvertSpreadsheetToDataTable(IExcelHelper spreadsheet);
    }
}