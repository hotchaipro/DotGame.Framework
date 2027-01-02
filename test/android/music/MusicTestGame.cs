// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Threading;
using System.Threading.Tasks;
using Android.Util;
using DotGame.Framework;
using DotGame.Framework.Audio;
using DotGame.Framework.Diagnostics;

namespace MusicTest;

/// <summary>
/// Plays, stops and unloads music over and over, against Android's own audio track and threads.
/// A failure in the background ends a Debug build, and is counted in a Release one. Each line in
/// the log is read by test/android/music.sh.
/// </summary>
internal sealed class MusicTestGame : Game
{
    private const string Tag = "MusicTest";
    private const int Rounds = 300;

    // How long each round plays before it stops: not at all, while it's still loading, and once
    // it's sounding
    private static readonly int[] PlayMilliseconds = [0, 1, 20, 60, 150];

    private bool _started;
    private int _failures;

    protected override void OnUpdate()
    {
        if (!this._started)
        {
            this._started = true;
            Trace.NonFatalException += this.OnNonFatal;
            _ = this.RunAsync();
        }
    }

    private async Task RunAsync()
    {
        try
        {
            for (int round = 0; round < Rounds; round++)
            {
                var music = await this.Content.LoadAsync<Music>("Music/loop");

                // Every other group of rounds prepares it first, so that Stop keeps its buffers
                bool isPrepared = ((round / PlayMilliseconds.Length) % 2) == 1;
                if (isPrepared)
                {
                    await music.PrepareAsync(loop: true);
                }

                music.Play(loop: true);
                if (!music.IsPlaying)
                {
                    this.Fail("the system refused to play");
                    break;
                }

                int playMilliseconds = PlayMilliseconds[round % PlayMilliseconds.Length];
                if (playMilliseconds > 0)
                {
                    await Task.Delay(playMilliseconds);
                }

                music.Stop();
                await this.Content.UnloadAsync(music);

                if (((round + 1) % 50) == 0)
                {
                    Log.Info(Tag, $"round {round + 1}");
                }
            }

            // The last releases, in the background
            await Task.Delay(1000);
        }
        catch (Exception exception)
        {
            this.Fail(exception.ToString());
        }

        Log.Info(Tag, $"done, {Volatile.Read(ref this._failures)} failed");
    }

    private void OnNonFatal(
        object? sender,
        NonFatalExceptionEventArgs e)
    {
        this.Fail(e.Exception.ToString());
    }

    private void Fail(
        string message)
    {
        Interlocked.Increment(ref this._failures);
        Log.Info(Tag, $"FAIL {message.ReplaceLineEndings(" | ")}");
    }
}
