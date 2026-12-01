using System.ComponentModel.DataAnnotations;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Services.Abstraction;

namespace Sakan.BLL.ViewModels.Properties
{
    public class PolicyListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int RulesCount { get; set; }
        public bool IsUsed { get; set; }
    }

    public class PolicyListViewModel
    {
        public List<PolicyListItemViewModel> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();
        public bool? IsActive { get; set; }
    }

    public class PolicyRuleViewModel 
    {
        [Range(0, int.MaxValue)]
        public int MinHoursBeforeCheckIn { get; set; }

        [Range(0, 100)]
        public decimal RefundPercentage { get; set; }
    }

    public class PolicyFormViewModel
    {
        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public List<PolicyRuleViewModel> Rules { get; set; } = new();
    }

    public class PolicyDetailsViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsUsed { get; set; }
        public List<PolicyRuleViewModel> Rules { get; set; } = new();
    }
}

