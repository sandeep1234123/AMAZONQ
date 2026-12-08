using System;
using System.Data;

namespace Genus.IoT.Essentials.Extensions
{
    public static class DateTimeExtensions
    {
        public static (DateTime StartDate, DateTime EndDate) GetWeekStartAndEndDate(int year, int weekNumber)
        {
            // Get the first day of the year
            DateTime firstDayOfYear = new DateTime(year, 1, 1);

            // Determine the first day of the first week (ISO 8601 standard: week starts on Monday)
            // ISO 8601 defines week 1 as the first week with at least four days in the new year.
            // This means the first Thursday of the year is always in week 1.
            DayOfWeek dayOfWeekFirstDayOfYear = firstDayOfYear.DayOfWeek;
            int daysToAdjust = (int)dayOfWeekFirstDayOfYear - (int)DayOfWeek.Monday;
            if (daysToAdjust < 0)
            {
                daysToAdjust += 7; // Adjust for Sunday being 0 and Monday 1
            }
            DateTime firstMondayOfYear = firstDayOfYear.AddDays(-daysToAdjust);

            // Calculate the start date of the target week
            DateTime startDate = firstMondayOfYear.AddDays((weekNumber - 1) * 7);

            // Calculate the end date of the target week
            DateTime endDate = startDate.AddDays(6);

            return (startDate, endDate);
        }

        public static string GetStringWeekStartAndEndDate(int year, int weekNumber)
        {
            try
            {
                var resultRange = GetWeekStartAndEndDate(year, weekNumber);
                return $"{resultRange.StartDate.ToString("dd-MM-yyyy")} - {resultRange.EndDate.ToString("dd-MM-yyyy")}";
            }
            catch (Exception ex) { return string.Empty; }
        }
    }
}
