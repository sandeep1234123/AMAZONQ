namespace Genus.IoT.Essentials.Prepayment
{
    public interface ISmsContentProvider
    {
        (string Content, string TemplateID) GetSmsContentForRecharge(Payment paymentRequest, 
            PaymentProcessResult paymentProcessResult);

        (string Content, string TemplateID) GetSmsContentForConversionToPrepaid(PaymentModeChangeRequest changeRequest);

        (string Content, string TemplateID) GetSmsContentForLowBalance(Subject subject, decimal oldBalance, decimal newBalance, DateTime lowBalanceDateTime);
    }
}
