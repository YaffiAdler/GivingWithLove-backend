using Bl.Dtos.Common;
using Microsoft.AspNetCore.Mvc;

namespace Web.Errors
{
    public static class ControllerDeleteExtensions
    {
        // 204 when the item was removed; 200 with the result when it was only deactivated because other data refers to it.
        public static IActionResult DeleteResponse(this ControllerBase controller, DeleteResult result)
        {
            return result == DeleteResult.Deactivated
                ? controller.Ok(new DeleteResultDto(nameof(DeleteResult.Deactivated)))
                : controller.NoContent();
        }
    }
}
