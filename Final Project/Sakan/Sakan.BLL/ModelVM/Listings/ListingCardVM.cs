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
        public RatingVM Rating { get; set; } = new();
    }
}
