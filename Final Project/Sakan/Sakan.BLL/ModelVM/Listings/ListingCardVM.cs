namespace Sakan.BLL.ModelVM.Listings
{
    public class ListingCardVM
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Currency { get; set; } = "EGP";
        // The period the shown price is for: "/ night", "/ month" and so on.
        public string PriceUnit { get; set; } = string.Empty;
        // What the place is, in the words the Explore card uses: property type, unit type and
        // how many guests it takes. Only the Explore grid fills these in.
        public string PropertyType { get; set; } = string.Empty;
        public string UnitType { get; set; } = string.Empty;
        public int MaxGuests { get; set; }

        public string Meta => string.Join(" · ", new[]
        {
            PropertyType,
            UnitType,
            MaxGuests > 0 ? MaxGuests + (MaxGuests == 1 ? " guest" : " guests") : string.Empty
        }.Where(part => !string.IsNullOrWhiteSpace(part)));

        // The search the guest came from. When set, the card's link carries it to the Details
        // page so the dates and guests do not have to be typed again. Only the Explore grid
        // fills these in; everywhere else they stay empty and the link is just the id.
        public string? CheckIn { get; set; }
        public string? CheckOut { get; set; }
        public int? Guests { get; set; }
        public string? Period { get; set; }

        public RatingVM Rating { get; set; } = new();
    }
}
