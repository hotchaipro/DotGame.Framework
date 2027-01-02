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
        public List<float> Floats { get; } = new(2000);

        public List<int> Ints { get; } = new(2000);

        public List<Vector2> Vector2s { get; } = new(2000);

        public List<Vector4> Vector4s { get; } = new(2000);

        public int Calls => this.Floats.Count + this.Ints.Count + this.Vector2s.Count + this.Vector4s.Count;

        public void SetValue(float value) => this.Floats.Add(value);

        public void SetValue(int value) => this.Ints.Add(value);

        public void SetValue(Vector2 value) => this.Vector2s.Add(value);

        public void SetValue(Vector4 value) => this.Vector4s.Add(value);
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

    [Theory]
    [InlineData("Missing")]
    [InlineData("time")]
    [InlineData("")]
    public void GetParameter_OfANameTheShaderDoesntDeclare_Throws(string name)
    {
        var error = Assert.Throws<ArgumentException>(() => this.NewShader().GetParameter<float>(name));

        Assert.Equal("name", error.ParamName);
        Assert.Contains($"'{name}'", error.Message, StringComparison.Ordinal);
        Assert.Contains("Time, Count, Origin", error.Message, StringComparison.Ordinal);
        Assert.Empty(this._platform.Parameters);
    }

    [Fact]
    public void GetParameter_OfAShaderWithNone_SaysSo()
    {
        var error = Assert.Throws<ArgumentException>(() => this.NewShader("// Parameters:\n").GetParameter<float>("Time"));

        Assert.Contains("It has none.", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void GetParameter_OfNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => this.NewShader().GetParameter<float>(null!));
    }

    [Fact]
    public void GetParameter_AfterTheShaderIsReleased_Throws()
    {
        var shader = this.NewShader();
        ((IDisposable)shader).Dispose();

        Assert.Throws<ObjectDisposedException>(() => shader.GetParameter<float>("Time"));
    }

    [Fact]
    public void SetValue_PassesTheValueToThePlatformAsItsType()
    {
        var shader = this.NewShader();

        shader.GetParameter<float>("Time").SetValue(1.5f);
        shader.GetParameter<int>("Count").SetValue(-7);
        shader.GetParameter<Vector2>("Origin").SetValue(new Vector2(1, 2));
        shader.GetParameter<Vector4>("Tint").SetValue(new Vector4(1, 2, 3, 4));

        Assert.Equal([1.5f], this._platform.Parameters["Time"].Floats);
        Assert.Equal([-7], this._platform.Parameters["Count"].Ints);
        Assert.Equal([new Vector2(1, 2)], this._platform.Parameters["Origin"].Vector2s);
        Assert.Equal([new Vector4(1, 2, 3, 4)], this._platform.Parameters["Tint"].Vector4s);
        Assert.All(this._platform.Parameters.Values, parameter => Assert.Equal(1, parameter.Calls));
    }

    [Fact]
    public void SetValue_OfAWholeNumber_SetsAFloatParameter()
    {
        this.NewShader().GetParameter<float>("Time").SetValue(1);

        Assert.Equal([1f], this._platform.Parameters["Time"].Floats);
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
    public void GetParameter_TakesOnlyTheDeclaredType(string name, string declared)
    {
        Check<float>("float");
        Check<int>("int");
        Check<Vector2>("float2");
        Check<Vector4>("float4");

        void Check<T>(string asked)
            where T : unmanaged
        {
            var shader = this.NewShader();
            if (asked == declared)
            {
                Assert.NotNull(shader.GetParameter<T>(name));
                return;
            }

            var error = Assert.Throws<InvalidOperationException>(() => shader.GetParameter<T>(name));
            Assert.Contains($"'{name}' as {declared},", error.Message, StringComparison.Ordinal);
            Assert.Contains($"as {asked}.", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void GetParameter_OfATypeNoParameterHas_Throws()
    {
        // A type argument the build can't see, as rule DG0008 stops one that it can
        Check<double>("Time");
        Check<uint>("Count");
        Check<Vector3>("Axis");
        Check<Matrix4x4>("Transform");

        void Check<T>(string name)
            where T : unmanaged
        {
            var error = Assert.Throws<NotSupportedException>(() => this.NewShader().GetParameter<T>(name));
            Assert.Contains("use float, int, Vector2 or Vector4", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void SetValue_AllocatesNothing()
    {
        var shader = this.NewShader();
        var time = shader.GetParameter<float>("Time");
        var count = shader.GetParameter<int>("Count");
        var origin = shader.GetParameter<Vector2>("Origin");
        var tint = shader.GetParameter<Vector4>("Tint");
        SetAll(0);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 1; i <= 1000; i++)
        {
            SetAll(i);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(1000f, this._platform.Parameters["Time"].Floats[^1]);

        void SetAll(int value)
        {
            time.SetValue(value);
            count.SetValue(value);
            origin.SetValue(new Vector2(value));
            tint.SetValue(new Vector4(value));
        }
    }

    [Theory]
    [InlineData("// Parameters: float Time")]
    [InlineData("// Parameters: float Time\nrest")]
    [InlineData("// Parameters: float Time\r\nrest")]
    public void Parse_ReadsOnlyTheFirstLine(string text)
    {
        var set = ShaderParameterSet.Parse(text, "key");

        Assert.True(set.TryGet("Time", out string? type));
        Assert.Equal("float", type);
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
