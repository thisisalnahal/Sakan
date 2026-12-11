using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.Service.Implementation
{
    internal static class PricingCalculator
    {
        public static (bool Success, string Message, decimal Rental) CalculateRental(
            IEnumerable<ListingPrice> prices, DateTime checkInDate, DateTime checkOutDate)
        {
            var start = checkInDate.Date;
            var end = checkOutDate.Date;

            if (end <= start)
                return (false, "Check-out must be after check-in.", 0);

            var map = prices
                .GroupBy(p => p.PricingPeriod)
                .ToDictionary(g => g.Key, g => g.First().Price);

            if (map.Count == 0)
                return (false, "This listing has no prices.", 0);

            var units = new (PricingPeriod Period, Func<DateTime, int, DateTime> Add)[]
            {
                (PricingPeriod.Yearly,    (d, n) => d.AddYears(n)),
                (PricingPeriod.Quarterly, (d, n) => d.AddMonths(3 * n)),
                (PricingPeriod.Monthly,   (d, n) => d.AddMonths(n)),
                (PricingPeriod.Weekly,    (d, n) => d.AddDays(7 * n)),
                (PricingPeriod.Daily,     (d, n) => d.AddDays(n)),
            };

            var cursor = start;
            decimal total = 0;

            foreach (var unit in units)
            {
                if (!map.TryGetValue(unit.Period, out var price))
                    continue;

                var count = 0;
                while (unit.Add(cursor, count + 1) <= end)
                    count++;

                if (count == 0)
                    continue;

                total += count * price;
                cursor = unit.Add(cursor, count);
            }

            if (cursor < end)
            {
                var left = (end - cursor).Days;
                return (false,
                    $"These dates cannot be priced: {left} day(s) are not covered by the price periods this listing offers.",
                    0);
            }

            return (true, "", Math.Round(total, 2));
        }
    }
}