// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Android.Util;
using DotGame.Framework;
using DotGame.Framework.Input;

namespace TextInputTest;

/// <summary>
/// Checks, against Android's own text field, that a <see cref="TextInput"/> has the text the game
/// gave it and reports only the player's changes. Each check is a line in the log, which
/// test/android/text-input.sh reads; it types the last check's text.
/// </summary>
internal sealed class TextInputTestGame : Game
{
    private const string Tag = "TextInputTest";

    // The field is on Android's thread: how long its answers are given to arrive
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan TypingTimeout = TimeSpan.FromSeconds(20);

    private static readonly (TextInputType Type, string Text)[] Cases =
    [
        (TextInputType.Text, "Player 42"),
        (TextInputType.Email, "a@example.com"),
        (TextInputType.Url, "https://example.com"),
        (TextInputType.Number, "1234"),
        (TextInputType.Decimal, "-12.5"),
        (TextInputType.Phone, "555"),
        (TextInputType.Search, "blue"),
        (TextInputType.Password, "secret"),
    ];

    private readonly List<(TextInput Input, string Text)> _inputs = new();
    private int _step;
    private int _changes;
    private int _failures;
    private TimeSpan _stepEnd;

    protected override Task OnStart()
    {
        // As a game makes them: the text given before the field has ever been shown
        foreach (var (type, text) in Cases)
        {
            var input = this.Input.CreateTextInput();
            input.TextChanged += (_, _) => this._changes++;
            input.InputType = type;
            input.MaxLength = 24;
            input.Text = text;
            this._inputs.Add((input, text));
        }

        this.NextStep(Settle);
        return Task.CompletedTask;
    }

    protected override void OnUpdate()
    {
        var typed = this._inputs.Count > 0 ? this._inputs[0].Input : null;
        const string TypedText = "Player 42Zed";

        // The typing check ends as soon as its text is there
        if ((this.Time.Total < this._stepEnd) && ((this._step != 3) || (typed?.Text != TypedText)))
        {
            return;
        }

        switch (this._step)
        {
            case 1:
                this.CheckTexts("created with text");
                foreach (var (input, _) in this._inputs)
                {
                    // A type that takes every case's characters, and isn't the one it has
                    input.InputType = (input.InputType == TextInputType.Text) ? TextInputType.Search : TextInputType.Text;
                }

                this.NextStep(Settle);
                break;

            case 2:
                this.CheckTexts("after its type changed");
                typed!.Focus();
                Log.Info(Tag, "type Zed");
                this.NextStep(TypingTimeout);
                break;

            case 3:
                this.Check("typed at its end", typed!.Text, TypedText);
                Log.Info(Tag, $"done, {this._failures} failed");
                this.NextStep(TimeSpan.MaxValue);
                break;
        }
    }

    private void NextStep(
        TimeSpan duration)
    {
        this._step++;
        this._stepEnd = (duration == TimeSpan.MaxValue) ? duration : this.Time.Total + duration;
    }

    private void CheckTexts(
        string name)
    {
        for (int i = 0; i < this._inputs.Count; i++)
        {
            this.Check($"{Cases[i].Type} {name}", this._inputs[i].Input.Text, this._inputs[i].Text);
        }

        this.Check($"no change reported {name}", this._changes.ToString(), "0");
    }

    private void Check(
        string name,
        string actual,
        string expected)
    {
        if (actual == expected)
        {
            Log.Info(Tag, $"ok   {name}");
            return;
        }

        this._failures++;
        Log.Info(Tag, $"FAIL {name}: expected '{expected}', got '{actual}'");
    }
}
