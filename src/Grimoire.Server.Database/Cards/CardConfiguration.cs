using Grimoire.Common.Cards;
using Grimoire.Server.Database.MariaDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Grimoire.Server.Database.Cards;

public class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.ToTable("cards");

        // UUID strings are varchar(36), never char(36): Pomelo maps char(36) to Guid and migrations crash.
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasMaxLength(36);

        builder.Property(c => c.OracleId).HasMaxLength(36);
        // Unique among imported cards; manual cards have none (a unique index allows any number of NULLs).
        builder.HasIndex(c => c.OracleId).IsUnique();

        builder.Property(c => c.ScryfallId).HasMaxLength(36);
        builder.Property(c => c.Source).HasConversion<string>().HasMaxLength(16);
        builder.Property(c => c.Name).HasMaxLength(300);
        builder.Property(c => c.ManaCost).HasMaxLength(100);
        builder.Property(c => c.ManaValue).HasPrecision(10, 2);
        builder.Property(c => c.TypeLine).HasMaxLength(300);
        builder.Property(c => c.OracleText).HasColumnType("text");
        builder.Property(c => c.Power).HasMaxLength(16);
        builder.Property(c => c.Toughness).HasMaxLength(16);
        builder.Property(c => c.Loyalty).HasMaxLength(16);

        builder.Property(c => c.Colors)
            .HasConversion(new JsonColumnConverter<List<string>>(), new JsonColumnComparer<List<string>>());
        builder.Property(c => c.ColorIdentity)
            .HasConversion(new JsonColumnConverter<List<string>>(), new JsonColumnComparer<List<string>>());
        builder.Property(c => c.Keywords)
            .HasConversion(new JsonColumnConverter<List<string>>(), new JsonColumnComparer<List<string>>());
        builder.Property(c => c.Legalities)
            .HasConversion(new JsonColumnConverter<Dictionary<string, Legality>>(), new JsonColumnComparer<Dictionary<string, Legality>>());
        builder.Property(c => c.Faces)
            .HasConversion(new JsonColumnConverter<List<CardFace>>(), new JsonColumnComparer<List<CardFace>>());

        builder.Property(c => c.Rarity).HasMaxLength(16);
        builder.Property(c => c.SetCode).HasMaxLength(16);
        builder.Property(c => c.PriceUsd).HasPrecision(10, 2);
        builder.Property(c => c.ImageUrl).HasMaxLength(500);
        builder.Property(c => c.ContentHash).HasMaxLength(64).IsFixedLength();

        builder.Property(c => c.Version).HasMaxLength(36).IsConcurrencyToken();
    }
}
