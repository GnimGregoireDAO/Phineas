namespace Phineas.Application.Assistant.Exceptions;

public sealed class AssistantAuditUnavailableException : Exception
{
    public AssistantAuditUnavailableException()
        : base("Assistant audit persistence is unavailable.")
    {
    }
}
