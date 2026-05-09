// Plugins/RemediationPlugin.cs
//
// Mock remediation tools. Note the discipline:
//   * INSPECT methods are read-only and the agent may call them freely.
//   * APPLY methods are NOT exposed as KernelFunctions — they're regular methods
//     that the orchestrator calls AFTER the human approval gate.
//
// This is the single most important security pattern in agentic systems:
// keep destructive capability off the LLM's tool surface until a human says go.

using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace IncidentResponse.Plugins;

public sealed class RemediationPlugin(string domain)
{
    private readonly string _domain = domain;

    // -------------------- INSPECT (agent-callable) ----------------------

    [KernelFunction("describe_resource")]
    [Description("Describe the current state of a named resource (read-only).")]
    public string DescribeResource(
        [Description("Resource name, e.g. 'deployment/api-gateway'")] string name)
    {
        return _domain switch
        {
            "db" => $"[db inspect {name}] connections=200/200 active_queries=183 slow=47 blocked=12",
            "network" => $"[net inspect {name}] healthy_targets=4/8 5xx_rate=12% tls=ok",
            "app" => $"[k8s describe {name}] replicas=3/4 ready, restarts=8, OOMKilled=2 in last 10m",
            _ => $"[inspect {name}] (no domain handler)"
        };
    }

    [KernelFunction("list_recent_changes")]
    [Description("List recent deployments / migrations / config changes for a system (read-only).")]
    public string ListRecentChanges(
        [Description("System name")] string system,
        [Description("Lookback hours (max 24)")] int lookbackHours = 6)
    {
        return $$"""
            [changes for {{system}} last {{lookbackHours}}h]
            2026-05-03T11:08Z  schema migration: add column orders.shipping_eta (no index)
            2026-05-03T09:30Z  deploy: api-gateway v2026.05.03-a (config: pool_size 150 -> 200)
            """;
    }

    // -------------------- APPLY (orchestrator-only, NOT a KernelFunction) ----

    /// <summary>
    /// Applies an approved remediation plan. Called by the orchestrator AFTER
    /// the human approval gate, never directly by an agent.
    /// </summary>
    public Task<string> ApplyAsync(string approvedPlan, CancellationToken ct = default)
    {
        // In production: parse the plan and dispatch to kubectl / pg / aws-cli etc.
        // For demo: pretend we did it.
        return Task.FromResult($"[applied] {_domain} remediation completed at {DateTime.UtcNow:O}");
    }
}
