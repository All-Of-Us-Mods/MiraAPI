using System;

namespace MiraAPI.GameOptions.Attributes;

/// <summary>
/// Attribute to set <see cref="IModdedOption.SharedWith"/> on a <see cref="ModdedOptionAttribute"/> or <see cref="ModdedOptionListAttribute"/>.
/// </summary>
/// <param name="roleTypes">The role types that also show this option.</param>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ModdedOptionSharedWithAttribute(params Type[] roleTypes) : Attribute
{
    internal Type[] RoleTypes { get; } = roleTypes;
}
