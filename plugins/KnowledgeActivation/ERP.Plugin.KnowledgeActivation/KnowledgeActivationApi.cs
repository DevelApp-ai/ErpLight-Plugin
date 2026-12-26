using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Entities;
using ERP.Plugin.KnowledgeActivation.Retrieval;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation;

/// <summary>
/// Minimal-API surface of the Knowledge Activation plugin (TDS
/// v3.0 sections 6.9 and 9.3, milestone M24 part 3): read-only
/// knowledge endpoints over the plugin's persistence schema,
/// contributed through <see cref="IEndpointContributor"/> and
/// mapped by the host into the /api/knowledgeactivation route
/// group, which already requires the per-plugin authorization
/// policy; patterns are relative to that group. The surface serves
/// the source register and the cosine search; the LLM-synthesized
/// answers deliberately have no endpoint (they flow through the
/// host workflows and the MCP tool surface of part 4), and no
/// write endpoints exist (the module template: industry modules
/// write through their services). Handlers project to plain DTOs,
/// so raw EF entities never cross the API boundary.
/// </summary>
public static class KnowledgeActivationApi
{
    /// <summary>
    /// Maps the plugin's read-only knowledge endpoints onto the
    /// host's /api/knowledgeactivation group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/knowledge/sources",
            async Task<IResult> (KnowledgeActivationDbContext database) =>
            {
                var sources = await database.KnowledgeSources
                    .OrderBy(source => source.SourceKey)
                    .ToListAsync();
                return Results.Ok(sources.Select(ToDto));
            });

        endpoints.MapGet(
            "/knowledge/sources/{sourceId:guid}",
            async Task<IResult> (KnowledgeActivationDbContext database, Guid sourceId) =>
            {
                var source = await database.KnowledgeSources
                    .FirstOrDefaultAsync(candidate => candidate.Id == sourceId);
                return source is null
                    ? Results.NotFound()
                    : Results.Ok(ToDto(source));
            });

        endpoints.MapGet(
            "/knowledge/search",
            async Task<IResult> (KnowledgeRetrievalService retrieval, string? query, int? maxResults) =>
            {
                if (string.IsNullOrWhiteSpace(query))
                {
                    return Results.BadRequest(new { error = "The query is required." });
                }

                var limit = maxResults ?? 5;
                if (limit < 1 || limit > KnowledgeRetrievalService.MaxResultLimit)
                {
                    return Results.BadRequest(new { error = $"The result limit must be between 1 and {KnowledgeRetrievalService.MaxResultLimit}." });
                }

                var hits = await retrieval.SearchAsync(query, limit);
                return Results.Ok(hits.Select(hit => new KnowledgeSearchHitDto(
                    hit.ChunkId,
                    hit.SourceId,
                    hit.SourceKey,
                    hit.Kind.ToString(),
                    hit.Ordinal,
                    hit.Level,
                    hit.CleanTitle,
                    hit.Citation,
                    hit.Content,
                    hit.Similarity)));
            });
    }

    private static KnowledgeSourceDto ToDto(KnowledgeSource source)
        => new(
            source.Id,
            source.SourceKey,
            source.Title,
            source.Kind.ToString(),
            source.Status.ToString(),
            source.Version,
            source.IngestedAt,
            source.ExternalRef);

    /// <summary>Knowledge source row served by GET /api/knowledgeactivation/knowledge/sources.</summary>
    public sealed record KnowledgeSourceDto(
        Guid Id,
        string SourceKey,
        string Title,
        string Kind,
        string Status,
        int Version,
        DateTime IngestedAt,
        Guid? ExternalRef);

    /// <summary>Retrieval hit served by GET /api/knowledgeactivation/knowledge/search.</summary>
    public sealed record KnowledgeSearchHitDto(
        Guid ChunkId,
        Guid SourceId,
        string SourceKey,
        string Kind,
        int Ordinal,
        int Level,
        string CleanTitle,
        string Citation,
        string Content,
        float Similarity);
}
