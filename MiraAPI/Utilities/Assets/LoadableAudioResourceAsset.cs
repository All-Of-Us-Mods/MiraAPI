using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading .WAV audio assets from the DLL's embedded resources.
/// </summary>
public class LoadableAudioResourceAsset : LoadableEmbeddedAsset<AudioClip>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableAudioResourceAsset"/> class with the provided resource path and the assembly containing the asset.
    /// </summary>
    /// <param name="path">The path of the wave file.</param>
    /// <param name="assembly">The <see cref="Assembly"/> containing the asset.</param>
    public LoadableAudioResourceAsset(string path, Assembly assembly)
        : base(path, assembly)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableAudioResourceAsset"/> class with the provided resource path.
    /// </summary>
    /// <param name="path">The path of the wave file.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [Obsolete("Pass typeof(YourPlugin).Assembly directly to the constructor for better performance. This will be removed in a future version.", true)]
    public LoadableAudioResourceAsset(string path)
        : base(path, Assembly.GetCallingAssembly())
    {
    }

    /// <inheritdoc />
    protected override AudioClip? LoadAssetInternal()
    {
        return AudioTools.LoadAudioFromResources(Path, Assembly);
    }
}
