// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ForwardingTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="UdpForwarder" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class to test the <see cref="UdpForwarder"/> class. Every test binds its sockets on the loopback
/// interface with a free port, so the tests need no reachable network and no fixture outside the
/// repository.
/// </summary>
[TestClass]
public class ForwardingTests
{
    /// <summary>
    /// The payload every test forwards.
    /// </summary>
    private static readonly byte[] Payload = Encoding.UTF8.GetBytes("test datagram");

    /// <summary>
    /// Checks whether a datagram that arrives at the listen port is forwarded to the forward endpoint.
    /// </summary>
    [TestMethod]
    public async Task ADatagramIsForwardedToTheForwardEndpoint()
    {
        using var target = new UdpClient(0, AddressFamily.InterNetwork);
        var listenPort = TestDataProvider.GetFreeUdpPort();
        var configuration = TestDataProvider.GetConfiguration(listenPort, TestDataProvider.GetLocalPort(target));
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());
        using var cancellationTokenSource = new CancellationTokenSource();

        var forwardingTask = forwarder.StartForwarding(cancellationTokenSource.Token);
        var forwarded = await ForwardOneDatagram(target, listenPort, TimeSpan.FromSeconds(10));
        await cancellationTokenSource.CancelAsync();
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsNotNull(forwarded, "The datagram was not forwarded.");
        CollectionAssert.AreEqual(Payload, forwarded!);
    }

    /// <summary>
    /// Checks whether the forwarding still works after the idle timeout has rebuilt both clients. Up to
    /// version 1.0.2 the timeout cancelled the cancellation token source of the forwarding for good, so
    /// the first timeout turned the forwarder into an endless reconnect loop.
    /// </summary>
    [TestMethod]
    public async Task TheForwardingStillWorksAfterTheIdleTimeout()
    {
        using var target = new UdpClient(0, AddressFamily.InterNetwork);
        var listenPort = TestDataProvider.GetFreeUdpPort();
        var configuration = TestDataProvider.GetConfiguration(listenPort, TestDataProvider.GetLocalPort(target), 1);
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());
        using var cancellationTokenSource = new CancellationTokenSource();

        var forwardingTask = forwarder.StartForwarding(cancellationTokenSource.Token);

        // Wait for at least two idle timeouts without any traffic.
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        Assert.IsFalse(forwardingTask.IsCompleted, "The forwarding stopped at the idle timeout.");

        var forwarded = await ForwardOneDatagram(target, listenPort, TimeSpan.FromSeconds(10));
        await cancellationTokenSource.CancelAsync();
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsNotNull(forwarded, "The datagram was not forwarded after the idle timeout.");
        CollectionAssert.AreEqual(Payload, forwarded!);
    }

    /// <summary>
    /// Checks whether the forwarding ends when the token that was passed in is cancelled.
    /// </summary>
    [TestMethod]
    public async Task TheForwardingEndsWhenTheTokenIsCancelled()
    {
        using var target = new UdpClient(0, AddressFamily.InterNetwork);
        var listenPort = TestDataProvider.GetFreeUdpPort();
        var configuration = TestDataProvider.GetConfiguration(listenPort, TestDataProvider.GetLocalPort(target));
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());
        using var cancellationTokenSource = new CancellationTokenSource();

        var forwardingTask = forwarder.StartForwarding(cancellationTokenSource.Token);
        await ForwardOneDatagram(target, listenPort, TimeSpan.FromSeconds(10));
        await cancellationTokenSource.CancelAsync();
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsTrue(forwardingTask.IsCompletedSuccessfully, "The forwarding did not end cleanly.");
    }

    /// <summary>
    /// Checks whether the forwarding ends when it is stopped instead of cancelled. Up to version 1.0.2
    /// the stop created a new cancellation token source and cancelled that one, so the running
    /// forwarding never noticed.
    /// </summary>
    [TestMethod]
    public async Task TheForwardingEndsWhenItIsStopped()
    {
        using var target = new UdpClient(0, AddressFamily.InterNetwork);
        var listenPort = TestDataProvider.GetFreeUdpPort();
        var configuration = TestDataProvider.GetConfiguration(listenPort, TestDataProvider.GetLocalPort(target));
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());

        var forwardingTask = forwarder.StartForwarding(CancellationToken.None);
        await ForwardOneDatagram(target, listenPort, TimeSpan.FromSeconds(10));
        forwarder.StopForwarding();
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsTrue(forwardingTask.IsCompletedSuccessfully, "The forwarding did not end cleanly.");
    }

    /// <summary>
    /// Checks whether the forwarding keeps retrying while the listen port is taken by someone else. Up to
    /// version 1.0.2 the Polly policy was a synchronous one around an asynchronous method, so it never
    /// saw the socket exception and the forwarding gave up after the first attempt.
    /// </summary>
    [TestMethod]
    public async Task TheForwardingKeepsRetryingWhileTheListenPortIsTaken()
    {
        var listenPort = TestDataProvider.GetFreeUdpPort();
        using var blocker = new UdpClient(listenPort);
        var configuration = TestDataProvider.GetConfiguration(listenPort, TestDataProvider.GetFreeUdpPort());
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());
        using var cancellationTokenSource = new CancellationTokenSource();

        var forwardingTask = forwarder.StartForwarding(cancellationTokenSource.Token);
        await Task.Delay(TimeSpan.FromSeconds(3));

        Assert.IsFalse(forwardingTask.IsCompleted, "The forwarding gave up although the listen port was only taken temporarily.");

        await cancellationTokenSource.CancelAsync();
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.IsTrue(forwardingTask.IsCompletedSuccessfully, "The forwarding did not end cleanly.");
    }

    /// <summary>
    /// Checks whether an invalid forward host ends the forwarding without throwing at the caller, because
    /// the forwarding runs as a background task of the hosted service.
    /// </summary>
    [TestMethod]
    public async Task AnInvalidForwardHostEndsTheForwardingWithoutThrowing()
    {
        var configuration = TestDataProvider.GetConfiguration(TestDataProvider.GetFreeUdpPort(), TestDataProvider.GetFreeUdpPort());
        configuration.ForwardHost = "not-an-ip-address";
        var forwarder = new UdpForwarder(configuration, TestDataProvider.GetSilentLogger());

        var forwardingTask = forwarder.StartForwarding(CancellationToken.None);
        await forwardingTask.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.IsTrue(forwardingTask.IsCompletedSuccessfully, "The forwarding did not end cleanly.");
    }

    /// <summary>
    /// Sends the payload to the listen port until the target client receives it or the timeout is reached.
    /// The datagram is repeated because UDP drops everything that arrives before the forwarder has bound
    /// its socket.
    /// </summary>
    /// <param name="target">The client that plays the forward endpoint.</param>
    /// <param name="listenPort">The listen port of the forwarder.</param>
    /// <param name="timeout">The timeout.</param>
    /// <returns>The received bytes, or null if nothing arrived.</returns>
    private static async Task<byte[]?> ForwardOneDatagram(UdpClient target, int listenPort, TimeSpan timeout)
    {
        var receiveTask = target.ReceiveAsync();
        var listenEndpoint = new IPEndPoint(IPAddress.Loopback, listenPort);
        using var sender = new UdpClient();
        using var timeoutTokenSource = new CancellationTokenSource(timeout);

        while (!timeoutTokenSource.IsCancellationRequested)
        {
            await sender.SendAsync(Payload, Payload.Length, listenEndpoint);
            var completedTask = await Task.WhenAny(receiveTask, Task.Delay(100));

            if (completedTask == receiveTask)
            {
                return (await receiveTask).Buffer;
            }
        }

        return null;
    }
}
