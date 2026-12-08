using BusinessIntelligence.Configuration;
using BusinessIntelligence.Interface;
using BusinessIntelligence.Mapper;
using BusinessIntelligence.MSEDCL;
using BusinessIntelligence.MSEDCL.Data.Response;
using BusinessIntelligence.MyProvider;
using BusinessIntelligence.MyProvider.Data;
using BusinessIntelligence.MyProvider.Data.Assets;
using BusinessIntelligence.MyProvider.Data.Assets.Model;
using BusinessIntelligence.SPM;
using BusinessIntelligence.SPM.Data;
using BusinessIntelligence.SPM.Data.Request;
using BusinessIntelligence.SPM.Data.Response;
using BusinessIntelligence.WorkFlowMapping;
using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.IdentityManagement;
using Genus.IoT.Essentials.Integration;
using Genus.IoT.Essentials.Prepayment;
using Genus.IoT.Essentials.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Providers.Repository;
using Providers.Repository.Data.DTOs.Request;
using Providers.Repository.Data.DTOs.Response;
using Providers.Repository.Data.Model;
using Providers.Repository.Interfaces;
using Providers.Utility;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Transactions;
using static BusinessIntelligence.MyProvider.Data.Assets.Model.ResourceResponse;

namespace BusinessIntelligence.MyProvider
{
    public class SwappingMeterService : BaseApplicationService, ISwappingMeterService
    {
        private readonly IMDMSyncServices syncServicesMDM;
        private readonly IMeterSwapIntegrationRepository repository;
        private readonly IFileService fileService;
        private readonly SysConfiguration sysConfiguration;
        private readonly IConsumerManagementService consumerManagementService;
        private readonly ISPMService sPMService;
        private readonly IMSEDCLService iMSEDCLService;
        private readonly IBulkImportService bulkImportService;
        private readonly RestClientHelper restClientHelper;
        private readonly IConfiguration _configuration;
        private readonly IMeterInstallationMapper _mapper;
        private readonly IHttpClientFactory _httpClientFactory;
        //private object configuration;

        public SwappingMeterService(IHttpClientFactory httpClientFactory, IMeterSwapIntegrationRepository initialMasterRepository, IMDMSyncServices mDMSyncServices, IFileService fileService, IConsumerManagementService consumerManagementService, IOptions<SysConfiguration> sysConfiguration, ApplicationUser user, IConfiguration configuration, ISPMService sPMService, IBulkImportService bulkImportService, IMSEDCLService iMSEDCLService, RestClientHelper restClientHelper, IMeterInstallationMapper mapper) : base(user, configuration)
        {
            this.syncServicesMDM = mDMSyncServices;
            this.repository = initialMasterRepository;
            this.fileService = fileService;
            this.sPMService = sPMService;
            this.sysConfiguration = sysConfiguration.Value;
            this.consumerManagementService = consumerManagementService;
            this.bulkImportService = bulkImportService;
            this.iMSEDCLService = iMSEDCLService;
            this.restClientHelper = restClientHelper;
            this._configuration = configuration;
            this._mapper = mapper;
            this._httpClientFactory = httpClientFactory;

        }

        public DataTable GetOperationList()
        {
             DataTable operationDataList = new DataTable();
            operationDataList = repository.GetOperationList();
            return operationDataList;
        }

        public DataTable GetSwappingMeterList(string value, int pageNo, int pageSize)
        {
            DataTable result = new DataTable();
            result = repository.GetSwappingMeterList(value, pageNo,pageSize);
            return result;
        }
    }
}
