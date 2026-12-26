using ERP.Plugin.KnowledgeActivation.Chunking;
using Xunit;

namespace ERP.Plugin.KnowledgeActivation.Tests;

/// <summary>
/// Tests for the structure-aware document chunker (TDS v3.0 section
/// 9.3, milestone M24 part 2): the domain wrapper over
/// MarkdownStructureChunker must project the document structure
/// (markdown headings, legal sections) deterministically and
/// preserve the chunker's outline for the structural chunk links.
/// </summary>
public class KnowledgeDocumentChunkerTests
{
    private const string ContractDocument = """
        # Supply Agreement ACME

        The supplier delivers the goods described in this agreement.

        ## 1. Scope

        The agreement covers the widget product line.

        ## 2. Liability

        The supplier is liable for defects up to the purchase price.
        """;

    [Fact]
    public async Task ChunkAsync_ProjectsMarkdownHeadingsWithLevelsAndOrder()
    {
        // Arrange
        var chunker = new KnowledgeDocumentChunker();

        // Act
        var plans = await chunker.ChunkAsync(ContractDocument, "legal.contract:acme");

        // Assert: every heading becomes one chunk, in document order, with
        // its outline level and cleaned title.
        Assert.True(plans.Count >= 3, $"expected at least 3 chunks, got {plans.Count}");
        Assert.Equal(0, plans[0].Ordinal);
        var title = Assert.Single(plans, plan =>
            plan.Level == 1 && (plan.CleanTitle ?? string.Empty).Contains("Supply Agreement ACME"));
        Assert.Contains("Supply Agreement ACME", title.CleanTitle ?? string.Empty);

        var scope = plans.Single(plan => (plan.CleanTitle ?? string.Empty).Contains("Scope"));
        Assert.True(scope.Level >= 2, "the section heading sits under the title heading");
        Assert.True(scope.Ordinal > 0, "the section chunk follows the title chunk in document order");
    }

    [Fact]
    public async Task ChunkAsync_ParentNodeIdsCarryTheOutline()
    {
        // Arrange
        var chunker = new KnowledgeDocumentChunker();

        // Act
        var plans = await chunker.ChunkAsync(ContractDocument, "legal.contract:acme");

        // Assert: at least one section sits under the title chunk, and the
        // plan records the chunker's parent node id (the structural edge
        // source of the ingest service).
        var nodeIds = plans.Select(plan => plan.NodeId).ToHashSet();
        Assert.Equal(plans.Count, nodeIds.Count);
        Assert.Contains(plans, plan => plan.ParentNodeId is not null && nodeIds.Contains(plan.ParentNodeId.Value));
    }

    [Fact]
    public async Task ChunkAsync_RecognizesLegalSectionGrammar()
    {
        // Arrange
        var chunker = new KnowledgeDocumentChunker();
        var legalDocument = """
            Supply Agreement

            § 5 Liability

            The supplier is liable for defects up to the purchase price.
            """;

        // Act
        var plans = await chunker.ChunkAsync(legalDocument, "legal.contract:acme-liability");

        // Assert: the legal section rule (priority 20 of the default
        // rules) recognizes the paragraph character grammar.
        Assert.Contains(plans, plan =>
            (plan.RawTitle ?? string.Empty).Contains("Liability")
            || (plan.CleanTitle ?? string.Empty).Contains("Liability"));
    }

    [Fact]
    public async Task ChunkAsync_IsDeterministicForTheSameDocument()
    {
        // Arrange
        var chunker = new KnowledgeDocumentChunker();

        // Act
        var first = await chunker.ChunkAsync(ContractDocument, "legal.contract:acme");
        var second = await chunker.ChunkAsync(ContractDocument, "legal.contract:acme");

        // Assert: same document, same projection (ordinal, level, titles,
        // content), so the ingest pipeline stays reproducible.
        Assert.Equal(first.Count, second.Count);
        for (var i = 0; i < first.Count; i++)
        {
            Assert.Equal(first[i].Ordinal, second[i].Ordinal);
            Assert.Equal(first[i].Level, second[i].Level);
            Assert.Equal(first[i].RawTitle, second[i].RawTitle);
            Assert.Equal(first[i].CleanTitle, second[i].CleanTitle);
            Assert.Equal(first[i].Content, second[i].Content);
        }
    }

    [Fact]
    public async Task ChunkAsync_RefusesBlankContentAndKey()
    {
        // Arrange
        var chunker = new KnowledgeDocumentChunker();

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(
            () => chunker.ChunkAsync("   ", "legal.contract:acme"));
        await Assert.ThrowsAsync<ArgumentException>(
            () => chunker.ChunkAsync(ContractDocument, "  "));
    }
}
