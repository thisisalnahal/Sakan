namespace Sakan.BLL.ModelVM.Accounts
{
    public class PaymentMethodVM
    {
        public int Id { get; set; }
        public string MethodType { get; set; } = string.Empty;   // Card or Wallet
        public string Brand { get; set; } = string.Empty;
        public string Last4 { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;        // Visa •••• 4242
        public string Expiry { get; set; } = "-";                // 12/29
        public bool IsDefault { get; set; }
        public bool IsExpired { get; set; }
        public decimal Balance { get; set; }
    }
}