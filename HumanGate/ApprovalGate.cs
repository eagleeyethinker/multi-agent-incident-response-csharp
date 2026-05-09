// HumanGate/ApprovalGate.cs
//
// Human-in-the-loop gate. In production this would post a Slack message,
// open a PagerDuty incident note, or surface in your on-call console and
// wait for an actual human to click "Approve". Here we read from stdin.
//
// The point: the LLM never executes a side-effecting tool without an
// explicit, auditable human "yes" linked to the exact plan it generated.

namespace IncidentResponse.HumanGate;

public static class ApprovalGate
{
    public static Task<bool> RequestAsync(string plan, CancellationToken ct = default)
    {
        Console.WriteLine();
        Console.WriteLine("================ APPROVAL REQUIRED ================");
        Console.WriteLine(plan);
        Console.WriteLine("===================================================");
        Console.Write("Approve remediation? [y/N]: ");

        // In CI/automated runs, default to no.
        if (Console.IsInputRedirected) return Task.FromResult(false);

        var answer = Console.ReadLine()?.Trim().ToLowerInvariant();
        var approved = answer == "y" || answer == "yes";

        Console.WriteLine(approved ? "[gate] APPROVED" : "[gate] REJECTED");
        return Task.FromResult(approved);
    }
}
