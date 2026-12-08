using BusinessIntelligence.Helpers;
using BusinessIntelligence.Interface;
using BusinessIntelligence.MSEDCL;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.SPM;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using Microsoft.Extensions.DependencyInjection;
using Providers.Repository.Interfaces;

namespace BusinessIntelligence
{
    public class DependencyRegistration
    {
        public void Register(IServiceCollection container)
        {
            container.AddScoped<IBulkImportService, BulkImportService>();
            container.AddScoped<IExcelHelper, ExcelHelper>();
            container.AddScoped<IVendorService, VendorService>();
            container.AddScoped<IAdminService, AdminService>();
            container.AddScoped<IMeterService, MeterService>();
            container.AddScoped<IModemService, ModemService>();
            container.AddScoped<IMeterInstallationService, MeterInstallationService>();
            container.AddScoped<IModemInstallationService, ModemInstallationService>();
            container.AddScoped<IProjectService, ProjectService>();
            container.AddScoped<IMoveOutService, MoveOutService>();
            container.AddScoped<IFileService, FileService>();
            container.AddScoped<IMeterReplacementService, MeterReplacementService>();
            container.AddScoped<INotificationService, NotificationService>();
            container.AddScoped<IConsumerManagementService, ConsumerManagementService>();
            container.AddScoped<IReportsService, ReportsService>();
            container.AddScoped<IMeterSwapIntegrationService, MeterSwapIntegrationService>();
            container.AddScoped<IHierarchyFilterService, HierarchyFilterService>();
            container.AddScoped<IBulkImportFactory, BulkImportFactory>();
            container.AddScoped<IModemReplacementService, ModemReplacementService>();
            container.AddScoped<IInitialMasterService, InitialMasterService>();
            container.AddScoped<IDTInstallationService, DTInstallationService>();
            container.AddScoped<IMCOService, MCOService>();
            container.AddScoped<IHTCTInstallationService, HTCTInstallationService>();
            container.AddScoped<ISwappingMeterService, SwappingMeterService>();
            container.AddScoped<ILTCTInstallationService, LTCTInstallationService>();
            container.AddScoped<IFeederInstallationService, FeederInstallationService>();
            container.AddScoped<ISyncMeterService, SyncMeterService>();
            //Hierarchy Integration
            container.AddScoped<IHierarchyIntegartionService, HierarchyIntegartionService>();
            //container.AddScoped<ISPMRepository, SPMRepository>();
            container.AddScoped<ISPMService, SPMService>();
            container.AddScoped<IMSEDCLService, MSEDCLService>();
            container.AddScoped<DefaultBulkDataProcessor>()
                .AddScoped<IBulkDataProcessor, DefaultBulkDataProcessor>(s => s.GetService<DefaultBulkDataProcessor>());
            container.AddScoped<MeterBulkDataProcessor>()
                .AddScoped<IBulkDataProcessor, MeterBulkDataProcessor>(s => s.GetService<MeterBulkDataProcessor>());
            container.AddScoped<ModemBulkDataProcessor>()
                .AddScoped<IBulkDataProcessor, ModemBulkDataProcessor>(s => s.GetService<ModemBulkDataProcessor>());
            //MI communication Log Depedency
            container.AddScoped<IMICommunicationLogService,
                  MICommunicationLogService>();

        }
    }
}