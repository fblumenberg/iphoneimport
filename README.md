# iPhone Importer

## Build the single executable

On Windows, install the .NET 10 SDK. From the repository root, run:

```powershell
dotnet publish src/IPhoneImporter/IPhoneImporter.csproj -c Release -o dist
```

The executable is `dist\iphoneimport.exe`. The project is configured for a self-contained, compressed, single-file Windows x64 release, so the target PC does not need a separate .NET runtime. If the publish directory contains a `.pdb` file, it is optional debugging information; `iphoneimport.exe` is the application to copy.

Run `dist\iphoneimport.exe` without arguments to open the GUI. To use the CLI, supply an output directory, for example:

```powershell
dist\iphoneimport.exe --output C:\Photos
```

Connect and unlock the phone, and accept its trust prompt before importing. Run `dist\iphoneimport.exe --help` for CLI options.
