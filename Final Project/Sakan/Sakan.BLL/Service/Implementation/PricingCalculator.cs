using Sakan.DAL.Entities;
using Sakan.DAL.Enums.ListingPrice;

namespace Sakan.BLL.Service.Implementation
{
    internal static class PricingCalculator
    {
        public static (bool Success, string Message, decimal Rental) CalculateRental(IEnumerable<ListingPrice> prices, int nights)
        {
            if (nights <= 0)
                return (false, "Number of nights must be greater than zero.", 0);

            var map = prices
                .GroupBy(p => p.PricingPeriod)
                .ToDictionary(g => g.Key, g => g.First().Price);

            if (map.Count == 0)
                return (false, "This listing has no prices.", 0);

            decimal daily;
            if (map.TryGetValue(PricingPeriod.Daily, out var d)) daily = d;
            else if (map.TryGetValue(PricingPeriod.Weekly, out var w)) daily = w / 7m;
            else if (map.TryGetValue(PricingPeriod.Monthly, out var m)) daily = m / 30m;
            else return (false, "This listing has no usable price.", 0);

            var remaining = nights;
            decimal total = 0;

            if (map.TryGetValue(PricingPeriod.Monthly, out var monthly))
            {
                total += (remaining / 30) * monthly;
                remaining %= 30;
            }

            if (map.TryGetValue(PricingPeriod.Weekly, out var weekly))
            {
                total += (remaining / 7) * weekly;
                remaining %= 7;
            }

            total += remaining * daily;
            return (true, "", Math.Round(total, 2));
        }
    }
}