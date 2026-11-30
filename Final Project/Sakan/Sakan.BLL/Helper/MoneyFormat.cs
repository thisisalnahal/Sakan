namespace Sakan.BLL.Helper
{
    public static class MoneyFormat
    {
        // 1234.5 -> 1,234.50 EGP
        public static string Egp(decimal amount, string currency = "EGP")
            => amount.ToString("N2") + " " + currency;
    }
}