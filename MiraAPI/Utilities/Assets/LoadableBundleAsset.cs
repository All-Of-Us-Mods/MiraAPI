using System;
using Reactor.Utilities.Extensions;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading assets from an <see cref="AssetBundle"/>.
/// </summary>
/// <param name="name">The name of the asset.</param>
/// <param name="bundle">The <see cref="AssetBundle"/> that contains the asset.</param>
/// <typeparam name="T">The type of the asset to be loaded.</typeparam>
public class LoadableBundleAsset<T>(string name, AssetBundle bundle) : LoadableAsset<T>
    where T : UObject
{
    /// <inheritdoc />
    protected override T? LoadAssetInternal()
    {
        var asset = bundle.LoadAsset<T>(name);

        if (!asset)
            throw new InvalidOperationException($"INVALID ASSET: {name}");

        return asset;
    }

    /// <inheritdoc />
    protected override void ReleaseAsset()
    {
        // Does nothing
    }
}
