using System;
using System.Collections.Generic;
using System.Data;
using System.Runtime.CompilerServices;

using Genus.IoT.Essentials.Metering;

namespace Genus.IoT.Essentials.Integration
{
    public interface IExternalCommandResponder
    {
        void OnConnectComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnDisconnectComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnDemandResetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnResetMeterRTCComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnSmartPrepayComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnDemandIntegrationPeriodSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnProfileCapturePeriodSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnBillingDaySetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnLoadLimitSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnLoadLimitFunctionSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnPaymentModeSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnMeteringModeSetComplete(ExternalRequestContext context, MeterOperationResult setResult);
        void OnGetRelayStatusComplete(ExternalRequestContext context, MeterOperationResult getResult, bool? isConnected);
        void OnGetGeneralSettingsComplete(ExternalRequestContext context, MeterOperationResult getResult, Dictionary<string, string> settings);
        void OnGetTariffCalendarComplete(ExternalRequestContext context, MeterOperationResult getResult, TimeOfUse[] touSettings);
        void OnSetTariffCalendarComplete(ExternalRequestContext context, MeterOperationResult setResult);

        void OnNameplateReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnInstantDataReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnLoadSurveyDataReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnDailyEnergyDataReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnBillingDataReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnEventsDataReadComplete(ExternalRequestContext context, DataSet meterData);
        void OnMeterAlertReceived(ExternalRequestContext context, string eswHexString);
    }

    public class DefaultExternalCommandResponder : IExternalCommandResponder
    {
        public virtual void OnBillingDaySetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnConnectComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnDemandIntegrationPeriodSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnDemandResetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnDisconnectComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnGetGeneralSettingsComplete(ExternalRequestContext context, MeterOperationResult getResult, Dictionary<string, string> settings)
        {
        }

        public virtual void OnGetRelayStatusComplete(ExternalRequestContext context, MeterOperationResult getResult, bool? isConnected)
        {
        }

        public virtual void OnGetTariffCalendarComplete(ExternalRequestContext context, MeterOperationResult getResult, TimeOfUse[] touSettings)
        {
        }

        public virtual void OnLoadLimitFunctionSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnLoadLimitSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnMeteringModeSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnPaymentModeSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnProfileCapturePeriodSetComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnResetMeterRTCComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnSmartPrepayComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnSetTariffCalendarComplete(ExternalRequestContext context, MeterOperationResult setResult)
        {
        }

        public virtual void OnNameplateReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnInstantDataReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnLoadSurveyDataReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnDailyEnergyDataReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnBillingDataReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnEventsDataReadComplete(ExternalRequestContext context, DataSet meterData)
        {
        }
        public virtual void OnMeterAlertReceived(ExternalRequestContext context, string eswHexString)
        {
        }
        private void ThrowNotExpectedException([CallerMemberName] string memberName = null)
        {
            throw new NotImplementedException($"Method {memberName} is not expected to be called in this deployment.");
        }
    }
}
