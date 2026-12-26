using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading assets from embedded resources.
/// </summary>
public class LoadableResourceAsset : LoadableEmbeddedAsset<Sprite>
{
    private readonly float _pixelsPerUnit;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableResourceAsset"/> class with the provided resource path and the assembly containing the asset.
    /// </summary>
    /// <param name="path">The path to the embedded resource.</param>
    /// <param name="assembly">The <see cref="Assembly"/> containing the asset.</param>
    /// <param name="pixelsPerUnit">The pixels per unit for the loaded sprite.</param>
    public LoadableResourceAsset(string path, Assembly assembly, float pixelsPerUnit = 100f)
        : base(path, assembly)
    {
        _pixelsPerUnit = pixelsPerUnit;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableResourceAsset"/> class with the provided resource path and the assembly containing the asset.
    /// </summary>
    /// <param name="path">The path to the embedded resource.</param>
    /// <param name="pixelsPerUnit">The pixels per unit for the loaded sprite.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [Obsolete("Pass typeof(YourPlugin).Assembly directly to the constructor for better performance. This will be removed in a future version.", true)]
    public LoadableResourceAsset(string path, float pixelsPerUnit = 100f)
        : base(path, Assembly.GetCallingAssembly())
    {
        _pixelsPerUnit = pixelsPerUnit;
    }

    /// <inheritdoc />
    protected override Sprite? LoadAssetInternal()
    {
        return SpriteTools.LoadSpriteFromPath(Path, Assembly, _pixelsPerUnit);
    }
}
