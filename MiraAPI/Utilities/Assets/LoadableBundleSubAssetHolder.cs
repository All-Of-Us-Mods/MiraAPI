using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Reactor.Utilities.Extensions;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading multiple assets from an <see cref="AssetBundle"/>.
/// </summary>
/// <param name="names">The name of the assets to pull from.</param>
/// <param name="bundle">The <see cref="AssetBundle"/> that contains the assets.</param>
public class LoadableBundleSubAssetHolder(string[] names, AssetBundle bundle)
{
    private readonly Dictionary<string, Sprite> _spriteLookup = [];

    /// <summary>
    /// Gets the sprites contained within the asset.
    /// </summary>
    public Sprite[] SubSprites { get; private set; } = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableBundleSubAssetHolder"/> class.
    /// </summary>
    /// <param name="name">The name of the asset.</param>
    /// <param name="bundle">The <see cref="AssetBundle"/> that contains the assets.</param>
    public LoadableBundleSubAssetHolder(string name, AssetBundle bundle)
        : this([name], bundle)
    {
    }

    /// <summary>
    /// Attempts to load all of the sprite assets within the sprite sheet.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown if the asset is not actually a sprite sheet.</exception>
    public void TryInit()
    {
        if (SubSprites.Length != 0)
            return;

        var newSprites = new List<Sprite>();
        var type = Il2CppType.From(typeof(Sprite));

        foreach (var name in names)
        {
            var loadedAssets = bundle.LoadAssetWithSubAssets(name, type)
                ?? throw new InvalidOperationException($"INVALID ASSETS: {name}");

            foreach (var obj in loadedAssets)
            {
                if (!obj.TryCast<Sprite>(out var img))
                    continue;

                img.DontDestroy().DontUnload();
                newSprites.Add(img);
                _spriteLookup.TryAdd(img.name, img);
            }
        }

        SubSprites = [.. newSprites];
    }

    /// <summary>
    /// Attempts to search and return a contained sprite by name.
    /// </summary>
    /// <param name="name">The name of the sprite to look for.</param>
    /// <returns>The sprite, if found, otherwise null.</returns>
    public Sprite? GetSprite(string name)
    {
        return _spriteLookup.GetValueOrDefault(name);
    }

    /// <summary>
    /// Unloads an asset.
    /// </summary>
    /// <returns>True if the asset was unloaded, false otherwise.</returns>
    public bool UnloadAsset()
    {
        if (SubSprites.Length == 0)
        {
            return false;
        }

        foreach (var sprite in SubSprites)
        {
            sprite.DestroyImmediate();
        }

        SubSprites = [];
        _spriteLookup.Clear();
        return true;
    }
}
