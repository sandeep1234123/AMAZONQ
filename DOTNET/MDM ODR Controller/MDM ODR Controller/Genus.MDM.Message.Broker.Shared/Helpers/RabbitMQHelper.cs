namespace Genus.Message.Broker.Helpers
{
    public class RabbitMQHelper
    {
        public const string RCDC_CREATE_EXCHANGE = "rcdc.create.exchange"; 
        public const string RCDC_MDAS_CREATE_QUEUE = "rcdc.mdas.create.queue";
        public const string RCDC_UPDATE_EXCHANGE = "rcdc.update.exchange";
        public const string RCDC_MDM_UPDATE_QUEUE = "rcdc.mdm.update.queue";
        public const string RCDC_SPM_UPDATE_QUEUE = "rcdc.spm.update.queue";

        public const string TOU_CREATE_EXCHANGE = "tou.create.exchange";
        public const string TOU_MDAS_CREATE_QUEUE = "tou.mdas.create.queue";
        public const string TOU_UPDATE_EXCHANGE = "tou.update.exchange";
        public const string TOU_MDM_UPDATE_QUEUE = "tou.mdm.update.queue";

        public const string GENERAL_SETTINGS_CREATE_EXCHANGE = "general.settings.create.exchange";
        public const string GENERAL_SETTINGS_MDAS_CREATE_QUEUE = "general.settings.mdas.create.queue";
        public const string GENERAL_SETTINGS_UPDATE_EXCHANGE = "general.settings.update.exchange";
        public const string GENERAL_SETTINGS_MDM_UPDATE_QUEUE = "general.settings.mdm.update.queue";

        public const string READ_SERVICE_CREATE_EXCHANGE = "read.service.create.exchange";
        public const string READ_SERVICE_MDAS_CREATE_QUEUE = "read.service.mdas.create.queue";
        public const string READ_SERVICE_UPDATE_EXCHANGE = "read.service.update.exchange";
        public const string READ_SERVICE_MDM_UPDATE_QUEUE = "read.service.mdm.update.queue";

        public const string PREPAID_PARAMETERS_CREATE_EXCHANGE = "prepaid.parameters.create.exchange";
        public const string PREPAID_PARAMETERS_MDAS_CREATE_QUEUE = "prepaid.parameters.mdas.create.queue";
        public const string PREPAID_PARAMETERS_UPDATE_EXCHANGE = "prepaid.parameters.update.exchange";
        public const string PREPAID_PARAMETERS_MDM_UPDATE_QUEUE = "prepaid.parameters.mdm.update.queue";
        public const string PREPAID_PARAMETERS_SPM_UPDATE_QUEUE = "prepaid.parameters.spm.update.queue";

        public const string FOTA_CREATE_EXCHANGE = "fota.create.exchange";
        public const string FOTA_MDAS_CREATE_QUEUE = "fota.mdas.create.queue";
        public const string FOTA_UPDATE_EXCHANGE = "fota.update.exchange";
        public const string FOTA_MDM_UPDATE_QUEUE = "fota.mdm.update.queue";

        public const string PEAK_LOAD_MANAGEMENT_CREATE_EXCHANGE = "peak.load.create.exchange";
        public const string PEAK_LOAD_MANAGEMENT_MDAS_CREATE_QUEUE = "peak.load.mdas.create.queue";
        public const string PEAK_LOAD_MANAGEMENT_UPDATE_EXCHANGE = "peak.load.update.exchange";
        public const string PEAK_LOAD_MANAGEMENT_MDM_UPDATE_QUEUE = "peak.load.mdm.update.queue";

        public const string BULK_ODR_CREATE_EXCHANGE = "bulk.odr.create.exchange";
        public const string BULK_ODR_MDAS_CREATE_QUEUE = "bulk.odr.mdas.create.queue";
        public const string BULK_ODR_UPDATE_EXCHANGE = "bulk.odr.update.exchange";
        public const string BULK_ODR_MDM_UPDATE_QUEUE = "bulk.odr.mdm.update.queue";

        public const string METERING_MODE_UPDATE_EXCHANGE = "metering.mode.update.exchange";
        public const string METERING_MODE_MDM_UPDATE_QUEUE = "metering.mode.mdm.update.queue";
        public const string METERING_MODE_ASSET_UPDATE_QUEUE = "metering.mode.asset.update.queue";
        //public const string METERING_MODE_SPM_UPDATE_QUEUE = "metering.mode.spm.update.queue";

        public const string OPERATING_MODE_UPDATE_EXCHANGE = "operating.mode.update.exchange";
        public const string OPERATING_MODE_MDM_UPDATE_QUEUE = "operating.mode.mdm.update.queue";
        public const string OPERATING_MODE_ASSET_UPDATE_QUEUE = "operating.mode.asset.update.queue";
        //public const string OPERATING_MODE_SPM_UPDATE_QUEUE = "operating.mode.spm.update.queue";

        public const string COMMON_CREATE_EXCHANGE = "common.create.exchange";
        public const string COMMON_MDAS_CREATE_QUEUE = "common.mdas.create.queue";

        // UPPCL
        public const string UPPCL_OPERATING_MODE_UPDATE_EXCHANGE = "uppcl.operating.mode.update.exchange";
        public const string UPPCL_OPERATING_MODE_MDM_UPDATE_QUEUE = "uppcl.operating.mode.mdm.update.queue";

        public const string UPPCL_CONNECTION_MODE_UPDATE_EXCHANGE = "uppcl.connection.mode.update.exchange";
        public const string UPPCL_CONNECTION_MODE_MDM_UPDATE_QUEUE = "uppcl.connection.mode.mdm.update.queue";

        //Rajasthan
        public const string RAJASTHAN_CONNECTION_MODE_UPDATE_EXCHANGE = "rajasthan.connection.mode.update.exchange";
        public const string RAJASTHAN_CONNECTION_MODE_MDM_UPDATE_QUEUE = "rajasthan.connection.mode.mdm.update.queue";

        // MSEDCL
        public const string MSEDCL_NET_METER_UPDATE_EXCHANGE = "msedcl.net.meter.update.exchange";
        public const string MSEDCL_NET_METER_UPDATE_MDM_UPDATE_QUEUE = "msedcl.net.meter.mdm.update.queue";
        public static IEnumerable<ExchangeQueueMapping> GetDiscomSpecificExchangeQueueMappings(string discomName)
        {
            var exchangeQueueMappings = new List<ExchangeQueueMapping>();
            if (discomName == null)
                return exchangeQueueMappings;

            if (discomName == "UPPCL")
            {
                return new List<ExchangeQueueMapping>
                        {
                            new ExchangeQueueMapping
                                {
                                    Exchange = UPPCL_OPERATING_MODE_UPDATE_EXCHANGE,
                                    Queues = new[] { UPPCL_OPERATING_MODE_MDM_UPDATE_QUEUE }
                                },
                             new ExchangeQueueMapping
                                {
                                    Exchange = UPPCL_CONNECTION_MODE_UPDATE_EXCHANGE,
                                    Queues = new[] { UPPCL_CONNECTION_MODE_MDM_UPDATE_QUEUE }
                                }
                        };
            }
            if (discomName == "RAJASTHAN")
            {
                return new List<ExchangeQueueMapping>
                        {
                             new ExchangeQueueMapping
                                {
                                    Exchange = RAJASTHAN_CONNECTION_MODE_UPDATE_EXCHANGE,
                                    Queues = new[] { RAJASTHAN_CONNECTION_MODE_MDM_UPDATE_QUEUE }
                                }
                        };
            }
            if (discomName == "MSEDCL")
            {
                return new List<ExchangeQueueMapping>
                        {
                             new ExchangeQueueMapping
                                {
                                    Exchange = MSEDCL_NET_METER_UPDATE_EXCHANGE,
                                    Queues = new[] { MSEDCL_NET_METER_UPDATE_MDM_UPDATE_QUEUE }
                                }
                        };
            }

            return exchangeQueueMappings;
        }

        public static IEnumerable<ExchangeQueueMapping> GetExchangeQueueMappings()
        {
            return new List<ExchangeQueueMapping>
            {
                new ExchangeQueueMapping
                {
                    Exchange = COMMON_CREATE_EXCHANGE,
                    Queues = new[] { COMMON_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = RCDC_CREATE_EXCHANGE,
                    Queues = new[] { RCDC_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = RCDC_UPDATE_EXCHANGE,
                    Queues = new[] { RCDC_MDM_UPDATE_QUEUE, RCDC_SPM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = TOU_CREATE_EXCHANGE,
                    Queues = new[] { TOU_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = TOU_UPDATE_EXCHANGE,
                    Queues = new[] { TOU_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = GENERAL_SETTINGS_CREATE_EXCHANGE,
                    Queues = new[] { GENERAL_SETTINGS_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = GENERAL_SETTINGS_UPDATE_EXCHANGE,
                    Queues = new[] { GENERAL_SETTINGS_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = READ_SERVICE_CREATE_EXCHANGE,
                    Queues = new[] { READ_SERVICE_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = READ_SERVICE_UPDATE_EXCHANGE,
                    Queues = new[] { READ_SERVICE_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = PREPAID_PARAMETERS_CREATE_EXCHANGE,
                    Queues = new[] { PREPAID_PARAMETERS_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = PREPAID_PARAMETERS_UPDATE_EXCHANGE,
                    Queues = new[] { PREPAID_PARAMETERS_MDM_UPDATE_QUEUE, PREPAID_PARAMETERS_SPM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = FOTA_CREATE_EXCHANGE,
                    Queues = new[] { FOTA_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = FOTA_UPDATE_EXCHANGE,
                    Queues = new[] { FOTA_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = PEAK_LOAD_MANAGEMENT_CREATE_EXCHANGE,
                    Queues = new[] { PEAK_LOAD_MANAGEMENT_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = PEAK_LOAD_MANAGEMENT_UPDATE_EXCHANGE,
                    Queues = new[] { PEAK_LOAD_MANAGEMENT_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = BULK_ODR_CREATE_EXCHANGE,
                    Queues = new[] { BULK_ODR_MDAS_CREATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = BULK_ODR_UPDATE_EXCHANGE,
                    Queues = new[] { BULK_ODR_MDM_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = METERING_MODE_UPDATE_EXCHANGE,
                    Queues = new[] { METERING_MODE_MDM_UPDATE_QUEUE
                                    , METERING_MODE_ASSET_UPDATE_QUEUE }
                },
                new ExchangeQueueMapping
                {
                    Exchange = OPERATING_MODE_UPDATE_EXCHANGE,
                    Queues = new[] { OPERATING_MODE_MDM_UPDATE_QUEUE
                                    , OPERATING_MODE_ASSET_UPDATE_QUEUE  }
                }

            };
        }
    }

    public class ExchangeQueueMapping
    {
        public string Exchange { get; set; }
        public IEnumerable<string> Queues { get; set; }
    }

}
