// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Graphics;

/// <summary>
/// Represents a handle to a shader uniform parameter.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="ShaderParameter"/> instances are lightweight handles that reference
/// parameters owned by a <see cref="Shader"/>. They do not independently own
/// resources and should not be disposed. The underlying resources are released
/// when the owning <see cref="Shader"/> is disposed.
/// </para>
/// <para>
/// Obtain instances via <see cref="Shader.GetParameter(string)"/>.
/// </para>
/// <para>
/// Each <c>SetValue</c> sets one type of parameter, <c>float</c>, <c>int</c>, <c>float2</c> or
/// <c>float4</c>, and nothing is converted: <c>SetValue(1)</c> passes an <c>int</c>, so a
/// <c>float</c> parameter needs <c>SetValue(1f)</c>. A parameter of any other type can't be set.
/// </para>
/// </remarks>
public sealed class ShaderParameter
{
    // What each SetValue calls: the platform's parameter for the type the shader declares, and one
    // that throws for the others. Chosen once, here, so that setting a value costs no check.
    private readonly Strategy<IShaderParameterStrategy> _float;
    private readonly Strategy<IShaderParameterStrategy> _int;
    private readonly Strategy<IShaderParameterStrategy> _float2;
    private readonly Strategy<IShaderParameterStrategy> _float4;

    internal ShaderParameter(
        Strategy<IShaderParameterStrategy> shaderParameterStrategy,
        string name,
        ShaderParameterSet.Declaration declaration)
    {
        ArgumentNullException.ThrowIfNull(shaderParameterStrategy);

        var mismatched = new Strategy<IShaderParameterStrategy>(new MismatchedShaderParameter(name, declaration));
        this._float = declaration.Type == ShaderParameterType.Float ? shaderParameterStrategy : mismatched;
        this._int = declaration.Type == ShaderParameterType.Int ? shaderParameterStrategy : mismatched;
        this._float2 = declaration.Type == ShaderParameterType.Float2 ? shaderParameterStrategy : mismatched;
        this._float4 = declaration.Type == ShaderParameterType.Float4 ? shaderParameterStrategy : mismatched;
    }

    /// <summary>Sets a <c>float</c> parameter, for everything drawn from now on.</summary>
    /// <exception cref="InvalidOperationException">The shader declares the parameter with another type.</exception>
    public void SetValue(float value)
    {
        this._float.Interface.SetValue(value);
    }

    /// <summary>Sets an <c>int</c> parameter, for everything drawn from now on.</summary>
    /// <exception cref="InvalidOperationException">The shader declares the parameter with another type.</exception>
    public void SetValue(int value)
    {
        this._int.Interface.SetValue(value);
    }

    /// <summary>Sets a <c>float2</c> parameter, for everything drawn from now on.</summary>
    /// <exception cref="InvalidOperationException">The shader declares the parameter with another type.</exception>
    public void SetValue(Vector2 value)
    {
        this._float2.Interface.SetValue(value);
    }

    /// <summary>Sets a <c>float4</c> parameter, for everything drawn from now on.</summary>
    /// <exception cref="InvalidOperationException">The shader declares the parameter with another type.</exception>
    public void SetValue(Vector4 value)
    {
        this._float4.Interface.SetValue(value);
    }
}
