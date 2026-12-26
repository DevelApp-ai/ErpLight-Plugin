namespace ERP.Plugin.KnowledgeActivation.Answers;

/// <summary>
/// The deterministic answer synthesis provider (TDS v3.0 section
/// 9.3, milestone M24 part 3): the extractive standalone default.
/// No LLM, no randomness, no network: the answer is the top context
/// chunk verbatim, which keeps the module and its pipeline fully
/// deterministic in CI and on machines without a model runtime.
/// The host (part 4) registers the Mistral or local
/// OpenAI-compatible provider over this default, and the answer
/// service composes the citations identically either way.
/// </summary>
public sealed class DeterministicAnswerSynthesisProvider : IAnswerSynthesisProvider
{
    /// <summary>
    /// Extracts the answer from the top context chunk verbatim.
    /// </summary>
    /// <param name="request">The question with its retrieved context and citations.</param>
    /// <exception cref="ArgumentException">The question is blank.</exception>
    /// <exception cref="InvalidOperationException">The request carries no context chunks.</exception>
    public Task<string> SynthesizeAsync(KnowledgeAnswerRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Question))
        {
            throw new ArgumentException("The question is required.", nameof(request));
        }

        if (request.ContextChunks.Count == 0)
        {
            throw new InvalidOperationException("The answer request carries no context chunks.");
        }

        return Task.FromResult(request.ContextChunks[0].Trim());
    }
}
