using ERP.Plugin.HealthCare;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Xunit;

namespace ERP.Plugin.HealthCare.Tests;

/// <summary>
/// Strict AI tier policy tests (TDS v3.0 sections 9.2 and 10.4,
/// milestone M21): the capability manifest stays on the three strict
/// tiers, the deployment-mode flag defaults to clinical-safe, and
/// clinical-safe mode disables exactly the autonomous tier with the
/// boundary documented in the response.
/// </summary>
public class AiTierPolicyTests
{
    [Fact]
    public void DeclaredCapabilities_StayOnTheThreeStrictTiers()
    {
        // Prohibited practices are never declared (EU AI Act, mirroring
        // the M18 AI register); the manifest carries only tiers 1-3.
        // Arrange + Act
        var capabilities = AiTierPolicyService.DeclaredCapabilities();

        // Assert: one capability per strict tier, nothing outside them.
        Assert.Equal(3, capabilities.Count);
        Assert.Contains(capabilities, capability => capability.Tier == HealthCareAiTier.ReadOnlyQa);
        Assert.Contains(capabilities, capability => capability.Tier == HealthCareAiTier.DraftSuggest);
        Assert.Contains(capabilities, capability => capability.Tier == HealthCareAiTier.AutonomousExecution);
        Assert.All(capabilities, capability =>
            Assert.InRange((int)capability.Tier, 1, 3));
        Assert.Equal(capabilities.Count, capabilities.Select(capability => capability.CapabilityId).Distinct().Count());
    }

    [Fact]
    public void Configuration_WithoutTheFlag_DefaultsToClinicalSafe()
    {
        // Arrange: the host configuration carries no deployment-mode key.
        var configuration = new StubConfiguration(null);

        // Act
        var policy = new AiTierPolicyService(configuration);

        // Assert: the default posture is clinical-safe, read from the
        // documented configuration key.
        Assert.Equal(HealthCareDeploymentMode.ClinicalSafe, policy.DeploymentMode);
        Assert.Equal("clinical-safe", policy.DeploymentModeName);
        Assert.Contains(AiTierPolicyService.DeploymentModeKey, configuration.RequestedKeys);
    }

    [Fact]
    public void Configuration_ReadsTheConfiguredModeValue()
    {
        // Arrange: the host configuration carries the full mode value.
        var configuration = new StubConfiguration("full");

        // Act
        var policy = new AiTierPolicyService(configuration);

        // Assert
        Assert.Equal(HealthCareDeploymentMode.Full, policy.DeploymentMode);
        Assert.Equal("full", policy.DeploymentModeName);
    }

    [Fact]
    public void ParseMode_IsCaseInsensitiveAndTrims()
    {
        // Arrange + Act + Assert
        Assert.Equal(HealthCareDeploymentMode.ClinicalSafe, AiTierPolicyService.ParseMode("Clinical-Safe"));
        Assert.Equal(HealthCareDeploymentMode.Full, AiTierPolicyService.ParseMode("  FULL "));
    }

    [Fact]
    public void ParseMode_UnknownValue_ThrowsInvalidOperationException()
    {
        // Arrange: a mode value outside the two valid ones.

        // Act + Assert: the unknown value is refused, naming the valid values.
        var error = Assert.Throws<InvalidOperationException>(
            () => AiTierPolicyService.ParseMode("everything"));
        Assert.Equal("The deployment mode must be clinical-safe or full.", error.Message);
    }

    [Fact]
    public void ClinicalSafeMode_DisablesExactlyTheAutonomousTier()
    {
        // Arrange: the default clinical-safe posture.
        var policy = new AiTierPolicyService(HealthCareDeploymentMode.ClinicalSafe);

        // Act
        var resolved = policy.ResolveCapabilities();

        // Assert: tiers 1 and 2 stay enabled; the autonomous tier is
        // disabled with the boundary documented, never hidden.
        Assert.Equal(3, resolved.Count);
        var autonomous = resolved.Single(capability => capability.Tier == HealthCareAiTier.AutonomousExecution);
        Assert.False(autonomous.Enabled);
        Assert.NotNull(autonomous.DisabledReason);
        Assert.Contains("clinical-safe", autonomous.DisabledReason);
        Assert.Contains("human in the loop", autonomous.DisabledReason);
        Assert.All(
            resolved.Where(capability => capability.Tier != HealthCareAiTier.AutonomousExecution),
            capability =>
            {
                Assert.True(capability.Enabled);
                Assert.Null(capability.DisabledReason);
            });
    }

    [Fact]
    public void FullMode_EnablesEveryDeclaredCapability()
    {
        // Arrange: the full deployment mode.
        var policy = new AiTierPolicyService(HealthCareDeploymentMode.Full);

        // Act
        var resolved = policy.ResolveCapabilities();

        // Assert: the whole manifest is enabled, with no disabled reasons.
        Assert.Equal(3, resolved.Count);
        Assert.All(resolved, capability =>
        {
            Assert.True(capability.Enabled);
            Assert.Null(capability.DisabledReason);
        });
        Assert.Contains(resolved, capability => capability.Tier == HealthCareAiTier.AutonomousExecution);
    }

    [Fact]
    public void ExplicitModeConstructor_MatchesTheConfigurationConstructor()
    {
        // Arrange: both construction seams.
        var configured = new AiTierPolicyService(new StubConfiguration("clinical-safe"));

        // Act
        var explicitMode = new AiTierPolicyService(HealthCareDeploymentMode.ClinicalSafe);

        // Assert: the two seams resolve the same posture.
        Assert.Equal(configured.DeploymentMode, explicitMode.DeploymentMode);
        Assert.Equal(configured.DeploymentModeName, explicitMode.DeploymentModeName);
    }

    /// <summary>
    /// Minimal IConfiguration stub: serves one value for the deployment
    /// mode key and records which keys were asked for.
    /// </summary>
    private sealed class StubConfiguration : IConfiguration
    {
        private readonly string? _value;

        public StubConfiguration(string? value) => _value = value;

        public List<string> RequestedKeys { get; } = new();

        public string? this[string key]
        {
            get
            {
                RequestedKeys.Add(key);
                return _value;
            }
            set => throw new NotSupportedException();
        }

        public IEnumerable<IConfigurationSection> GetChildren()
            => Enumerable.Empty<IConfigurationSection>();

        public IChangeToken GetReloadToken() => null!;

        public IConfigurationSection GetSection(string key) => null!;
    }
}
