namespace Bl.Dtos.Common
{
    // What a delete did: Deleted removed the row; Deactivated kept it for the history because other data refers to it.
    public enum DeleteResult
    {
        Deleted,
        Deactivated
    }
}
