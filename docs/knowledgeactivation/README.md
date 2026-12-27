# Knowledge Activation plugin (ERP.Plugin.KnowledgeActivation)

The Knowledge Activation module for ErpLight: the Legaldesk GraphRAG
substrate productized inside the ErpLight PostgreSQL (TDS v3.0
sections 6.9 and 9.3, milestone M24). Contracts come first: a
contract source anchors to the host's LegalContract register
(milestone M16) through a logical Guid reference, never an FK across
schemas, so the host stays the source of truth. Versioned ingestion
keeps the corpus current (supersede and deletion sync), retrieval
cites at clause level, and an answer is only ever synthesized from
the cited retrieval (TDS 9.3.4 answer-integrity rule: no grounded
sources, no citations, no synthesized answer).

This is a substrate module, not an industry module: it does not
follow the M19 industry module template, it carries the RAG substrate
of TDS v3.0 section 9 instead, and the industry modules consume it.

- Module id: `KnowledgeActivation`, class
  `ERP.Plugin.KnowledgeActivation.KnowledgeActivationModule`.
- Services (all registered in `ConfigureServices`):
  - `KnowledgeIngestService`: the versioned ingestion pipeline over
    the structure-aware `KnowledgeDocumentChunker`
    (MarkdownStructureChunker, org decision #70) and an
    `IEmbeddingProvider`; re-ingest supersedes the previous version's
    chunks and the deletion sync marks removed sources
    `KnowledgeSourceStatus.Deleted`, so retrieval never cites a dead
    document. Each run records an `IngestRun` row for traceability.
  - `KnowledgeRetrievalService`: cosine retrieval over the current
    corpus with the one-hop chunk link traversal, so the clause's
    outline neighbours join the context as graph-joined supporting
    chunks.
  - `CitationAssembler`: numbers and deduplicates the citations by
    label; a citation names the clause (for example
    "Supply Agreement ACME, 3. Termination"), never the bare
    document, and a blank label falls back to the source title and
    section position.
  - `KnowledgeAnswerService` with `IAnswerSynthesisProvider`: the
    cited-answer flow. The standalone default is the deterministic
    `DeterministicAnswerSynthesisProvider` (the top retrieved clause
    verbatim, no LLM, deterministic everywhere); in the wired host
    the synthesis overlay of milestone M24 part 4 replaces it with
    the host-owned Mistral or local OpenAI-compatible provider, so
    the plugin never carries an API key.
- Persistence: PostgreSQL schema `knowledgeactivation` (org-standard
  DB, milestone M8 pattern), created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass). Model: `KnowledgeSource`
  (unique SourceKey, Kind, logical ExternalRef to the host's legal
  register, SHA-256 ContentHash, Version, status), `KnowledgeChunk`
  (structure-aware chunk with the embedding vector, heading path and
  clause position), the clause-level `ChunkLink` (typed by
  `ChunkLinkKind`, the graph context of the one-hop traversal) and
  `IngestRun`. Cross-plugin references are logical Guids, never FKs
  across schemas.
- JSON Schema: `KnowledgeActivationSchemaProvider`
  (`ISchemaProvider`) serves a draft 2020-12 document generated from
  the plugin's EF Core model, so data-entry forms and the layered
  validation chain (M15) see the same shapes as the database.
- Endpoints: read-only knowledge endpoints under
  `/api/knowledgeactivation` (contributed through
  `IEndpointContributor`, mapped by the host behind the
  `Plugin-KnowledgeActivation` authorization policy): the source
  register and the cosine search. The LLM-synthesized answers
  deliberately have no endpoint here: they flow through the host's
  Elsa workflow and the MCP tool surface of milestone M24 part 4
  (per-user permission check, strict draft 2020-12 input
  re-validation, HITL risk tier gate), and no write endpoints exist.
- The exit-criterion demo runs in
  `ContractQuestionDemoTests`: a contract question ("What is the
  notice period?") over an ingested supply agreement is answered
  grounded, from the termination clause, with the clause citation.

The host side of the milestone (the synthesis overlay, the knowledge
answer workflow on Elsa, the AI tool surface and the AI register
transparency entry) is documented in the host repository's
[docs/M24-Knowledge-Activation.md]
(https://github.com/DevelApp-ai/ErpLight/blob/main/docs/M24-Knowledge-Activation.md).
