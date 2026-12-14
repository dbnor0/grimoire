namespace Grimoire.Server.Search.Cards;

public enum CardIndexOutcome
{
    Indexed,
    Deleted,

    /// <summary>ES already holds a newer or equal version (409 version conflict). Counts as success.</summary>
    StaleRejected,

    /// <summary>Delete of a document that isn't there (404). Counts as success.</summary>
    AlreadyDeleted,

    Failed,
}
