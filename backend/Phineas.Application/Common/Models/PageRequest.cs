namespace Phineas.Application.Common.Models;

public sealed record PageRequest(
    int Page = 1,
    int PageSize = 20)
{
    public PageRequest Normalize(int maxPageSize = 100)
    {
        return this with
        {
            Page = Math.Max(1, Page),
            PageSize = Math.Clamp(PageSize, 1, maxPageSize)
        };
    }

    public int Skip => (Page - 1) * PageSize;
}