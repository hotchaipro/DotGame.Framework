// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Collections.Generic;

namespace DotGame.Framework.Platform.Common.Graphics;

/// <summary>
/// How the two stages of a shader with a vertex shader of its own share its parameters.
/// </summary>
internal static class ShaderStages
{
    /// <summary>
    /// The parameter the sprite batch sets itself: the projection from a game's coordinates, which a
    /// vertex shader multiplies positions by.
    /// </summary>
    internal const string ProjectionName = "MatrixTransform";

    /// <summary>The size of the projection, a float4x4.</summary>
    internal const int ProjectionSize = 64;

    /// <summary>
    /// Whether the vertex stage reads the same buffer of parameters as the pixel stage, so one copy of
    /// the values does for both. Slang puts a shader's global uniforms in one buffer, laid out the same
    /// in each stage that uses any of them. A pixel stage that uses none has no buffer.
    /// </summary>
    /// <param name="vertex">Each parameter's offset in the vertex stage's buffer.</param>
    /// <param name="pixel">Each parameter's offset in the pixel stage's buffer.</param>
    internal static bool ShareParameters<T>(
        Dictionary<string, T> vertex,
        Dictionary<string, T> pixel)
        where T : struct, IEquatable<T>
    {
        if (vertex.Count == 0)
        {
            return false;
        }

        if (pixel.Count == 0)
        {
            return true;
        }

        if (vertex.Count != pixel.Count)
        {
            return false;
        }

        foreach (var (name, offset) in vertex)
        {
            if (!pixel.TryGetValue(name, out var pixelOffset) || !offset.Equals(pixelOffset))
            {
                return false;
            }
        }

        return true;
    }
}
