namespace Dal.Models;

// One run of the import of the external Eichud registry into the local Eichud table.
public partial class EichudSyncRun
{
    public int EichudSyncRunCode { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? FinishedAt { get; set; }

    public int AddedCount { get; set; }

    public int UpdatedCount { get; set; }

    // People that disappeared from the source; they are kept and marked, never deleted.
    public int RemovedCount { get; set; }

    public string? Error { get; set; }
}
