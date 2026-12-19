using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sakan.DAL.Entities;

namespace Sakan.DAL.DataBase.Configurations
{
    public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
    {
        public void Configure(EntityTypeBuilder<Favorite> builder)
        {
            builder.HasKey(f => f.Id);

            builder.Property(f => f.UserId).IsRequired().HasMaxLength(450);

            // A listing can only be saved once per user.
            builder.HasIndex(f => new { f.UserId, f.ListingId }).IsUnique();

            // NoAction on the user, because the user already reaches Favorites through Wishlists.
            // Two cascade paths from AspNetUsers would be rejected by SQL Server.
            builder.HasOne(f => f.User)
                   .WithMany(u => u.Favorites)
                   .HasForeignKey(f => f.UserId)
                   .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(f => f.Wishlist)
                   .WithMany(w => w.Favorites)
                   .HasForeignKey(f => f.WishlistId)
                   .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(f => f.Listing)
                   .WithMany(l => l.Favorites)
                   .HasForeignKey(f => f.ListingId)
                   .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
