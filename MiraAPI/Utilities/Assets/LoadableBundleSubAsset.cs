using System;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading multiple assets from a <see cref="LoadableBundleSubAssetHolder"/>.
/// </summary>
/// <param name="name">The name of the asset.</param>
/// <param name="assetHolder">The <see cref="LoadableBundleSubAssetHolder"/> that contains the asset.</param>
public class LoadableBundleSubAsset(string name, LoadableBundleSubAssetHolder assetHolder) : LoadableAsset<Sprite>
{
    /// <inheritdoc />
    protected override Sprite? LoadAssetInternal()
    {
        assetHolder.TryInit();

        var loadedAsset = assetHolder.GetSprite(name);

        if (!loadedAsset)
            throw new InvalidOperationException($"INVALID ASSETS: {name}");

        return loadedAsset;
    }

    /// <inheritdoc />
    protected override void ReleaseAsset()
    {
        // Does nothing
    }
}
