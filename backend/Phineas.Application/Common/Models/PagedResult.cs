namespace Phineas.Application.Common.Models;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map)
    {
        return new PagedResult<TOut>(
            Items.Select(map).ToList(),
            Page,
            PageSize,
            TotalCount
        );
    }
}