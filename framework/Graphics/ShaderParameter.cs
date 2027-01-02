// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Runtime.CompilerServices;
using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Graphics;

/// <summary>
/// Represents a handle to a shader uniform parameter.
/// </summary>
/// <typeparam name="T">
/// The type of its values: <see cref="float"/>, <see cref="int"/>, <see cref="Vector2"/> or
/// <see cref="Vector4"/>, for a parameter the shader declares as <c>float</c>, <c>int</c>,
/// <c>float2</c> or <c>float4</c>.
/// </typeparam>
/// <remarks>
/// <para>
/// <see cref="ShaderParameter{T}"/> instances are lightweight handles that reference
/// parameters owned by a <see cref="Shader"/>. They do not independently own
/// resources and should not be disposed. The underlying resources are released
/// when the owning <see cref="Shader"/> is disposed.
/// </para>
/// <para>
/// Obtain instances via <see cref="Shader.GetParameter{T}(string)"/>, which checks the type.
/// </para>
/// </remarks>
public sealed class ShaderParameter<T>
    where T : unmanaged
{
    private readonly Strategy<IShaderParameterStrategy> _strategy;

    internal ShaderParameter(
        Strategy<IShaderParameterStrategy> shaderParameterStrategy)
    {
        ArgumentNullException.ThrowIfNull(shaderParameterStrategy);

        this._strategy = shaderParameterStrategy;
    }

    /// <summary>Sets the parameter, for everything drawn from now on.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetValue(T value)
    {
        // NOTE: Every compiler keeps only the branch for T, so this costs the one call. NativeAOT inlines
        // it only when told to, and Unsafe.BitCast is slower than Unsafe.As for a Vector2 on the web.
        // Shader.GetParameter gives out no other T.
        if (typeof(T) == typeof(float))
        {
            this._strategy.Interface.SetValue(Unsafe.As<T, float>(ref value));
        }
        else if (typeof(T) == typeof(int))
        {
            this._strategy.Interface.SetValue(Unsafe.As<T, int>(ref value));
        }
        else if (typeof(T) == typeof(Vector2))
        {
            this._strategy.Interface.SetValue(Unsafe.As<T, Vector2>(ref value));
        }
        else if (typeof(T) == typeof(Vector4))
        {
            this._strategy.Interface.SetValue(Unsafe.As<T, Vector4>(ref value));
        }
    }
}
