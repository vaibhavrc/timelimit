using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Application.Contracts.Common;

public class PagedRequestDto
{
    private int _pageSize = AppConstants.DefaultPageSize;

    public int PageNumber { get; set; } = AppConstants.DefaultPageNumber;

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value switch
        {
            < 1 => AppConstants.DefaultPageSize,
            > AppConstants.MaxPageSize => AppConstants.MaxPageSize,
            _ => value
        };
    }
}

public record PagedResultDto<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int PageNumber,
    int PageSize);
