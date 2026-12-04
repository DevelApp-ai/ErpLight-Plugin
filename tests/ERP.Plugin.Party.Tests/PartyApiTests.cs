using ERP.Plugin.Party.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ERP.Plugin.Party.Tests;

/// <summary>
/// Plugin API endpoint tests (TDS v2.0 §4.1/R3, milestone M9): the module
/// contributes read-only CRM endpoints through
/// <see cref="IEndpointContributor"/>, relative to the host's /api/party
/// route group. The recording route builder keeps the contributed
/// endpoints so the tests can assert the registered patterns and HTTP
/// methods.
/// </summary>
public class PartyApiTests
{
    [Fact]
    public void PartyModule_IsAnEndpointContributor()
    {
        // Arrange
        var module = new PartyModule();

        // Act + Assert
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    [Fact]
    public void MapEndpoints_RegistersReadOnlyApiPatterns()
    {
        // Arrange
        var module = new PartyModule();
        var builder = new RecordingEndpointRouteBuilder();

        // Act
        module.MapEndpoints(builder);

        // Assert
        var patterns = Patterns(builder);
        Assert.Equal(3, patterns.Count);
        Assert.Contains("/parties", patterns);
        Assert.Contains("/parties/{partyId}", patterns);
        Assert.Contains("/customers", patterns);
    }

    [Fact]
    public void MapEndpoints_RegistersGetEndpointsOnly()
    {
        // CRM reads come from the party persistence schema.
        // Arrange
        var module = new PartyModule();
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
            .AddDbContext<PartyDbContext>()
            .BuildServiceProvider();

        public IApplicationBuilder CreateApplicationBuilder() => new ApplicationBuilder(ServiceProvider);
    }
}
