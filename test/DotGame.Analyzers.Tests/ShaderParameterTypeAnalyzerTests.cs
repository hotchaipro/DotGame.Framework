// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace DotGame.Analyzers.Tests;

public sealed class ShaderParameterTypeAnalyzerTests
{
    private const string Framework = """
        namespace DotGame.Framework.Graphics
        {
            public class ShaderParameter<T> where T : unmanaged { }
            public class Shader
            {
                public ShaderParameter<T> GetParameter<T>(string name) where T : unmanaged => null;
            }
        }

        namespace Other
        {
            public class Shader { public T GetParameter<T>(string name) => default; }
        }
        """;

    private static ImmutableArray<Diagnostic> Analyze(
        string body)
    {
        var references = new List<MetadataReference>();
        foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        string source = $$"""
            using System;
            using System.Numerics;
            using DotGame.Framework.Graphics;
            enum Mode { A }
            class MyGame
            {
                {{body}}
            }
            """;
        var compilation = CSharpCompilation.Create(
            "Sample",
            [CSharpSyntaxTree.ParseText(Framework), CSharpSyntaxTree.ParseText(source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
        Assert.True(errors.Length == 0, string.Join("\n", errors.Select(d => d.ToString())));

        return compilation
            .WithAnalyzers([new ShaderParameterTypeAnalyzer()])
            .GetAnalyzerDiagnosticsAsync()
            .GetAwaiter()
            .GetResult();
    }

    [Theory]
    [InlineData("double")]
    [InlineData("bool")]
    [InlineData("uint")]
    [InlineData("Mode")]
    [InlineData("System.Numerics.Vector3")]
    [InlineData("System.Numerics.Matrix4x4")]
    public void ATypeNoParameterHasIsAnError(string type)
    {
        var diagnostic = Assert.Single(Analyze($"void Load(Shader shader) => shader.GetParameter<{type}>(\"A\");"));

        Assert.Equal("DG0008", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Contains($"'{type}'", diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("float")]
    [InlineData("int")]
    [InlineData("Vector2")]
    [InlineData("Vector4")]
    public void ASupportedTypeIsFine(string type)
    {
        Assert.Empty(Analyze($"void Load(Shader shader) => shader.GetParameter<{type}>(\"A\");"));
    }

    [Fact]
    public void AMethodGroupIsChecked()
    {
        Assert.Equal("DG0008", Assert.Single(Analyze("Func<string, ShaderParameter<double>> Load(Shader shader) => shader.GetParameter<double>;")).Id);
    }

    [Fact]
    public void ATypeParameterIsFine()
    {
        Assert.Empty(Analyze("ShaderParameter<T> Load<T>(Shader shader) where T : unmanaged => shader.GetParameter<T>(\"A\");"));
    }

    [Fact]
    public void AnotherTypesMethodIsFine()
    {
        Assert.Empty(Analyze("void Load(Other.Shader shader) => shader.GetParameter<double>(\"A\");"));
    }
}
