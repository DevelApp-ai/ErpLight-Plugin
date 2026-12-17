using ERP.Plugin.DigitalInfrastructure.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Plugin.DigitalInfrastructure.Tests;

/// <summary>
/// Plugin API endpoint tests (TDS v3.0 section 7, milestone M22): the
/// module contributes read-only hosted tenant, subscription, resource
/// pool, service level agreement and cost-allocation rule endpoints
/// through <see cref="IEndpointContributor"/>, relative to the host's
/// /api/digitalinfrastructure route group. The recording route
/// builder keeps the contributed endpoints so the tests can assert
/// the registered patterns and HTTP methods.
/// </summary>
public class DigitalInfrastructureApiTests
{
    [Fact]
    public void DigitalInfrastructureModule_IsAnEndpointContributor()
    {
        // Arrange
        var module = new DigitalInfrastructureModule();

        // Act + Assert
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    [Fact]
    public void MapEndpoints_RegistersReadOnlyApiPatterns()
    {
        // Arrange
        var module = new DigitalInfrastructureModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert
        var patterns = Patterns(builder);
        Assert.Equal(10, patterns.Count);
        Assert.Contains("/hosted-tenants", patterns);
        Assert.Contains("/hosted-tenants/{tenantId}", patterns);
        Assert.Contains("/hosted-tenants/{tenantId}/subscriptions", patterns);
        Assert.Contains("/subscriptions", patterns);
        Assert.Contains("/subscriptions/{subscriptionId}", patterns);
        Assert.Contains("/resource-pools", patterns);
        Assert.Contains("/resource-pools/{poolId}", patterns);
        Assert.Contains("/resource-pools/{poolId}/cost-allocation-rules", patterns);
        Assert.Contains("/service-level-agreements", patterns);
        Assert.Contains("/service-level-agreements/{slaId}", patterns);
    }

    [Fact]
    public void MapEndpoints_RegistersGetEndpointsOnly()
    {
        // Hosting surface reads come from the plugin persistence schema.
        // Arrange
        var module = new DigitalInfrastructureModule();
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
            .AddDbContext<DigitalInfrastructureDbContext>()
            .BuildServiceProvider();

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }
}
