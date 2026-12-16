[![License](https://img.shields.io/github/license/SkyCD/SkyCD.UI.Sounds?style=flat-square&label=license&color=blue&logo=opensourceinitiative&logoColor=white)](https://github.com/SkyCD/SkyCD.UI.Sounds/blob/main/LICENSE)
[![Release](https://img.shields.io/github/v/tag/SkyCD/SkyCD.UI.Sounds?style=flat-square&sort=semver&logo=github&logoColor=white&label=release&color=brightgreen)](https://github.com/SkyCD/SkyCD.UI.Sounds/releases)
[![Build](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.UI.Sounds/package.yml?style=flat-square&branch=main&logo=github&logoColor=white&label=build)](https://github.com/SkyCD/SkyCD.UI.Sounds/actions/workflows/package.yml?branch=main)
[![NuGet downloads](https://img.shields.io/nuget/dt/SkyCD.UI.Sounds?style=flat-square&logo=nuget&logoColor=white&label=NuGet%20downloads)](https://www.nuget.org/packages/SkyCD.UI.Sounds)
[![.NET](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FSkyCD%2FSkyCD.UI.Sounds%2Fmain%2Fsrc%2FSkyCD.UI.Sounds%2FSkyCD.UI.Sounds.csproj&query=%2F%2FTargetFramework%5B1%5D&label=.NET&color=512BD4&logo=dotnet&logoColor=white)](https://learn.microsoft.com/en-us/dotnet/core/versions/)

# SkyCD.UI.Sounds

SkyCD.UI.Sounds lets a desktop program play the computer's own notification sounds: the "finished" chime, the "something went wrong" beep, and similar cues. It ships no audio files and changes no volume. It asks Windows, macOS, or Linux to play whatever sound the user has configured for that event, so an event the user muted or never assigned stays silent. One call site gives a program the same completion and error cues on all three platforms.

## Why this library?

The part that is tedious to get right is written down here: every event carries a Windows system alias, an Apple sound name, a freedesktop event id, and an event to fall back to when a desktop theme has nothing for it. `SystemSound.Play` picks the platform itself, so one package covers all three systems and the caller chooses no runtime identifier, and the call returns without waiting for playback and without reporting failure, which keeps a chime at the end of a long task from blocking or faulting the code that asks for it. Nothing outside the base class library is installed, so there is no audio package or native asset to carry.

## Installation

### From the SkyCD NuGet feed

The package is published to GitHub Packages, not to nuget.org. GitHub Packages requires a token with the `read:packages` scope even for public packages, so add the source with `--user` and a personal access token, or with the `GITHUB_TOKEN` of a GitHub Actions run. In a project that also restores from nuget.org, keep the `skycd` source in `<packageSourceMapping>` so only `SkyCD.*` ids resolve from it.

```powershell
dotnet nuget add source https://nuget.pkg.github.com/SkyCD/index.json --name skycd
dotnet add package SkyCD.UI.Sounds --version 0.1.0
```

The package id `SkyCD.UI.Sounds` is the project and assembly name, the packaged license is MIT, and `0.1.0` is the newest tag (`v0.1.0`), whose push triggers the `publish` job that sends the `.nupkg` to that feed.

### From source

There are no submodules, native build tools, or workloads to install, and the library needs only the current .NET SDK. `src/SkyCD.UI.Sounds/SkyCD.UI.Sounds.csproj` declares no package and no project reference, and the committed `packages.lock.json` records an empty dependency list, so nothing in the graph points at a host application, a plugin SDK, or a UI framework.

```sh
git clone https://github.com/SkyCD/SkyCD.UI.Sounds
cd SkyCD.UI.Sounds
dotnet restore SkyCD.UI.Sounds.slnx --locked-mode
dotnet pack src/SkyCD.UI.Sounds -c Release -o artifacts
```

Then add `artifacts` as a local feed and install from it:

```powershell
dotnet nuget add source "$PWD/artifacts" --name skycd-sounds-local
dotnet add package SkyCD.UI.Sounds --version 0.1.0
```

## Usage

Ask for a sound by event, never by file name or platform. `Play` is a plain static method with no UI framework behind it, so a window, a command handler, and a service all call it the same way.

```csharp
using SkyCD.UI.Sounds;

SystemSound.Play(SystemSoundKind.Complete);
SystemSound.Play(SystemSoundKind.Error);
```

The call returns immediately, so it is safe at the end of a long-running operation:

```csharp
public static void NotifyAfterImport(bool succeeded, bool canceled)
{
    if (canceled)
    {
        return;
    }

    SystemSound.Play(succeeded ? SystemSoundKind.DownloadComplete : SystemSoundKind.DeviceError);
}
```

The 49 kinds cover generic alerts (`Complete`, `Error`, `Warning`, `Information`, `Question`, `Bell`, `Attention`, `Alarm`, `Reminder`), messages and calls (`Message`, `InstantMessage`, `NewMail`, `SentMail`, `IncomingCall`, `OutgoingCall`, `BusyCall`), transfers and devices (`DownloadComplete`, `UploadComplete`, `DeviceAdded`, `DeviceRemoved`, `DeviceError`), network and power (`NetworkConnected`, `NetworkDisconnected`, `NetworkError`, `PowerConnected`, `PowerDisconnected`, `BatteryLow`, `BatteryCritical`, `BatteryFull`), sessions (`Login`, `Logout`, `ServiceLogin`, `ServiceLogout`, `Suspend`, `Resume`, `SuspendError`, `LidOpen`, `LidClose`), updates (`UpdateAvailable`, `UrgentUpdate`), and interface events (`Screenshot`, `CameraShutter`, `FileTrashed`, `TrashEmptied`, `VolumeChanged`, `WindowOpened`, `WindowClosed`, `ButtonPressed`, `ButtonReleased`).

Each kind maps to one name per platform in `src/SkyCD.UI.Sounds/Playback/SoundMapping.cs`, an `internal` type that the assembly exposes to its own test project and to nothing else, so a caller cannot select a platform name directly. The Linux events follow the [freedesktop.org Sound Naming specification](https://specifications.freedesktop.org/sound-naming/latest/), which lists most of those names as standard sounds, so a theme that implements the spec plays without any file this package carries:

| Platform | Mechanism |
| --- | --- |
| Windows | `PlaySoundW`, imported from `winmm.dll`, with a system sound alias and the `AsyncAliasWithoutDefault = 0x00010003` flags, which request an alias, return without waiting, and suppress the default sound. If that call reports failure, `MessageBeep` from `user32.dll` runs with the alert type of the resolved fallback kind: Error `0x10`, Question `0x20`, Warning `0x30`, Information `0x40`, otherwise `0`. |
| macOS | `/usr/bin/afplay /System/Library/Sounds/<name>.aiff`, using Apple's built-in sound names such as `Glass`, `Basso`, `Funk`, `Pop`, `Ping`. |
| Linux | `/usr/bin/canberra-gtk-play --id=<event>` for the active desktop theme, then `/usr/share/sounds/freedesktop/stereo/<event>.oga` through `/usr/bin/paplay` or `/usr/bin/pw-play`, then the same two steps for the fallback event. |

Only `SystemSound.Play(SystemSoundKind kind)` is public. It chooses the operating system at run time through `OperatingSystem.IsWindows()`, `IsMacOS()` and `IsLinux()`, so the two Windows imports are never reached elsewhere. It returns `void` and has nothing to await, dispose, or cancel: macOS and Linux work continues on a background task after the call returns, and the Linux fallback chain is walked until an event plays or a terminal kind is reached. `Play` throws `ArgumentOutOfRangeException` for an undefined enum value, which is the only case the caller sees. Otherwise failures are swallowed: absent binaries, a `Win32Exception`, `InvalidOperationException` or `IOException` while starting a process, and a non-zero exit code all end in silence. Five kinds are terminal and fall back to themselves (`Error`, `Warning`, `Information`, `Question`, `Bell`); the rest point at one of them, for example `Complete` to `Information` and `BatteryCritical` to `Error`. Several kinds intentionally share a sound, and `BatteryLow` and `BatteryCritical` share the Linux event `battery-low` while differing in the Windows and macOS names. The class holds no state between calls, so the caller needs no locking; the standard output and error streams of the helper processes are read and discarded.

## Testing & Quality

Commands as `.github/workflows/package.yml` ("Sounds package") runs them, in job order:

```sh
dotnet restore SkyCD.UI.Sounds.slnx --locked-mode
dotnet format SkyCD.UI.Sounds.slnx --verify-no-changes --no-restore --verbosity minimal
dotnet build SkyCD.UI.Sounds.slnx -c Release --no-restore
dotnet pack src/SkyCD.UI.Sounds -c Release --no-build -o artifacts
test "$GITHUB_REF_NAME" = "v$(dotnet msbuild src/SkyCD.UI.Sounds -getProperty:PackageVersion)"
dotnet restore SkyCD.UI.Sounds.slnx --locked-mode
dotnet test SkyCD.UI.Sounds.slnx -c Release --no-restore
```

The `package` job runs on `ubuntu-latest`, the `test` job on the `ubuntu-latest`, `windows-latest`, and `macos-latest` matrix, and `publish` runs on `ubuntu-latest` only for `v*` tags. The `package` and `test` jobs install the .NET SDK version the workflow pins, and the repository has no `global.json`. `Directory.Build.props` sets `RestorePackagesWithLockFile` and both projects commit a `packages.lock.json`, which is what the `--locked-mode` restore above relies on. `Nullable` and `ImplicitUsings` are enabled in both projects, and no `TreatWarningsAsErrors` is set anywhere. Tests use xUnit v3 `3.2.2` (exact-version bracket) with `Microsoft.NET.Test.Sdk` 18.11.0: one `[Fact]` plus two `[Theory]` members over all 49 enum values, so 99 executed cases on each operating system.

What the tests assert without audio hardware: every defined kind maps to a non-empty Windows alias, macOS name, and Linux event, every fallback chain terminates instead of cycling, `Play` accepts every defined kind on the runner's own platform, and an undefined value throws. What they cannot assert: that anyone hears anything. A call that finds no alias, no sound file, and no player still succeeds, and CI runners have no audio session, so the Play cases pass by staying silent. Real verification needs a desktop session with sound on, on each platform.

The workflow has no license, SBOM, or dependency-audit gate; the MIT terms are declared by `PackageLicenseExpression` and the packaged `LICENSE`, and the only extra gates are the tag-equality check and the `if-no-files-found: error` on the uploaded artifact.

## Contributing

- Report a bug at https://github.com/SkyCD/SkyCD.UI.Sounds/issues/new with the package version, the operating system and desktop session, and a minimal repro. For app-level symptoms, open the issue in the host repository https://github.com/SkyCD/SkyCD/issues.
- If no issue covers your fix, open one before writing code. Branch from `main` as `<issue>-<short-slug>` and keep one issue per branch.
- Commit messages begin with the issue number, for example `[2] Name platform sound mapping arguments`.
- PRs target `main`, start with `Fixes #<issue-number>: <issue title>`, and list the commands from `## Testing & Quality` that you ran.
- Run `dotnet format SkyCD.UI.Sounds.slnx --verify-no-changes` before committing, and keep both `packages.lock.json` files up to date, because CI restores with `--locked-mode`.
- New NuGet dependencies must pass the SkyCD license gate (permissive licenses only; GPL/LGPL/AGPL, SSPL-1.0, and CC-BY-NC are rejected): https://github.com/SkyCD/SkyCD/blob/main/docs/legal/dependency-policy.md
- This project is licensed under the MIT license in `LICENSE`. `src/` is original work, and the package bundles no third-party code, artwork or native library.
