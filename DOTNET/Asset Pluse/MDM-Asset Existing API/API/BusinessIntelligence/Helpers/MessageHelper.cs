using OfficeOpenXml;

namespace BusinessIntelligence.Helpers
{
    public static class MessageHelper
    {
        public const string FileNotExists = "File not found on {0}";
        public const string TemplateNotExists = "{0} template not exists";
        public const string ExcelFileFormat = "Excel file format is not valid";
        public const string TemplateColumnsNotMatch = "Template columns don't match with excel - {0}";
        public const string PermissionNotGranted = "Access Permission Not Granted";
    }
}