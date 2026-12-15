using System.ComponentModel.DataAnnotations;

namespace SchulIT.Mvp.Models;

public enum IncidentCategory
{
    Hardware = 1,
    Software = 2,
    Internet = 3,
    Beamer = 4,
    Sonstiges = 5
}

public enum IncidentStatus
{
    Open = 0,
    InProgress = 1,
    Done = 2
}

public sealed class Incident
{
    public int Id { get; set; }
    [MaxLength(20)] public string Room { get; set; } = "";
    [MaxLength(80)] public string ReporterName { get; set; } = "";
    [MaxLength(254)] public string ReporterEmail { get; set; } = "";
    public IncidentCategory Category { get; set; }
    [MaxLength(1000)] public string Description { get; set; } = "";
    public IncidentStatus Status { get; set; } = IncidentStatus.Open;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? NotificationSentAtUtc { get; set; }
}

public sealed class AdminUser
{
    public int Id { get; set; }
    [MaxLength(30)] public string UserName { get; set; } = "";
    [MaxLength(30)] public string NormalizedUserName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public sealed class ReportInput
{
    [Display(Name = "Raum")]
    [Required, StringLength(20)]
    [RegularExpression(@"[A-Za-z0-9ÄÖÜäöüß][A-Za-z0-9ÄÖÜäöüß. /_-]{0,19}")]
    public string Room { get; set; } = "";

    [Display(Name = "Name")]
    [Required, StringLength(80, MinimumLength = 2)]
    public string ReporterName { get; set; } = "";

    [Display(Name = "E-Mail-Adresse")]
    [Required, StringLength(254), EmailAddress]
    public string ReporterEmail { get; set; } = "";

    [Display(Name = "Kategorie")]
    [Required, EnumDataType(typeof(IncidentCategory))]
    public IncidentCategory? Category { get; set; }

    [Display(Name = "Problembeschreibung")]
    [Required, StringLength(1000)]
    public string Description { get; set; } = "";
}

public sealed class DashboardViewModel
{
    public IReadOnlyList<Incident> Incidents { get; init; } = [];
    public string Search { get; init; } = "";
    public IncidentStatus? Status { get; init; }
    public int TotalCount { get; init; }
    public int OpenCount { get; init; }
    public int InProgressCount { get; init; }
    public int DoneCount { get; init; }
}

public sealed class LoginInput
{
    [Display(Name = "Benutzername")]
    [Required, StringLength(30)]
    public string UserName { get; set; } = "";

    [Display(Name = "Passwort")]
    [Required, StringLength(128)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public sealed class StatusInput
{
    [Range(1, int.MaxValue)] public int Id { get; set; }
    [Required, EnumDataType(typeof(IncidentStatus))]
    public IncidentStatus? Status { get; set; }
}

public static class Labels
{
    public static string Label(this IncidentCategory value) => value switch
    {
        IncidentCategory.Hardware => "Hardware",
        IncidentCategory.Software => "Software",
        IncidentCategory.Internet => "Internet/WLAN",
        IncidentCategory.Beamer => "Beamer",
        _ => "Sonstiges"
    };

    public static string Label(this IncidentStatus value) => value switch
    {
        IncidentStatus.Open => "Offen",
        IncidentStatus.InProgress => "In Bearbeitung",
        _ => "Erledigt"
    };
}
