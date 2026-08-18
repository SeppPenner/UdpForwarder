// --------------------------------------------------------------------------------------------------------------------
// <copyright file="UdpForwarderConfigurationTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="UdpForwarderConfiguration" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class to test the <see cref="UdpForwarderConfiguration"/> class.
/// </summary>
[TestClass]
public class UdpForwarderConfigurationTests
{
    /// <summary>
    /// Checks whether a valid configuration passes the validation.
    /// </summary>
    [TestMethod]
    public void AValidConfigurationIsValid()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        Assert.IsTrue(configuration.IsValid());
    }

    /// <summary>
    /// Checks whether the forward endpoint is built from the forward host and the forward port.
    /// </summary>
    [TestMethod]
    public void TheForwardEndpointIsBuiltFromTheHostAndThePort()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        Assert.AreEqual(new IPEndPoint(IPAddress.Loopback, 1800), configuration.ForwardEndpoint);
    }

    /// <summary>
    /// Checks whether the forward endpoint is available without a validation run before. Up to version
    /// 1.0.2 it was only set inside <see cref="UdpForwarderConfiguration.IsValid"/>, so the instance the
    /// service actually used had no endpoint at all.
    /// </summary>
    [TestMethod]
    public void TheForwardEndpointIsAvailableWithoutValidation()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        Assert.IsNotNull(configuration.ForwardEndpoint);
    }

    /// <summary>
    /// Checks whether the forward endpoint is null for a host name, because nothing is resolved at runtime.
    /// </summary>
    [TestMethod]
    public void TheForwardEndpointIsNullForAHostName()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        configuration.ForwardHost = "localhost";
        Assert.IsNull(configuration.ForwardEndpoint);
    }

    /// <summary>
    /// Checks whether an invalid listen port is rejected.
    /// </summary>
    /// <param name="listenPort">The listen port.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(65536)]
    public void AnInvalidListenPortIsRejected(int listenPort)
    {
        var configuration = TestDataProvider.GetConfiguration(listenPort, 1800);
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether an invalid forward port is rejected.
    /// </summary>
    /// <param name="forwardPort">The forward port.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(65536)]
    public void AnInvalidForwardPortIsRejected(int forwardPort)
    {
        var configuration = TestDataProvider.GetConfiguration(1700, forwardPort);
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether a missing forward host is rejected.
    /// </summary>
    [TestMethod]
    public void AMissingForwardHostIsRejected()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        configuration.ForwardHost = string.Empty;
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether a host name as forward host is rejected, only IP addresses are allowed.
    /// </summary>
    [TestMethod]
    public void AHostNameAsForwardHostIsRejected()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        configuration.ForwardHost = "localhost";
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether an invalid service delay is rejected.
    /// </summary>
    [TestMethod]
    public void AnInvalidServiceDelayIsRejected()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        configuration.ServiceDelayInMilliSeconds = 0;
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether an invalid heartbeat interval is rejected.
    /// </summary>
    [TestMethod]
    public void AnInvalidHeartbeatIntervalIsRejected()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800);
        configuration.HeartbeatIntervalInMilliSeconds = 0;
        Assert.ThrowsExactly<ConfigurationException>(() => configuration.IsValid());
    }

    /// <summary>
    /// Checks whether a timeout that is not positive falls back to 30 seconds. A timeout of zero would
    /// let the forwarder reconnect in an endless loop.
    /// </summary>
    /// <param name="timeoutSeconds">The timeout in seconds.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void ATimeoutThatIsNotPositiveFallsBackToThirtySeconds(int timeoutSeconds)
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800, timeoutSeconds);
        Assert.IsTrue(configuration.IsValid());
        Assert.AreEqual(30, configuration.TimeoutSeconds);
        Assert.AreEqual(TimeSpan.FromSeconds(30), configuration.Timeout);
    }

    /// <summary>
    /// Checks whether the timeout is the configured amount of seconds.
    /// </summary>
    [TestMethod]
    public void TheTimeoutIsTheConfiguredAmountOfSeconds()
    {
        var configuration = TestDataProvider.GetConfiguration(1700, 1800, 5);
        Assert.AreEqual(TimeSpan.FromSeconds(5), configuration.Timeout);
    }

    /// <summary>
    /// Checks whether the section name the code binds is still the section name of the shipped
    /// appsettings file. Up to version 1.0.2 the code bound the assembly name instead, so the service
    /// died at startup with an invalid configuration.
    /// </summary>
    [TestMethod]
    public void TheShippedAppSettingsFileBindsToAValidConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Path.Combine(AppContext.BaseDirectory, "TestData"))
            .AddJsonFile("appsettings.json", false, false)
            .Build();

        var udpForwarderConfiguration = new UdpForwarderConfiguration();
        configuration.Bind(ConfigurationKeys.SectionName, udpForwarderConfiguration);

        Assert.IsTrue(udpForwarderConfiguration.IsValid(), "The shipped appsettings file does not bind any more.");
        Assert.AreNotEqual(0, udpForwarderConfiguration.ListenPort);
        Assert.AreNotEqual(0, udpForwarderConfiguration.ForwardPort);
        Assert.IsNotNull(udpForwarderConfiguration.ForwardEndpoint);
    }
}
