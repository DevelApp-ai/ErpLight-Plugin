using ERP.Plugin.HealthCare.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Plugin.HealthCare.Tests;

/// <summary>
/// Plugin API endpoint tests (TDS v3.0 section 7, milestone M21): the
/// module contributes read-only patient, practitioner, organization,
/// observation and encounter endpoints through
/// <see cref="IEndpointContributor"/>, relative to the host's
/// /api/healthcare route group. The recording route builder keeps
/// the contributed endpoints so the tests can assert the registered
/// patterns and HTTP methods.
/// </summary>
public class HealthCareApiTests
{
    [Fact]
    public void HealthCareModule_IsAnEndpointContributor()
    {
        // Arrange
        var module = new HealthCareModule();

        // Act + Assert
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    [Fact]
    public void MapEndpoints_RegistersReadOnlyApiPatterns()
    {
        // Arrange
        var module = new HealthCareModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert
        var patterns = Patterns(builder);
        Assert.Equal(11, patterns.Count);
        Assert.Contains("/patients", patterns);
        Assert.Contains("/patients/{patientId}", patterns);
        Assert.Contains("/practitioners", patterns);
        Assert.Contains("/practitioners/{practitionerId}", patterns);
        Assert.Contains("/organizations", patterns);
        Assert.Contains("/organizations/{organizationId}", patterns);
        Assert.Contains("/observations", patterns);
        Assert.Contains("/observations/{observationId}", patterns);
        Assert.Contains("/encounters", patterns);
        Assert.Contains("/encounters/{encounterId}", patterns);
        Assert.Contains("/ai-capabilities", patterns);
    }

    [Fact]
    public void MapEndpoints_RegistersGetEndpointsOnly()
    {
        // Patient, practitioner, organization, observation and encounter
        // reads come from the plugin persistence schema.
        // Arrange
        var module = new HealthCareModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert: the M9 surface is read-only, so every endpoint is a GET.
        var endpoints = builder.DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .ToList();
        Assert.NotEmpty(endpoints);
        Assert.All(endpoints, endpoint =>
            Assert.Equal("GET", endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Single()));
    }

    private static List<string?> Patterns(RecordingEndpointRouteBuilder builder)
        => builder.DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();

    /// <summary>
    /// Minimal IEndpointRouteBuilder implementation that records the data
    /// sources contributed by MapEndpoints, mirroring how the host groups
    /// plugin endpoints under /api/{module}.
    /// </summary>
    private sealed class RecordingEndpointRouteBuilder : IEndpointRouteBuilder
    {
        private readonly List<EndpointDataSource> _dataSources = new();

        public ICollection<EndpointDataSource> DataSources => _dataSources;

        public IServiceProvider ServiceProvider { get; } = new ServiceCollection()
            .AddDbContext<HealthCareDbContext>()
            .AddSingleton(_ => new AiTierPolicyService(HealthCareDeploymentMode.ClinicalSafe))
            .BuildServiceProvider();

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }
}
