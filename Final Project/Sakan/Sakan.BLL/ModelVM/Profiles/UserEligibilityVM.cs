namespace Sakan.BLL.ModelVM.Profiles
{
    public class UserEligibilityVM
    {
        public bool IsActive { get; set; }
        public bool IsIdentityVerified { get; set; }
        public bool CanBook { get; set; }
        public bool CanHost { get; set; }
    }
}
