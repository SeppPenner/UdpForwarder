// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UdpForwarderService.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The UDP forwarder service.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder;

/// <seealso cref="BackgroundService"/>
/// <inheritdoc cref="BackgroundService"/>
/// <summary>
/// The UDP forwarder service.
/// </summary>
internal sealed class UdpForwarderService : BackgroundService
{
    /// <summary>
    /// The stopwatch for the application lifetime.
    /// </summary>
    private readonly Stopwatch uptimeStopWatch = Stopwatch.StartNew();

    /// <summary>
    /// Gets or sets the last heartbeat timestamp.
    /// </summary>
    private DateTimeOffset LastHeartbeatAt { get; set; }

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    private ILogger Logger { get; set; } = Log.Logger;

    /// <summary>
    /// Gets or sets the service configuration.
    /// </summary>
    private UdpForwarderConfiguration ServiceConfiguration { get; set; }

    /// <summary>
    /// The UDP forwarder.
    /// </summary>
    private readonly UdpForwarder udpForwarder;

    /// <summary>
    /// Initializes a new instance of the <see cref="UdpForwarderService"/> class.
    /// </summary>
    /// <param name="configuration">The UDP forwarder configuration.</param>
    public UdpForwarderService(UdpForwarderConfiguration configuration)
    {
        // Load the configuration.
        this.ServiceConfiguration = configuration;

        // Create the logger.
        this.Logger = LoggerConfig.GetLoggerConfiguration(nameof(UdpForwarderService))
            .WriteTo.Sink((ILogEventSink)Log.Logger)
            .CreateLogger();

        // Create the UDP forwarder.
        this.udpForwarder = new UdpForwarder(configuration, this.Logger);
    }

    /// <inheritdoc cref="BackgroundService"/>
    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        this.Logger.Information("Starting UDP forwarder service");
        await base.StartAsync(cancellationToken);
    }

    /// <inheritdoc cref="BackgroundService"/>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        this.Logger.Information("Stopping UDP forwarder service");
        this.udpForwarder.StopForwarding();
        await base.StopAsync(cancellationToken);
    }

    /// <inheritdoc cref="BackgroundService"/>
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        this.Logger.Information("Executing UDP forwarder service");

        // Start the forwarding. The task runs until the service stops, the token of ExecuteAsync is
        // the one that is cancelled on shutdown.
        var forwardingTask = this.udpForwarder.StartForwarding(cancellationToken);

        while (!cancellationToken.IsCancellationRequested)
        {
            // Run the heartbeat and log some memory information.
            this.LogHeartbeat();

            try
            {
                await Task.Delay(this.ServiceConfiguration.ServiceDelayInMilliSeconds, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The service is stopping, that is not an error.
                break;
            }
        }

        // Wait for the forwarding to shut down as well.
        await forwardingTask;
    }

    /// <summary>
    /// Logs the heartbeat if the heartbeat interval has elapsed since the last one.
    /// </summary>
    private void LogHeartbeat()
    {
        var now = DateTimeOffset.UtcNow;
        var heartbeatInterval = TimeSpan.FromMilliseconds(this.ServiceConfiguration.HeartbeatIntervalInMilliSeconds);

        if (now - this.LastHeartbeatAt < heartbeatInterval)
        {
            return;
        }

        this.LastHeartbeatAt = now;
        this.LogMemoryInformation();
    }

    /// <summary>
    /// Logs the memory information.
    /// </summary>
    private void LogMemoryInformation()
    {
        var totalMemory = GC.GetTotalMemory(false);
        var memoryInfo = GC.GetGCMemoryInfo();
        var totalMemoryFormatted = SystemGlobals.GetValueWithUnitByteSize(totalMemory);
        var heapSizeFormatted = SystemGlobals.GetValueWithUnitByteSize(memoryInfo.HeapSizeBytes);
        var memoryLoadFormatted = SystemGlobals.GetValueWithUnitByteSize(memoryInfo.MemoryLoadBytes);
        this.Logger.Information(
            "Heartbeat for service {ServiceName}: Total {Total}, heap size: {HeapSize}, memory load: {MemoryLoad}, uptime {Uptime}",
            Program.ServiceName, totalMemoryFormatted, heapSizeFormatted, memoryLoadFormatted, this.uptimeStopWatch.Elapsed);
    }
}
