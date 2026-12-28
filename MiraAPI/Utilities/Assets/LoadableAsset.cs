using System;
using Reactor.Utilities.Extensions;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// An abstract class that provides a simple pattern for loading assets.
/// Mira uses the <see cref="LoadableAsset{T}"/> pattern in various locations.
/// You can create your own implementation of this class to load assets in different ways.
/// </summary>
/// <typeparam name="T">The type of the asset to be loaded.</typeparam>
public abstract class LoadableAsset<T>
    where T : UObject
{
    /// <summary>
    /// Gets or sets reference to the loaded asset. Intended to be used for caching purposes.
    /// </summary>
    protected T? LoadedAsset { get; set; }

    /// <summary>
    /// Loads the asset from the source.
    /// </summary>
    /// <returns>The loaded asset.</returns>
    public virtual T LoadAsset()
    {
        if (LoadedAsset != null)
            return LoadedAsset;

        LoadedAsset = LoadAssetInternal();

        if (LoadedAsset == null)
            throw new InvalidOperationException($"Failed to load asset of type {typeof(T).Name}.");

        return LoadedAsset;
    }

    /// <summary>
    /// The internal loading method for the loadable asset.
    /// </summary>
    /// <returns>The loaded asset.</returns>
    /// <exception cref="NotImplementedException">Thrown because the method wasn't overridden.</exception>
    protected virtual T? LoadAssetInternal() => throw new NotImplementedException();

    /// <summary>
    /// Converts the <see cref="LoadableAsset{T}"/> into its <typeparamref name="T"/> by loading the asset.
    /// </summary>
    /// <param name="loadable">The <see cref="LoadableAsset{T}"/> to get the asset from.</param>
    public static implicit operator T(LoadableAsset<T>? loadable)
    {
        return loadable?.LoadAsset()!;
    }

    /// <summary>
    /// Unloads an asset.
    /// </summary>
    /// <returns>True if the asset was unloaded, false otherwise.</returns>
    public virtual bool UnloadAsset()
    {
        if (LoadedAsset == null)
        {
            return false;
        }

        ReleaseAsset();
        LoadedAsset = null;
        return true;
    }

    /// <summary>
    /// Releases information about the loaded asset upon unload.
    /// </summary>
    protected virtual void ReleaseAsset()
    {
        LoadedAsset!.DestroyImmediate();
    }
}
