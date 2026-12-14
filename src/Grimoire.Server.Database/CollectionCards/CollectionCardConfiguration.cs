using Grimoire.Common.Cards;
using Grimoire.Common.CollectionCards;
using Grimoire.Common.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grimoire.Server.Database.CollectionCards;

public class CollectionCardConfiguration : IEntityTypeConfiguration<CollectionCard>
{
    public void Configure(EntityTypeBuilder<CollectionCard> builder)
    {
        builder.ToTable("collection_cards", table =>
            table.HasCheckConstraint("CK_collection_cards_Quantity", "`Quantity` BETWEEN 1 AND 9999"));

        builder.HasKey(cc => cc.Id);
        builder.Property(cc => cc.Id).HasMaxLength(36);
        builder.Property(cc => cc.UserId).HasMaxLength(36);
        builder.Property(cc => cc.CardId).HasMaxLength(36);

        builder.Property(cc => cc.Finish).HasConversion<string>().HasMaxLength(16);
        builder.Property(cc => cc.Condition).HasConversion<string>().HasMaxLength(16);
        builder.Property(cc => cc.Notes).HasMaxLength(500);

        builder.Property(cc => cc.Version).HasMaxLength(36).IsConcurrencyToken();

        // One row per (user, card, finish, condition); a second "add" of the same thing is a conflict.
        builder.HasIndex(cc => new { cc.UserId, cc.CardId, cc.Finish, cc.Condition }).IsUnique();

        // Foreign keys without navigation properties.
        // Deleting a user deletes their collection; deleting a card removes it from every collection.
        builder.HasOne<User>().WithMany().HasForeignKey(cc => cc.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Card>().WithMany().HasForeignKey(cc => cc.CardId).OnDelete(DeleteBehavior.Cascade);
    }
}
