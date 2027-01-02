// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

namespace DotGame.Framework.Platform.Graphics;

/// <summary>A shader parameter's type: one for each overload of <c>ShaderParameter.SetValue</c>.</summary>
internal enum ShaderParameterType : byte
{
    /// <summary>A type no overload sets, such as <c>float3</c> or <c>bool</c>.</summary>
    Other,
    Float,
    Int,
    Float2,
    Float4,
}
