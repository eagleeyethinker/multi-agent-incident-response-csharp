// Agents/CommsAgent.cs
// SEQUENTIAL PATTERN — final stage in the pipeline.
//
// After remediation has been applied (and verified), the comms agent
// drafts a status-page update for the customer. Tone-aware, no jargon.

using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class CommsAgentFactory
{
    public static ChatCompletionAgent Create(Kernel kernel) => new()
    {
        Name = "CommsAgent",
        Description = "Drafts customer-facing incident communications.",
        Instructions = """
            You are the Communications agent.
            Given the resolved incident summary, draft a status-page update.

            REQUIREMENTS:
              * Plain language. No internal acronyms (no "OOM", "5xx", "HPA"). Translate.
              * Three sections: WHAT HAPPENED · WHAT WE DID · WHAT'S NEXT.
              * No blame. No timelines you can't keep.
              * Under 120 words total.
              * End with a single line: "We're sorry for the disruption."
            """,
        Kernel = kernel.Clone(),
        Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
        {
            FunctionChoiceBehavior = FunctionChoiceBehavior.None(),
            Temperature = 0.4,
            MaxTokens = 400
        })
    };
}
