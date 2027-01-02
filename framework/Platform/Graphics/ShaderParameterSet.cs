// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using System.IO;

namespace DotGame.Framework.Platform.Graphics;

/// <summary>
/// The parameters a shader's source declares, which the content pipeline writes as the first line of
/// its GLSL and its pixel shader's MSL:
/// <code>// Parameters: float Time, float2 Origin</code>
/// </summary>
/// <remarks>
/// A compiled shader can't tell a mistaken name from a parameter the compiler removed as unused, and
/// what's removed varies by platform and driver. This list is the same on all of them.
/// </remarks>
internal sealed class ShaderParameterSet
{
    private const string Prefix = "// Parameters:";

    private readonly Dictionary<string, Declaration> _declarations;

    private ShaderParameterSet(
        Dictionary<string, Declaration> declarations)
    {
        this._declarations = declarations;
    }

    /// <summary>A parameter's type, and its name in Slang.</summary>
    internal readonly record struct Declaration(ShaderParameterType Type, string TypeName);

    internal bool TryGet(
        string name,
        out Declaration declaration)
    {
        return this._declarations.TryGetValue(name, out declaration);
    }

    /// <summary>The names, for an error message.</summary>
    internal string DescribeNames()
    {
        return this._declarations.Count == 0
            ? "It has none."
            : $"It has {string.Join(", ", this._declarations.Keys)}.";
    }

    /// <summary>
    /// Reads the parameters from a compiled shader's text, of which only the first line matters.
    /// </summary>
    /// <param name="shaderText">The shader's GLSL or its pixel shader's MSL, or just its first line.</param>
    /// <param name="contentKey">The shader's content key, for an error message.</param>
    internal static ShaderParameterSet Parse(
        string? shaderText,
        string contentKey)
    {
        var line = shaderText.AsSpan();
        int end = line.IndexOfAny('\r', '\n');
        if (end >= 0)
        {
            line = line[..end];
        }

        if (!line.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"The shader '{contentKey}' doesn't list its parameters, so it was compiled by an older content pipeline. Build it again with this version's.");
        }

        var declarations = new Dictionary<string, Declaration>(StringComparer.Ordinal);
        var rest = line[Prefix.Length..].Trim();
        while (!rest.IsEmpty)
        {
            int comma = rest.IndexOf(',');
            var item = comma < 0 ? rest : rest[..comma];
            rest = comma < 0 ? default : rest[(comma + 1)..].TrimStart();

            int space = item.IndexOf(' ');
            if (space <= 0)
            {
                throw new InvalidDataException($"The shader '{contentKey}' has a parameter that can't be read: '{item}'.");
            }

            string typeName = item[..space].ToString();
            var type = typeName switch
            {
                "float" => ShaderParameterType.Float,
                "int" => ShaderParameterType.Int,
                "float2" => ShaderParameterType.Float2,
                "float4" => ShaderParameterType.Float4,
                _ => ShaderParameterType.Other,
            };
            declarations[item[(space + 1)..].ToString()] = new Declaration(type, typeName);
        }

        return new ShaderParameterSet(declarations);
    }
}
