using FluentAssertions;
using Phineas.Domain.Enums;
using Phineas.Domain.Rules;

namespace Phineas.Tests.Domain;

public sealed class AnnouncementRulesTests
{
    [Theory]
    [InlineData(AnnouncementStatus.Draft, AnnouncementStatus.Published, true)]
    [InlineData(AnnouncementStatus.Draft, AnnouncementStatus.Archived, true)]
    [InlineData(AnnouncementStatus.Published, AnnouncementStatus.Archived, true)]
    [InlineData(AnnouncementStatus.Draft, AnnouncementStatus.Draft, false)]
    [InlineData(AnnouncementStatus.Published, AnnouncementStatus.Draft, false)]
    [InlineData(AnnouncementStatus.Published, AnnouncementStatus.Published, false)]
    [InlineData(AnnouncementStatus.Archived, AnnouncementStatus.Draft, false)]
    [InlineData(AnnouncementStatus.Archived, AnnouncementStatus.Published, false)]
    [InlineData(AnnouncementStatus.Archived, AnnouncementStatus.Archived, false)]
    public void CanTransition_ReturnsExpectedResult(
        AnnouncementStatus current,
        AnnouncementStatus target,
        bool expected)
    {
        AnnouncementRules.CanTransition(current, target).Should().Be(expected);
    }

    [Theory]
    [InlineData(AnnouncementStatus.Draft, true)]
    [InlineData(AnnouncementStatus.Published, false)]
    [InlineData(AnnouncementStatus.Archived, false)]
    public void CanEdit_OnlyDrafts(AnnouncementStatus status, bool expected)
    {
        AnnouncementRules.CanEdit(status).Should().Be(expected);
    }
}