using Sakan.BLL.ModelVM.Properties;
using Sakan.BLL.Service.Abstraction;
using Sakan.DAL.Repositories.Abstraction;

namespace Sakan.BLL.Service.Implementation
{
    public class AddressService : IAddressService
    {
        private readonly IPropertyRepository _properties;

        public AddressService(IPropertyRepository properties)
        {
            _properties = properties;
        }

        public (bool Success, string Message, ExactAddressVM? Data) GetExactAddress(int propertyId)
        {
            try
            {
                var address = _properties.GetAddress(propertyId);

                if (address == null)
                    return (false, "Address not found.", null);

                var vm = new ExactAddressVM
                {
                    PropertyId = address.PropertyId,
                    Country = address.Country,
                    City = address.City,
                    Governorate = address.Governorate,
                    District = address.District,
                    Street = address.Street,
                    BuildingNumber = address.BuildingNumber,
                    PostalCode = address.PostalCode,
                    ApartmentNumber = address.ApartmentNumber,
                    FloorNumber = address.FloorNumber,
                    Latitude = address.Latitude,
                    Longitude = address.Longitude,
                    AdditionalDetails = address.AdditionalDetails
                };

                return (true, string.Empty, vm);
            }
            catch (Exception ex)
            {
                return (false, ex.Message, null);
            }
        }
    }
} 
