using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.Helper
{
    public static class RentalPlan
    {
        public const int MaxUnits = 366;

        public static DateTime ComputeCheckOut(PricingPeriod type, DateTime start, int units)
        {
            units = Math.Clamp(units, 1, MaxUnits);
            var s = start.Date;
            return type switch
            {
                PricingPeriod.Daily => s.AddDays(units),
                PricingPeriod.Weekly => s.AddDays(7 * units),
                PricingPeriod.Monthly => s.AddMonths(units),
                PricingPeriod.Quarterly => s.AddMonths(3 * units),
                PricingPeriod.Yearly => s.AddYears(units),
                _ => throw new ArgumentOutOfRangeException(nameof(type))
            };
        }

        public static string UnitLabel(PricingPeriod type, int units)
        {
            var singular = type switch
            {
                PricingPeriod.Daily => "night",
                PricingPeriod.Weekly => "week",
                PricingPeriod.Monthly => "month",
                PricingPeriod.Quarterly => "quarter",
                PricingPeriod.Yearly => "year",
                _ => "unit"
            };
            return units == 1 ? singular : singular + "s";
        }
    }
}
