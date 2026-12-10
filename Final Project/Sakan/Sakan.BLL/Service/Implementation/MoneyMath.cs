namespace Sakan.BLL.Service.Implementation
{
    internal static class MoneyMath
    {
        public static decimal Round(decimal value) =>
            Math.Round(value, 2, MidpointRounding.AwayFromZero);

        public static decimal Percent(decimal amount, decimal rate) => Round(amount * rate);
    }
}
