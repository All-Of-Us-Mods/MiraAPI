using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace MiraAPI.Patches.Stubs;

/// <summary>
/// Reverse patches for <see cref="Minigame"/>s.
/// </summary>
[HarmonyPatch]
[SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Stub parameters.")]
public static class OptionBehaviourStubs
{
    /// <summary>
    /// Reverse patch for <see cref="OptionBehaviour.SetUpFromData"/>.
    /// </summary>
    /// <param name="instance">The OptionBehaviour instance.</param>
    /// <param name="data">Associated BaseGameSetting.</param>
    /// <param name="maskLayer">Associated integer mask layer.</param>
    [HarmonyReversePatch]
    [HarmonyPatch(typeof(OptionBehaviour), nameof(OptionBehaviour.SetUpFromData))]
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void SetUpFromData(OptionBehaviour instance, BaseGameSetting data, int maskLayer)
    {
        // nothing needed
    }
}
