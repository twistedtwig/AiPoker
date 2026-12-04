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

public sealed class ApiResult<T> : ApiResult
{
    private ApiResult(HttpStatusCode statusCode, T? value, ValidationResponse? validation)
        : base(statusCode, validation)
    {
        Value = value;
    }

    /// <summary>The response body; only set when <see cref="ApiResult.IsSuccess"/> is true.</summary>
    public T? Value { get; }

    public static ApiResult<T> Succeeded(T value, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        return new ApiResult<T>(statusCode, value, null);
    }

    public static new ApiResult<T> Failed(HttpStatusCode statusCode, ValidationResponse validation)
    {
        return new ApiResult<T>(statusCode, default, validation);
    }
}
