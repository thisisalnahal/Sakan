using Sakan.BLL.ModelVM;
using Sakan.BLL.Service.Abstraction;
using Sakan.BLL.Services.Abstraction;
using Sakan.BLL.ViewModels.Properties;
using Sakan.DAL.Entities;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Services.Implementation
{
    public class AmenityService : IAmenityService
    {
        private const int PageSize = 10;
        private readonly IAmenityRepository _repo;
        private readonly IAuditService _audit;

        public AmenityService(IAmenityRepository repo, IAuditService audit)
        {
            _repo = repo;
            _audit = audit;
        }

        public (bool Success, string Message, AmenityListViewModel? Data) GetList(string? search, bool? isActive, int page)
        {
            try
            {
                if (page < 1) page = 1;
                var (items, total) = _repo.GetPaged(search, isActive, page, PageSize);

                var vm = new AmenityListViewModel
                {
                    Search = search,
                    IsActive = isActive,
                    Paging = new PagingInfo { Page = page, PageSize = PageSize, TotalCount = total },
                    Items = items.Select(a => new AmenityListItemViewModel
                    {
                        Id = a.Id,
                        Name = a.Name,
                        Category = a.Category,
                        Icon = a.Icon,
                        IsActive = a.IsActive
                    }).ToList()
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }

        public (bool Success, string Message, AmenityFormViewModel? Data) GetForEdit(int id)
        {
            var amenity = _repo.GetById(id);
            if (amenity == null)
                return (false, "Amenity not found.", null);

            var vm = new AmenityFormViewModel
            {
                Id = amenity.Id,
                Name = amenity.Name,
                Category = amenity.Category,
                Icon = amenity.Icon,
                IsActive = amenity.IsActive
            };

            return (true, string.Empty, vm);
        }

        public (bool Success, string Message) Create(AmenityFormViewModel model, string adminId)
        {
            var name = model.Name.Trim();
            if (_repo.NameExists(name))
                return (false, "An amenity with this name already exists.");

            var amenity = new Amenity
            {
                Name = name,
                Category = model.Category.Trim(),
                Icon = string.IsNullOrWhiteSpace(model.Icon) ? null : model.Icon.Trim(),
                IsActive = model.IsActive
            };

            var result = _repo.Create(amenity);
            if (result.HasError)
                return (false, result.Error ?? "Could not create the amenity.");

            _audit.Log(adminId, "CreateAmenity", nameof(Amenity), amenity.Id.ToString(),
                $"Name={amenity.Name}, Category={amenity.Category}");
            return (true, "Amenity created successfully.");
        }

        public (bool Success, string Message) Update(AmenityFormViewModel model, string adminId)
        {
            var amenity = _repo.GetById(model.Id);
            if (amenity == null)
                return (false, "Amenity not found.");

            var name = model.Name.Trim();
            if (_repo.NameExists(name, model.Id))
                return (false, "Another amenity with this name already exists.");

            amenity.Name = name;
            amenity.Category = model.Category.Trim();
            amenity.Icon = string.IsNullOrWhiteSpace(model.Icon) ? null : model.Icon.Trim();
            amenity.IsActive = model.IsActive;

            var result = _repo.Update(amenity);
            if (result.HasError)
                return (false, result.Error ?? "Could not update the amenity.");

            _audit.Log(adminId, "UpdateAmenity", nameof(Amenity), amenity.Id.ToString(),
                $"Name={amenity.Name}, Category={amenity.Category}, IsActive={amenity.IsActive}");
            return (true, "Amenity updated successfully.");
        }

        public (bool Success, string Message) ToggleActive(int id, string adminId)
        {
            var amenity = _repo.GetById(id);
            if (amenity == null)
                return (false, "Amenity not found.");

            var newState = !amenity.IsActive;
            var result = _repo.SetActive(id, newState);
            if (result.HasError)
                return (false, result.Error ?? "Could not change the amenity status.");

            _audit.Log(adminId, newState ? "ActivateAmenity" : "DeactivateAmenity",
                nameof(Amenity), id.ToString(), $"Name={amenity.Name}");
            return (true, newState ? "Amenity activated." : "Amenity deactivated.");
        }
    }
}

