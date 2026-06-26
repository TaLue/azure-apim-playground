using Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Presentation.Utils;

// Maps an Application-layer Error onto an HTTP response, mirroring the reference project's
// ToActionErrorResult extension (trimmed to the ErrorTypes this playground uses).
public static class ErrorResultUtils
{
    public static IActionResult ToActionErrorResult(this Result result, ControllerBase controller)
    {
        if (result.IsSuccess)
        {
            return controller.Ok();
        }

        var error = result.Error;
        var payload = new
        {
            code = error.Code,
            message = error.Description
        };

        return error.Type switch
        {
            ErrorType.NotFound => controller.NotFound(payload),
            ErrorType.Validation => controller.BadRequest(payload),
            _ => controller.StatusCode(StatusCodes.Status500InternalServerError, payload)
        };
    }
}
