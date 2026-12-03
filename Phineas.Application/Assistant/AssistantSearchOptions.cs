namespace Phineas.Application.Assistant;

public sealed class AssistantSearchOptions
{
    public const string SectionName = "AssistantSearch";

    public bool Enabled { get; set; }
    public bool RoleFieldMatrixApproved { get; set; }
    public bool AuditPolicyApproved { get; set; }
    public bool ProviderPrivacyApproved { get; set; }
    public string[] AllowedRoles { get; set; } = [];
    public string Endpoint { get; set; } = "http://127.0.0.1:11434/api/generate";
    public string Model { get; set; } = "qwen2.5:7b";
    public int TimeoutSeconds { get; set; } = 10;
}
