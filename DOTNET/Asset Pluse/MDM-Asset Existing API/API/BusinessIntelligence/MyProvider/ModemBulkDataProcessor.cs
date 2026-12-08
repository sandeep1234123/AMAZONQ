using BusinessIntelligence.Helpers;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.Essentials.IdentityManagement;
using Microsoft.Extensions.Configuration;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Interfaces;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Services;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Microsoft.Extensions.Logging;
using Providers.Repository.Data.DTOs.DB;
using Providers.Repository;

namespace BusinessIntelligence.MyProvider
{
    public class ModemBulkDataProcessor : DefaultBulkDataProcessor
    {
        private readonly IExcelHelper spreadsheet;
        private readonly AssetTemplatesInfo assetTemplatesInfo;
        private readonly IBulkImportRepository repository;
        private readonly IModemRepository modemRepositor;
        private readonly ApplicationUser user;

        public ModemBulkDataProcessor(IBulkImportRepository repository, IModemRepository modemRepositor, AssetTemplatesInfo assetTemplatesInfo, ReadConfigurationfile readConfigurationfolder, IExcelHelper spreadsheet, ApplicationUser user, IConfiguration configuration)
            : base(repository, assetTemplatesInfo, readConfigurationfolder, spreadsheet, user, configuration)
        {
            this.spreadsheet = spreadsheet;
            this.assetTemplatesInfo = assetTemplatesInfo;
            this.repository = repository;
            this.modemRepositor = modemRepositor;
            this.user = user;
        }

        protected override void ModifyDataToRow(Dictionary<string, int> spreadsheetColumns, IExcelHelper spreadsheet, AssetTemplateInfo template, int rowIndex, DataRow row, DataTable xlsRecords)
        {
            if (spreadsheet != null)
            {
                //foreach (var columnMap in spreadsheetColumns)
                //{
                //    if (template.Parameters.TryGetValue(columnMap.Key, out var value))
                //    {
                //        row[value] = spreadsheet[rowIndex, columnMap.Value].Value?.ToString();
                //    }
                //}

                base.ModifyDataToRow(spreadsheetColumns, spreadsheet, template, rowIndex, row, xlsRecords);

                if (spreadsheetColumns.TryGetValue("CurrentRating", out var val))
                {
                    List<string> currtgData = spreadsheet[rowIndex, val].Value?.ToString()?.Split("-").ToList();

                    if (currtgData != null && currtgData.Any())
                    {
                        if (currtgData.Count == 2)
                        {
                            row["currrtgmax"] = currtgData[1];
                        }

                        row["currrtgmin"] = currtgData[0];
                    }
                }
            }
        }

        protected override void PostImportDataAction(AssetsRequest request, AssetTemplateInfo template, Dictionary<string, int> spreadsheetColumns, IExcelHelper spreadsheet, int rowIndex)
        {
            string modemNo = string.Empty;

            if (spreadsheet != null && spreadsheetColumns.TryGetValue("Full MID", out var idx))
            {
                modemNo = spreadsheet[rowIndex, idx].Value?.ToString();

                if (!string.IsNullOrWhiteSpace(modemNo))
                {
                    //Seals import
                    List<ModemSeal> modemSeals = new List<ModemSeal> {
                        new ModemSeal { SealNumber = "LHS_Seal", SealType = "intact"},
                        new ModemSeal { SealNumber = "RHS_Seal", SealType = "intact" },
                        new ModemSeal { SealNumber = "LHS_Hologram", SealType = "intact" },
                        new ModemSeal { SealNumber = "RHS_Hologram", SealType = "intact" },
                        new ModemSeal { SealNumber = "Module_Seal", SealType = "intact" },
                        new ModemSeal { SealNumber = "Battery_Hologram", SealType = "intact" },
                        new ModemSeal { SealNumber = "Accessories_Seal1", SealType = "intact" },
                        new ModemSeal { SealNumber = "Accessories_Seal2", SealType = "intact" },
                        new ModemSeal { SealNumber = "Accessories_Seal3", SealType = "intact" },
                    };

                    foreach (ModemSeal modemSeal in modemSeals)
                    {
                        if (spreadsheetColumns.TryGetValue(modemSeal.SealNumber, out var val))
                        {
                            string currtgData = spreadsheet[rowIndex, val].Value?.ToString();

                            if (!string.IsNullOrWhiteSpace(currtgData))
                            {
                                modemSeal.SealNumber = currtgData;
                            }
                            else
                            {
                                modemSeal.SealNumber = null;
                            }
                        }
                        else
                        {
                            modemSeal.SealNumber = null;
                        }
                    }

                    modemSeals = modemSeals.Where(x => !string.IsNullOrWhiteSpace(x.SealNumber)).ToList();

                    if (modemSeals.Count() > 0)
                    {
                        modemRepositor.AddModemSeals(modemNo, modemSeals, 0);
                    }


                    ////Meter Files
                    //Modem modem = new Modem { ModemNumber = modemNo };

                    //if (spreadsheetColumns.TryGetValue("DI No.", out var diIdx))
                    //{
                    //    string diNo = spreadsheet[rowIndex, diIdx].Value?.ToString();
                    //    meter.DispatchInstructionNumber = diNo;
                    //}
                    //if (spreadsheetColumns.TryGetValue("DC No.", out var dcIdx))
                    //{
                    //    string dcNo = spreadsheet[rowIndex, dcIdx].Value?.ToString();
                    //    meter.DeliveryChallanNumber = dcNo;
                    //}
                    //if (spreadsheetColumns.TryGetValue("IR No.", out var irIdx))
                    //{
                    //    string irNo = spreadsheet[rowIndex, irIdx].Value?.ToString();
                    //    meter.InspectionReport = irNo;
                    //}

                    //string mtrFileId = meterRepositor.AddMeterFiles(meter);
                    //meterRepositor.UpdateMeterFile(meter.MeterNumber, mtrFileId);
                }
            }
        }

        protected override void PostImportFileAction(AssetsRequest request, AssetTemplateInfo template)
        {
            
            if (template?.Name.ToLower() == "modeminsert")
            {
                string modemStatus = user?.Configuration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
                repository.PostModemCreation(request.bulkUploadId, modemStatus);
            }
            else if(template?.Name.ToLower() == "meterinsert")
            {
                string mtrStatus = user?.Configuration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
                repository.PostMeterCreation(request.bulkUploadId, mtrStatus);
            }
        }

        protected override DataTable CreateDataTableTemplate(AssetTemplateInfo assets)
        {
            DataTable xlsRecords = base.CreateDataTableTemplate(assets);
            xlsRecords.Columns.Add(new DataColumn("currrtgmin"));
            xlsRecords.Columns.Add(new DataColumn("currrtgmax"));
            return xlsRecords;
        }
    }
}
