using System;
using System.Collections;
using System.Reflection;
using MiraAPI.GameOptions.OptionTypes;

namespace MiraAPI.GameOptions.Attributes;

/// <summary>
/// Attribute for creating a list of enum options.
/// </summary>
/// <typeparam name="T">The enum type.</typeparam>
/// <param name="title">The option's title.</param>
/// <param name="idPrefix">The common translation ID prefix of all enum values.</param>
/// <param name="allowedValues">An option array of enum values to filter down what values can actually be used.</param>
/// <param name="values">An optional array of string values to use in place of the <see langword="enum"/> name.</param>
[AttributeUsage(AttributeTargets.Property)]
public class ModdedEnumOptionListAttribute<T>(string? title, string idPrefix, T[]? allowedValues = null, string[]? values = null)
    : ModdedOptionListAttribute(title), ITypedOptionList<T>
    where T : struct, Enum
{
    /// <inheritdoc cref="ModdedEnumOptionListAttribute{T}(string, string, T[], string[])"/>
    public ModdedEnumOptionListAttribute(string? title, T[]? allowedValues = null, string[]? values = null)
        : this(title, string.Empty, allowedValues, values)
    {
    }

    /// <inheritdoc cref="ModdedEnumOptionListAttribute{T}(string, string, T[], string[])"/>
    public ModdedEnumOptionListAttribute(T[]? allowedValues = null, string[]? values = null, string idPrefix = "")
        : this(null, idPrefix, allowedValues, values)
    {
    }

    /// <inheritdoc/>
    internal override IBaseModdedOptionList CreateOptionList(IList list, PropertyInfo property, AbstractOptionGroup group)
    {
        var optList = new ModdedOptionList<ModdedEnumOption<T>>(
            list.Count, idx => new(group.GroupPrefix, GetFormattedTitle(idx, property), (T)(list[idx] ?? 0), idPrefix, allowedValues, values));
        return optList;
    }

    /// <inheritdoc/>
    public override void SetValue(int idx, object value)
    {
        SetValueUnboxed(idx, (T)value);
    }

    /// <inheritdoc/>
    public void SetValueUnboxed(int idx, T value)
    {
        (HolderOptionList?.ElementAt(idx) as ModdedEnumOption<T>)?.SetValue(value);
    }

    /// <inheritdoc/>
    public override object GetValue(int idx)
    {
        return GetValueUnboxed(idx);
    }

    /// <inheritdoc/>
    public T GetValueUnboxed(int idx)
    {
        return HolderOptionList?.ElementAt(idx) is ModdedEnumOption<T> opt
            ? opt.Value
            : throw new InvalidOperationException($"HolderOption for option \"{Titles[idx]}\" is not a ModdedEnumOption<{typeof(T).FullName}>");
    }
}
