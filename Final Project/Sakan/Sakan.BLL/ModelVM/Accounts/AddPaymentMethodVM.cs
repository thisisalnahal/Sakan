using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Accounts
{
    public class AddPaymentMethodVM
    {
        [Required(ErrorMessage = "Please choose a type.")]
        public string MethodType { get; set; } = "Card";   // Card or Wallet

        [Required(ErrorMessage = "This field is required.")]
        [StringLength(30)]
        [Display(Name = "Card number or wallet mobile")]
        public string Number { get; set; } = string.Empty;

        [Display(Name = "Month")]
        public int? ExpiryMonth { get; set; }

        [Display(Name = "Year")]
        public int? ExpiryYear { get; set; }
    }
}