namespace Bl.Dtos.Common
{
    // Body of the 200 answer of a delete that only deactivated the item (a real delete answers 204). Result is "Deactivated".
    public sealed record DeleteResultDto(string Result);
}
