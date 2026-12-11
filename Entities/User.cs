using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CoFarmer.Entities;

[Table("users")]
public class User
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required, MaxLength(150)]
    [Column("email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    [Column("full_name")]
    public string FullName { get; set; } = string.Empty;

    // Integrasi Telegram Bot
    [Column("telegram_chat_id")]
    public long? TelegramChatId { get; set; }

    [MaxLength(12)]
    [Column("telegram_pairing_code")]
    public string? TelegramPairingCode { get; set; }

    [Column("active_telegram_project_id")]
    public Guid? ActiveTelegramProjectId { get; set; }

    // Integrasi Google Calendar OAuth 2.0
    [MaxLength(150)]
    [Column("google_email")]
    public string? GoogleEmail { get; set; }

    [Column("google_access_token")]
    public string? GoogleAccessToken { get; set; }

    [Column("google_refresh_token")]
    public string? GoogleRefreshToken { get; set; }

    [Column("google_token_expiry")]
    public DateTime? GoogleTokenExpiry { get; set; }

    [MaxLength(150)]
    [Column("google_calendar_id")]
    public string GoogleCalendarId { get; set; } = "primary";

    [Column("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    

    // Navigation Properties
    public ICollection<FarmProject> FarmProjects { get; set; } = new List<FarmProject>();
    
}