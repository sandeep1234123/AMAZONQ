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

namespace BusinessIntelligence.MyProvider
{
    public class MeterBulkDataProcessor : DefaultBulkDataProcessor
    {
        private readonly IExcelHelper spreadsheet;
        private readonly AssetTemplatesInfo assetTemplatesInfo;
        private readonly IBulkImportRepository repository;
        private readonly IMeterRepository meterRepositor;
        private readonly ApplicationUser user;

        public MeterBulkDataProcessor(IBulkImportRepository repository, IMeterRepository meterRepositor, AssetTemplatesInfo assetTemplatesInfo, ReadConfigurationfile readConfigurationfolder, IExcelHelper spreadsheet, ApplicationUser user, IConfiguration configuration)
            : base(repository, assetTemplatesInfo, readConfigurationfolder, spreadsheet, user, configuration)
        {
            this.spreadsheet = spreadsheet;
            this.assetTemplatesInfo = assetTemplatesInfo;
            this.repository = repository;
            this.meterRepositor = meterRepositor;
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
            string meterNo = string.Empty;

            if (spreadsheet != null && spreadsheetColumns.TryGetValue("Full MID", out var idx))
            {
                meterNo = spreadsheet[rowIndex, idx].Value?.ToString();

                if (!string.IsNullOrWhiteSpace(meterNo))
                {
                    //Seals import
                    List<MeterSeal> meterSeals = new List<MeterSeal> {
                        new MeterSeal { SealNumber = "LHS_Seal", SealType = "intact"},
                        new MeterSeal { SealNumber = "RHS_Seal", SealType = "intact" },
                        new MeterSeal { SealNumber = "LHS_Hologram", SealType = "intact" },
                        new MeterSeal { SealNumber = "RHS_Hologram", SealType = "intact" },
                        new MeterSeal { SealNumber = "Module_Seal", SealType = "intact" },
                        new MeterSeal { SealNumber = "Battery_Hologram", SealType = "intact" },
                        new MeterSeal { SealNumber = "Accessories_Seal1", SealType = "intact" },
                        new MeterSeal { SealNumber = "Accessories_Seal2", SealType = "intact" },
                        new MeterSeal { SealNumber = "Accessories_Seal3", SealType = "intact" },
                    };

                    foreach (MeterSeal meterSeal in meterSeals)
                    {
                        if (spreadsheetColumns.TryGetValue(meterSeal.SealNumber, out var val))
                        {
                            string currtgData = spreadsheet[rowIndex, val].Value?.ToString();

                            if (!string.IsNullOrWhiteSpace(currtgData))
                            {
                                meterSeal.SealNumber = currtgData;
                            }
                            else
                            {
                                meterSeal.SealNumber = null;
                            }
                        }
                        else
                        {
                            meterSeal.SealNumber = null;
                        }
                    }

                    meterSeals = meterSeals.Where(x => !string.IsNullOrWhiteSpace(x.SealNumber)).ToList();

                    if (meterSeals.Count() > 0)
                    {
                        meterRepositor.AddMeterSeals(meterNo, meterSeals, 0);
                    }


                    //Meter Files
                    Meter meter = new Meter { MeterNumber = meterNo };

                    if (spreadsheetColumns.TryGetValue("DI No.", out var diIdx))
                    {
                        string diNo = spreadsheet[rowIndex, diIdx].Value?.ToString();
                        meter.DispatchInstructionNumber = diNo;
                    }
                    if (spreadsheetColumns.TryGetValue("DC No.", out var dcIdx))
                    {
                        string dcNo = spreadsheet[rowIndex, dcIdx].Value?.ToString();
                        meter.DeliveryChallanNumber = dcNo;
                    }
                    if (spreadsheetColumns.TryGetValue("IR No.", out var irIdx))
                    {
                        string irNo = spreadsheet[rowIndex, irIdx].Value?.ToString();
                        meter.InspectionReport = irNo;
                    }

                    string mtrFileId = meterRepositor.AddMeterFiles(meter);
                    meterRepositor.UpdateMeterFile(meter.MeterNumber, mtrFileId);
                }
            }
        }

        protected override void PostImportFileAction(AssetsRequest request, AssetTemplateInfo template)
        {
            if (template?.Name.ToLower() == "meterinsert")
            {
                string mtrStatus = user?.Configuration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
                repository.PostMeterCreation(request.bulkUploadId, mtrStatus);
            }
            else if (template?.Name.ToLower() == "modeminsert")
            {
                string mtrStatus = user?.Configuration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
                repository.PostModemCreation(request.bulkUploadId, mtrStatus);
            }
            //TODO: NFMS
            else if (template?.Name.ToLower() == "nfmsinsert")
            {
                string mtrStatus = user?.Configuration?.SysConfig?.Misc?.DefaultMeterState ?? "Inventory";
                repository.PostModemCreation(request.bulkUploadId, mtrStatus);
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
