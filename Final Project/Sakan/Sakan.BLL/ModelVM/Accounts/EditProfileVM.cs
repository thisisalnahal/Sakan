using Sakan.DAL.Enums.ApplicationUser;
using System.ComponentModel.DataAnnotations;

namespace Sakan.BLL.ModelVM.Accounts
{
    public class EditProfileVM
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(150)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Display name is required.")]
        [StringLength(100)]
        [Display(Name = "Display name")]
        public string DisplayName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Please enter a valid phone number.")]
        [StringLength(20)]
        [Display(Name = "Phone")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Please select your gender.")]
        public Gender? Gender { get; set; }

        // Only used to show the page, never posted.
        public bool IsVerified { get; set; }
        public bool HasPhoto { get; set; }
        public string UserId { get; set; } = string.Empty;
    }
}