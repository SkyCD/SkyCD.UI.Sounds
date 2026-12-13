using SkyCD.UI.Sounds.Playback;
using Xunit;

namespace SkyCD.UI.Sounds.Tests;

public sealed class SystemSoundTests
{
    public static TheoryData<SystemSoundKind> SoundKinds => new(Enum.GetValues<SystemSoundKind>());

    [Theory]
    [MemberData(nameof(SoundKinds))]
    public void PlayAcceptsEveryDefinedKind(SystemSoundKind kind)
    {
        SystemSound.Play(kind);
    }

    [Theory]
    [MemberData(nameof(SoundKinds))]
    public void EachKindHasPlatformMappingsAndATerminatingFallback(SystemSoundKind kind)
    {
        var visited = new HashSet<SystemSoundKind>();
        while (visited.Add(kind))
        {
            var mapping = SoundMapping.Get(kind);
            Assert.False(string.IsNullOrWhiteSpace(mapping.WindowsAlias));
            Assert.False(string.IsNullOrWhiteSpace(mapping.MacSound));
            Assert.False(string.IsNullOrWhiteSpace(mapping.LinuxEvent));

            if (mapping.Fallback == kind)
            {
                return;
            }

            kind = mapping.Fallback;
        }

        Assert.Fail($"Fallback for {kind} contains a cycle.");
    }

    [Fact]
    public void PlayRejectsUnknownKind()
    {
        Assert.Throws<ArgumentOutOfRangeException>("kind", () => SystemSound.Play((SystemSoundKind)(-1)));
    }
}
