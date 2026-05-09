// Orchestration/IncidentOrchestrator.cs
//
// MAGNETIC / ORCHESTRATOR-WORKER PATTERN — top-level coordinator.
// Also exhibits HIERARCHICAL pattern: this orchestrator owns sub-orchestrations
// (concurrent fan-out + group chat) and only exposes summarized results.
//
// End-to-end pipeline:
//   1. SEQUENTIAL    : TriageAgent classifies the alert.
//   2. CONCURRENT    : LogAgent ‖ MetricsAgent ‖ KbSearchAgent investigate in parallel.
//   3. GROUP CHAT    : DiagnosticAgent ⇌ KnowledgeAgent debate, LeadAgent decides.
//   4. HANDOFF       : Route to DB / Network / App remediation specialist.
//   5. HUMAN GATE    : Block on human approval before any write tool fires.
//   6. SEQUENTIAL    : CommsAgent drafts status-page update.

using IncidentResponse.Agents;
using IncidentResponse.HumanGate;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Orchestration;
using Microsoft.SemanticKernel.Agents.Orchestration.Concurrent;
using Microsoft.SemanticKernel.Agents.Orchestration.GroupChat;
using Microsoft.SemanticKernel.Agents.Runtime.InProcess;
using Microsoft.SemanticKernel.ChatCompletion;
using System.Text.Json;

namespace IncidentResponse.Orchestration;

public sealed class IncidentOrchestrator(Kernel kernel)
{
    private static readonly TimeSpan StageTimeout = TimeSpan.FromSeconds(120);

    public async Task<string> HandleIncidentAsync(string alertJson, CancellationToken ct = default)
    {
        await using var runtime = new InProcessRuntime();
        await runtime.StartAsync(ct);

        try
        {
            // ---------------------------------------------------------------
            // STAGE 1 — SEQUENTIAL: Triage
            // ---------------------------------------------------------------
            Banner("STAGE 1 · TRIAGE  (sequential)");
            var triageJson = await InvokeSingleAgentAsync(
                TriageAgentFactory.Create(kernel),
                $"Alert payload:\n{alertJson}",
                ct);
            Console.WriteLine(triageJson);

            using var triage = JsonDocument.Parse(triageJson);

            // ---------------------------------------------------------------
            // STAGE 2 — CONCURRENT: parallel investigation fan-out
            // ---------------------------------------------------------------
            Banner("STAGE 2 · INVESTIGATE  (concurrent fan-out)");
            var concurrent = new ConcurrentOrchestration(
                LogAgentFactory.Create(kernel),
                MetricsAgentFactory.Create(kernel),
                KbSearchAgentFactory.Create(kernel))
            {
                ResponseCallback = LogAgentMessage
            };

            var concurrentResult = await concurrent.InvokeAsync(triageJson, runtime, ct);
            string[] findings = await concurrentResult.GetValueAsync(StageTimeout, ct);

            var combinedFindings = string.Join("\n\n---\n\n", findings);
            Console.WriteLine(combinedFindings);

            // ---------------------------------------------------------------
            // STAGE 3 — GROUP CHAT: root-cause debate
            // ---------------------------------------------------------------
            Banner("STAGE 3 · DEBATE  (group chat)");
            var debate = new GroupChatOrchestration(
                new RoundRobinGroupChatManager { MaximumInvocationCount = 5 },
                DiagnosticAgentFactory.Create(kernel),
                KnowledgeAgentFactory.Create(kernel),
                LeadAgentFactory.Create(kernel))
            {
                ResponseCallback = LogAgentMessage
            };

            var debateInput =
                $"Triage: {triageJson}\n\nInvestigation findings:\n{combinedFindings}";
            var debateResult = await debate.InvokeAsync(debateInput, runtime, ct);
            var hypothesisJson = await debateResult.GetValueAsync(StageTimeout, ct);

            using var hypothesis = JsonDocument.Parse(hypothesisJson);
            var remediationClass = hypothesis.RootElement
                .GetProperty("remediation_class").GetString()!;

            // ---------------------------------------------------------------
            // STAGE 4 — HANDOFF: pick remediation specialist
            // ---------------------------------------------------------------
            Banner($"STAGE 4 · REMEDIATION PLAN  (handoff → {remediationClass})");
            ChatCompletionAgent specialist = remediationClass switch
            {
                "db"      => DbRemediationAgentFactory.Create(kernel),
                "network" => NetworkRemediationAgentFactory.Create(kernel),
                "app"     => AppRemediationAgentFactory.Create(kernel),
                _         => throw new InvalidOperationException(
                                 $"Unknown remediation_class '{remediationClass}'")
            };

            var plan = await InvokeSingleAgentAsync(specialist, hypothesisJson, ct);
            Console.WriteLine(plan);

            // ---------------------------------------------------------------
            // STAGE 5 — HUMAN GATE
            // ---------------------------------------------------------------
            Banner("STAGE 5 · HUMAN APPROVAL");
            if (!await ApprovalGate.RequestAsync(plan, ct))
            {
                return "Remediation plan REJECTED by SRE. Incident escalated to on-call.";
            }

            // (In production: execute the approved plan via a separate agent that
            //  has WRITE access to the relevant tools, then verify with a fresh
            //  metrics check. Omitted here for brevity.)
            Console.WriteLine("[approved] Executing remediation... (mock)");
            await Task.Delay(500, ct);
            Console.WriteLine("[ok] Remediation applied. Metrics returning to baseline.");

            // ---------------------------------------------------------------
            // STAGE 6 — SEQUENTIAL: customer comms
            // ---------------------------------------------------------------
            Banner("STAGE 6 · COMMUNICATIONS  (sequential)");
            var commsInput =
                $"Resolved incident summary:\n" +
                $"  Hypothesis: {hypothesisJson}\n" +
                $"  Plan:       {plan}\n" +
                $"  Status:     applied successfully";
            var statusUpdate = await InvokeSingleAgentAsync(
                CommsAgentFactory.Create(kernel), commsInput, ct);
            Console.WriteLine(statusUpdate);

            return statusUpdate;
        }
        finally
        {
            await runtime.RunUntilIdleAsync();
        }
    }

    // ---- helpers --------------------------------------------------------

    private static async Task<string> InvokeSingleAgentAsync(
        ChatCompletionAgent agent, string input, CancellationToken ct)
    {
        var thread = new ChatHistoryAgentThread();
        var sb = new System.Text.StringBuilder();
        await foreach (var item in agent.InvokeAsync(input, thread, cancellationToken: ct))
        {
            sb.Append(item.Message.Content);
        }
        return sb.ToString().Trim();
    }

    private static ValueTask LogAgentMessage(ChatMessageContent msg)
    {
        Console.WriteLine($"  [{msg.AuthorName ?? "agent"}] {Truncate(msg.Content, 220)}");
        return ValueTask.CompletedTask;
    }

    private static string Truncate(string? s, int n)
        => string.IsNullOrEmpty(s) ? "" : s.Length <= n ? s : s[..n] + "…";

    private static void Banner(string text)
    {
        Console.WriteLine();
        Console.WriteLine("------------------------------------------------------------");
        Console.WriteLine($">> {text}");
        Console.WriteLine("------------------------------------------------------------");
    }
}
