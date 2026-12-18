# Project rules for Claude

## What this is

UdpForwarder is a small service executable that listens for UDP datagrams on a local port and
forwards every datagram to another endpoint, local or remote. It runs as a console application, as a
Windows service (`UseWindowsService`) or as a systemd unit (`UseSystemd`), and it logs to the console
through Serilog. The repository is **not** published as a NuGet package: no `GeneratePackageOnBuild`,
no push script. A release is a pair of zip archives, one per platform.

One solution `src/UdpForwarder.sln` with exactly one project:

- `src/UdpForwarder/UdpForwarder.csproj`, SDK `Microsoft.NET.Sdk`, `OutputType` `Exe`. Up to
  version 1.0.3 this was `Microsoft.NET.Sdk.Web` with an ASP.NET Core host that never served a
  single request, see the releasing section.

Layout inside `src/UdpForwarder`:

- `Program.cs`: the entry point and the only place that wires anything up. `SetupLogging` builds the
  global Serilog logger, `ReadConfiguration` reads `appsettings.json` and validates it before the host
  exists, `CreateHostBuilder` builds the generic host with `UseContentRoot`, the three service
  registrations (the validated configuration, the logger, the hosted service), `UseSerilog`,
  `UseWindowsService` and `UseSystemd`.
- `UdpForwarderService.cs`: a `BackgroundService`. It owns the `UdpForwarder`, starts the forwarding
  and logs a heartbeat with memory information.
- `UdpForwarder.cs`: the forwarding itself. One `UdpClient` listens, a second one sends, a Polly
  policy retries the connect forever, and an idle timeout rebuilds both clients.
- `Configuration/UdpForwarderConfiguration.cs`: the configuration object, bound from
  `appsettings.json`, with `IsValid` as its own validation.
- `Constants/ConfigurationKeys.cs`: the name of the configuration section.
  `Constants/LoggerConfig.cs`: the Serilog configuration of a per type child logger.
  `Constants/LoggingKeys.cs`: the enricher property name. `Constants/SystemGlobals.cs`: the byte size
  formatting used by the heartbeat.
- `Exceptions/ConfigurationException.cs`: thrown by `IsValid`.
- `Extensions/IntegerExtensions.cs`: `IsPortValid`. `Extensions/ObjectExtensions.cs`:
  `IsEmptyOrNull`.
- `GlobalUsings.cs`: all usings of the project, including the alias `ILogger = Serilog.ILogger`.
- `appsettings.json` and `appsettings.Development.json`, identical in content, and
  `Properties/launchSettings.json`.

Layout inside `src/UdpForwarder.Tests`:

- `UdpForwarderConfigurationTests.cs`: the validation of every configuration property, the forward
  endpoint, the timeout fallback and the binding of the shipped `appsettings.json`, which the project
  file links into `TestData` so that a renamed section breaks a test instead of a release.
- `ForwardingTests.cs`: the forwarding itself over the loopback interface with two `UdpClient`s, plus
  the shutdown and the idle timeout reconnect.
- `ExtensionTests.cs`: `IsPortValid` and `IsEmptyOrNull`. `SystemGlobalsTests.cs`: the byte size
  formatting. `LoggerConfigTests.cs`: the child logger configuration.
- `TestDataProvider.cs`: free ports, a silent logger and the configuration objects the test classes
  share.
- `GlobalUsings.cs`: all usings of the test project.

The forwarder, the constants and the extensions are `internal`, the main project therefore carries an
`InternalsVisibleTo` entry for `UdpForwarder.Tests`.

Repository root: `README.md` (badges and a pointer to the how to use file), `HowToUse.md` (the JSON
configuration), `Changelog.md`, `License.txt` (MIT), `buildForWindows.bat`, `buildForLinux.bat`,
`.gitattributes` and `.gitignore`. The `.editorconfig` sits in `src`, not in the root. There is no
`.github` folder and no pipeline file.

## Build

```powershell
dotnet build src/UdpForwarder.sln -c Release
```

```powershell
dotnet test src/UdpForwarder.sln
```

- Single target framework `net11.0` in both projects, no multi-targeting. `RuntimeIdentifier` is not
  set in the project file, the publish scripts pass `-r` on the command line.
- All build properties live directly in the `.csproj` files and are duplicated there. There is **no**
  `Directory.Build.props` in this repository.
- `TreatWarningsAsErrors` is enabled, so every warning breaks the build, NuGet warnings (`NU****`)
  from restore included. A clean build reports zero warnings, keep it that way.
- `NU1803` (HTTP source usage during restore) is the one warning suppressed via `NoWarn`. Fix
  warnings instead of extending that list. `NuGetAudit` and `NuGetAuditMode=all` are on, so a
  vulnerable transitive package fails the build too.
- Versions come from GitVersion.MsBuild out of the git tags, for example `1.0.4-1` for the first
  commit after tag `1.0.3`. Never edit a version property or an assembly version by hand.
- Restore needs nuget.org. Several private feeds are configured globally on this machine; if one of
  them answers 404 for public packages, restore fails with `NU1301`. Then build with an explicit
  source: `dotnet build src/UdpForwarder.sln --source https://api.nuget.org/v3/index.json`.
- Tests are MSTest, in the single test project `src/UdpForwarder.Tests`, with the same package set as
  the sibling repositories: `Microsoft.NET.Test.Sdk`, `MSTest.TestAdapter`, `MSTest.TestFramework`,
  `coverlet.collector` and `GitVersion.MsBuild`. `dotnet test` runs 41 tests in about six seconds.
  The forwarding tests bind UDP sockets on `127.0.0.1` with port `0`, so they need no fixture outside
  the repository and no reachable network, but they do need the loopback interface, and they wait for
  real timeouts, which is where those six seconds go. Never claim a test run happened without running
  it.
- Do not reference a package that the shared framework already contains, NuGet reports it as
  `NU1510` and that breaks the build. `Microsoft.Extensions.Configuration.Json` and
  `Microsoft.Extensions.Hosting` are referenced again since version 1.0.4, which is correct: they are
  only part of a shared framework when the web SDK is used, and this project does not use it any more.
- Beyond the tests, a behaviour change is verified by running the published executable and reading
  its console output. The service logs `Clients connected, forwarding from ... to ...` once the
  sockets are up, and a heartbeat line every 30 seconds.

## Code conventions

Follow the surrounding code, it is consistent throughout every file:

- File header comment block with `<copyright file="..." company="Hämmer Electronics">` and a
  `<summary>`, then the file-scoped namespace.
- XML doc comments on every type and every member, private members included, no exceptions.
  Overrides and interface implementations additionally carry `<inheritdoc cref="..."/>` and
  `<seealso cref="..."/>`.
- `Nullable` and `ImplicitUsings` are enabled.
- New `using` directives go into the `GlobalUsings.cs` of the respective project, inside the existing
  `#pragma warning disable IDE0065` block, never at the top of a file. The editorconfig requires
  usings inside the namespace (`csharp_using_directive_placement=inside_namespace:warning`), which
  global usings cannot satisfy, that is what the pragma is for. Do not add other pragmas. The comment
  text in that block is German because Visual Studio generated it, leave it alone.
- Fields, properties, methods and events are always accessed with `this.` qualification
  (`dotnet_style_qualification_for_*` at severity `warning`).
- `src/.editorconfig` also enforces braces everywhere, no multiple blank lines, four spaces, CRLF,
  UTF-8, file scoped namespaces, `System` usings sorted first and `IDE0005` as warning. Analyzer
  warnings are fixed, not silenced.
- The source files are UTF-8 **without** BOM and contain `Hämmer` in the header comment. Keep it a
  real umlaut, and keep the files valid UTF-8, otherwise the comment turns into `HÃ¤mmer`.

## Known quirks

Do not silently "clean up" these, they are existing behaviour:

- **The configuration section is not the assembly name.** The section in `appsettings.json` is
  `UdpForwarderService`, the assembly and the service name are `UdpForwarder`. The section name lives
  in `ConfigurationKeys.SectionName` and both `Program` and `Startup` bind through it. Renaming the
  section breaks every `appsettings.json` that is already deployed, including the ones in the
  released zip archives. Up to version 1.0.2 the code bound the assembly name instead, which is why
  those releases died at startup with `The listen port is invalid.`
- **The configuration is read before the host.** `Program.ReadConfiguration` builds its own
  `ConfigurationBuilder` so that an invalid configuration is rejected before anything is started, and
  exactly that validated instance is registered in the container. Nothing binds the section a second
  time. The file is read from the directory of the executable, not from the current directory, which
  matters because a Windows service starts in `C:\Windows\System32`. The host itself reads the same
  file again through `Host.CreateDefaultBuilder`, but only for its own settings.
- **`IsValid` throws instead of returning `false`.** Every failing check throws a
  `ConfigurationException`, so the method only ever returns `true`. The
  `InvalidOperationException("The configuration is invalid!")` in `Program.ReadConfiguration` is
  therefore unreachable, it stays as a backstop.
- **No web host, no open TCP port.** A run opens exactly two UDP sockets, the listen port and an
  ephemeral one for sending, and no TCP port at all. Up to version 1.0.3 the service ran an ASP.NET
  Core host with `AddControllers`, `AddRazorPagesOptions`, `MapControllers` and
  `UseSerilogRequestLogging` without a single controller in the repository, which bound
  `http://localhost:5000` and logged `No action descriptors found` on every start. Do not bring that
  back for the hosted service, `AddHostedService` on the generic host does the same job.
- **The forwarding is a task of `ExecuteAsync`, not of `StartAsync`.** `UdpForwarderService` starts
  the forwarding with the token of `ExecuteAsync`, which is the token that gets cancelled on
  shutdown. The token of `StartAsync` only signals a failed startup and must not be used for it.
- **Two intervals for one loop.** The loop of `ExecuteAsync` ticks with
  `ServiceDelayInMilliSeconds` and logs the heartbeat once `HeartbeatIntervalInMilliSeconds` has
  elapsed since the last one. Both are 30000 in the shipped settings, so the heartbeat appears once
  per tick there.
- **The idle timeout rebuilds both clients.** Without a datagram for `TimeoutSeconds` the forwarder
  closes and reopens both sockets. That is deliberate, a gateway that goes silent is the normal case
  this tool was written for. It also means the listen port is free for a moment every timeout.
- **Two loggers.** `Program.SetupLogging` builds the global `Log.Logger` with the console sink, and
  `LoggerConfig.GetLoggerConfiguration` builds a child logger per type that writes **into** the
  global logger as a sink and adds the `LoggerType` enricher. A message logged through the child
  therefore appears once, with the type in the output template.
- **The `ILogger` alias.** `GlobalUsings.cs` aliases `ILogger = Serilog.ILogger`. It was needed while
  the web SDK pulled `Microsoft.Extensions.Logging` in through `ImplicitUsings`, and it stays so that
  a later using of that namespace cannot silently turn every `ILogger` in this project into the other
  one.
- **Ports 1700 and 1800.** The defaults in `appsettings.json` are the Semtech UDP packet forwarder
  ports of a LoRaWAN gateway, and `ForwardHost` is a fixed address in a private network. They are
  example values, the tool itself knows nothing about LoRaWAN.
- **`ForwardHost` must be an IP address.** `IsValid` uses `IPAddress.TryParse`, a host name is
  rejected. That is deliberate, the forwarder resolves nothing at runtime.
- **`ObjectExtensions.IsEmptyOrNull` is unused.** Nothing in the service calls it, only the tests do.
  It stays because the sibling repositories carry the same extension.
- **The profile name in `launchSettings.json`** is `UdpForwarderService`, which happens to be spelled
  like the configuration section but has nothing to do with it. A profile name is only a label in
  Visual Studio. The profile sets `DOTNET_ENVIRONMENT`, not `ASPNETCORE_ENVIRONMENT`, because the
  generic host only reads the first one. `Program.EnvironmentName` still accepts both, in that order,
  for machines that already set the ASP.NET variable in a service definition.
- **`.gitignore` ignores `*.exe`, `[Bb]in` and `publish/`**, so a publish inside the working tree
  never lands in the repository by accident. Since version 1.0.3 the release archives are not
  committed either, see below.
- **AppVeyor badge without CI in the repository.** `README.md` links an AppVeyor build that is
  configured outside of this repository.
- **`.gitattributes` sets `* text=auto`** and every rule of the Visual Studio template below it is
  commented out. A binary file that gets added to the repository needs its own rule, otherwise git
  decides by heuristic whether to normalize its line endings.

## Releasing

1. Make the change.
2. Add an entry at the top of `Changelog.md` in the existing format:
   `* **Version 1.0.3.0 (2026-08-18)** : Short description.`
3. Commit that.
4. Tag the commit with the plain version number, no `v` prefix (`1.0.3`, `1.0.2`, ...). The existing
   tags are lightweight tags, create new ones the same way. The tag has to exist **before** the zip
   archives are built, otherwise GitVersion stamps a prerelease version such as
   `1.0.3-1+Branch.master.Sha...` into the shipped executable.
5. Run `buildForWindows.bat` and `buildForLinux.bat`. Both publish self contained into
   `src/UdpForwarder/publish/`, so the target machine needs no installed runtime. Both delete that
   folder first and drop the pdb files afterwards, and the second run overwrites the first, so zip in
   between.
6. Zip the publish folder as `Windows-x64.zip` and `Linux-x64.zip`, with the platform folder as the
   single top level entry inside the archive, the way the archives of the older versions are built.
7. Push the commits and the tag.
8. Attach both archives to the GitHub release of the tag. The GitHub CLI is not installed on this
   machine, so the release is created over the REST API with the token that `git push` uses:

   ```powershell
   $cred = "protocol=https`nhost=github.com`n`n" | git credential fill
   $tok = ($cred | Select-String '^password=').ToString().Split('=',2)[1]
   ```

   `POST /repos/SeppPenner/UdpForwarder/releases` with the tag name creates the release,
   `POST https://uploads.github.com/repos/SeppPenner/UdpForwarder/releases/<id>/assets?name=<file>`
   with `Content-Type: application/zip` uploads an archive. Never write the token into a file, a
   command line that gets logged or a chat message.

The version in the `Changelog.md` has four parts (`1.0.3.0`), the tag has three (`1.0.3`).
GitVersion turns the tag into the assembly version.

A self contained publish is 231 files and 79.7 MB unpacked. Version 1.0.3 was 355 files and 106.3 MB,
because it still carried the ASP.NET Core runtime of the web host.

Up to version 1.0.2 the archives were committed to `Published/<version>/` inside the repository and
were framework dependent. Since version 1.0.3 they are self contained and live only as release
assets on the tag, because a self contained archive is roughly fifty times the size and would grow
the repository with every release. The old archives are still reachable through the tags `1.0.0` to
`1.0.2`.

## Git

- **Never amend a commit.** No `git commit --amend`, not for a typo in the message, not to add a
  forgotten file, not even when the commit is still local. Write a follow-up commit instead. The
  release versions come from tags on exact commits, an amended commit leaves its tag pointing at a
  commit that no longer exists in the branch.

## Writing style

- Commit messages are written **in English only**: short, precise subject line, explanatory body when
  needed.
- Code comments and comments in project files such as `.csproj` are **always English**, regardless of
  the language used in the conversation.
- **No em dashes or en dashes** (`—`, `–`), neither in prose, commit messages, code comments nor
  documentation. Use a regular hyphen, comma, colon, parentheses or a separate sentence.
- German texts (documentation, chat replies) always use real umlauts and ß, never ASCII
  transliterations such as `ae`, `oe`, `ue` or `ss`. Identifiers, file names and configuration keys
  stay unchanged where umlauts are technically undesirable.
