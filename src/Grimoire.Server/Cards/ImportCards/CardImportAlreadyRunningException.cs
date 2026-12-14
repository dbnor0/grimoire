namespace Grimoire.Server.Cards.ImportCards;

public class CardImportAlreadyRunningException : Exception
{
    public CardImportAlreadyRunningException()
        : base("A card import is already running.")
    {
    }
}
