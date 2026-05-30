using System.ComponentModel.DataAnnotations;

namespace PwWorldGen.App.Domain.Models;

public class CaveGameProfile
{
    [MaxLength(256)]
    public string Id { get; set; } = null!;

    [MaxLength(256)]
    public string Username { get; set; } = null!;

    public int PracticeWins { get; set; } = 0;

    public int Wins { get; set; } = 0;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
}