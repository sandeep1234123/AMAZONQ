using System;
using System.Data;
using Genus.IoT.Essentials.Prepayment;

namespace Genus.IoT.Essentials.Extensions
{
    public static class ReadingDateExtensions
    {
        public static int DaysInMonthOfReadingDate(this DateTime readingDate)
        {
            DateTime date = DateAfterDayAdjustment(readingDate);
            return DateTime.DaysInMonth(date.Year, date.Month);
        }

        public static decimal RemainingDaysInMonthOfReadingDate(this DateTime readingDate)
        {
            DateTime date = DateAfterDayAdjustment(readingDate);

            decimal daysOfMonth = readingDate.DaysInMonthOfReadingDate();
            decimal remainingDays = daysOfMonth - date.Day;
            
            return remainingDays;
        }

        public static bool IsFirstMonthReading(this DateTime readingDate, DateTime conversionDate)
        {
            DateTime date = DateAfterDayAdjustment(readingDate);

            return date.Year == conversionDate.Year && date.Month == conversionDate.Month;
        }

        public static int DaysInMonthOfConversionDate(this DateTime conversionDate)
        {
            DateTime date = conversionDate;
            return DateTime.DaysInMonth(date.Year, date.Month);
        }

        private static DateTime DateAfterDayAdjustment(DateTime date)
        {
            return date.AddDays(-1);
        }
    }
}
