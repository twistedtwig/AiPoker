using AiPoker.Application.Common;
using AiPoker.Contracts;
using HoH.Architecture.CQRS.Shared.Results;
using IResult = HoH.Architecture.CQRS.Shared.Results.IResult;
using Results = AiPoker.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace AiPoker.Api.Controllers;

[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult FromFailure(IResult result)
    {
        var failure = result.FindFailure();
        var body = failure is null
            ? new ValidationResponse(false, new Dictionary<string, List<string>> { [Results.GeneralErrorKey] = ["The request failed."] })
            : new ValidationResponse(false, failure.Validation.Errors);
        var statusCode = failure?.Kind switch
        {
            FailureKind.NotFound => StatusCodes.Status404NotFound,
            FailureKind.Forbidden => StatusCodes.Status403Forbidden,
            FailureKind.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return StatusCode(statusCode, body);
    }

    protected ActionResult FromCommand(ICommandResult result)
    {
        return result.Success ? NoContent() : FromFailure(result);
    }

    protected ActionResult<T> FromQuery<T>(IQueryResult<T> result) where T : class
    {
        return result.Success ? Ok(result.Result) : FromFailure(result);
    }
}
