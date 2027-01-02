// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using DotGame.Framework.Platform.Common.Graphics;
using Xunit;

namespace DotGame.Framework.Tests.Graphics;

/// <summary>
/// When a shader's own vertex shader gets the parameters a game sets: when it reads the buffer the
/// pixel shader does, which is where their values are.
/// </summary>
public sealed class ShaderStagesTests
{
    private static Dictionary<string, int> Layout(
        params (string Name, int Offset)[] parameters)
    {
        var layout = new Dictionary<string, int>();
        foreach (var (name, offset) in parameters)
        {
            layout.Add(name, offset);
        }

        return layout;
    }

    [Fact]
    public void StagesThatReadTheSameBuffer_ShareIt()
    {
        Assert.True(ShaderStages.ShareParameters(
            Layout(("Time", 0), ("MatrixTransform", 16), ("Offset", 80)),
            Layout(("Offset", 80), ("Time", 0), ("MatrixTransform", 16))));
    }

    [Fact]
    public void APixelShaderWithNoParameters_LeavesThemToTheVertexShader()
    {
        Assert.True(ShaderStages.ShareParameters(Layout(("MatrixTransform", 0), ("Offset", 64)), Layout()));
    }

    [Fact]
    public void AVertexShaderWithNoParameters_GetsNone()
    {
        Assert.False(ShaderStages.ShareParameters(Layout(), Layout(("Time", 0))));
        Assert.False(ShaderStages.ShareParameters(Layout(), Layout()));
    }

    /// <summary>One copy of the values would put the projection over the pixel shader's.</summary>
    [Fact]
    public void StagesWithABufferEach_ShareNothing()
    {
        Assert.False(ShaderStages.ShareParameters(Layout(("MatrixTransform", 0)), Layout(("Tint", 0))));
        Assert.False(ShaderStages.ShareParameters(Layout(("MatrixTransform", 0)), Layout(("MatrixTransform", 0), ("Tint", 64))));
        Assert.False(ShaderStages.ShareParameters(Layout(("MatrixTransform", 0), ("Time", 64)), Layout(("MatrixTransform", 16), ("Time", 0))));
    }
}
