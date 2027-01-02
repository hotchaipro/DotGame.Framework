// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using DotGame.ContentPipeline.Testing;
using DotGame.Framework.ContentPipeline.BuildTool.Graphics;
using Xunit;

namespace DotGame.Framework.ContentPipeline.Tests.Build;

/// <summary>
/// The line that lists a shader's declared parameters, which the framework checks a game's names and
/// types against.
/// </summary>
public sealed class ShaderParameterListTests
{
    private const string FragmentOnly = "[shader(\"pixel\")] float4 main(VertexOutput input) { }";

    private const string TimeReflection = """
        { "parameters": [
            { "name": "Time", "binding": { "kind": "uniform", "offset": 0 }, "type": { "kind": "scalar", "scalarType": "float32" } },
            { "name": "Image", "binding": { "kind": "descriptorTableSlot", "index": 1 }, "type": { "kind": "resource", "baseShape": "texture2D" } }
        ] }
        """;

    private const string Input = """

        Sampler2D Image;
        struct Input { float4 Position : SV_POSITION; float4 Color : COLOR0; float2 At : TEXCOORD0; float4 Data : TEXCOORD1; };

        """;

    [Fact]
    public void Compile_StartsTheGlslAndThePixelShadersMslWithTheList()
    {
        using var directory = new TestDirectory();
        string source = directory.WriteFile("glow.slang", "[shader(\"vertex\")] Out vs() { }\n" + FragmentOnly);
        directory.SetToolConfig("reflection", directory.WriteFile("reflection.txt", TimeReflection));
        var compiler = new ShaderCompiler { SlangC = Paths.FakeTool, SpirvCross = Paths.FakeTool, Spirv2Dxil = Paths.FakeTool };

        compiler.Compile(source, directory.Path_("out"), "glow", directory.Path_("obj"), ShaderTypes.Msl | ShaderTypes.Glsl);

        Assert.StartsWith("// Parameters: float Time\n", File.ReadAllText(directory.Path_("out", "glow.glsl")), StringComparison.Ordinal);
        Assert.StartsWith("// Parameters: float Time\n", File.ReadAllText(directory.Path_("out", "glow.frag.msl")), StringComparison.Ordinal);
        Assert.DoesNotContain("// Parameters:", File.ReadAllText(directory.Path_("out", "glow.vert.msl")), StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(directory.Path_("obj"), "*.json"));
    }

    [Fact]
    public void AShaderWithNoParameters_HasAnEmptyList()
    {
        Assert.Equal("// Parameters:\n", ShaderParameterList.FromReflection("""{ "parameters": [] }"""));
    }

    [Fact]
    public void TheRealCompiler_ListsEveryDeclaredParameter_UsedOrNot_WithItsType()
    {
        Assert.Equal(
            "// Parameters: float Time, int Count, float2 Origin, float4 Tint, float3 Axis, bool Enabled, uint Bits, float4x4 Transform, float[3] Steps, struct Nested",
            CompileForReal("""
                uniform float Time;
                uniform int Count;
                uniform float2 Origin;
                uniform float4 Tint;
                uniform float3 Axis;
                uniform bool Enabled;
                uniform uint Bits;
                uniform float4x4 Transform;
                uniform float Steps[3];
                struct Pair { float A; float B; };
                uniform Pair Nested;
                static const float Fixed = 2;
                """ + Input + """
                [shader("pixel")]
                float4 main(Input input) : SV_Target { return Image.Sample(input.At) * input.Color * input.Data * Time; }
                """));
    }

    [Fact]
    public void TheRealCompiler_ListsParameters_WhenTheShaderUsesNone()
    {
        Assert.Equal("// Parameters: float Time", CompileForReal("uniform float Time;" + Input + """
            [shader("pixel")]
            float4 main(Input input) : SV_Target { return Image.Sample(input.At) * input.Color * input.Data; }
            """));
    }

    [Fact]
    public void TheRealCompiler_ListsAConstantBuffersMembers_OnlyWithoutGlobalParameters()
    {
        const string Main = """
            [shader("pixel")]
            float4 main(Input input) : SV_Target { return Image.Sample(input.At) * input.Color * input.Data * Glow; }
            """;

        Assert.Equal("// Parameters: float Glow, float2 Size", CompileForReal("cbuffer Settings { float Glow; float2 Size; };" + Input + Main));
        Assert.Equal("// Parameters: float Time", CompileForReal("uniform float Time; cbuffer Settings { float Glow; float2 Size; };" + Input + Main));
    }

    // The list, which must be the same in the GLSL and the MSL
    private static string CompileForReal(string slang)
    {
        var compiler = new ShaderCompiler
        {
            SlangC = RealTools.Require("slangc"),
            SpirvCross = RealTools.Require("spirv-cross"),
            Spirv2Dxil = Paths.FakeTool,
        };
        using var directory = new TestDirectory();
        string source = directory.WriteFile("test.slang", slang);

        compiler.Compile(source, directory.Path_("out"), "test", directory.Path_("obj"), ShaderTypes.Msl | ShaderTypes.Glsl);

        string glsl = File.ReadLines(directory.Path_("out", "test.glsl")).First();
        Assert.Equal(glsl, File.ReadLines(directory.Path_("out", "test.frag.msl")).First());
        return glsl;
    }
}
