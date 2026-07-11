namespace TodoApi.Models
{
    public class TodoItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty; 
        public string Notes { get; set; } = string.Empty;         
        public bool IsCompleted { get; set; }
        //todo | inProgress | inReview | done
        public string Status { get; set; } = "todo";
        public int Progress { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public int UserId { get; set; }
        public User? User { get; set; }
        // ← stored as JSON strings in DB
        public string ImagesJson { get; set; } = "[]";
        public string AttachmentsJson { get; set; } = "[]";
        public string LinksJson { get; set; } = "[]";

    }
}
