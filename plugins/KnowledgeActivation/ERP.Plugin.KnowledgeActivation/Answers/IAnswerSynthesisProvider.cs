namespace ERP.Plugin.KnowledgeActivation.Answers;

/// <summary>
/// The answer synthesis request (TDS v3.0 section 9.3, milestone
/// M24 part 3): the question, the retrieved context chunks in
/// context order, and their citation labels. The synthesis
/// provider turns it into one answer text; the answer service
/// carries the citations alongside.
/// </summary>
/// <param name="Question">The question asked.</param>
/// <param name="ContextChunks">The retrieved context chunk texts, in context order.</param>
/// <param name="Citations">The citation labels of the context chunks, in the same order.</param>
public sealed record KnowledgeAnswerRequest(
    string Question,
    IReadOnlyList<string> ContextChunks,
    IReadOnlyList<string> Citations);

/// <summary>
/// The answer synthesis provider of the Knowledge Activation module
/// (TDS v3.0 section 9.3, milestone M24 part 3): the abstraction
/// the host implements with the Mistral or local OpenAI-compatible
/// runtimes (EU data residency, part 4); the plugin's deterministic
/// extractive provider is the standalone default. Synthesis sees
/// only retrieved context and citations, never the database, so the
/// cited-answer contract holds for every implementation.
/// </summary>
public interface IAnswerSynthesisProvider
{
    /// <summary>
    /// Synthesizes one answer from the retrieved context.
    /// </summary>
    /// <param name="request">The question with its retrieved context and citations.</param>
    /// <exception cref="ArgumentException">The question is blank.</exception>
    /// <exception cref="InvalidOperationException">The request carries no context chunks.</exception>
    Task<string> SynthesizeAsync(KnowledgeAnswerRequest request, CancellationToken cancellationToken = default);
}
