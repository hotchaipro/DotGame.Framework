// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

namespace DotGame.Framework.Desktop;

/// <summary>Which window system a <see cref="NativeWindowHandle"/> belongs to.</summary>
public enum NativeWindowKind
{
    /// <summary>There's no window, or the system isn't one of these.</summary>
    None,

    /// <summary>Windows: the handle is an <c>HWND</c>.</summary>
    Win32,

    /// <summary>macOS: the handle is an <c>NSWindow*</c>.</summary>
    Cocoa,

    /// <summary>Linux with X11: the handle is a <c>Window</c>, an ID, and the display a <c>Display*</c>.</summary>
    X11,

    /// <summary>Linux with Wayland: the handle is a <c>wl_surface*</c>, and the display a <c>wl_display*</c>.</summary>
    Wayland,
}
