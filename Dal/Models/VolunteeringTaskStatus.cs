namespace Dal.Models;

// Stored as text in the database, so the values must never be renamed without a data migration.
public enum VolunteeringTaskStatus
{
    Open,
    Assigned,
    Done,
    Cancelled
}
