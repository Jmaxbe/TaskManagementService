namespace Tasks.Listener.Consumer;

/// <summary>
/// Shared Serilog output template that writes required enrichment fields.
/// </summary>
internal static class SerilogOutput
{
    /// <summary>
    /// Console and file output template.
    /// </summary>
    public const string Template =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] machine={MachineName} environment={EnvironmentName} application={Application} correlation={CorrelationId} request={RequestId} user={UserId} project={ProjectId} trace={TraceId} span={SpanId} {Message:lj}{NewLine}{Exception}";
}
