using FluentAssertions;
using Phineas.Application.Common.Models;

namespace Phineas.Tests.Application.Common;

public sealed class PageRequestTests
{
    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-5, 500, 1, 100)]
    [InlineData(3, 20, 3, 20)]
    public void Normalize_WithAnyValues_ClampsPageAndPageSize(
        int page,
        int pageSize,
        int expectedPage,
        int expectedPageSize)
    {
        var normalized = new PageRequest(page, pageSize).Normalize();

        normalized.Page.Should().Be(expectedPage);
        normalized.PageSize.Should().Be(expectedPageSize);
    }

    [Fact]
    public void Skip_OnThirdPage_ReturnsPreviousItemsCount()
    {
        new PageRequest(3, 20).Skip.Should().Be(40);
    }
}