namespace LogiTrack.Api.Controllers;
using LogiTrack.SharedKernel.Common;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/v{version:apiVersion}/[controller]")]
public abstract class ApiControllerBase : ControllerBase
{
    protected IActionResult MapToActionResult<T>(Result<T> result)
    {
        if (result.IsSuccess) return Ok(result.Value);
        return MapError(result.Error);
    }

    protected IActionResult MapToNoContent(Result result)
    {
        if (result.IsSuccess) return NoContent();
        return MapError(result.Error);
    }

    private IActionResult MapError(Error error) => error.Type switch
    {
        ErrorType.NotFound => NotFound(CreateProblem(404, error)),
        ErrorType.Validation => UnprocessableEntity(CreateProblem(422, error)),
        ErrorType.BusinessRule => UnprocessableEntity(CreateProblem(422, error)),
        ErrorType.Conflict => Conflict(CreateProblem(409, error)),
        ErrorType.Concurrency => Conflict(CreateProblem(409, error)),
        ErrorType.Unauthorized => Unauthorized(CreateProblem(401, error)),
        ErrorType.Forbidden => Forbid(),
        _ => StatusCode(500, CreateProblem(500, error))
    };

    private ProblemDetails CreateProblem(int status, Error error)
    {
        var p = new ProblemDetails { Status = status, Title = error.Type.ToString(), Detail = error.Description };
        p.Extensions["errorCode"] = error.Code;
        p.Extensions["correlationId"] = HttpContext.TraceIdentifier;
        return p;
    }
}
