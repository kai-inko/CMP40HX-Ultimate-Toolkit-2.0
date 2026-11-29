# CMP40HX Ultimate Toolkit 2.0

Windows desktop toolkit for NVIDIA CMP 40HX driver management, diagnostics, GPU
preferences, and unlocker workflows. Built with C# and Windows Forms.

**Current version:** `2.0.0-alpha.1`. This is an experimental toolkit, not an
official NVIDIA utility or a guarantee of successful hardware unlocking.

## Scope and features

- Driver-package download and local driver-profile switching.
- Default-GPU preferences.
- CMP40HX diagnostics and status reporting.
- An unlocker interface with bundled check, install, and uninstall executables.
- A live log and optional compute/bandwidth benchmark helpers.

The supported device identifier is `PCI\VEN_10DE&DEV_1F0B` (CMP 40HX).
CMP70HX and CMP90HX are outside this project's supported scope.
Much of the desktop interface is currently in Vietnamese.

## Requirements

- 64-bit Windows with .NET Framework 4.7 or a compatible later .NET Framework runtime.
- A .NET SDK with MSBuild for building the solution; the build below was verified
  with SDK `10.0.403`.
- Internet access for initial NuGet restore and optional downloads.
- Administrator approval: the entire GUI requests elevation, including tools it launches.

The solution targets **x64**, **.NET Framework 4.7**, and **C# 7.3**.
Reference assemblies are restored from NuGet, so a separate .NET Framework
Developer Pack is not required for compilation.

## Build and run

```powershell
git clone https://github.com/kai-inko/CMP40HX-Ultimate-Toolkit-2.0.git
cd CMP40HX-Ultimate-Toolkit-2.0
.\build.cmd
.\dist\CMP40HX-Toolkit\CMP40HX-Toolkit.exe
```

`build.cmd` builds the application in Release mode into `dist/CMP40HX-Toolkit/`
and removes debug-symbol files from that output folder. Keep the **whole output
folder** together: the executable depends on its companion assemblies and files.
This is a .NET Framework application, not a self-contained .NET runtime bundle.

To build all projects instead:

```powershell
dotnet build Cmp40Hx.sln -c Release --nologo
```

The toolkit stores profiles, update state, logs, unlocker files, and downloads
beside the executable. Use a writable application folder. Review logs and saved
reports for machine-specific information before sharing them.

## Safety and third-party executables

Driver installation, removal, profile switching, and unlocking can interrupt GPU
operation or leave a system requiring recovery. Back up important data and driver
settings, keep a known-good driver and recovery method available, and review
diagnostics before making changes. A passing diagnostic does not guarantee a safe
or compatible driver modification.

Depending on the selected actions, unlocker workflows can change PCIe state,
scheduled tasks, EFI/boot entries, GSP settings, and Windows security/power
settings. Options include disabling Defender realtime protection or adding
exclusions, disabling Fast Startup and PCIe power saving, and selecting High
Performance. These can reduce security or change system behavior. Review each
option rather than enabling everything; cancellation can leave changes applied,
and uninstall does not restore power settings.

The following files in `cmpunlocker/` are copied into the build output:

- `40HXCheck.exe`
- `40HXInstaller.exe`
- `40HXUninstaller.exe`

Treat these as separate binary tools, not source built by this solution.
The download configuration references the
[Cyridd/cmpunlocker](https://github.com/Cyridd/cmpunlocker) project.
Review provenance, applicable terms, and downloaded files before execution;
their presence here is not an independent security audit or endorsement.
The bundled executables are not Authenticode-signed; the configured download
source alone does not prove the origin of the bundled bytes.
No unlocker binary or driver-changing operation was executed for this README update.

## Tests

```powershell
dotnet build Cmp40Hx.sln -c Release --nologo
dotnet test tests/Cmp40Hx.Core.Tests/Cmp40Hx.Core.Tests.csproj -c Release --no-build --nologo
python -m pip install pytest
python -m pytest tests/test_benchmark_headers.py -q -p no:cacheprovider
```

Verification for this documentation update:

- Solution build succeeded with **0 warnings and 0 errors**.
- **142 .NET tests passed**.
- **6 Python benchmark-header tests passed**.

These results do not establish real-device unlocking, driver compatibility,
benchmark performance, or end-to-end desktop behavior.

## Optional benchmarks

The application ships Python compute helpers and
`Benchmarks/Run-FullBenchmark.ps1`. Benchmark dependencies are separate from the
desktop application's .NET requirements.

From the built application folder, with a trusted CUDA-enabled clpeak installation:

```powershell
.\Benchmarks\Run-FullBenchmark.ps1 -ClpeakPath "C:\tools\clpeak\clpeak.exe"
.\Benchmarks\Run-FullBenchmark.ps1 -ClpeakPath "C:\tools\clpeak\clpeak.exe" -BandwidthOnly
```

The script selects CMP 40HX devices reported by clpeak's CUDA backend and stops
if none are found. It performs no downloads, driver changes, or elevation.
Compute-library requirements depend on the selected clpeak build.
Benchmarks exercise the GPU; ensure adequate power and cooling.

## Source layout

| Path | Contents |
| --- | --- |
| `src/Cmp40Hx.App/` | Windows Forms interface, diagnostics views, benchmark setup |
| `src/Cmp40Hx.Core/` | Profiles, downloads, GPU detection, unlocker planning and logic |
| `src/Cmp40Hx.Native/` | Windows native interop |
| `tests/Cmp40Hx.Core.Tests/` | xUnit core tests |
| `tests/test_benchmark_headers.py` | Benchmark-header regression tests |
| `cmpunlocker/` | Bundled check/install/uninstall binaries |
| `build.cmd` | Application build into the portable output folder |
| `Directory.Build.props` | Shared version, language, and x64 settings |

## Licensing

No root project license file is included in this snapshot. Do not assume a
license from repository visibility. Review ownership and the separate terms of
third-party tools and dependencies before redistribution.
