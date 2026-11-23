using FluentAssertions;
using Phineas.Application.Common.Models;

namespace Phineas.Tests.Application.Common;

public sealed class PagedResultTests
{
    [Fact]
    public void Map_WithProjection_KeepsPagingInformation()
    {
        var source = new PagedResult<int>([1, 2], 2, 2, 5);

        var mapped = source.Map(value => value.ToString());

        mapped.Items.Should().Equal("1", "2");
        mapped.Page.Should().Be(2);
        mapped.PageSize.Should().Be(2);
        mapped.TotalCount.Should().Be(5);
    }
}