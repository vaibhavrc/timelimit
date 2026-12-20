namespace Timelimit.Application.Contracts.Common;

public record ApiErrorDto(
    string Code,
    string Message,
    string? TraceId = null,
    IDictionary<string, string[]>? ValidationErrors = null);
