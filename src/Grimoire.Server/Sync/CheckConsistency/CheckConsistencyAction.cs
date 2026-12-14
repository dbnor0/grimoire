using Grimoire.Common.Sync;
using Grimoire.Server.Database.Cards;
using Grimoire.Server.Search.Cards;
using Microsoft.Extensions.Logging;

namespace Grimoire.Server.Sync.CheckConsistency;

public class CheckConsistencyAction : ICheckConsistencyAction
{
    private readonly ICardRepository _cardRepository;
    private readonly ICardSearch _cardSearch;
    private readonly ILogger<CheckConsistencyAction> _logger;

    public CheckConsistencyAction(ICardRepository cardRepository, ICardSearch cardSearch, ILogger<CheckConsistencyAction> logger)
    {
        _cardRepository = cardRepository;
        _cardSearch = cardSearch;
        _logger = logger;
    }

    public async Task<ConsistencyReport> ExecuteAsync(CancellationToken ct)
    {
        _logger.LogDebug("CALL CheckConsistencyAction -> ICardRepository.GetAllVersionsAsync");
        Dictionary<string, string> db = await _cardRepository.GetAllVersionsAsync(ct);
        _logger.LogDebug("CALL CheckConsistencyAction <- ICardRepository.GetAllVersionsAsync count={Count}", db.Count);

        _logger.LogDebug("CALL CheckConsistencyAction -> ICardSearch.GetAllVersionsAsync");
        Dictionary<string, string> es = await _cardSearch.GetAllVersionsAsync(ct);
        _logger.LogDebug("CALL CheckConsistencyAction <- ICardSearch.GetAllVersionsAsync count={Count}", es.Count);

        ConsistencyReport report = CardConsistency.Compare(db, es, out List<string> _, out List<string> _);
        _logger.LogInformation("SYNC consistency db={Db} es={Es} missing={Missing} orphaned={Orphaned} stale={Stale}",
            report.DbCount, report.EsCount, report.MissingInEs.Count, report.OrphanedInEs.Count, report.StaleInEs.Count);
        return report;
    }
}
