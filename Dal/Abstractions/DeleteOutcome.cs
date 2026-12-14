namespace Dal.Abstractions
{
    // What a delete did: the row was removed, kept and only switched off because other data refers to it, or was not there.
    public enum DeleteOutcome
    {
        NotFound,
        Deleted,
        Deactivated
    }
}
