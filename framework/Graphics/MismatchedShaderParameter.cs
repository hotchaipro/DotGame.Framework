// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Graphics;

/// <summary>
/// What a <see cref="ShaderParameter"/> calls for each type of value its parameter isn't: it throws.
/// </summary>
internal sealed class MismatchedShaderParameter : IShaderParameterStrategy
{
    private readonly string _name;
    private readonly ShaderParameterSet.Declaration _declaration;

    internal MismatchedShaderParameter(
        string name,
        ShaderParameterSet.Declaration declaration)
    {
        this._name = name;
        this._declaration = declaration;
    }

    public void SetValue(float value) => throw this.Error("float");

    public void SetValue(int value) => throw this.Error("int");

    public void SetValue(Vector2 value) => throw this.Error("float2");

    public void SetValue(Vector4 value) => throw this.Error("float4");

    private InvalidOperationException Error(
        string passed)
    {
        return new InvalidOperationException(this._declaration.Type == ShaderParameterType.Other
            ? $"The shader declares the parameter '{this._name}' as {this._declaration.TypeName}, which can't be set: only float, int, float2 and float4 can."
            : $"The shader declares the parameter '{this._name}' as {this._declaration.TypeName}, and the value given is {passed}.");
    }
}
