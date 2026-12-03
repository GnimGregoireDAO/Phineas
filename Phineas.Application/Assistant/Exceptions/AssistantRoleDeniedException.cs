namespace Phineas.Application.Assistant.Exceptions;

public sealed class AssistantRoleDeniedException : Exception
{
    public AssistantRoleDeniedException()
        : base("The assistant search role is not approved.")
    {
    }
}
