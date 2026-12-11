using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Accounts
{
    public class SubmitVerificationVM
    {
        [Required(ErrorMessage = "Please choose a document type.")]
        public string DocumentType { get; set; } = "NationalId";
    }
}