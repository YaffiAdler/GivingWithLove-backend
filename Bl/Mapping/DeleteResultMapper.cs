using Bl.Dtos.Common;
using Bl.Exceptions;
using Dal.Abstractions;

namespace Bl.Mapping
{
    internal static class DeleteResultMapper
    {
        public static DeleteResult ToResult(DeleteOutcome outcome, string entityName, int id)
        {
            return outcome switch
            {
                DeleteOutcome.Deleted => DeleteResult.Deleted,
                DeleteOutcome.Deactivated => DeleteResult.Deactivated,
                _ => throw new NotFoundException(entityName, id)
            };
        }
    }
}
