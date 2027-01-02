// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System.Text.Json;

namespace DotGame.Framework.ContentPipeline.BuildTool.Graphics;

/// <summary>
/// The line that lists the parameters a shader's source declares, which starts its GLSL and its pixel
/// shader's MSL:
/// <code>// Parameters: float Time, float2 Origin</code>
/// The framework checks the names and types a game uses against it (its ShaderParameterSet reads it).
/// </summary>
/// <remarks>
/// It comes from slangc's reflection of the source, not from the compiled shader, which leaves out
/// parameters the shader doesn't use.
/// </remarks>
internal static class ShaderParameterList
{
    private const string Prefix = "// Parameters:";

    /// <summary>The line, with its line break, from the JSON slangc's <c>-reflection-json</c> writes.</summary>
    public static string FromReflection(string json)
    {
        using var document = JsonDocument.Parse(json);
        var globals = new List<string>();
        List<string>? buffer = null;
        foreach (JsonElement parameter in document.RootElement.GetProperty("parameters").EnumerateArray())
        {
            JsonElement type = parameter.GetProperty("type");
            if (parameter.TryGetProperty("binding", out JsonElement binding) && binding.GetProperty("kind").GetString() == "uniform")
            {
                globals.Add(Describe(parameter));
            }
            else if (buffer is null && type.GetProperty("kind").GetString() == "constantBuffer"
                && type.GetProperty("elementType").TryGetProperty("fields", out JsonElement fields))
            {
                buffer = [];
                foreach (JsonElement field in fields.EnumerateArray())
                {
                    buffer.Add(Describe(field));
                }
            }
        }

        // A shader gets one buffer of parameters. Its global uniforms share the first, so a constant
        // buffer's members are parameters only in a shader with no global uniforms.
        List<string> parameters = globals.Count > 0 ? globals : buffer ?? [];
        return parameters.Count == 0 ? Prefix + "\n" : $"{Prefix} {string.Join(", ", parameters)}\n";
    }

    private static string Describe(JsonElement variable) =>
        $"{TypeName(variable.GetProperty("type"))} {variable.GetProperty("name").GetString()}";

    /// <summary>A type's name in Slang, with no spaces or commas, which separate the list.</summary>
    private static string TypeName(JsonElement type)
    {
        string kind = type.GetProperty("kind").GetString()!;
        return kind switch
        {
            "scalar" => type.GetProperty("scalarType").GetString() switch
            {
                "float32" => "float",
                "int32" => "int",
                "uint32" => "uint",
                "float16" => "half",
                "float64" => "double",
                { } other => other,
                null => kind,
            },
            "vector" => $"{TypeName(type.GetProperty("elementType"))}{type.GetProperty("elementCount").GetInt32()}",
            "matrix" => $"{TypeName(type.GetProperty("elementType"))}{type.GetProperty("rowCount").GetInt32()}x{type.GetProperty("columnCount").GetInt32()}",
            "array" => $"{TypeName(type.GetProperty("elementType"))}[{type.GetProperty("elementCount").GetInt32()}]",
            _ => kind,
        };
    }
}
