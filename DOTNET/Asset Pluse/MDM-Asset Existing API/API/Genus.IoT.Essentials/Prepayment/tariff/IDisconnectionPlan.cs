using Genus.IoT.Essentials.Prepayment;

namespace Genus.IoT.Essentials.Prepayment
{
    public interface IDisconnectionPlan
    {
        DisconnectionStatus SuggestDisconnection(Subject subject, ChargeCalculation charges, 
            LowBalanceStatus lowBalanceStatus, EmergencyCreditStatus emergencyCreditStatus);
    }


    public class DisconnectionStatus
    {
        public RelayStatus RelayStatusRequest { get; set; }
    }

}
