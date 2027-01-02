// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using DotGame.Framework.Content;
using DotGame.Framework.Platform.Graphics;

namespace DotGame.Framework.Graphics;

/// <summary>A custom way to draw sprites, compiled by the content pipeline from Slang. Load it from content, and begin a batch with it.</summary>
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
    /// <param name="name">The parameter's name in the shader's source. Case matters.</param>
    /// <returns>
    /// A <see cref="ShaderParameter"/> handle that can be used to set the parameter value.
    /// </returns>
    /// <remarks>
    /// The returned <see cref="ShaderParameter"/> is a lightweight handle and does not
    /// own resources independently. Its lifetime is tied to this <see cref="Shader"/>
    /// instance; disposing the shader invalidates all associated parameter handles.
    /// <para>
    /// A parameter that's declared but that the shader never uses is fine: setting it does nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentException">The shader doesn't declare a parameter with this name.</exception>
    public ShaderParameter GetParameter(
        string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        var strategy = this.Strategy.Interface;
        if (!this._parameters.TryGet(name, out var declaration))
        {
            throw new ArgumentException(
                $"The shader has no parameter named '{name}'. {this._parameters.DescribeNames()}",
                nameof(name));
        }

        return new ShaderParameter(strategy.GetParameter(name), name, declaration);
    }

    void IDisposable.Dispose()
    {
        GC.SuppressFinalize(this);
        this.Strategy.Dispose();
    }
}
