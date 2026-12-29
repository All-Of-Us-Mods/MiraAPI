using System.Reflection;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading assets from embedded resources.
/// </summary>
/// <param name="path">The path to the embedded resource.</param>
/// <param name="assembly">The <see cref="Assembly"/> containing the asset.</param>
/// <param name="pixelsPerUnit">The pixels per unit for the loaded sprite.</param>
public class LoadableResourceAsset(string path, Assembly assembly, float pixelsPerUnit = 100f) : LoadableEmbeddedAsset<Sprite>(path, assembly)
{
    private readonly float _pixelsPerUnit = pixelsPerUnit;

    /// <inheritdoc/>
    protected override Sprite? LoadAssetInternal()
    {
        return SpriteTools.LoadSpriteFromPath(Path, Assembly, _pixelsPerUnit);
    }
}
