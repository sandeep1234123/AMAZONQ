using System.Text.Json.Serialization;

namespace Genus.IoT.Essentials.Prepayment
{
    public class ChargeCalculation
    {
        [JsonPropertyOrder(-20)]
        public DateTime ReadingDate { get; set; }

        [JsonPropertyOrder(-19)]
        public Decimal CurrentImportReading { get; set; }

        [JsonPropertyOrder(-18)]
        public Decimal CurrentExportReading { get; set; }

        [JsonPropertyOrder(-17)]
        public DateTime PreviousReadingDate { get; set; }

        [JsonPropertyOrder(-16)]
        public Decimal PreviousImportReading { get; set; }

        [JsonPropertyOrder(-15)]
        public Decimal PreviousExportReading { get; set; }

        [JsonPropertyOrder(-10)]
        public decimal Amount { get; set; }

        [JsonPropertyOrder(0)]
        public decimal UnitsConsumed { get; set; }

        [JsonPropertyOrder(10)]
        public AmountAndDescription EnergyCharges { get; set; }

        [JsonPropertyOrder(20)]
        public AmountAndDescription FixedCharges { get; set; }

        [JsonPropertyOrder(30)]
        public AmountAndDescription ED { get; set; }

        [JsonPropertyOrder(40)]
        public AmountAndDescription GreenEnergyCess { get; set; }

        [JsonPropertyOrder(50)]
        public AmountAndDescription FPPC { get; set; }

        [JsonPropertyOrder(60)]
        public AmountAndDescription Taxes { get; set; }

        [JsonPropertyOrder(70)]
        public AmountAndDescription PrepaidRebate { get; set; }

        [JsonPropertyOrder(80)]
        public AmountAndDescription Rebates { get; set; }

        [JsonPropertyOrder(90)]
        public AmountAndDescription ArrearSettled { get; set; }

        [JsonPropertyOrder(100)]
        public decimal NewBalance { get; set; }

        [JsonPropertyOrder(110)]
        public LowBalanceStatus LowBalanceStatus { get; set; }

        [JsonPropertyOrder(120)]
        public EmergencyCreditStatus EmergencyCreditStatus { get; set; }

        [JsonPropertyOrder(130)]
        public DisconnectionStatus DisconnectionStatus { get; set; }

        [JsonPropertyOrder(140)]
        public SolarUnitsMgmt SolarUnitsMgmt { get; set; }
    }


    public class SolarUnitsMgmt
    {
        public decimal OldSolarUnitsAdjusted { get; set; }
        public decimal NewSolarUnitsCredit { get; set; }
        public decimal TotalSolarUnitsCredit { get; set; }
    }
}
