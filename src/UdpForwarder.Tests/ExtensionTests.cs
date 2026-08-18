// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ExtensionTests.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class to test the extension classes.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Tests;

/// <summary>
/// A class to test the extension classes.
/// </summary>
[TestClass]
public class ExtensionTests
{
    /// <summary>
    /// Checks whether a port inside the valid range is accepted.
    /// </summary>
    /// <param name="port">The port.</param>
    [TestMethod]
    [DataRow(1)]
    [DataRow(1700)]
    [DataRow(65535)]
    public void APortInsideTheValidRangeIsValid(int port)
    {
        Assert.IsTrue(port.IsPortValid());
    }

    /// <summary>
    /// Checks whether a port outside the valid range is rejected.
    /// </summary>
    /// <param name="port">The port.</param>
    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    [DataRow(65536)]
    public void APortOutsideTheValidRangeIsInvalid(int port)
    {
        Assert.IsFalse(port.IsPortValid());
    }

    /// <summary>
    /// Checks whether a null enumerable counts as empty.
    /// </summary>
    [TestMethod]
    public void ANullEnumerableIsEmptyOrNull()
    {
        IEnumerable<int>? enumerable = null;
        Assert.IsTrue(enumerable.IsEmptyOrNull());
    }

    /// <summary>
    /// Checks whether an empty enumerable counts as empty.
    /// </summary>
    [TestMethod]
    public void AnEmptyEnumerableIsEmptyOrNull()
    {
        Assert.IsTrue(Array.Empty<int>().IsEmptyOrNull());
    }

    /// <summary>
    /// Checks whether an enumerable with items does not count as empty.
    /// </summary>
    [TestMethod]
    public void AnEnumerableWithItemsIsNotEmptyOrNull()
    {
        Assert.IsFalse(new[] { 1, 2, 3 }.IsEmptyOrNull());
    }
}
