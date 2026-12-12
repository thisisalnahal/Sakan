namespace Sakan.BLL.ModelVM.Profiles
{
    public class PriceQuoteVM
    {
        public int Nights { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal SecurityDepositAmount { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal CommissionRate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; } = "EGP";
    }
}
