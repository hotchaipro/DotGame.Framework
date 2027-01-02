// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Collections.Generic;
using Android.Opengl;
using DotGame.Framework.Platform.Graphics;
using static DotGame.Framework.Android.Graphics.GLBindings;

namespace DotGame.Framework.Android.Graphics;

internal sealed class ShaderStrategy : IShaderStrategy, IDisposable
{
    private readonly GraphicsServiceStrategy _graphicsService;
    private int _programId;
    private readonly int _generation = GLResources.Generation;
    private readonly string _vertexSource;
    private readonly string _fragmentSource;
    private readonly Dictionary<string, ShaderParameterStrategy> _cachedParameters = new();

    internal ShaderStrategy(
        int programId,
        string vertexSource,
        string fragmentSource,
        GraphicsServiceStrategy graphicsService)
    {
        if (programId == 0)
        {
            throw new ArgumentException("Invalid GL program.", nameof(programId));
        }

        ArgumentNullException.ThrowIfNull(graphicsService);

        this._programId = programId;
        this._vertexSource = vertexSource;
        this._fragmentSource = fragmentSource;
        this._graphicsService = graphicsService;
    }

    ~ShaderStrategy()
    {
        this.Dispose(false);
    }

    internal int ProgramId => this._programId != 0
        ? this._programId
        : throw new ObjectDisposedException(nameof(ShaderStrategy));

    internal string VertexSource => this._vertexSource;

    internal string FragmentSource => this._fragmentSource;

    /// <summary>
    /// Takes over the parameters of the shader this one replaces after a context loss, with the
    /// values they were last set to. They're the same objects, as a game keeps the ones it was given.
    /// </summary>
    internal void AdoptShaderParameters(
        ShaderStrategy other)
    {
        foreach (var (parameterName, parameter) in other._cachedParameters)
        {
            parameter.MoveTo(this, GLES20.GlGetUniformLocation(this.ProgramId, parameterName));
            this._cachedParameters.Add(parameterName, parameter);
        }

        // NOTE: So disposing the old shader doesn't dispose them
        other._cachedParameters.Clear();
    }

    public Strategy<IShaderParameterStrategy> GetParameter(
        string name)
    {
        if (!this._cachedParameters.TryGetValue(name, out var parameter))
        {
            int location = GLES20.GlGetUniformLocation(this.ProgramId, name);
            parameter = new ShaderParameterStrategy(this, name, location);
            this._cachedParameters.Add(name, parameter);
        }

        return new Strategy<IShaderParameterStrategy>(parameter);
    }

    /// <summary>
    /// Binds the program to set a uniform on it. False while a lost context is being restored, when the
    /// program's name could be another's: the value is set once the new program takes the parameters.
    /// </summary>
    private bool TryUseProgram()
    {
        if (this._generation != GLResources.Generation)
        {
            return false;
        }

        // Uniforms persist on the program object. Any sprites already
        // queued in the active batch that reference this program would
        // otherwise replay with the new value at Submit time. Flush
        // first so prior sprites render with their intended uniforms.
        this._graphicsService.FlushPendingSprites();
        this._graphicsService.UseProgram(this.ProgramId);
        return true;
    }

    internal void SetParameterValue(
        int location,
        float value)
    {
        if (this.TryUseProgram())
        {
            glUniform1f(location, value);
        }
    }

    internal void SetParameterValue(
        int location,
        int value)
    {
        if (this.TryUseProgram())
        {
            glUniform1i(location, value);
        }
    }

    internal void SetParameterValue(
        int location,
        Vector2 value)
    {
        if (this.TryUseProgram())
        {
            glUniform2f(location, value.X, value.Y);
        }
    }

    internal void SetParameterValue(
        int location,
        Vector4 value)
    {
        if (this.TryUseProgram())
        {
            glUniform4f(location, value.X, value.Y, value.Z, value.W);
        }
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        this.Dispose(true);
    }

    private void Dispose(
        bool _)
    {
        var programId = this._programId;
        if (programId != 0)
        {
            this._programId = 0;

            foreach (var parameter in this._cachedParameters.Values)
            {
                parameter.Dispose();
            }

            GLResources.DeleteProgram(programId, this._generation);
        }
    }
}
