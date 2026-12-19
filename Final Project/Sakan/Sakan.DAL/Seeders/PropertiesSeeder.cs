using Microsoft.EntityFrameworkCore;
using Sakan.DAL.DataBase;
using Sakan.DAL.Entities;
using Sakan.DAL.Enums.Property;
using Sakan.DAL.Enums.RentalUnit;
using Sakan.DAL.Enums.SharedSpace;

namespace Sakan.DAL.Seeders
{

    internal static class PropertiesSeeder
    {
        internal static void Run(ApplicationDbContext db)
        {
            SeedPolicies(db);
            SeedAmenities(db);
            SeedProperties(db);
        }

        // policies
        private static void SeedPolicies(ApplicationDbContext db)
        {
            if (db.CancellationPolicies.Any()) return;

            db.CancellationPolicies.AddRange(
                Policy("Flexible", "Full refund up to 24 hours before check-in.",
                    (24, 100m), (0, 0m)),
                Policy("Moderate", "Full refund 7 days before check-in, 50% refund 48 hours before check-in.",
                    (168, 100m), (48, 50m), (0, 0m)),
                Policy("Strict", "50% refund up to 14 days before check-in, no refund after that.",
                    (336, 50m), (0, 0m)));

            db.SaveChanges();
        }

        private static CancellationPolicy Policy(string name, string description, params (int Hours, decimal Percent)[] rules)
        {
            return new CancellationPolicy
            {
                Name = name,
                Description = description,
                IsActive = true,
                CancellationPolicyRules = rules.Select(r => new CancellationPolicyRule
                {
                    MinHoursBeforeCheckIn = r.Hours,
                    RefundPercentage = r.Percent
                }).ToList()
            };
        }

        // amenities
        // NOTE: names/categories are a first draft; adjust them to match the requirements document.
        private static void SeedAmenities(ApplicationDbContext db)
        {
            if (db.Amenities.Any()) return;

            var list = new (string Name, string Category, string? Icon)[]
            {
                ("WiFi", "Basics", "bi-wifi"),
                ("Air conditioning", "Basics", "bi-snow"),
                ("Heating", "Basics", "bi-thermometer-sun"),
                ("Hot water", "Basics", "bi-droplet-half"),
                ("Washing machine", "Basics", "bi-basket"),
                ("Refrigerator", "Kitchen", "bi-snow2"),
                ("Microwave", "Kitchen", null),
                ("Oven", "Kitchen", null),
                ("Coffee machine", "Kitchen", "bi-cup-hot"),
                ("TV", "Entertainment", "bi-tv"),
                ("Towels", "Bathroom", null),
                ("Hair dryer", "Bathroom", "bi-wind"),
                ("Smoke alarm", "Safety", "bi-bell"),
                ("First aid kit", "Safety", "bi-bandaid"),
                ("Fire extinguisher", "Safety", "bi-fire"),
                ("Parking", "Outdoor", "bi-p-square"),
                ("Swimming pool", "Outdoor", "bi-water"),
                ("Garden", "Outdoor", "bi-tree"),
                ("Balcony", "Outdoor", "bi-building")
            };

            db.Amenities.AddRange(list.Select(a => new Amenity
            {
                Name = a.Name,
                Category = a.Category,
                Icon = a.Icon,
                IsActive = true
            }));

            db.SaveChanges();
        }

        private static void SeedProperties(ApplicationDbContext db)
        {
            if (db.Properties.Any()) return;

            var users = db.Set<ApplicationUser>();
            var host1 = users.FirstOrDefault(u => u.Email == "host1@sakan.local");
            var host2 = users.FirstOrDefault(u => u.Email == "host2@sakan.local");

            if (host1 == null || host2 == null)
                throw new InvalidOperationException("Run the M1 seeder first: host1/host2 users are missing.");

            var amenities = db.Amenities.ToDictionary(a => a.Name);
            var now = DateTime.UtcNow;

            var properties = new List<Property>
            {
                // 1) Entire apartment Cairo
                new Property
                {
                    HostId = host1.Id,
                    Title = "Modern 2BR Apartment in Nasr City",
                    Description = "Bright, fully furnished two-bedroom apartment close to City Stars and public transport.",
                    PropertyType = PropertyType.Apartment,
                    RentalMode = RentalMode.EntireProperty,
                    GenderPreference = null,
                    IsActive = true,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-60),
                    UpdatedAt = now.AddDays(-60),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Cairo",
                        Governorate = "Cairo",
                        District = "Nasr City",
                        Street = "Abbas El Akkad St",
                        BuildingNumber = "12",
                        PostalCode = "11765",
                        ApartmentNumber = "5",
                        FloorNumber = 3,
                        Latitude = 30.062600m,
                        Longitude = 31.330000m,
                        AdditionalDetails = "Next to the pharmacy, elevator available."
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Entire apartment", UnitType.EntireProperty, "Whole apartment for your group.", 4, 2, 1, 95m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "Hot water", "TV"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Kitchen", SpaceType.Kitchen, "Fully equipped kitchen."),
                        Space("Living room", SpaceType.LivingRoom, "Sofa and dining table.")
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Air conditioning", "Hot water", "TV", "Refrigerator", "Washing machine", "Smoke alarm")
                },

                // 2) Shared apartment with private rooms female only
                new Property
                {
                    HostId = host1.Id,
                    Title = "Girls Shared Apartment near Cairo University",
                    Description = "Private rooms in quiet shared apartment for female students and professionals.",
                    PropertyType = PropertyType.Apartment,
                    RentalMode = RentalMode.SeparateRooms,
                    GenderPreference = GenderPreference.FemaleOnly,
                    IsActive = true,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-45),
                    UpdatedAt = now.AddDays(-45),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Giza",
                        Governorate = "Giza",
                        District = "Dokki",
                        Street = "Gamaa St",
                        BuildingNumber = "24",
                        PostalCode = "12611",
                        ApartmentNumber = "8",
                        FloorNumber = 7,
                        Latitude = 30.026200m,
                        Longitude = 31.208500m
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Bedroom 1", UnitType.PrivateRoom, "Single room with a desk.", 1, 1, 0, 14m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning")),
                        Unit("Bedroom 2", UnitType.PrivateRoom, "Double room with a balcony.", 2, 1, 0, 18m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "Balcony")),
                        Unit("Bedroom 3", UnitType.PrivateRoom, "Single room, semi furnished.", 1, 1, 1, 12m,
                            FurnishingStatus.SemiFurnished, UA(amenities, "WiFi")),
                        Unit("Bedroom 4", UnitType.PrivateRoom, "Double room with a desk and a private balcony.", 2, 1, 0, 20m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "Balcony"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Kitchen", SpaceType.Kitchen, "Shared kitchen."),
                        Space("Living room", SpaceType.LivingRoom, "Shared living area."),
                        Space("Bathroom", SpaceType.Bathroom, "Shared bathroom."),
                        Space("Balcony", SpaceType.Balcony, null)
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Hot water", "Washing machine", "Refrigerator", "Smoke alarm")
                },

                // 3) Hotel Alexandria
                new Property
                {
                    HostId = host2.Id,
                    Title = "Corniche Sea View Hotel",
                    Description = "Three-star hotel on Alexandria Corniche with sea-view rooms and breakfast.",
                    PropertyType = PropertyType.Hotel,
                    RentalMode = RentalMode.SeparateRooms,
                    GenderPreference = null,
                    IsActive = true,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-90),
                    UpdatedAt = now.AddDays(-30),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Alexandria",
                        Governorate = "Alexandria",
                        District = "Stanley",
                        Street = "Corniche Rd",
                        BuildingNumber = "101",
                        PostalCode = "21500",
                        Latitude = 31.235200m,
                        Longitude = 29.949600m,
                        AdditionalDetails = "Reception on the ground floor."
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Room 101", UnitType.HotelRoom, "Double room, city view.", 2, 1, 1, 22m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "TV", "Hair dryer")),
                        Unit("Room 102", UnitType.HotelRoom, "Double room, sea view.", 2, 1, 1, 24m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "TV", "Hair dryer")),
                        Unit("Room 201", UnitType.HotelRoom, "Family room.", 4, 2, 1, 35m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "TV", "Towels")),
                        Unit("Room 202", UnitType.HotelRoom, "Triple room with balcony.", 3, 1, 1, 30m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "TV", "Balcony")),
                        Unit("Room 203", UnitType.HotelRoom, "Double room, corner view of the corniche.", 2, 1, 1, 26m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "TV", "Hair dryer"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Lobby & reception", SpaceType.Other, "24/7 reception."),
                        Space("Breakfast hall", SpaceType.Other, "Breakfast served 7-11 AM.")
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Air conditioning", "Hot water", "Parking", "Smoke alarm", "Fire extinguisher", "First aid kit")
                },

                // 4) Villa Sheikh Zayed
                new Property
                {
                    HostId = host2.Id,
                    Title = "Palm Villa with Private Pool",
                    Description = "Spacious four-bedroom villa with garden and private swimming pool.",
                    PropertyType = PropertyType.Villa,
                    RentalMode = RentalMode.EntireProperty,
                    GenderPreference = null,
                    IsActive = true,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-75),
                    UpdatedAt = now.AddDays(-75),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Sheikh Zayed",
                        Governorate = "Giza",
                        District = "Beverly Hills",
                        Street = "Compound Rd",
                        BuildingNumber = "21",
                        PostalCode = "12588",
                        Latitude = 30.013100m,
                        Longitude = 30.980800m,
                        AdditionalDetails = "Gated compound, show your ID at the gate."
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Entire villa", UnitType.EntireProperty, "The whole villa with garden and pool.", 8, 4, 3, 320m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "Swimming pool", "Garden", "Parking"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Garden", SpaceType.Other, "Private garden with seating."),
                        Space("Living room", SpaceType.LivingRoom, "Large reception area."),
                        Space("Kitchen", SpaceType.Kitchen, "Open kitchen.")
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Air conditioning", "Heating", "Swimming pool", "Garden", "Parking", "Washing machine", "Oven", "Smoke alarm")
                },

                // 5) Studio Zamalek
                new Property
                {
                    HostId = host1.Id,
                    Title = "Cozy Studio in Zamalek",
                    Description = "Compact studio in the heart of Zamalek, perfect for short stays.",
                    PropertyType = PropertyType.Studio,
                    RentalMode = RentalMode.EntireProperty,
                    GenderPreference = null,
                    IsActive = true,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-20),
                    UpdatedAt = now.AddDays(-20),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Cairo",
                        Governorate = "Cairo",
                        District = "Zamalek",
                        Street = "26th of July St",
                        BuildingNumber = "3",
                        PostalCode = "11211",
                        ApartmentNumber = "2",
                        FloorNumber = 1,
                        Latitude = 30.062600m,
                        Longitude = 31.219700m
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Entire studio", UnitType.EntireProperty, "Open-plan studio with kitchenette.", 2, 1, 1, 38m,
                            FurnishingStatus.Furnished, UA(amenities, "WiFi", "Air conditioning", "Coffee machine"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Balcony", SpaceType.Balcony, "Small balcony over the street.")
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Air conditioning", "Hot water", "Coffee machine", "Microwave", "Balcony")
                },

                // 6) House Tanta
                new Property
                {
                    HostId = host2.Id,
                    Title = "Family House in Tanta",
                    Description = "Quiet three-bedroom family house near the city center.",
                    PropertyType = PropertyType.House,
                    RentalMode = RentalMode.EntireProperty,
                    GenderPreference = null,
                    IsActive = false,
                    ApprovalStatus = PropertyApprovalStatus.Approved, // NEW: seeded demo properties are already approved
                    CreatedAt = now.AddDays(-10),
                    UpdatedAt = now.AddDays(-2),
                    PropertyAddress = new PropertyAddress
                    {
                        Country = "Egypt",
                        City = "Tanta",
                        Governorate = "Gharbia",
                        District = "El Gaish",
                        Street = "El Gaish St",
                        BuildingNumber = "45",
                        PostalCode = "31511",
                        Latitude = 30.786500m,
                        Longitude = 31.000400m
                    },
                    RentalUnits = new List<RentalUnit>
                    {
                        Unit("Entire house", UnitType.EntireProperty, "The whole house for your family.", 6, 3, 2, 180m,
                            FurnishingStatus.SemiFurnished, UA(amenities, "WiFi", "Heating", "Parking"))
                    },
                    SharedSpaces = new List<SharedSpace>
                    {
                        Space("Living room", SpaceType.LivingRoom, "Family living room."),
                        Space("Kitchen", SpaceType.Kitchen, null)
                    },
                    PropertyAmenities = PA(amenities, "WiFi", "Heating", "Hot water", "Parking", "Refrigerator", "TV")
                }
            };

            db.Properties.AddRange(properties);
            db.SaveChanges();
        }

        // helpers
        private static RentalUnit Unit(string name, UnitType type, string description, int maxGuests,
            int? bedrooms, int? bathrooms, decimal? area, FurnishingStatus furnishing, List<UnitAmenity> amenities)
        {
            return new RentalUnit
            {
                Name = name,
                UnitType = type,
                Description = description,
                MaxGuests = maxGuests,
                Bedrooms = bedrooms,
                Bathrooms = bathrooms,
                AreaSqm = area,
                FurnishingStatus = furnishing,
                IsActive = true,
                UnitAmenities = amenities
            };
        }

        private static SharedSpace Space(string name, SpaceType type, string? description)
        {
            return new SharedSpace
            {
                Name = name,
                SpaceType = type,
                Description = description
            };
        }

        private static List<PropertyAmenity> PA(Dictionary<string, Amenity> all, params string[] names)
        {
            return names.Select(n => new PropertyAmenity { AmenityId = all[n].Id }).ToList();
        }

        private static List<UnitAmenity> UA(Dictionary<string, Amenity> all, params string[] names)
        {
            return names.Select(n => new UnitAmenity { AmenityId = all[n].Id }).ToList();
        }
    }
}