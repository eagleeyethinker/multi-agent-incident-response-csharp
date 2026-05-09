// Agents/RemediationAgents.cs
// HANDOFF PATTERN — three specialists, the orchestrator picks one.
//
// Each specialist has a different toolset. Note the WRITE tools are gated
// behind ApprovalGate before execution — the agent generates the plan,
// the human approves, then we execute.

using IncidentResponse.Plugins;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace IncidentResponse.Agents;

public static class DbRemediationAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new RemediationPlugin("db"), "db_ops");

        return new ChatCompletionAgent
        {
            Name = "DbRemediationAgent",
            Description = "Database-focused remediation specialist.",
            Instructions = """
                You are the Database remediation specialist.
                Given a root-cause hypothesis, propose a precise, minimal remediation plan.
                Use the `db_ops` plugin tools to inspect (read-only) before proposing writes.

                OUTPUT (markdown):
                  ### Remediation plan
                  1. <step 1>
                  2. <step 2>
                  Estimated risk: low|medium|high
                  Rollback procedure: <one sentence>

                DO NOT execute write operations. The orchestrator will gate that on
                human approval. Your job is to produce the plan.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
                Temperature = 0.1,
                MaxTokens = 700
            })
        };
    }
}

public static class NetworkRemediationAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new RemediationPlugin("network"), "net_ops");

        return new ChatCompletionAgent
        {
            Name = "NetworkRemediationAgent",
            Description = "Network and load-balancer remediation specialist.",
            Instructions = """
                You are the Network remediation specialist (load balancers, DNS, mesh).
                Use `net_ops` tools to inspect routes, health checks, and TLS state.
                Produce a minimal plan with explicit rollback steps. Do not execute writes.

                OUTPUT FORMAT: same as DbRemediationAgent.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
                Temperature = 0.1,
                MaxTokens = 700
            })
        };
    }
}

public static class AppRemediationAgentFactory
{
    public static ChatCompletionAgent Create(Kernel parentKernel)
    {
        var kernel = parentKernel.Clone();
        kernel.Plugins.AddFromObject(new RemediationPlugin("app"), "app_ops");

        return new ChatCompletionAgent
        {
            Name = "AppRemediationAgent",
            Description = "Application-tier remediation specialist (k8s pods, deployments).",
            Instructions = """
                You are the Application remediation specialist.
                Use `app_ops` tools (kubectl-like) to inspect pods, deployments, HPAs.
                Prefer minimal interventions: scale, restart, rollback before code changes.
                Produce a plan with rollback. Do not execute writes.

                OUTPUT FORMAT: same as DbRemediationAgent.
                """,
            Kernel = kernel,
            Arguments = new KernelArguments(new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto(),
                Temperature = 0.1,
                MaxTokens = 700
            })
        };
    }
}
