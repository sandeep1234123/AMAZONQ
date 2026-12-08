using BusinessIntelligence.Helpers;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace BusinessIntelligence.MyProvider
{
    public class DefaultBulkDataProcessor : IBulkDataProcessor
    {
        private readonly IBulkImportRepository repository;
        private readonly IExcelHelper spreadsheet;
        private readonly AssetTemplatesInfo assetTemplatesInfo;
        private readonly ReadConfigurationfile readConfigurationfolder;

        private IConfiguration configuration { get; }
        public DateTime startDate { get; set; } = DateTime.Now;

        public DefaultBulkDataProcessor(IBulkImportRepository repository, AssetTemplatesInfo assetTemplatesInfo, ReadConfigurationfile readConfigurationfolder, IExcelHelper spreadsheet, ApplicationUser user, IConfiguration configuration)
        {
            this.spreadsheet = spreadsheet;
            this.repository = repository;
            this.assetTemplatesInfo = assetTemplatesInfo;
            this.configuration = configuration;
            this.readConfigurationfolder = readConfigurationfolder;
        }

        public List<string> ValidateFileDetails(AssetsRequest request)
        {
            return IsValidFileDetails(request);
        }

        public string ImportFileData(AssetsRequest request)
        {
            return ProcessImportData(request);
        }

        private string ProcessImportData(AssetsRequest request)
        {
            int successCount = 0;
            int failCount = 0;
            try
            {
                string fileLocation = Path.Combine(request.FilePath, request.FileName);
                AssetTemplateInfo template = assetTemplatesInfo.GetAssetsInfo(request.AssetType);
                spreadsheet.AddAdditionalColumns(fileLocation);
                var spreadsheetColumns = spreadsheet.GetSpreadsheetColumns(fileLocation);
                DataTable xlsRecords = CreateDataTableTemplate(template);
                int rows = spreadsheet.RowCount();

                for (int rowIndex = 2; rowIndex <= rows; rowIndex++)
                {
                    BooleanResponse result = ProcessRow(rowIndex, spreadsheetColumns, spreadsheet, template, request, xlsRecords);

                    if (result.Status == ResponseStatus.Success)
                    {
                        successCount++;
                    }
                    else
                    {
                        failCount++;
                    }

                    spreadsheet.ExcelWorksheet.Cells[rowIndex, spreadsheetColumns[AssetEnum.AssetAdditionalColumn.Category.ToString()]].Value = result.Message;
                    spreadsheet.ExcelWorksheet.Cells[rowIndex, spreadsheetColumns[AssetEnum.AssetAdditionalColumn.Detail.ToString()]].Value = result.ErrorDescription;
                }

                PostImportFileAction(request, template);

                FileInfo excelFile = new FileInfo(fileLocation);
                spreadsheet.ExcelWorksheet.Protection.IsProtected = false;
                spreadsheet.ExcelPackage.SaveAs(excelFile);

                string jsonTemplate = readConfigurationfolder.GetJson("BulkImportTemplate");
                jsonTemplate = jsonTemplate?.Replace("{{Successful}}", Convert.ToString(successCount));
                jsonTemplate = jsonTemplate?.Replace("{{Error}}", Convert.ToString(failCount));

                repository.UpdateBulkdata(request.FileName, request.FilePath, request.AssetType, ResponseStatus.Success.ToString(), jsonTemplate, startDate, DateTime.Now, request.CreatedDate, 0, 0);
            }
            catch (Exception ex)
            {
                repository.UpdateBulkdata(request.FileName, request.FilePath, request.AssetType, ResponseStatus.Failed.ToString(), ex.ToString(), startDate, DateTime.Now, request.CreatedDate, 0, 0);
            }

            return request.AssetType;
        }

        private BooleanResponse ProcessRow(int rowIndex, Dictionary<string, int> spreadsheetColumns, IExcelHelper spreadsheet, AssetTemplateInfo template, AssetsRequest request, DataTable xlsRecords)
        {
            var result = new BooleanResponse();
            DataRow row = xlsRecords.Rows.Add();

            try
            {
                ModifyDataToRow(spreadsheetColumns, spreadsheet, template, rowIndex, row, xlsRecords);
                row["bulkuploadid"] = request.bulkUploadId;

                result = repository.SaveAssetsData(template.Query, xlsRecords);

                if (result.Status == ResponseStatus.Success)
                {
                    PostImportDataAction(request, template, spreadsheetColumns, spreadsheet, rowIndex);
                }
                else
                {
                    result.Status = ResponseStatus.Failed;
                    result.Message = ResponseStatus.Failed.ToString();
                }
            }
            catch (Exception ex)
            {
                result.Status = ResponseStatus.Failed;
                result.Message = ResponseStatus.Failed.ToString();
                result.ErrorDescription = ex.ToString();
            }

            xlsRecords.Rows.Clear();
            return result;
        }

        protected virtual List<string> IsValidFileDetails(AssetsRequest request)
        {
            List<string> errors = new List<string>();

            try
            {
                string fileLocation = Path.Combine(request.FilePath, request.FileName);
                //validate file path 
                if (!File.Exists(fileLocation))
                {
                    errors.Add(string.Format(MessageHelper.FileNotExists, fileLocation));
                }
                else
                {
                    //validate permission access or not
                    FileInfo f = new FileInfo(fileLocation);
                    //Sandeep by Commented the read permission to access the read linux file
                    //if ((f.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    //{
                    //    errors.Add($"{MessageHelper.PermissionNotGranted}, file location - {fileLocation}, Attributes - {JsonConvert.SerializeObject(f.Attributes)}");
                    //    //errors.Add(string.Format(MessageHelper.PermissionNotGranted, fileLocation));
                    //}

                    //validate file type
                    var isValid = spreadsheet.LoadDocument(new MemoryStream(File.ReadAllBytes(fileLocation)));
                    if (!isValid)
                    {
                        errors.Add(MessageHelper.ExcelFileFormat);
                    }

                    //validate template
                    AssetTemplateInfo template = assetTemplatesInfo.GetAssetsInfo(request.AssetType);

                    if (template == null)
                    {
                        errors.Add(string.Format(MessageHelper.TemplateNotExists, $"AssetType - {request.AssetType}"));
                    }
                    else
                    {
                        //validate file columns
                        var spreadsheetColumns = spreadsheet.GetSpreadsheetColumns(fileLocation);
                        if (spreadsheetColumns.Count() > 0)
                        {
                            var spreadColumnsIsValid = new List<string>();
                            if (template.Parameters.Keys.Count > spreadsheetColumns.Keys.Count)
                            {
                                errors.Add("Spreadsheet's Columns are not same as template");
                            }
                            else
                            {
                                //TODO
                                spreadColumnsIsValid = template.Parameters.Keys.Except(spreadsheetColumns.Keys).ToList();

                                if (spreadColumnsIsValid.Count() > 0)
                                {
                                    errors.Add(string.Format(MessageHelper.TemplateNotExists, string.Join(",", spreadColumnsIsValid)));
                                }
                            }
                        }
                        else
                        {
                            errors.Add($"Columns don't get from spreadsheet location - {fileLocation}");
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                errors.Add(ex.Message);
            }

            return errors;
        }

        protected virtual void ModifyDataToRow(Dictionary<string, int> spreadsheetColumns, IExcelHelper spreadsheet, AssetTemplateInfo template, int rowIndex, DataRow row, DataTable xlsRecords)
        {
            foreach (var columnMap in spreadsheetColumns)
            {
                if (template.Parameters.TryGetValue(columnMap.Key, out var value))
                {
                    row[value] = spreadsheet[rowIndex, columnMap.Value].Value?.ToString();
                }
            }
        }

        protected virtual void PostImportDataAction(AssetsRequest request, AssetTemplateInfo template, Dictionary<string, int> spreadsheetColumns, IExcelHelper spreadsheet, int rowIndex)
        {

        }

        protected virtual void PostImportFileAction(AssetsRequest request, AssetTemplateInfo template)
        {
        }

        protected virtual DataTable CreateDataTableTemplate(AssetTemplateInfo assets)
        {
            DataTable xlsRecords = new DataTable();
            foreach (var dt in assets.Parameters)
            {
                xlsRecords.Columns.Add(dt.Value);
            }

            xlsRecords.Columns.Add("bulkuploadid");
            return xlsRecords;
        }
    }
}
