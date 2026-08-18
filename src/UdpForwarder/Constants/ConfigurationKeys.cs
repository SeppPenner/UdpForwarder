// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ConfigurationKeys.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   A class that contains the configuration keys.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder.Constants;

/// <summary>
/// A class that contains the configuration keys.
/// </summary>
internal static class ConfigurationKeys
{
    /// <summary>
    /// The name of the configuration section inside the appsettings files.
    /// </summary>
    /// <remarks>
    /// This is deliberately not the assembly name. Every deployed appsettings file uses this exact
    /// section, renaming it breaks all of them.
    /// </remarks>
    public const string SectionName = "UdpForwarderService";
}
