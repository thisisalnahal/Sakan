using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Accounts
{
    // Used by both the "verify email" and the "forgot password" code pages.
    public class VerifyCodeVM
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter the 6-digit code.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "The code must be exactly 6 digits.")]
        [Display(Name = "Verification code")]
        public string Code { get; set; } = string.Empty;
    }
}
