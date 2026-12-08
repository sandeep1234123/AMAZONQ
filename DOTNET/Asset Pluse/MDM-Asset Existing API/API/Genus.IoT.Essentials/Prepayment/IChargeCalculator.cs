using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Prepayment
{
    public interface IChargeCalculator
    {
        ChargeCalculation ProcessUnbilled(Subject subject, Tariff tariff);

        MonthlyChargeRecord ProcessMonthlyBill(Subject subject, Tariff tariff, MonthlyChargeRecord monthlyChargeRecord);
    }
}
