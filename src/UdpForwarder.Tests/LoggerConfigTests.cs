// --------------------------------------------------------------------------------------------------------------------
// <copyright file="LoggerConfigTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="LoggerConfig" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class to test the <see cref="LoggerConfig"/> class.
/// </summary>
[TestClass]
public class LoggerConfigTests
{
    /// <summary>
    /// Checks whether the returned configuration creates a logger.
    /// </summary>
    [TestMethod]
    public void TheConfigurationOfATypeCreatesALogger()
    {
        using var logger = LoggerConfig.GetLoggerConfiguration("SomeType").CreateLogger();
        Assert.IsNotNull(logger);
    }

    /// <summary>
    /// Checks whether a missing type is rejected with the type as parameter name. Up to version 1.0.2 the
    /// message and the parameter name were passed the other way round, so the exception claimed that a
    /// parameter named "The type of logger must be given" was wrong.
    /// </summary>
    /// <param name="type">The type.</param>
    [TestMethod]
    [DataRow("")]
    [DataRow(" ")]
    public void AMissingTypeIsRejected(string type)
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() => LoggerConfig.GetLoggerConfiguration(type));
        Assert.AreEqual("type", exception.ParamName);
        Assert.IsTrue(exception.Message.StartsWith("The type of logger must be given.", StringComparison.Ordinal));
    }
}
