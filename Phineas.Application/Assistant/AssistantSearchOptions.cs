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
    public string Model { get; set; } = "qwen2.5:3b";
    public string BasicAuthUsername { get; set; } = string.Empty;
    public string BasicAuthPassword { get; set; } = string.Empty;
    public int AuditRetentionDays { get; set; } = 90;
    public int TimeoutSeconds { get; set; } = 30;
}
