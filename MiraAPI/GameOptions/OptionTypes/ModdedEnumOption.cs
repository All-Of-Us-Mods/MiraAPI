using System;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using MiraAPI.Networking;
using MiraAPI.Utilities;

namespace MiraAPI.GameOptions.OptionTypes;

/// <summary>
/// An option for selecting an <see langword="enum"/> value.
/// </summary>
/// <typeparam name="T">The <see cref="Enum"/> type.</typeparam>
public class ModdedEnumOption<T> : ModdedBaseStringOption<T>
    where T : struct, Enum
{
    /// <inheritdoc/>
    protected override string OptionTypeName => "EnumOption";

    /// <summary>
    /// Initializes a new instance of the <see cref="ModdedEnumOption{T}"/> class.
    /// </summary>
    /// <param name="groupPrefix">The translation ID prefix of the group containing this option.</param>
    /// <param name="title">The title of the option.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="idPrefix">The common translation ID prefix of all enum values.</param>
    /// <param name="allowedValues">An option array of enum values to filter down what values can actually be used.</param>
    /// <param name="values">An optional array of string values to use in place of the <see langword="enum"/> name.</param>
    /// <param name="includeInPreset">Whether to include this option in the preset or not.</param>
    public ModdedEnumOption(string groupPrefix, string title, T defaultValue, string idPrefix, T[]? allowedValues = null, string[]? values = null, bool includeInPreset = true)
        : base(groupPrefix, title, defaultValue, includeInPreset)
    {
        UnderlyingValues = [.. (allowedValues ?? Enum.GetValues<T>()).Distinct()];

        if (values != null && values.Length != UnderlyingValues.Length)
            throw new ArgumentException($"The number of custom values ({values.Length}) must exactly match the number of enum values ({UnderlyingValues.Length}) in {typeof(T).Name}.", nameof(values));

        if (Array.IndexOf(UnderlyingValues, defaultValue) == -1)
            throw new ArgumentException($"The defaultValue '{defaultValue}' is not present in the allowed enum values.", nameof(defaultValue));

        idPrefix = idPrefix.Replace("%type%", typeof(T).Name);

        Values = [.. (values ?? UnderlyingValues.Cast<object>()).Select(x => idPrefix + x)];

        InitializeData(GetIndex(defaultValue));
    }

    /// <inheritdoc cref="ModdedEnumOption{T}(string, string, T, string, T[], string[], bool)"/>
    public ModdedEnumOption(string groupPrefix, string title, T defaultValue, T[]? allowedValues = null, string[]? values = null, bool includeInPreset = true)
        : this(groupPrefix, title, defaultValue, string.Empty, allowedValues, values, includeInPreset)
    {
    }

    /// <inheritdoc cref="ModdedEnumOption{T}(string, string, T, string, T[], string[], bool)"/>
    public ModdedEnumOption(string title, T defaultValue, T[]? allowedValues = null, string[]? values = null, bool includeInPreset = true)
        : this(string.Empty, title, defaultValue, string.Empty, allowedValues, values, includeInPreset)
    {
    }

    /// <inheritdoc cref="ModdedEnumOption{T}(string, string, T, string, T[], string[], bool)"/>
    public ModdedEnumOption(string title, T defaultValue, string idPrefix, T[]? allowedValues = null, string[]? values = null, bool includeInPreset = true)
        : this(string.Empty, title, defaultValue, idPrefix, allowedValues, values, includeInPreset)
    {
    }

    /// <inheritdoc/>
    public override NetData GetNetData()
    {
        var buffer = new byte[Unsafe.SizeOf<T>()];
        Unsafe.WriteUnaligned(ref buffer[0], _value);
        return new(Id, buffer);
    }

    /// <inheritdoc/>
    public override void HandleNetData(byte[] data)
    {
        SetValue(Unsafe.ReadUnaligned<T>(ref data[0]));
    }

    /// <inheritdoc/>
    protected override ConfigDescription? CreateDescription()
    {
        return new(string.Empty, new AcceptableEnumValues<T>(UnderlyingValues));
    }
}
