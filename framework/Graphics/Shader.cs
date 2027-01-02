// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using DotGame.Framework.Content;
using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Graphics;

/// <summary>A custom way to draw sprites, compiled by the content pipeline from Slang. Load it from content, and draw with it in a batch's <see cref="SpriteBatch.UseShader(Shader)"/>.</summary>
public sealed class Shader : IContent
{
    [PlatformContract]
    internal Shader(
        Strategy<IShaderStrategy> shaderStrategy,
        ShaderParameterSet parameters)
    {
        ArgumentNullException.ThrowIfNull(shaderStrategy);
        ArgumentNullException.ThrowIfNull(parameters);

        this.Strategy = shaderStrategy;
        this._parameters = parameters;
    }

    private readonly ShaderParameterSet _parameters;

    [PlatformContract]
    internal readonly Strategy<IShaderStrategy> Strategy;

    /// <summary>Whether it has been released.</summary>
    public bool IsDisposed => this.Strategy.IsDisposed;

    /// <summary>
    /// Gets a handle to one of the parameters the shader declares: a <c>uniform</c> in its source.
    /// </summary>
    /// <typeparam name="T">
    /// The type of its values, which must be what the shader declares: <see cref="float"/>,
    /// <see cref="int"/>, <see cref="Vector2"/> (<c>float2</c>) or <see cref="Vector4"/> (<c>float4</c>).
    /// Build rule DG0008 catches any other.
    /// </typeparam>
    /// <param name="name">The parameter's name in the shader's source. Case matters.</param>
    /// <returns>
    /// A <see cref="ShaderParameter{T}"/> handle that can be used to set the parameter value.
    /// </returns>
    /// <remarks>
    /// The returned <see cref="ShaderParameter{T}"/> is a lightweight handle and does not
    /// own resources independently. Its lifetime is tied to this <see cref="Shader"/>
    /// instance; disposing the shader invalidates all associated parameter handles.
    /// <para>
    /// A parameter that's declared but that the shader never uses is fine: setting it does nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">The shader doesn't declare a parameter with this name.</exception>
    /// <exception cref="InvalidOperationException">The shader declares the parameter with another type.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> isn't a type a parameter can have.</exception>
    public ShaderParameter<T> GetParameter<T>(
        string name)
        where T : unmanaged
    {
        ArgumentNullException.ThrowIfNull(name);

        string typeName = TypeNameOf<T>()
            ?? throw new NotSupportedException(
                $"A shader parameter can't be a {DiagnosticInfo.TypeName<T>()}: use float, int, Vector2 or Vector4.");

        var strategy = this.Strategy.Interface;
        if (!this._parameters.TryGet(name, out string? declared))
        {
            throw new ArgumentException(
                $"The shader has no parameter named '{name}'. {this._parameters.DescribeNames()}",
                nameof(name));
        }

        if (declared != typeName)
        {
            throw new InvalidOperationException(
                $"The shader declares the parameter '{name}' as {declared}, and it was asked for as {typeName}.");
        }

        return new ShaderParameter<T>(strategy.GetParameter(name));
    }

    /// <summary>The Slang type that <typeparamref name="T"/> sets, or null if it sets none.</summary>
    private static string? TypeNameOf<T>()
    {
        return typeof(T) == typeof(float) ? "float"
            : typeof(T) == typeof(int) ? "int"
            : typeof(T) == typeof(Vector2) ? "float2"
            : typeof(T) == typeof(Vector4) ? "float4"
            : null;
    }

    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
        this.Strategy.Dispose();
    }
}
