using System.Reflection;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading assets from embedded resources.
/// </summary>
/// <typeparam name="T">The type of the asset to be loaded.</typeparam>
/// <param name="path">The path to the embedded resource.</param>
/// <param name="assembly">The <see cref="System.Reflection.Assembly"/> containing the asset.</param>
public abstract class LoadableEmbeddedAsset<T>(string path, Assembly assembly) : LoadableAsset<T>
    where T : UObject
{
    /// <summary>
    /// Gets the embedded resource path for the asset.
    /// </summary>
    protected string Path { get; } = path;

    /// <summary>
    /// Gets the <see cref="System.Reflection.Assembly"/> containing the asset.
    /// </summary>
    protected Assembly Assembly { get; } = assembly;
}
