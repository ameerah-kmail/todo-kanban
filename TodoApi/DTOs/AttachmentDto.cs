namespace TodoApi.DTOs;

public class AttachmentDto
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // "image" | "file" | "link"
    public long Size { get; set; } = 0;
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}