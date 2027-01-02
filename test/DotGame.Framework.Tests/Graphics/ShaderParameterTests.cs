// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using DotGame.Framework.Graphics;
using DotGame.Framework.Platform;
using DotGame.Framework.Platform.Graphics;
using Xunit;

namespace DotGame.Framework.Tests.Graphics;

/// <summary>
/// A shader's parameters are checked by name and type against what its source declares, the same on
/// every platform.
/// </summary>
public sealed class ShaderParameterTests
{
    private const string Declared = "// Parameters: float Time, int Count, float2 Origin, float4 Tint, float3 Axis, bool Enabled, float4x4 Transform, float[3] Steps\nshader code";

    private sealed class FakeParameter : IShaderParameterStrategy
    {
        public object? Value { get; private set; }

        public int Calls { get; private set; }

        public float LastFloat { get; private set; }

        public void SetValue(float value)
        {
            this.Calls++;
            this.LastFloat = value;
        }

        public void SetValue(int value) => this.Set(value);

        public void SetValue(Vector2 value) => this.Set(value);

        public void SetValue(Vector4 value) => this.Set(value);

        private void Set(object value)
        {
            this.Calls++;
            this.Value = value;
        }
    }

    private sealed class FakeShader : IShaderStrategy
    {
        public Dictionary<string, FakeParameter> Parameters { get; } = [];

        public Strategy<IShaderParameterStrategy> GetParameter(
            string name)
        {
            var parameter = new FakeParameter();
            this.Parameters[name] = parameter;
            return new Strategy<IShaderParameterStrategy>(parameter);
        }
    }

    private readonly FakeShader _platform = new();

    private Shader NewShader(string text = Declared) =>
        new(new Strategy<IShaderStrategy>(this._platform), ShaderParameterSet.Parse(text, "Shaders/test"));

    private static void Set(ShaderParameter parameter, string type)
    {
        switch (type)
        {
            case "float":
                parameter.SetValue(1f);
                break;
            case "int":
                parameter.SetValue(1);
                break;
            case "float2":
                parameter.SetValue(Vector2.One);
                break;
            case "float4":
                parameter.SetValue(Vector4.One);
                break;
        }
    }

    [Theory]
    [InlineData("Missing")]
    [InlineData("time")]
    [InlineData("")]
    public void GetParameter_OfANameTheShaderDoesntDeclare_Throws(string name)
    {
        var error = Assert.Throws<ArgumentException>(() => this.NewShader().GetParameter(name));

        Assert.Equal("name", error.ParamName);
        Assert.Contains($"'{name}'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Time, Count, Origin", error.Message, StringComparison.Ordinal);
        Assert.Empty(this._platform.Parameters);
    }

    [Fact]
    public void GetParameter_OfAShaderWithNone_SaysSo()
    {
        var error = Assert.Throws<ArgumentException>(() => this.NewShader("// Parameters:\n").GetParameter("Time"));

        Assert.Contains("It has none.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetParameter_OfNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => this.NewShader().GetParameter(null!));
    }

    [Fact]
    public void GetParameter_AfterTheShaderIsReleased_Throws()
    {
        var shader = this.NewShader();
        ((IDisposable)shader).Dispose();

        Assert.Throws<ObjectDisposedException>(() => shader.GetParameter("Time"));
    }

    [Theory]
    [InlineData("Time", "float")]
    [InlineData("Count", "int")]
    [InlineData("Origin", "float2")]
    [InlineData("Tint", "float4")]
    [InlineData("Axis", "float3")]
    [InlineData("Enabled", "bool")]
    [InlineData("Transform", "float4x4")]
    [InlineData("Steps", "float[3]")]
    public void SetValue_TakesOnlyTheDeclaredType(string name, string declared)
    {
        var parameter = this.NewShader().GetParameter(name);
        var platform = this._platform.Parameters[name];

        int expected = 0;
        foreach (string passed in new[] { "float", "int", "float2", "float4" })
        {
            if (passed == declared)
            {
                Set(parameter, passed);
                expected++;
            }
            else
            {
                var error = Assert.Throws<InvalidOperationException>(() => Set(parameter, passed));
                Assert.Contains($"'{name}'", error.Message, StringComparison.Ordinal);
                Assert.Contains(declared, error.Message, StringComparison.Ordinal);
            }

            Assert.Equal(expected, platform.Calls);
        }
    }

    [Fact]
    public void SetValue_AllocatesNothing()
    {
        var parameter = this.NewShader().GetParameter("Time");
        parameter.SetValue(0f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++)
        {
            parameter.SetValue((float)i);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(999f, this._platform.Parameters["Time"].LastFloat);
    }

    [Theory]
    [InlineData("// Parameters: float Time")]
    [InlineData("// Parameters: float Time\nrest")]
    [InlineData("// Parameters: float Time\r\nrest")]
    public void Parse_ReadsOnlyTheFirstLine(string text)
    {
        var set = ShaderParameterSet.Parse(text, "key");

        Assert.True(set.TryGet("Time", out var declaration));
        Assert.Equal(new ShaderParameterSet.Declaration(ShaderParameterType.Float, "float"), declaration);
        Assert.False(set.TryGet("rest", out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#ifdef FRAGMENT\n// Parameters: float Time\n#endif")]
    public void Parse_OfAShaderFromAnOlderPipeline_SaysToBuildItAgain(string? text)
    {
        var error = Assert.Throws<InvalidDataException>(() => ShaderParameterSet.Parse(text, "Shaders/wave"));

        Assert.Contains("'Shaders/wave'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Build it again", error.Message, StringComparison.Ordinal);
    }
}
