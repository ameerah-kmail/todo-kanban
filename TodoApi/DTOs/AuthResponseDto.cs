namespace TodoApi.DTOs;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public ProfileDto User { get; set; } = new();
}