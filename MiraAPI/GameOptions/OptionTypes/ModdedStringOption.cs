using System;
using BepInEx.Configuration;
using MiraAPI.Networking;

namespace MiraAPI.GameOptions.OptionTypes;

/// <summary>
/// An option for selecting a string value from a predefined list.
/// </summary>
public class ModdedStringOption : ModdedBaseStringOption<string>
{
    /// <inheritdoc/>
    protected override string OptionTypeName => "StringOption";

    /// <summary>
    /// Initializes a new instance of the <see cref="ModdedStringOption"/> class.
    /// </summary>
    /// <param name="groupPrefix">The translation ID prefix of the group containing this option.</param>
    /// <param name="title">The title of the option.</param>
    /// <param name="defaultValue">The default value as a string.</param>
    /// <param name="values">An option list of string values to use.</param>
    /// <param name="includeInPreset">Whether to include this option in the preset or not.</param>
    public ModdedStringOption(string groupPrefix, string title, string defaultValue, string[] values, bool includeInPreset = true)
        : base(groupPrefix, title, defaultValue, includeInPreset)
    {
        Values = values;
        UnderlyingValues = values;

        InitializeData(GetIndex(defaultValue));
    }

    /// <inheritdoc cref="ModdedStringOption(string, string, string, string[], bool)"/>
    public ModdedStringOption(string title, string defaultValue, string[] values, bool includeInPreset = true)
        : this(string.Empty, title, defaultValue, values, includeInPreset)
    {
    }

    /// <inheritdoc/>
    public override NetData GetNetData()
    {
        return new NetData(Id, BitConverter.GetBytes(GetIndex(_value)));
    }

    /// <inheritdoc/>
    public override void HandleNetData(byte[] data)
    {
        SetValue(UnderlyingValues[BitConverter.ToInt32(data)]);
    }

    /// <inheritdoc/>
    protected override ConfigDescription? CreateDescription()
    {
        return new(string.Empty, new AcceptableValueList<string>(UnderlyingValues));
    }
}
