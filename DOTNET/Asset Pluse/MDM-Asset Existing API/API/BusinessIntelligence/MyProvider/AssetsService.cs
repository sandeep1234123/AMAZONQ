using BusinessIntelligence.Helpers;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MyProvider.Data.Assets;
using Providers.Common.Data;
using Providers.Repository.Data.DTOs.Enum;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Interfaces;
using Providers.Utility;
using Providers.WorkFlowMapping;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;

namespace BusinessIntelligence.MyProvider
{
    internal class AssetsService : IAssetsService
    {
        private readonly IAssetsRepository _assetsRepository;
        private readonly IExcelHelper _spreadsheet;
        private readonly ILocalFileService _localFileService;
        //rabbitMq
        //QueuePublisher publisher;

        public AssetsService(IAssetsRepository assetsRepository, IExcelHelper spreadsheet, ILocalFileService localFileService)
        {
            _assetsRepository = assetsRepository;
            _spreadsheet = spreadsheet;
            _localFileService = localFileService;
        }

        public AssetResponse ManageAssetData(AssetsRequest request)
        {
            Random rnd = new Random();
          
            AssetResponse response = new AssetResponse();
            List<BooleanResponse> dbResults = new List<BooleanResponse>();
            try
            {
                if (!IsValidSpreadSheet(request, ref response))
                    return response;

                var template = new AssetsInfo();
                var templates = CustomCast.JsonToEntityList<AssetsInfo>().ToList(); //.FirstOrDefault(x => x.Name == request.AssetType);
                foreach (var asset in templates) 
                { 
                    if (asset.Name == request.AssetType) 
                    { 
                        template = asset; 
                        break; 
                    } 
                }

                _spreadsheet.AddAdditionalColumns(request.FilePath);
                var spreadsheetColumns = _spreadsheet.GetSpreadsheetColumns(request.FilePath);

                DataTable xlsRecords = DataTemplate(template);
                var rows = _spreadsheet.RowCount();
                for (var rowIndex = 2; rowIndex <= rows; rowIndex++)
                {
                    var result = new BooleanResponse();
                    try
                    {
                        DataRow row = xlsRecords.Rows.Add();
                        foreach (var columnMap in spreadsheetColumns)
                        {
                            if (template.Parameters.TryGetValue(columnMap.Key, out var value))
                            {
                                row[value] = _spreadsheet[rowIndex, columnMap.Value].Text;
                            }
                        }

                        result = _assetsRepository.SaveAssetsData(template.Query, xlsRecords);
                        dbResults.Add(result);
                    }
                    catch (System.Exception ex)
                    {
                        result.Status = ResponseStatus.Failed;
                        result.Message = ResponseStatus.Failed.ToString();
                        result.ErrorDescription = ex.ToString();
                        dbResults.Add(result);
                    }
                    _spreadsheet.ExcelWorksheet.Cells[rowIndex, spreadsheetColumns[AssetEnum.AssetAdditionalColumn.Category.ToString()]].Value = result.Message;
                    _spreadsheet.ExcelWorksheet.Cells[rowIndex, spreadsheetColumns[AssetEnum.AssetAdditionalColumn.Detail.ToString()]].Value = result.ErrorDescription;

                    xlsRecords.Clear();
                }

                FileInfo excelFile = new FileInfo(request.FilePath);
                _spreadsheet.ExcelWorksheet.Protection.IsProtected = false;
                _spreadsheet.ExcelPackage.SaveAs(excelFile);
            }
            catch (System.Exception ex)
            {
                response.Status = ResponseStatus.Failed;
                response.Message = ex.Message;
                response.ErrorDescription = ex.Message.ToString();
            }
            return response;
        }

        public AssetTypeResponse GetAssetTypes()
        {
            AssetTypeResponse response = new AssetTypeResponse();
            try
            {
                var templates = CustomCast.JsonToEntityList<AssetsInfo>()?.ToList();
                foreach (var template in templates)
                {
                    AllAssetType result = new AllAssetType();
                    result.AssetType = template.Name;
                    var sampleFilePath = $"{Directory.GetCurrentDirectory()}/TemplateSampleFile";
                    _localFileService.CreateDirectoryIfNotExists(sampleFilePath);
                    result.SampleFilePath = $"{sampleFilePath}/{result.AssetType}.xlsx";
                    if (!System.IO.File.Exists(result.SampleFilePath))
                    {
                        var templateparameters = (List<string>)template.Parameters.ToList().Select(x => x.Key).ToList();
                        _spreadsheet.CreateExcel(templateparameters, result.SampleFilePath);
                    }
                    response.Data.Add(result);
                }
            }
            catch (System.Exception ex)
            {
                response.Status = ResponseStatus.Failed;
                response.Message = ex.Message;
                response.ErrorDescription = ex.ToString();
            }

            return response;
        }

        public MemoryStream GetAssetTypeByName(string assestType)
        {
            AssetTypeResponse response = new AssetTypeResponse();
            MemoryStream stream = new MemoryStream();
            try
            {

                //var templates1 = CustomCast.JsonToEntityList<AssetsInfo>()?.FirstOrDefault(x => x.Name == assestType);
                AssetsInfo template = null;
                var templates = CustomCast.JsonToEntityList<AssetsInfo>();
                foreach (var asset in templates)
                {
                    if (asset.Name == assestType)
                    { template = asset; break; }
                }

                //var templateparameters = (List<string>)template.Parameters.ToList().Select(x => x.Key).ToList();
                List<string> templateparameters = new List<string>();
                var perameter = template.Parameters;
                foreach (var temp in perameter)
                {
                    templateparameters.Add(temp.Key);
                }
                stream = _spreadsheet.CreateExcelFile(templateparameters);

            }
            catch (System.Exception ex)
            {
                response.Status = ResponseStatus.Failed;
                response.Message = ex.Message;
                response.ErrorDescription = ex.ToString();
            }

            return stream;

        }

        private DataTable DataTemplate(AssetsInfo assets)
        {
            DataTable xlsRecords = new DataTable();
            foreach (var dt in assets.Parameters)
            {
                xlsRecords.Columns.Add(Convert.ToString(dt.Value));
            }
            return xlsRecords;
        }

        private bool IsValidSpreadSheet(AssetsRequest request, ref AssetResponse response)
        {
            var result = false;
            try
            {
                //validate file path 
                if (!System.IO.File.Exists(request.FilePath))
                {
                    response = response.BadRequestResult(string.Format(MessageHelper.FileNotExists, request.FilePath));
                    return result;
                }

                //validate permission access or not
                FileInfo f = new FileInfo(request.FilePath);

                if ((f.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    response = response.BadRequestResult(string.Format(MessageHelper.PermissionNotGranted, request.FilePath));
                    return result;
                }

                //validate template   
                AssetsInfo template = null;
                var templates = CustomCast.JsonToEntityList<AssetsInfo>().ToList();
                foreach (var asset in templates) { if (asset.Name == request.AssetType) { template = asset; break; } }
                if (template == null)
                {
                    response = response.BadRequestResult(string.Format(MessageHelper.TemplateNotExists, request.FilePath));
                    return result;
                }

                //validate file type
                var isValid = _spreadsheet.LoadDocument(new MemoryStream(System.IO.File.ReadAllBytes(request.FilePath)));
                if (!isValid)
                {
                    response = response.BadRequestResult(MessageHelper.ExcelFileFormat);
                    return result;
                }

                //validate file columns
                var spreadsheetColumns = _spreadsheet.GetSpreadsheetColumns(request.FilePath);
                var spreadColumnsIsValid = new List<string>();
                for (int i = 0; i < template.Parameters.Keys.Count; i++)
                {
                    if (template.Parameters.Keys.ElementAt(i) != spreadsheetColumns.Keys.ElementAt(i))
                        spreadColumnsIsValid.Add(template.Parameters.Keys.ElementAt(i));
                }

                if (spreadColumnsIsValid.Count() > 0)
                {
                    response = response.BadRequestResult(string.Format(MessageHelper.TemplateNotExists, string.Join(",", spreadColumnsIsValid)));
                    return result;
                }

                return true;
            }
            catch (System.Exception ex)
            {
                response.Status = ResponseStatus.Failed;
                response.Message = ResponseStatus.Failed.ToString();
                response.ErrorDescription = ex.ToString();
                return result;
            }
        }
    }
}
