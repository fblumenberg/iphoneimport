# iPhone Importer

## Build requirements

- A Windows x64 machine with the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed and `dotnet` available in `PATH`. Choose the **Windows x64 SDK** installer, not just the runtime. The application targets `net10.0-windows`, uses Windows Forms, and publishes for `win-x64`. Check the SDK with `dotnet --version` (it should report 10.x).
- The project source, either from a Git checkout ([Git for Windows download](https://git-scm.com/install/windows)) or a downloaded archive. Run the commands below from the directory containing `IPhoneImporter.sln`.
- Access to NuGet on the first build, or an already populated local package cache. `dotnet publish` restores the application's packages automatically: `MediaDevices` 1.10.1, `System.CommandLine` 2.0.0-beta4.22272.1, and `Spectre.Console` 0.*. The test project has additional xUnit, Moq, FluentAssertions, and test SDK packages.

No Visual Studio installation, separate Windows Forms workload, Python, or Spec Kitty installation is required to build the application. A connected phone is not required for the build.

Optional: [Visual Studio Community](https://visualstudio.microsoft.com/downloads/) provides an IDE if you prefer one to the `dotnet` command line.

## Build the single executable

From the repository root, run:

```powershell
dotnet publish src/IPhoneImporter/IPhoneImporter.csproj -c Release -o dist
```

The executable is `dist\iphoneimport.exe`. The project is configured for a self-contained, compressed, single-file Windows x64 release, so the target PC does not need a separate .NET runtime. If the publish directory contains a `.pdb` file, it is optional debugging information; `iphoneimport.exe` is the application to copy.

Run `dist\iphoneimport.exe` without arguments to open the GUI. To use the CLI, supply an output directory, for example:

```powershell
dist\iphoneimport.exe --output C:\Photos
```

Connect and unlock the phone, and accept its trust prompt before importing. Run `dist\iphoneimport.exe --help` for CLI options.
