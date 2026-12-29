using System;
using System.Reflection;
using MiraAPI.GameOptions.OptionTypes;

namespace MiraAPI.GameOptions.Attributes;

/// <summary>
/// Attribute for creating an enum option.
/// </summary>
/// <typeparam name="T">The enum type.</typeparam>
/// <param name="title">The title of the option.</param>
/// <param name="idPrefix">The common translation ID prefix of all enum values.</param>
/// <param name="allowedValues">An option array of enum values to filter down what values can actually be used.</param>
/// <param name="values">An optional array of string values to use in place of the <see langword="enum"/> name.</param>
[AttributeUsage(AttributeTargets.Property)]
public class ModdedEnumOptionAttribute<T>(string? title, string idPrefix, T[]? allowedValues = null, string[]? values = null)
    : ModdedOptionAttribute(title), ITypedOption<T>
    where T : struct, Enum
{
    /// <inheritdoc cref="ModdedEnumOptionAttribute{T}(string, string, T[], string[])"/>
    public ModdedEnumOptionAttribute(string? title, T[]? allowedValues = null, string[]? values = null)
        : this(title, string.Empty, allowedValues, values)
    {
    }

    /// <inheritdoc cref="ModdedEnumOptionAttribute{T}(string, string, T[], string[])"/>
    public ModdedEnumOptionAttribute(T[]? allowedValues = null, string[]? values = null, string idPrefix = "")
        : this(null, idPrefix, allowedValues, values)
    {
    }

    /// <inheritdoc/>
    internal override IModdedOption CreateOption(object? value, PropertyInfo property, AbstractOptionGroup group)
    {
        var opt = new ModdedEnumOption<T>(group.GroupPrefix, Title ?? property.Name, (T)(value ?? 0), idPrefix, allowedValues, values);
        Title = opt.Title;
        return opt;
    }

    /// <inheritdoc/>
    public override void SetValue(object value)
    {
        SetValueUnboxed((T)value);
    }

    /// <inheritdoc/>
    public void SetValueUnboxed(T value)
    {
        (HolderOption as ModdedEnumOption<T>)?.SetValue(value);
    }

    /// <inheritdoc/>
    public override object GetValue()
    {
        return GetValueUnboxed();
    }

    /// <inheritdoc/>
    public T GetValueUnboxed()
    {
        return HolderOption is ModdedEnumOption<T> opt
            ? opt.Value
            : throw new InvalidOperationException($"HolderOption for option \"{Title}\" is not a ModdedEnumOption<{typeof(T).Name}>");
    }
}
