using System;
using UnityEngine.AddressableAssets;

namespace MiraAPI.Utilities.Assets;

/// <summary>
/// A utility class for loading an asset from ALL addressable locations.
/// </summary>
/// <param name="uid">The guid of the asset.</param>
/// <typeparam name="T">The type of the asset to be loaded.</typeparam>
public class LoadableAddressableAsset<T>(string uid) : LoadableAsset<T>
    where T : UObject
{
    private readonly Action<LoadableAddressableAsset<T>>? _gcAction;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadableAddressableAsset{T}"/> class, with added garbageCollector logic,
    /// to help with <see href="https://github.com/BepInEx/Il2CppInterop/issues/40"/>.
    /// </summary>
    /// <param name="uid">The guid of the asset.</param>
    /// <param name="garbageCollection">A lambda that allows GCHandle.Alloc calls without garbage collection interferences.</param>
    public LoadableAddressableAsset(string uid, Action<LoadableAddressableAsset<T>>? garbageCollection)
        : this(uid)
    {
        _gcAction = garbageCollection;
    }

    /// <inheritdoc />
    protected override T? LoadAssetInternal()
    {
        var remoteReference = new AssetReference(uid);
        return Helpers.RunInNoGcRegion(() =>
        {
            var asset = remoteReference.LoadAssetAsync<T>().WaitForCompletion();

            if (!asset)
                throw new InvalidOperationException($"INVALID ASSET: {uid}");

            LoadedAsset = asset;
            _gcAction?.Invoke(this);
            return asset;
        });
    }

    /// <inheritdoc />
    protected override void ReleaseAsset()
    {
        Addressables.Release(LoadedAsset);
    }
}
