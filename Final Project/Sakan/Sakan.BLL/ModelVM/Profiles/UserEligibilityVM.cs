using Sakan.DAL.Enums.ApplicationUser;

namespace Sakan.BLL.ModelVM.Profiles
{
    public class UserEligibilityVM
    {
        public bool IsActive { get; set; }
        public bool IsIdentityVerified { get; set; }

        // Needed for the gender rule of a property (MaleOnly or FemaleOnly).
        public Gender? Gender { get; set; }

        // CanBook and CanHost require an active account with the corresponding role.
        public bool CanBook { get; set; }
        public bool CanHost { get; set; }
    }
}
