// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

namespace DotGame.Framework.Desktop;

/// <summary>
/// The system's own handle for the game's window, to pass to native code such as a file dialog, and
/// which window system it belongs to. The window stays the engine's: don't destroy it.
/// </summary>
public readonly record struct NativeWindowHandle
{
    internal NativeWindowHandle(
        NativeWindowKind kind,
        nint handle,
        nint display = 0)
    {
        this.Kind = kind;
        this.Handle = handle;
        this.Display = display;
    }

    /// <summary>The window system, which says what <see cref="Handle"/> and <see cref="Display"/> are.</summary>
    public NativeWindowKind Kind { get; }

    /// <summary>The window: an <c>HWND</c>, <c>NSWindow*</c>, X11 <c>Window</c> or <c>wl_surface*</c>.</summary>
    public nint Handle { get; }

    /// <summary>
    /// The connection to the display server that the window belongs to, on Linux: an X11 <c>Display*</c>
    /// or a <c>wl_display*</c>. Zero on Windows and macOS.
    /// </summary>
    public nint Display { get; }
}
