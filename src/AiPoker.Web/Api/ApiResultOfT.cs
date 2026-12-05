using System.Net;
using AiPoker.Contracts;

namespace AiPoker.Web.Api;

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
