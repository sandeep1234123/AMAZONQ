using Microsoft.Extensions.Logging;
using Providers.Common;
using Providers.Common.Data;
using Providers.Repository.Data;
using Providers.Repository.Interfaces;
using System;
using System.Collections.Generic;
using System.Data;

namespace Providers.Repository
{
    internal class AssetsSettingRepository : IAssetsSettingRepository
    {
        private readonly IDataService _dataService;
        public AssetsSettingRepository(IDataService dataService)
        {
            _dataService = dataService ?? throw new ArgumentNullException(nameof(dataService));
        }

        public bool SaveAssetsSetting(string assetDeatails)
        {
           var data = _dataService.GetConnectionString();
            return true;
        }
    }
}