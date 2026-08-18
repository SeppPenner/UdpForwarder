// --------------------------------------------------------------------------------------------------------------------
// <copyright file="TestDataProvider.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that provides the test data used by all test classes.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class that provides the test data used by all test classes.
/// </summary>
internal static class TestDataProvider
{
    /// <summary>
    /// The host every test forwards to.
    /// </summary>
    public const string ForwardHost = "127.0.0.1";

    /// <summary>
    /// Gets a valid configuration for the given ports.
    /// </summary>
    /// <param name="listenPort">The listen port.</param>
    /// <param name="forwardPort">The forward port.</param>
    /// <param name="timeoutSeconds">The idle timeout in seconds.</param>
    /// <returns>A new <see cref="UdpForwarderConfiguration"/>.</returns>
    public static UdpForwarderConfiguration GetConfiguration(int listenPort, int forwardPort, int timeoutSeconds = 30)
    {
        return new UdpForwarderConfiguration
        {
            ListenPort = listenPort,
            ForwardPort = forwardPort,
            ForwardHost = ForwardHost,
            TimeoutSeconds = timeoutSeconds,
            ServiceDelayInMilliSeconds = 1000,
            HeartbeatIntervalInMilliSeconds = 1000
        };
    }

    /// <summary>
    /// Gets a logger without any sink, so that a test run stays readable.
    /// </summary>
    /// <returns>A new <see cref="ILogger"/>.</returns>
    public static ILogger GetSilentLogger()
    {
        return new LoggerConfiguration().CreateLogger();
    }

    /// <summary>
    /// Gets a free UDP port of the loopback interface.
    /// </summary>
    /// <returns>The port as <see cref="int"/>.</returns>
    public static int GetFreeUdpPort()
    {
        using var client = new UdpClient(0, AddressFamily.InterNetwork);
        return GetLocalPort(client);
    }

    /// <summary>
    /// Gets the local port the given client is bound to.
    /// </summary>
    /// <param name="client">The client.</param>
    /// <returns>The port as <see cref="int"/>.</returns>
    public static int GetLocalPort(UdpClient client)
    {
        return ((IPEndPoint)client.Client.LocalEndPoint!).Port;
    }
}
