using BusinessIntelligence.Mapper;
using DocumentFormat.OpenXml.Office2016.Drawing.ChartDrawing;
using Microsoft.AspNetCore.JsonPatch.Adapters;
using Microsoft.Extensions.DependencyInjection;
using Providers.AdapterFactory;
using Providers.AdapterSource;
using Providers.Repository;
using Providers.Repository.Interfaces;


namespace Providers
{
    public class DependencyRegistration
    {
        public void Register(IServiceCollection container)
        {
            container.AddScoped<IBulkImportRepository, BulkImportRepository>();
            container.AddScoped<IVendorRepository, VendorRepository>();
            container.AddScoped<IAdminRepository, AdminRepository>();
            container.AddScoped<IProjectRepository, ProjectRepository>();
            container.AddScoped<IMeterRepository, MeterRepository>();
            container.AddScoped<IModemRepository, ModemRepository>();
            container.AddScoped<IMeterInstallationRepository, MeterInstallationRepository>();
            container.AddScoped<IModemInstallationRepository, ModemInstallationRepository>();
            container.AddScoped<IModemReplacementRepository, ModemReplacementRepository>();
            container.AddScoped<IFileRepository, FileRepository>();
            container.AddScoped<IMoveOutRepository, MoveOutRepository>();
            container.AddScoped<IMeterReplacementRepository, MeterReplacementRepository>();
            container.AddScoped<IOfficeHierarchyRepository, OfficeHierarchyRepository>();
            //Dependencies Injections added for Network Meters
            container.AddScoped<INetworkMeterRepository, NetworkMeterRepository>();
            container.AddScoped<INetworkModemRepository, NetworkModemRepository>();
            //Dependencies Injections added for Consumer
            container.AddScoped<IConsumerManagementRepository, ConsumerManagementRepository>();
            container.AddScoped<IReportsRepository, ReportsRepository>();
            container.AddScoped<IMeterSwapIntegrationRepository, MeterSwapIntegrationRepository>();
            container.AddScoped<IHierarchyFilterRepository, HierarchyFilterRepository>();
            container.AddScoped<IInitialMasterRepository, InitialMasterRepository>();
            container.AddScoped<ISyncMeterRepository, SyncMeterRepository>();
            //Add NSC Mapper
            container.AddScoped<IMeterInstallationMapper, MeterInstallationMapper>();
            //Add Hierarchy Intergation
            container.AddScoped<IHierarchyChangeRepository, HierarchyIntegartionRepository>();
            container.AddScoped<IMCORepository, MCORepository>();
            container.AddScoped<ICommonRepository, CommonRepository>();
            //MI communication Log Depedency
            container.AddScoped<IMICommunicationLogRepository,
                  MICommunicationLogRepository>();
            

        }
    }
}