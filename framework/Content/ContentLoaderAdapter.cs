// Copyright (c) 2026 Hot Chai Games LLC. Licensed under the MIT License.

using System;
using System.Threading.Tasks;

namespace DotGame.Framework.Content;

/// <summary>
/// A loader of any type of content, so that <see cref="ContentService"/> can keep them together.
/// </summary>
internal abstract class ContentLoaderAdapter
{
    /// <summary>The loader's type, for the trace.</summary>
    public abstract string? Name { get; }

    public abstract Task<Object> LoadAsync(
        string contentKey);
}

/// <inheritdoc/>
internal sealed class ContentLoaderAdapter<TContent>(
    IContentLoader<TContent> loader) : ContentLoaderAdapter
    where TContent : class, IContent
{
    public override string? Name => DiagnosticInfo.FullTypeName(loader);

    public override async Task<Object> LoadAsync(
        string contentKey)
    {
        return await loader.LoadAsync(contentKey).ConfigureAwait(false);
    }
}
