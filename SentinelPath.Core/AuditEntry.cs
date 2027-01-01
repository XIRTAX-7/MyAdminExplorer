namespace SentinelPath.Core;

public sealed record AuditEntry(DateTimeOffset Timestamp, string Actor, string Action, string Target);
