using System.Data;

namespace Genus.IoT.Essentials.Prepayment
{
    public interface ITariffProvider
    {
        Tariff GetTariff(string tariffCode);
        DataTable GetFppc(string tariffCode);
        TaxConsumedUnitBased GetFppcSurcharge(string tariffCode, DateTime readingDate);
        Tariff GetApplicableTariff(DataTable tariffTable);
    }
}
