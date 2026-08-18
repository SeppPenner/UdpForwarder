// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SystemGlobalsTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the <see cref="SystemGlobals" /> class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class to test the <see cref="SystemGlobals"/> class.
/// </summary>
[TestClass]
public class SystemGlobalsTests
{
    /// <summary>
    /// Checks whether a value up to one kilobyte is formatted as bytes. The comparison is done against
    /// the divider itself, because the class switches the unit above the divider, not at it.
    /// </summary>
    [TestMethod]
    public void AValueUpToTheKiloBytesDividerIsFormattedAsBytes()
    {
        Assert.AreEqual("512 bytes", SystemGlobals.GetValueWithUnitByteSize(512));
        Assert.AreEqual("1024 bytes", SystemGlobals.GetValueWithUnitByteSize(1024));
    }

    /// <summary>
    /// Checks whether a value above one kilobyte is formatted as kilobytes.
    /// </summary>
    [TestMethod]
    public void AValueAboveTheKiloBytesDividerIsFormattedAsKiloBytes()
    {
        Assert.AreEqual($"{2m} kB", SystemGlobals.GetValueWithUnitByteSize(2048));
        Assert.AreEqual($"{1.5m} kB", SystemGlobals.GetValueWithUnitByteSize(1536));
    }

    /// <summary>
    /// Checks whether a value above one megabyte is formatted as megabytes.
    /// </summary>
    [TestMethod]
    public void AValueAboveTheMegaBytesDividerIsFormattedAsMegaBytes()
    {
        Assert.AreEqual($"{3m} MB", SystemGlobals.GetValueWithUnitByteSize(3 * 1024 * 1024));
    }

    /// <summary>
    /// Checks whether a value above one gigabyte is formatted as gigabytes.
    /// </summary>
    [TestMethod]
    public void AValueAboveTheGigaBytesDividerIsFormattedAsGigaBytes()
    {
        Assert.AreEqual($"{4m} GB", SystemGlobals.GetValueWithUnitByteSize(4L * 1024 * 1024 * 1024));
    }

    /// <summary>
    /// Checks whether the value is rounded to the given amount of decimals.
    /// </summary>
    [TestMethod]
    public void TheValueIsRoundedToTheGivenAmountOfDecimals()
    {
        Assert.AreEqual($"{1.1m} kB", SystemGlobals.GetValueWithUnitByteSize(1130, 1));
    }
}
