namespace Genus.IoT.Essentials.Prepayment
{
    public interface IPrepaidConsumerProvider
    {
        Subject GetPrepaidConsumer(string meterID, string consumerNumber = null);
        MonthlyChargeRecord GetPrepaidConsumerBillingData(Subject subject, DateTime billingDate);
    }
}
