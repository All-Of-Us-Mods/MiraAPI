using System.Reflection;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading .WAV audio assets from the DLL's embedded resources.
/// </summary>
/// <param name="path">The path of the wave file.</param>
/// <param name="assembly">The <see cref="Assembly"/> containing the asset.</param>
public class LoadableAudioResourceAsset(string path, Assembly assembly) : LoadableEmbeddedAsset<AudioClip>(path, assembly)
{
    /// <inheritdoc/>
    protected override AudioClip? LoadAssetInternal()
    {
        return AudioTools.LoadAudioFromResources(Path, Assembly);
    }
}
