using Phineas.Application.Assistant.DTOs;

namespace Phineas.Application.Assistant.Interfaces;

public interface IAssistantSearchService
{
    Task<AssistantSearchResponse> SearchAsync(
        Guid actorUserId,
        IReadOnlyCollection<string> roles,
        AssistantSearchRequest request,
        CancellationToken cancellationToken);

    Task<AssistantAuditPage> GetAuditPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
