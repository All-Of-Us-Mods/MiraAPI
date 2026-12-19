using System;
using System.Diagnostics.CodeAnalysis;
using Reactor.Utilities.Extensions;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// Wrapper class to turn any <typeparamref name="T"/> asset into a <see cref="LoadableAsset{T}"/>.
/// </summary>
/// <typeparam name="T">The type of the asset to be loaded. Must be a subclass of <see cref="UObject"/>.</typeparam>
public class LoadableAssetWrapper<T> : LoadableAsset<T>
    where T : UObject
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableAssetWrapper{T}"/> class.
    /// </summary>
    /// <param name="asset">The asset to wrap. This should be a reference to a <see cref="UObject"/>.</param>
    public LoadableAssetWrapper(T asset)
    {
        LoadedAsset = asset.DontDestroy();
    }

    /// <inheritdoc/>
    [SuppressMessage("Style", "IDE0029:Use coalesce expression", Justification = "Null coalescing bypasses Unity lifetime checks.")]
    public override T LoadAsset()
    {
        return LoadedAsset == null ? throw new InvalidOperationException("The asset could not be loaded!") : LoadedAsset;
    }
}
