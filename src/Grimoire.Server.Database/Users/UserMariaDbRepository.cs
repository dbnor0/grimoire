using Grimoire.Common.Timing;
using Grimoire.Common.Users;
using Grimoire.Server.Database.MariaDb;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Database.Users;

public class UserMariaDbRepository : IUserRepository
{
    private readonly IDbContextFactory<GrimoireDbContext> _dbContextFactory;
    private readonly OperationTimer _timer;
    private readonly ILogger<UserMariaDbRepository> _logger;

    public UserMariaDbRepository(IDbContextFactory<GrimoireDbContext> dbContextFactory, OperationTimer timer, ILogger<UserMariaDbRepository> logger)
    {
        _dbContextFactory = dbContextFactory;
        _timer = timer;
        _logger = logger;
    }

    public async Task AddAsync(User user, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        db.Users.Add(user);

        _logger.LogDebug("CALL UserMariaDbRepository -> EF SaveChangesAsync insert user {UserId}", user.Id);
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("CALL UserMariaDbRepository <- EF SaveChangesAsync insert user {UserId}", user.Id);
    }

    public async Task<User?> GetByIdAsync(string id, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL UserMariaDbRepository -> EF user by Id {UserId}", id);
        User? user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        _logger.LogDebug("CALL UserMariaDbRepository <- EF user by Id {UserId} found={Found}", id, user is not null);

        return user;
    }

    public async Task<string?> FindIdByNameAsync(string name, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        _logger.LogDebug("CALL UserMariaDbRepository -> EF user id by Name");
        string? id = await db.Users.Where(u => u.Name == name).Select(u => u.Id).FirstOrDefaultAsync(ct);
        _logger.LogDebug("CALL UserMariaDbRepository <- EF user id by Name found={Found}", id is not null);

        return id;
    }

    public async Task<List<User>> ListAsync(string? afterId, int limit, CancellationToken ct)
    {
        using OperationMeasurement measurement = _timer.Measure("db");
        await using GrimoireDbContext db = await _dbContextFactory.CreateDbContextAsync(ct);

        IQueryable<User> query = db.Users.AsNoTracking();
        if (afterId is not null)
            query = query.Where(u => string.Compare(u.Id, afterId) > 0);

        _logger.LogDebug("CALL UserMariaDbRepository -> EF users after={AfterId} limit={Limit}", afterId, limit);
        List<User> users = await query.OrderBy(u => u.Id).Take(limit).ToListAsync(ct);
        _logger.LogDebug("CALL UserMariaDbRepository <- EF users found={Found}", users.Count);

        return users;
    }
}
