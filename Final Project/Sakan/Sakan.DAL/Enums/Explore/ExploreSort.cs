namespace Sakan.DAL.Enums.Explore
{
    // The order the Explore grid is shown in. Recommended is the order the page had before a
    // sort control existed: newest published first.
    //
    // The two price orders compare the price of ONE pricing period (the one picked in the
    // filter, "Daily" when none is picked), because a nightly and a monthly price cannot be
    // compared. Listings with no price in that period come last.
    public enum ExploreSort
    {
        Recommended,
        PriceLowToHigh,
        PriceHighToLow,
        Rating
    }
}
