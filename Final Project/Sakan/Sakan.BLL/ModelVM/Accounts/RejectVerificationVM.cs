using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Accounts
{
    public class RejectVerificationVM
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please choose a reason.")]
        [StringLength(100)]
        public string Reason { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
