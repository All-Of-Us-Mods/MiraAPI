using System;
using System.Diagnostics.CodeAnalysis;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using MiraAPI.Utilities;
using UnityEngine;

namespace MiraAPI.Example.Options;

[SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Demo.")]
[SuppressMessage("Performance", "CA1822:Mark members as static", Justification = "Read above.")]
[SuppressMessage("Minor Code Smell", "S3400:Methods should not return constants", Justification = "Read above.")]
public class ExampleOptions : AbstractOptionGroup
{
    public override string GroupName => "options.exampleOptions1";
    public override Color GroupColor => Color.green;
    public override bool ShowInMatchInfoGuide => true;
    public override string GroupPrefix => "options.exampleOptions1.";

    [ModdedToggleOption("toggleOpt1")]
    [ModdedOptionVisibility] // Automatically resolves to using ToggleOpt1Visibility, can also target toggle options
    public bool ToggleOpt1 { get; set; } = false;

    [ModdedToggleOption("toggleOpt2")]
    [ModdedOptionVisibility(nameof(ToggleOpt1))] // ToggleOpt2 will be visible only when ToggleOpt1 is true
    public bool ToggleOpt2 { get; set; } = true;

    [ModdedNumberOption("numberOpt", min: 0, max: 10, increment: .25f, formatString: "0.00", suffixType: MiraNumberSuffixes.Percent)]
    [ModdedOptionVisibility(nameof(NumberOptVisibility))] // Can also target static methods
    public float NumberOpt { get; set; } = 4f;

    [ModdedNumberOption("numberOpt", min: 0, max: 10, increment: 2, formatString: "0", suffixType: MiraNumberSuffixes.Distance)]
    public int NumberOpt2 { get; set; } = 4; // Can also be int!

    // These three can target both instance and static methods
    [ModdedOptionGetter(nameof(GetApi))] // Can also automatically resolve to {Option Name}Getter
    [ModdedOptionSetter(nameof(SetApi))] // Can also automatically resolve to {Option Name}Setter
    [ModdedOptionChanged(nameof(ApiChanged))] // Can also automatically resolve to {Option Name}Changed
    [ModdedEnumOption<Api>("bestApi")] // Not specifying strings will automatically build translation ids based on the defined enum values
    public Api BestApi { get; set; } = Api.MiraAPI;

    // Make sure to use ModdedArray<T> when dealing with option lists!
    [ModdedEnumOptionList<ValueState>("valueState{0}", [ValueState.None, ValueState.Primary, ValueState.Secondary])] // You can even filter out specific values!
    public ModdedArray<ValueState> ValueStates { get; set; } = [ValueState.Primary, ValueState.Secondary, ValueState.None, ValueState.None, ValueState.None];

    [ModdedPlayerOption("players")]
    public NetworkedPlayerInfo PlayerSelected { get; } // The setter is even optional! If you are not expecting to change the values at runtime by yourself, it's recommended you omit the setter

    // [ModdedFlagsOption<FlagValues>("flags")]
    // public FlagValues SomeFlags { get; } = FlagValues.Flag1 | FlagValues.Flag2;

    public bool ToggleOpt1Visibility()
    {
        return true;
    }

    public static bool NumberOptVisibility()
    {
        return true;
    }

    public static Api GetApi(Api currentValue)
    {
        return currentValue;
    }

    public static Api SetApi(Api newValue, Api oldValue)
    {
        return default;
    }

    public static void ApiChanged(Api currentValue)
    {
        // Something
    }
}

public enum Api
{
    MiraAPI,
    Mitochondria,
    Reactor,
}

public enum ValueState
{
    None,
    Primary,
    Secondary,
    Tertiary,
}

// [Flags]
// public enum FlagValues
// {
//     None = 1 << 0,
//     Flag1 = 1 << 1,
//     Flag2 = 1 << 2,
//     Flag3 = 1 << 3,
//     All = Flag1 | Flag2 | Flag3,
// }
