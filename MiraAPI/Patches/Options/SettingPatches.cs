using System;
using System.Linq;
using HarmonyLib;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.OptionTypes;
using MiraAPI.Utilities;

namespace MiraAPI.Patches.Options;

/// <summary>
/// Patches for the various game settings.
/// </summary>
[HarmonyPatch]
public static class SettingPatches
{
    /// <summary>
    /// Prefix for the <see cref="FloatGameSetting.GetValueString"/> method. Adds support for custom number suffixes.
    /// </summary>
    /// <param name="__instance">The <see cref="FloatGameSetting"/> instance.</param>
    /// <param name="__result">The result of the <see cref="FloatGameSetting.GetValueString"/> method.</param>
    /// <param name="value">The <see langword="float"/> value.</param>
    /// <returns><see langword="false"/> to skip original method.</returns>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(FloatGameSetting), nameof(FloatGameSetting.GetValueString))]
    public static bool ValueStringPatch(
        FloatGameSetting __instance,
        ref string __result,
        [HarmonyArgument(0)] float value)
    {
        return SetResult(ref __result, value, (MiraNumberSuffixes)__instance.SuffixType, __instance.FormatString, __instance);
    }

    /// <summary>
    /// Prefix for the <see cref="IntGameSetting.GetValueString"/> method. Adds support for custom number suffixes.
    /// </summary>
    /// <param name="__instance">The <see cref="IntGameSetting"/> instance.</param>
    /// <param name="__result">The result of the <see cref="IntGameSetting.GetValueString"/> method.</param>
    /// <param name="value">The <see langword="float"/> value.</param>
    /// <returns><see langword="false"/> to skip original method.</returns>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(IntGameSetting), nameof(IntGameSetting.GetValueString))]
    public static bool ValueStringPatch(
        IntGameSetting __instance,
        ref string __result,
        [HarmonyArgument(0)] float value)
    {
        return SetResult(ref __result, value, (MiraNumberSuffixes)__instance.SuffixType, __instance.FormatString, __instance);
    }

    private static bool SetResult(ref string __result, float value, MiraNumberSuffixes suffix, string formatString, BaseGameSetting setting)
    {
        var custom = ModdedOptionsManager.ModdedOptions.Values.FirstOrDefault(opt => opt.Data == setting);

        if (custom is not ModdedNumberOption moddedNumberOption)
            return true;

        if (moddedNumberOption.NegativeWordValue != "#" && Math.Abs(value + 1f) < 0.0001f)
        {
            __result = $"<b>{moddedNumberOption.NegativeWordValue}</b>";
        }
        else if (moddedNumberOption.ZeroWordValue != "#" && Math.Abs(value) < 0.0001f)
        {
            __result = $"<b>{moddedNumberOption.ZeroWordValue}</b>";
        }
        else
        {
            __result = Helpers.FormatValue(value, suffix, formatString);
        }

        return false;
    }
}
