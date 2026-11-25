namespace Phineas.Application.Common.Models;

public sealed record PageRequest(int Page = 1, int PageSize = 20)
{
    public const int DefaultMaxPageSize = 100;

    public int Skip => (Page - 1) * PageSize;

    public PageRequest Normalize(int maxPageSize = DefaultMaxPageSize) =>
        new(Math.Max(Page, 1), Math.Clamp(PageSize, 1, maxPageSize));
}