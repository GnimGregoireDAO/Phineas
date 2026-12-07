namespace Phineas.Application.Assistant.Exceptions;

public sealed class AssistantUnavailableException : Exception
{
    public AssistantUnavailableException()
        : base("Assistant search is not enabled or approved for this deployment.")
    {
    }
}
