// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UdpForwarder.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The UDP forwarder class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder;

/// <summary>
/// The UDP forwarder class.
/// </summary>
internal sealed class UdpForwarder
{
    /// <summary>
    /// The UDP forwarder configuration.
    /// </summary>
    private readonly UdpForwarderConfiguration udpForwarderConfiguration;

    /// <summary>
    /// The logger.
    /// </summary>
    private readonly ILogger logger;

    /// <summary>
    /// The UDP connection retry policy.
    /// </summary>
    private static readonly AsyncRetryPolicy RetryPolicy = Policy
              .Handle<Exception>()
              .WaitAndRetryForeverAsync(
                sleepDurationProvider: retryAttempt =>
                {
                    if (retryAttempt < 5)
                    {
                        var timeToWait = TimeSpan.FromSeconds(Math.Pow(2, retryAttempt));
                        Log.Logger.Error("Waiting {Seconds} seconds, request failed", timeToWait.TotalSeconds);
                        return timeToWait;
                    }
                    else
                    {
                        var timeToWait = TimeSpan.FromSeconds(10);
                        Log.Logger.Error("Waiting {Seconds} seconds, request failed", timeToWait.TotalSeconds);
                        return timeToWait;
                    }
                },
                onRetry: (ex, _) =>
                {
                    Log.Logger.Error(ex, "An error occured: {Message}", ex.Message);
                });

    /// <summary>
    /// The cancellation token source.
    /// </summary>
    private CancellationTokenSource cancellationTokenSource = new();

    /// <summary>
    /// The listening UDP client.
    /// </summary>
    private UdpClient? listenClient;

    /// <summary>
    /// The forwarding UDP client.
    /// </summary>
    private UdpClient? forwardClient;

    /// <summary>
    /// Initializes a new instance of the <see cref="UdpForwarder"/> class.
    /// </summary>
    /// <param name="udpForwarderConfiguration">The UDP forwarder configuration.</param>
    /// <param name="logger">The logger.</param>
    public UdpForwarder(UdpForwarderConfiguration udpForwarderConfiguration, ILogger logger)
    {
        this.udpForwarderConfiguration = udpForwarderConfiguration;
        this.logger = logger;
    }

    /// <summary>
    /// Starts the UDP forwarding. The task runs until the given token is cancelled or
    /// <see cref="StopForwarding"/> is called.
    /// </summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task StartForwarding(CancellationToken cancellationToken)
    {
        this.cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var stoppingToken = this.cancellationTokenSource.Token;
        this.logger.Information("Starting UDP forwarding.");

        try
        {
            var forwardEndpoint = this.udpForwarderConfiguration.ForwardEndpoint
                ?? throw new ConfigurationException("The forward host is invalid.");

            while (!stoppingToken.IsCancellationRequested)
            {
                // Check if the clients are connected.
                while (this.listenClient is null || this.forwardClient is null)
                {
                    // Clients are not yet connected, try to reconnect with Polly.
                    await RetryPolicy.ExecuteAsync(_ => this.Reconnect(), stoppingToken);
                }

                // Get data in receive task.
                var receiveTask = this.listenClient.ReceiveAsync();

                // Wait for data, for the idle timeout or for the service to stop.
                var timeoutTask = Task.Delay(this.udpForwarderConfiguration.Timeout, stoppingToken);
                var completedTask = await Task.WhenAny(receiveTask, timeoutTask);

                if (completedTask == receiveTask)
                {
                    // Data was received.
                    var receivedResult = await receiveTask;
                    var receivedData = receivedResult.Buffer;

                    // Forward data.
                    await this.forwardClient.SendAsync(receivedData, receivedData.Length, forwardEndpoint);

                    this.logger.Information("Forwarded {Bytes} bytes", receivedData.Length);
                }
                else
                {
                    // The service is stopping, leave the loop.
                    stoppingToken.ThrowIfCancellationRequested();

                    // The receive task is abandoned now and faults as soon as the client is disposed,
                    // observe it so that it does not end up as an unobserved task exception.
                    _ = receiveTask.ContinueWith(static task => task.Exception, TaskContinuationOptions.OnlyOnFaulted);

                    // Timeout reached, reconnect.
                    this.logger.Information("Reached the timeout of {Timeout}, reconnecting now", this.udpForwarderConfiguration.Timeout);
                    await this.Reconnect();
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The service is stopping, that is not an error.
        }
        catch (Exception ex)
        {
            this.logger.Error(ex, "The UDP forwarding stopped unexpectedly: {Message}", ex.Message);
        }
        finally
        {
            // Close connections.
            await this.CloseConnections();
            this.logger.Information("Stopped UDP forwarding.");
        }
    }

    /// <summary>
    /// Stops the UDP forwarding.
    /// </summary>
    public void StopForwarding()
    {
        this.cancellationTokenSource.Cancel();
    }

    /// <summary>
    /// Reconnects the UDP clients.
    /// </summary>
    private async Task Reconnect()
    {
        await this.CloseConnections();
        this.Connect();
    }

    /// <summary>
    /// Closes the UDP connections.
    /// </summary>
    private async Task CloseConnections()
    {
        // Dispose the listen client.
        this.listenClient?.Close();
        this.listenClient?.Dispose();
        this.listenClient = null;

        // Dispose the forward client.
        this.forwardClient?.Close();
        this.forwardClient?.Dispose();
        this.forwardClient = null;

        // Wait for closed connections.
        await Task.Delay(100);
    }

    /// <summary>
    /// Connects the UDP clients.
    /// </summary>
    private void Connect()
    {
        this.listenClient = new UdpClient(this.udpForwarderConfiguration.ListenPort);
        this.forwardClient = new UdpClient();

        this.logger.Information("Clients connected, forwarding from {ListenPort} to {ForwardEndpoint}",
            this.udpForwarderConfiguration.ListenPort,
            this.udpForwarderConfiguration.ForwardEndpoint);
    }
}
