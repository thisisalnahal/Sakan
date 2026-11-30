using System.ComponentModel.DataAnnotations;
using Sakan.BLL.ModelVM;
using Sakan.BLL.Services.Abstraction;

namespace Sakan.BLL.ViewModels.Properties
{
    public class AmenityListItemViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public bool IsActive { get; set; }
    }

    public class AmenityListViewModel
    {
        public List<AmenityListItemViewModel> Items { get; set; } = new();
        public PagingInfo Paging { get; set; } = new();
        public string? Search { get; set; }
        public bool? IsActive { get; set; }
    }

    public class AmenityFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Icon { get; set; }

        public bool IsActive { get; set; } = true;
    }
}

