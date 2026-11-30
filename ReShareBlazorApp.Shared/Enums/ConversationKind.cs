namespace ReShareBlazorApp.Shared.Enums
{
    public enum ConversationKind
    {
        // Rozmowa dwóch użytkowników (zwykle w sprawie ogłoszenia).
        UserToUser = 0,
        // Rozmowa administracji ze zgłaszającym (odpowiedź na zgłoszenie).
        ReportSupport = 1,
        // Rozmowa administracji z osobą, która wysłała „Szybką wiadomość” z formularza Kontakt.
        ContactSupport = 2
    }
}
