namespace Phineas.Api.Endpoints.Announcements.Contracts;

/// <summary>Explicit confirmation that a person reviewed the text before publication.</summary>
public sealed record PublishAnnouncementInputRequest
{
    /// <summary>Must be true.</summary>
    public bool Reviewed { get; init; }
}