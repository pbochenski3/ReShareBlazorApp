namespace ReShareBlazorApp.Api.Date
{
    // Dziennik zdarzeń komunikatora. Opis zdarzenia (Details) jest zaszyfrowany.
    public class MessageLog
    {
        public int Id { get; set; }
        public string Action { get; set; } = "";
        public int? ConversationId { get; set; }
        public int? MessageId { get; set; }
        public int? ActorId { get; set; }
        public string Details { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
