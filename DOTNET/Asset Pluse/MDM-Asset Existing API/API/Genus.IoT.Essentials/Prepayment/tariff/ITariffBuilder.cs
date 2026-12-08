using System.Data;

namespace Genus.IoT.Essentials.Prepayment
{
    public interface ITariffBuilder
    {
        Tariff BuildTariff(DataTable dataTable);
    }
}
