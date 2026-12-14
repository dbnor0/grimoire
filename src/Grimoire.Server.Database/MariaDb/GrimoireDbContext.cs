using Grimoire.Common.Cards;
using Grimoire.Common.CollectionCards;
using Grimoire.Common.Outbox;
using Grimoire.Common.Users;
using Microsoft.EntityFrameworkCore;

namespace Grimoire.Server.Database.MariaDb;

public class GrimoireDbContext : DbContext
{
    public GrimoireDbContext(DbContextOptions<GrimoireDbContext> options)
        : base(options)
    {
    }

    public DbSet<Card> Cards => Set<Card>();
    public DbSet<User> Users => Set<User>();
    public DbSet<CollectionCard> CollectionCards => Set<CollectionCard>();
    public DbSet<OutboxEvent> Outbox => Set<OutboxEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GrimoireDbContext).Assembly);
    }
}
