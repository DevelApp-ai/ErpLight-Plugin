using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.HealthCare;

/// <summary>
/// The strict AI capability tiers of the Health Care module (TDS v3.0
/// section 9.2, milestone M21). The tiers mirror the TDS risk ladder:
/// tier 1 answers questions from the records, tier 2 drafts suggestions
/// for human review, tier 3 executes inside a bounded playbook without
/// step-by-step human approval. The EU AI Act posture is a property of
/// the manifest (see <see cref="AiTierPolicyService"/>): prohibited
/// practices are never declared, mirroring the M18 AI register, which
/// refuses prohibited capabilities outright.
/// </summary>
public enum HealthCareAiTier
{
    /// <summary>Tier 1: read-only Q&amp;A over the health care records.</summary>
    ReadOnlyQa = 1,

    /// <summary>Tier 2: draft/suggest; a human approves before anything is recorded.</summary>
    DraftSuggest = 2,

    /// <summary>Tier 3: autonomous execution inside a bounded playbook.</summary>
    AutonomousExecution = 3,
}

/// <summary>
/// The deployment-mode flag of the Health Care module (TDS v3.0
/// section 10.4, milestone M21). Clinical-safe is the default: the
/// autonomous tier is disabled where assistant outputs could feed
/// clinical decision support. Full mode enables the whole manifest.
/// The specific industry models arrive later (Lars 2026-12-17); the
/// mode is a deployment posture, so amending the capabilities does
/// not change the flag's contract.
/// </summary>
public enum HealthCareDeploymentMode
{
    /// <summary>Default: the autonomous tier is disabled.</summary>
    ClinicalSafe,

    /// <summary>Every declared capability is enabled.</summary>
    Full,
}

/// <summary>
/// One declared AI capability of the Health Care module on the TDS
/// 9.2 risk ladder.
/// </summary>
/// <param name="CapabilityId">Stable capability identifier.</param>
/// <param name="Name">Human-readable capability name.</param>
/// <param name="Tier">The strict tier the capability sits on.</param>
/// <param name="Description">What the capability does and its human-approval boundary.</param>
public sealed record HealthCareAiCapability(
    string CapabilityId,
    string Name,
    HealthCareAiTier Tier,
    string Description);

/// <summary>
/// One capability resolved against the active deployment mode: the
/// boundary is served with the capability, never hidden, so the API
/// surface documents why a tier is off.
/// </summary>
/// <param name="CapabilityId">Stable capability identifier.</param>
/// <param name="Name">Human-readable capability name.</param>
/// <param name="Tier">The strict tier the capability sits on.</param>
/// <param name="Description">What the capability does and its human-approval boundary.</param>
/// <param name="Enabled">Whether the capability is enabled under the active mode.</param>
/// <param name="DisabledReason">Why the capability is disabled; null when enabled.</param>
public sealed record ResolvedHealthCareAiCapability(
    string CapabilityId,
    string Name,
    HealthCareAiTier Tier,
    string Description,
    bool Enabled,
    string? DisabledReason);

/// <summary>
/// The strict AI tier policy of the Health Care module (TDS v3.0
/// sections 9.2 and 10.4, milestone M21): the capability manifest and
/// the deployment-mode flag that resolves it. The manifest declares
/// the module's AI posture on the three strict tiers; prohibited
/// practices are never declared (EU AI Act, mirroring the M18 AI
/// register, which refuses prohibited capabilities). Clinical-safe is
/// the default mode and disables the autonomous tier where assistant
/// outputs could feed clinical decision support: the boundary is that
/// a human stays in the loop. The service is pure domain: it reads the
/// flag once at construction and never touches persistence, so the
/// read-only API surface and the later write services share one
/// resolved capability contract. An unknown mode value is refused with
/// <see cref="InvalidOperationException"/> naming the valid values.
/// </summary>
public sealed class AiTierPolicyService
{
    /// <summary>The configuration key of the deployment-mode flag.</summary>
    public const string DeploymentModeKey = "ErpLight:HealthCare:DeploymentMode";

    /// <summary>The clinical-safe mode value, the default posture.</summary>
    public const string ClinicalSafeMode = "clinical-safe";

    /// <summary>The full mode value.</summary>
    public const string FullMode = "full";

    // The capability manifest (TDS v3.0 section 9.2): the module's AI
    // posture on the three strict tiers. Prohibited practices are
    // never declared here; the industry complexity handling is amended
    // later when the specific industry models arrive (Lars 2026-12-17).
    private static readonly IReadOnlyList<HealthCareAiCapability> Manifest =
        new List<HealthCareAiCapability>
        {
            new(
                "healthcare-record-qa",
                "Health care record Q&A",
                HealthCareAiTier.ReadOnlyQa,
                "Answers questions from the health care records; strictly read-only, never drafts and never executes."),
            new(
                "clinical-note-draft",
                "Clinical note drafting",
                HealthCareAiTier.DraftSuggest,
                "Drafts clinical note suggestions for human review; a human approves before anything is recorded."),
            new(
                "encounter-coding-autonomy",
                "Autonomous encounter coding",
                HealthCareAiTier.AutonomousExecution,
                "Executes encounter coding inside a bounded playbook without step-by-step human approval."),
        };

    private readonly HealthCareDeploymentMode _mode;

    /// <summary>
    /// Resolves the mode from the host configuration. A missing value
    /// means clinical-safe (the default posture); an unknown value is
    /// refused.
    /// </summary>
    /// <exception cref="InvalidOperationException">The configured mode is neither clinical-safe nor full.</exception>
    public AiTierPolicyService(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var configured = configuration[DeploymentModeKey];
        _mode = configured is null ? HealthCareDeploymentMode.ClinicalSafe : ParseMode(configured);
    }

    /// <summary>Test and host seam: constructs the policy with an explicit mode.</summary>
    public AiTierPolicyService(HealthCareDeploymentMode mode)
    {
        _mode = mode;
    }

    /// <summary>The active deployment mode.</summary>
    public HealthCareDeploymentMode DeploymentMode => _mode;

    /// <summary>The active deployment mode as its configuration value ("clinical-safe" or "full").</summary>
    public string DeploymentModeName
        => _mode == HealthCareDeploymentMode.ClinicalSafe ? ClinicalSafeMode : FullMode;

    /// <summary>
    /// Parses one deployment-mode configuration value; the comparison is
    /// case-insensitive.
    /// </summary>
    /// <exception cref="InvalidOperationException">The value is neither clinical-safe nor full.</exception>
    public static HealthCareDeploymentMode ParseMode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var trimmed = value.Trim();
        if (string.Equals(trimmed, ClinicalSafeMode, StringComparison.OrdinalIgnoreCase))
        {
            return HealthCareDeploymentMode.ClinicalSafe;
        }

        if (string.Equals(trimmed, FullMode, StringComparison.OrdinalIgnoreCase))
        {
            return HealthCareDeploymentMode.Full;
        }

        throw new InvalidOperationException("The deployment mode must be clinical-safe or full.");
    }

    /// <summary>The declared capability manifest (the three strict tiers; never prohibited practices).</summary>
    public static IReadOnlyList<HealthCareAiCapability> DeclaredCapabilities() => Manifest;

    /// <summary>
    /// Resolves the manifest against the active deployment mode. In
    /// clinical-safe mode the autonomous tier is disabled and the reason
    /// documents the boundary; every other tier stays enabled. In full
    /// mode every declared capability is enabled.
    /// </summary>
    public IReadOnlyList<ResolvedHealthCareAiCapability> ResolveCapabilities()
        => Manifest
            .Select(capability => _mode == HealthCareDeploymentMode.ClinicalSafe
                && capability.Tier == HealthCareAiTier.AutonomousExecution
                    ? new ResolvedHealthCareAiCapability(
                        capability.CapabilityId,
                        capability.Name,
                        capability.Tier,
                        capability.Description,
                        Enabled: false,
                        DisabledReason: "The autonomous tier is disabled in clinical-safe deployment mode: "
                            + "assistant outputs must not feed clinical decision support without a human in the loop.")
                    : new ResolvedHealthCareAiCapability(
                        capability.CapabilityId,
                        capability.Name,
                        capability.Tier,
                        capability.Description,
                        Enabled: true,
                        DisabledReason: null))
            .ToList();
}
