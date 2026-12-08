using BusinessIntelligence.Interface;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace BusinessIntelligence.MyProvider
{
    public interface IBulkImportFactory
    {
        IBulkDataProcessor GetParserInstance(string actionType);
    }

    public class BulkImportFactory : IBulkImportFactory
    {
        private readonly IServiceProvider serviceProvider;

        public BulkImportFactory(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        public IBulkDataProcessor GetParserInstance(string actionType)
        {
            IBulkDataProcessor bulkresponse = null;

            if (actionType.Contains("MeterInsert", StringComparison.InvariantCultureIgnoreCase))
            {
                bulkresponse = serviceProvider.GetRequiredService<MeterBulkDataProcessor>();
            }
            else if(actionType.Contains("ModemInsert", StringComparison.InvariantCultureIgnoreCase))
            {
                bulkresponse = serviceProvider.GetRequiredService<ModemBulkDataProcessor>();
            }
            //TODO: NFMS
            else if (actionType.Contains("NFMSInsert", StringComparison.InvariantCultureIgnoreCase))
            {
                bulkresponse = serviceProvider.GetRequiredService<ModemBulkDataProcessor>();
            }
            else
            {
                bulkresponse = serviceProvider.GetRequiredService<DefaultBulkDataProcessor>();
            }

            return bulkresponse;
        }
    }
}
