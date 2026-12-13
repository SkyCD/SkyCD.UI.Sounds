using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SkyCD.UI.Sounds.Playback;

namespace SkyCD.UI.Sounds;

/// <summary>Plays desktop sounds using the operating system's available sound facilities.</summary>
public static class SystemSound
{
    private const uint AsyncAliasWithoutDefault = 0x00010003;

    /// <summary>Requests a sound and returns without waiting for playback.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The sound kind is undefined.</exception>
    public static void Play(SystemSoundKind kind)
    {
        var sound = SoundMapping.Get(kind);
        if (OperatingSystem.IsWindows())
        {
            if (!PlaySound(sound.WindowsAlias, IntPtr.Zero, AsyncAliasWithoutDefault))
            {
                _ = MessageBeep(GetWindowsAlert(kind));
            }
        }
        else if (OperatingSystem.IsMacOS())
        {
            _ = TryPlayAsync("/usr/bin/afplay", $"/System/Library/Sounds/{sound.MacSound}.aiff");
        }
        else if (OperatingSystem.IsLinux())
        {
            _ = PlayLinuxAsync(kind);
        }
    }

    private static uint GetWindowsAlert(SystemSoundKind kind)
    {
        var fallback = SoundMapping.Get(kind).Fallback;
        return fallback == kind
            ? kind switch
            {
                SystemSoundKind.Error => 0x10,
                SystemSoundKind.Question => 0x20,
                SystemSoundKind.Warning => 0x30,
                SystemSoundKind.Information => 0x40,
                _ => 0,
            }
            : GetWindowsAlert(fallback);
    }

    private static async Task PlayLinuxAsync(SystemSoundKind kind)
    {
        while (true)
        {
            var sound = SoundMapping.Get(kind);
            if (await TryPlayAsync("/usr/bin/canberra-gtk-play", $"--id={sound.LinuxEvent}").ConfigureAwait(false)
                || await TryPlayFreedesktopFileAsync(sound.LinuxEvent).ConfigureAwait(false)
                || sound.Fallback == kind)
            {
                return;
            }

            kind = sound.Fallback;
        }
    }

    private static async Task<bool> TryPlayFreedesktopFileAsync(string soundEvent)
    {
        var path = $"/usr/share/sounds/freedesktop/stereo/{soundEvent}.oga";
        return File.Exists(path)
            && (await TryPlayAsync("/usr/bin/paplay", path).ConfigureAwait(false)
                || await TryPlayAsync("/usr/bin/pw-play", path).ConfigureAwait(false));
    }

    private static async Task<bool> TryPlayAsync(string executable, string argument)
    {
        if (!File.Exists(executable))
        {
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            startInfo.ArgumentList.Add(argument);

            using var process = Process.Start(startInfo);
            if (process is null)
            {
                return false;
            }

            await Task.WhenAll(
                process.StandardOutput.BaseStream.CopyToAsync(Stream.Null),
                process.StandardError.BaseStream.CopyToAsync(Stream.Null),
                process.WaitForExitAsync()).ConfigureAwait(false);

            return process.ExitCode == 0;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(string sound, IntPtr module, uint flags);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MessageBeep(uint type);
}
