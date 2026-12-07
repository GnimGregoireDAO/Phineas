namespace Phineas.Application.Assistant.Exceptions;

public sealed class AssistantProviderException : Exception
{
    public AssistantProviderException(string message = "The assistant search provider failed.")
        : base(message)
    {
    }
}
