namespace Timelimit.Application.Contracts.Common;

public class AuthException(
    string code,
    string message,
    int statusCode,
    IDictionary<string, string[]>? validationErrors = null) : Exception(message)
{
    public string Code { get; } = code;
    public int StatusCode { get; } = statusCode;
    public IDictionary<string, string[]>? ValidationErrors { get; } = validationErrors;
}
