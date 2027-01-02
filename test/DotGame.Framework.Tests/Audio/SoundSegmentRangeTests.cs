// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using DotGame.Framework.Audio;
using DotGame.Framework.Platform;
using DotGame.Framework.Platform.Audio;
using Xunit;

namespace DotGame.Framework.Tests.Audio;

/// <summary>
/// A voice's segment has to be inside its sound, but for the few milliseconds that encoding can take
/// off a sound's end. The sound lasts a second.
/// </summary>
public sealed class SoundSegmentRangeTests : IAudioServiceStrategy, IVoiceStrategy
{
    private readonly AudioService _audio;
    private readonly Sound _sound = new(new Strategy<ISoundStrategy>(new FakeSound()));
    private int _voices;

    public SoundSegmentRangeTests()
    {
        this._audio = new AudioService(new Strategy<IAudioServiceStrategy>(this));
    }

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(400, 600)]
    [InlineData(400, 605)]
    [InlineData(0, 1010)]
    public void A_segment_in_the_sound_is_made(
        int offset,
        int duration)
    {
        this._audio.CreateVoice(this._sound, TimeSpan.FromMilliseconds(offset), TimeSpan.FromMilliseconds(duration));

        Assert.Equal(1, this._voices);
    }

    [Theory]
    [InlineData(0, 1011, "duration")]
    [InlineData(400, 650, "duration")]
    [InlineData(1500, 10, "offset")]
    public void A_segment_past_the_end_is_refused(
        int offset,
        int duration,
        string parameter)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            this._audio.CreateVoice(this._sound, TimeSpan.FromMilliseconds(offset), TimeSpan.FromMilliseconds(duration)));

        Assert.Equal(parameter, error.ParamName);
        Assert.Equal(0, this._voices);
    }

    [Fact]
    public void Times_as_large_as_they_go_are_refused_too()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => this._audio.CreateVoice(this._sound, TimeSpan.Zero, TimeSpan.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => this._audio.CreateVoice(this._sound, TimeSpan.MaxValue, TimeSpan.MaxValue));
    }

    Task IAudioServiceStrategy.OnInitialize() => Task.CompletedTask;

    Strategy<IVolumeControlStrategy> IAudioServiceStrategy.MasterVolumeControl => throw new NotSupportedException();

    Strategy<IVolumeControlStrategy> IAudioServiceStrategy.CreateVolumeControl() => throw new NotSupportedException();

    Strategy<IVoiceStrategy> IAudioServiceStrategy.CreateVoice(
        Strategy<ISoundStrategy> sound,
        TimeSpan offset,
        TimeSpan duration)
    {
        this._voices++;
        return new Strategy<IVoiceStrategy>(this);
    }

    bool IAudioServiceStrategy.ShouldPlayMusic() => true;

    bool IVoiceStrategy.IsPlaying => false;

    void IVoiceStrategy.SetVolumeControl(Strategy<IVolumeControlStrategy>? volumeControl)
    {
    }

    void IVoiceStrategy.SetLooping(bool isLooping)
    {
    }

    void IVoiceStrategy.SetPlaybackRate(float rate)
    {
    }

    void IVoiceStrategy.Play()
    {
    }

    void IVoiceStrategy.Stop()
    {
    }

    void IVoiceStrategy.Pause()
    {
    }

    public void Dispose()
    {
    }

    private sealed class FakeSound : ISoundStrategy
    {
        public TimeSpan Duration => TimeSpan.FromSeconds(1);

        public void Dispose()
        {
        }
    }
}
