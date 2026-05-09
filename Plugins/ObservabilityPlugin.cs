// Plugins/ObservabilityPlugin.cs
//
// Mock observability tools — in production, replace these with real clients for
// Loki, Prometheus, OpenTelemetry, and your vector store of choice.
//
// IMPORTANT: every method here is READ-ONLY. The agents that use this plugin
// (LogAgent, MetricsAgent, KbSearchAgent) must never mutate production state.

using System.ComponentModel;
using Microsoft.SemanticKernel;

namespace IncidentResponse.Plugins;

public sealed class ObservabilityPlugin
{
    [KernelFunction("query_logs")]
    [Description("Query application logs for a system and time window. Returns matching log lines.")]
    public string QueryLogs(
        [Description("Target system, e.g. 'postgres-primary' or 'api-gateway'")] string system,
        [Description("Filter expression, e.g. 'level=error AND message=~timeout'")] string filter,
        [Description("Lookback window in minutes (max 60)")] int lookbackMinutes = 30)
    {
        // Mock data — swap for real Loki/CloudWatch query in production.
        return $$"""
            [logs for system={{system}} filter='{{filter}}' last={{lookbackMinutes}}m]
            2026-05-03T13:42:01Z ERROR pg_connection_pool exhausted (max=200, in_use=200)
            2026-05-03T13:42:08Z WARN  query_planner: seq scan on orders (rows=24M)
            2026-05-03T13:42:15Z ERROR statement timeout after 30000ms
            2026-05-03T13:42:22Z ERROR pg_connection_pool exhausted (max=200, in_use=200)
            ... (47 more matching lines)
            """;
    }

    [KernelFunction("get_metrics")]
    [Description("Fetch CPU, memory, error rate, and latency metrics for a system.")]
    public string GetMetrics(
        [Description("Target system")] string system,
        [Description("Lookback window in minutes (max 60)")] int lookbackMinutes = 30)
    {
        return $$"""
            [metrics for system={{system}} last={{lookbackMinutes}}m vs prior hour]
            cpu_pct        : 94 (prev 38) -- ANOMALY
            mem_pct        : 71 (prev 64)
            req_rate       : 1240/s (prev 1180/s)
            err_rate       : 8.4% (prev 0.2%) -- ANOMALY
            p95_latency_ms : 4820 (prev 180) -- ANOMALY
            """;
    }

    [KernelFunction("search_kb")]
    [Description("Semantic search over runbooks and historical incidents.")]
    public string SearchKb(
        [Description("Natural-language query")] string query,
        [Description("Max results")] int topK = 5)
    {
        // Mock — swap for vector search in production.
        return $$"""
            [kb search for: "{{query}}" top={{topK}}]
            RUNBOOK: pg-connection-pool-exhaustion.md
              - Check for long-running transactions: SELECT * FROM pg_stat_activity ...
              - If pool sized correctly, look for missing indexes on hot tables.
            INC-2148 (2026-04-12, resolved 23min):
              symptom: cpu spike + connection pool exhaustion on postgres-primary
              root_cause: missing index on orders.customer_id after schema migration
              fix: CREATE INDEX CONCURRENTLY idx_orders_customer_id ON orders(customer_id);
            INC-2071 (2026-03-28, resolved 41min):
              symptom: similar — connection pool exhaustion
              root_cause: runaway BI query from analytics replica fail-over
              fix: cancel offending pid, add query timeout to BI role
            """;
    }
}
