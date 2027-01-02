// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Desktop.Graphics;

/// <summary>
/// A parameter the shader declares but the compiler removed as unused, so it has no place in the
/// uniform buffer: setting it does nothing. It's a class of its own so that setting a parameter the
/// shader uses needn't check.
/// </summary>
internal sealed class UnusedShaderParameterStrategy : IShaderParameterStrategy
{
    public void SetValue(
        float value)
    {
    }

    public void SetValue(
        int value)
    {
    }

    public void SetValue(
        Vector2 value)
    {
    }

    public void SetValue(
        Vector4 value)
    {
    }
}
