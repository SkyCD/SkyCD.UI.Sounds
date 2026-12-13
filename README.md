# SkyCD.UI.Sounds

Native desktop sound cues for .NET 10 applications on Windows, macOS, and Linux. Avalonia apps can call the API directly from a command, view model, or event handler.

```csharp
using SkyCD.UI.Sounds;

SystemSound.Play(SystemSoundKind.Complete);
SystemSound.Play(SystemSoundKind.Error);
```

Calls return without waiting for playback. Playback is best effort. Windows uses system sound aliases and alert sounds. macOS uses the built-in system sound files. Linux tries the active desktop theme through `canberra-gtk-play`, then looks for the sound in the freedesktop theme and tries `paplay` or `pw-play`. Events can share a fallback tone. Some machines have missing or disabled sounds.

Licensed under MIT.
