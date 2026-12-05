using System.Net;
using AiPoker.Contracts;

namespace AiPoker.Web.Api;

/// <summary>Outcome of an API call: success, or the <see cref="ValidationResponse"/> the API (or the client) produced.</summary>
public class ApiResult
{
    public const string GeneralErrorKey = "general";

    protected ApiResult(HttpStatusCode statusCode, ValidationResponse? validation)
    {
        StatusCode = statusCode;
        Validation = validation;
    }

    public HttpStatusCode StatusCode { get; }

    public ValidationResponse? Validation { get; }

    public bool IsSuccess => Validation is null;

    public bool IsUnauthorized => StatusCode == HttpStatusCode.Unauthorized;

    public static ApiResult Succeeded(HttpStatusCode statusCode = HttpStatusCode.NoContent)
    {
        return new ApiResult(statusCode, null);
    }

    public static ApiResult Failed(HttpStatusCode statusCode, ValidationResponse validation)
    {
        return new ApiResult(statusCode, validation);
    }

    public static ValidationResponse CreateValidation(string message)
    {
        return new ValidationResponse(false, new Dictionary<string, List<string>> { [GeneralErrorKey] = [message] });
    }

    public IReadOnlyList<string> FindErrorMessages()
    {
        if (Validation is null)
        {
            return [];
        }

        return Validation.Errors.SelectMany(error => error.Value).Where(message => !string.IsNullOrWhiteSpace(message)).ToList();
    }
}
