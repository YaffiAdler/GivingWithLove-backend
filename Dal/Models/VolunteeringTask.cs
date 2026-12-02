namespace Dal.Models;

// A planned piece of volunteer work (for example a ride between two places at a given time).
// Table only for now: the API and the business rules are added in a later stage.
// When a task is done, the Volunteering row it produced is linked through VolunteeringCode.
public partial class VolunteeringTask
{
    public int TaskCode { get; set; }

    public int SubProjectCode { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime ScheduledAt { get; set; }

    public string? FromLocation { get; set; }

    public string? ToLocation { get; set; }

    // The Eichud person who receives the service.
    public int? PoorManCode { get; set; }

    public int? AssignedVolunteerCode { get; set; }

    public VolunteeringTaskStatus Status { get; set; } = VolunteeringTaskStatus.Open;

    // Name of the user who created the task; becomes a key once users exist.
    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? VolunteeringCode { get; set; }

    public bool IsActive { get; set; } = true;

    public virtual SubProject SubProjectCodeNavigation { get; set; } = null!;

    public virtual Eichud? PoorManCodeNavigation { get; set; }

    public virtual Volunteer? AssignedVolunteerCodeNavigation { get; set; }

    public virtual Volunteering? VolunteeringCodeNavigation { get; set; }
}
