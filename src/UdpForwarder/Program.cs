// --------------------------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Hämmer Electronics">
//   Copyright (c) All rights reserved.
// </copyright>
// <summary>
//   The program class.
// </summary>
// --------------------------------------------------------------------------------------------------------------------

namespace UdpForwarder;

/// <summary>
/// The program class.
/// </summary>
public static class Program
{
    /// <summary>
    /// Gets the service assembly name.
    /// </summary>
    private static AssemblyName? ServiceAssemblyName => Assembly.GetEntryAssembly()?.GetName();

    /// <summary>
    /// Gets the service version.
    /// </summary>
    private static Version ServiceVersion => ServiceAssemblyName?.Version ?? new Version();

    /// <summary>
    /// Gets or sets the UDP forwarder service configuration.
    /// </summary>
    private static UdpForwarderConfiguration UdpForwarderConfiguration { get; set; } = new();

    /// <summary>
    /// Gets the environment name.
    /// </summary>
    private static string EnvironmentName
    {
        get
        {
            var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? string.Empty;

            if (string.IsNullOrWhiteSpace(env))
            {
                env = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? string.Empty;
            }

            return env;
        }
    }

    /// <summary>
    /// Gets or sets the service name.
    /// </summary>
    public static string ServiceName { get; set; } = ServiceAssemblyName?.Name ?? "---";

    /// <summary>
    /// The main method.
    /// </summary>
    /// <param name="args">Some arguments.</param>
    /// <returns>The result code.</returns>
    public static async Task<int> Main(string[] args)
    {
        // Set up the logging first, a configuration error needs to be logged as well.
        SetupLogging();

        try
        {
            ReadConfiguration();
            Log.Information("Starting {ServiceName}, Version {Version}", ServiceName, ServiceVersion);
            await CreateHostBuilder(args, AppContext.BaseDirectory).Build().RunAsync();
        }
        catch (ConfigurationException exc)
        {
            Log.Fatal(exc, "The configuration is invalid: {Message}", exc.Message);
            return 1;
        }
        catch (Exception exc)
        {
            Log.Fatal(exc, "Host terminated unexpectedly.");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }

        return 0;
    }

    /// <summary>
    /// Creates the host builder.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <param name="currentLocation">The directory of the executable.</param>
    /// <returns>A new <see cref="IHostBuilder"/>.</returns>
    private static IHostBuilder CreateHostBuilder(string[] args, string currentLocation)
    {
        return Host.CreateDefaultBuilder(args)
            .UseContentRoot(currentLocation)
            .ConfigureServices(services =>
            {
                // Add the configuration that was already read and validated above.
                services.AddSingleton(UdpForwarderConfiguration);

                // Add the logger.
                services.AddSingleton(Log.Logger);

                // Add the service that does the forwarding.
                services.AddHostedService<UdpForwarderService>();
            })
            .UseSerilog()
            .UseWindowsService()
            .UseSystemd();
    }

    /// <summary>
    /// Reads the configuration.
    /// </summary>
    private static void ReadConfiguration()
    {
        // Read the settings next to the executable. A Windows service starts in the system directory,
        // a relative file name would not be found there.
        var basePath = AppContext.BaseDirectory;

        var configurationBuilder = new ConfigurationBuilder();
        configurationBuilder.SetBasePath(basePath);
        configurationBuilder.AddJsonFile("appsettings.json", false, true);

        if (!string.IsNullOrWhiteSpace(EnvironmentName))
        {
            var appsettingsFileName = $"appsettings.{EnvironmentName}.json";

            if (File.Exists(Path.Combine(basePath, appsettingsFileName)))
            {
                configurationBuilder.AddJsonFile(appsettingsFileName, false, true);
            }
        }

        var configuration = configurationBuilder.Build();
        configuration.Bind(ConfigurationKeys.SectionName, UdpForwarderConfiguration);

        if (!UdpForwarderConfiguration.IsValid())
        {
            throw new InvalidOperationException("The configuration is invalid!");
        }
    }

    /// <summary>
    /// Sets up the logging.
    /// </summary>
    private static void SetupLogging()
    {
        const string customTemplate = "{Timestamp:dd.MM.yy HH:mm:ss.fff}\t[{Level:u3}]\t{Type}\t{Id}\t{Message}{NewLine}{Exception}";

        var loggerConfiguration = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .Enrich.WithExceptionDetails()
            .Enrich.WithMachineName()
            .Destructure.ByTransforming<IPEndPoint>(ep => new { Ip = ep.Address.ToString(), ep.Port })
            .Destructure.ByTransforming<IPAddress>(ip => ip.ToString())
            .WriteTo.Console(outputTemplate: customTemplate);

        if (EnvironmentName != "Development")
        {
            loggerConfiguration
                .MinimumLevel.Information();
        }

        Log.Logger = loggerConfiguration.CreateLogger();
    }
}
