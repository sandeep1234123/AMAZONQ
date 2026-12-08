namespace Genus.IoT.Essentials.Prepayment
{
    public interface IEventNotifier
    {
        void NotifyRecharge(Payment paymentRequest, PaymentProcessResult paymentProcessResult);

        void NotifyAttributeChange (ChangeRequest changeRequest);

        void NotifyLowBalance(Subject subject, decimal oldBalance, decimal newBalance, DateTime lowBalanceDateTime);

        void NotifyBalanceChange(Subject subject, decimal newBalance, DateTime balanceDateTime);

        void NotifyPreDisconnection(Subject subject, decimal newBalance, DateTime balanceDateTime);
    }
}
