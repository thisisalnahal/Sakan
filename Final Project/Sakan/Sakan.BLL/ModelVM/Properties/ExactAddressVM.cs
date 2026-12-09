namespace Sakan.BLL.ModelVM.Properties
{
    
    public class ExactAddressVM
    {
        public int PropertyId { get; set; }
        public string Country { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string? Governorate { get; set; }
        public string? District { get; set; }
        public string? Street { get; set; }
        public string? BuildingNumber { get; set; }
        public string? PostalCode { get; set; }
        public string? ApartmentNumber { get; set; }
        public int? FloorNumber { get; set; }
        public decimal Latitude { get; set; }
        public decimal Longitude { get; set; }
        public string? AdditionalDetails { get; set; }
    }
}
