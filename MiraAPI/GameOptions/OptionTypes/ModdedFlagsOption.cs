// using System;
// using System.Linq;
// using System.Runtime.CompilerServices;
// using BepInEx.Configuration;
// using MiraAPI.GameOptions.Components;
// using MiraAPI.Networking;
// using MiraAPI.Patches.Options;
// using MiraAPI.Translation;
// using MiraAPI.Utilities;
// using UnityEngine;

// namespace MiraAPI.GameOptions.OptionTypes;

// /// <summary>
// /// An interface used to mark an option class as a flags option.
// /// </summary>
// public interface IFlagsOption
// {
//     /// <summary>
//     /// Gets the combined bits value of the option's selected flags.
//     /// </summary>
//     uint Value { get; }

//     /// <inheritdoc cref="IModdedOption.GetDisplayValue"/>
//     string GetDisplayValue();
// }

// /// <summary>
// /// An option for selecting multiple <typeparamref name="T"/> values.
// /// </summary>
// /// <typeparam name="T">The type of the flag enum used as the backing value.</typeparam>
// public class ModdedFlagsOption<T> : ModdedOption<T>, IFlagsOption
//     where T : struct, Enum
// {
//     private static readonly bool IsSignedUnderlyingType;

//     static ModdedFlagsOption()
//     {
//         var underlyingType = Enum.GetUnderlyingType(typeof(T));
//         IsSignedUnderlyingType = underlyingType == typeof(sbyte) ||
//                                  underlyingType == typeof(short) ||
//                                  underlyingType == typeof(int);
//     }

//     /// <summary>
//     /// Gets an array of uint values where only a bit is turned on to denote each flag contained within <typeparamref name="T"/>. This is equivalent to <see cref="AllowedValues"/>.
//     /// </summary>
//     public uint[] Flags { get; }

//     /// <summary>
//     /// Gets the string values of the option.
//     /// </summary>
//     public string[] Values { get; } = [];

//     /// <summary>
//     /// Gets the String Name values of the option.
//     /// </summary>
//     public StringNames[] StringNameValues { get; } = [];

//     /// <summary>
//     /// Gets the <see cref="StringNames"/> ID of the translation that corresponds to when no options are selected.
//     /// </summary>
//     public StringNames NoneName { get; }

//     /// <summary>
//     /// Gets the <see cref="StringNames"/> ID of the translation that corresponds to when all options are selected.
//     /// </summary>
//     public StringNames AllName { get; }

//     /// <summary>
//     /// Gets the "maximum" value of the flag option, which is where all defined flags are turned on.
//     /// </summary>
//     public uint All { get; }

//     /// <summary>
//     /// Gets a (possibly) filtered array of strongly typed values that are allowed to be used by the option.
//     /// </summary>
//     public T[] AllowedValues { get; }

//     /// <inheritdoc/>
//     uint IFlagsOption.Value => AsUInt32(ref _value);

//     private readonly string allTranslationId;
//     private readonly string noneTranslationId;

//     /// <summary>
//     /// Initializes a new instance of the <see cref="ModdedFlagsOption{T}"/> class.
//     /// </summary>
//     /// <param name="groupPrefix">The translation ID prefix of the group containing this option.</param>
//     /// <param name="title">The title of the option.</param>
//     /// <param name="defaultValue">The default value.</param>
//     /// <param name="idPrefix">The common translation ID prefix of all enum values.</param>
//     /// <param name="allowedValues">An option array of enum values to filter down what values can actually be used.</param>
//     /// <param name="values">An optional array of string values to use in place of the <see langword="enum"/> name.</param>
//     /// <param name="noneId">The core part of the translation ID corresponding to when no options are selected.</param>
//     /// <param name="allId">The core part of the translation ID corresponding to when all options are selected.</param>
//     /// <param name="includeInPreset">Whether to include this option in the preset or not.</param>
//     public ModdedFlagsOption(string groupPrefix, string title, T defaultValue, string idPrefix, T[]? allowedValues = null, string[]? values = null, string? noneId = null, string? allId = null, bool includeInPreset = true)
//         : base(groupPrefix, title, defaultValue, includeInPreset)
//     {
//         var enumType = typeof(T);

//         if (!enumType.IsDefined<FlagsAttribute>(false))
//             throw new ArgumentException($"{enumType.Name} does not have [Flags], and therefore cannot be used for multi-select options.");

//         var underlyingType = Enum.GetUnderlyingType(enumType);

//         if (underlyingType == typeof(long) || underlyingType == typeof(ulong))
//             throw new ArgumentException($"{enumType.Name} cannot be backed by a 64-bit integer. Only enums up to 32 bits are supported.");

//         allowedValues ??= Enum.GetValues<T>();
//         allowedValues = [.. allowedValues.Distinct()];

//         var tuples = allowedValues
//             .Select(x => (Val: x, Bit: AsUInt32(ref x)))
//             .Where(val => val.Bit > 0 && (val.Bit & (val.Bit - 1)) == 0)
//             .ToArray();

//         if (values != null && values.Length != tuples.Length)
//         {
//             throw new ArgumentException($"The number of custom values ({values.Length}) must exactly match the number of allowed single-bit flags ({tuples.Length}).", nameof(values));
//         }

//         var all = 0u;

//         foreach (var (_, bit) in tuples)
//         {
//             all |= bit;
//         }

//         var defaultBits = AsUInt32(ref defaultValue);

//         if ((defaultBits & ~all) != 0)
//         {
//             throw new ArgumentException($"The defaultValue contains flags that are not present in the allowed subset.", nameof(defaultValue));
//         }

//         idPrefix = idPrefix.Replace("%type%", enumType.Name);

//         allTranslationId = idPrefix + (allId ?? "All");
//         noneTranslationId = idPrefix + (noneId ?? "None");

//         All = all;
//         Flags = [.. tuples.Select(x => x.Bit)];
//         AllowedValues = [.. tuples.Select(x => x.Val)];
//         AllName = MiraLocaleManager.GetOrCreateLocaleString(allTranslationId);
//         NoneName = MiraLocaleManager.GetOrCreateLocaleString(noneTranslationId);
//         Values = [.. (values ?? AllowedValues.Cast<object>()).Select(x => idPrefix + x)];
//         StringNameValues = [.. Values.Select(MiraLocaleManager.GetOrCreateLocaleString)];

//         var value = Value;

//         var data = ScriptableObject.CreateInstance<FlagsGameSetting>();
//         data.Type = global::OptionTypes.MultipleChoice; // How nice of Innersloth to provide us with a pre-defined enum value
//         data.Value = AsUInt32(ref value);
//         data.All = All;
//         data.Flags = Flags;
//         data.Values = StringNameValues;
//         data.NoneName = NoneName;
//         data.AllName = AllName;
//         data.Title = StringName;

//         Data = data;
//     }

//     /// <inheritdoc cref="ModdedFlagsOption(string, string, T, string, T[], string[], string, string, bool)"/>
//     public ModdedFlagsOption(string groupPrefix, string title, T defaultValue, T[]? allowedValues = null, string[]? values = null, string? noneId = null, string? allId = null, bool includeInPreset = true)
//         : this(groupPrefix, title, defaultValue, string.Empty, allowedValues, values, noneId, allId, includeInPreset)
//     {
//     }

//     /// <inheritdoc cref="ModdedFlagsOption(string, string, T, string, T[], string[], string, string, bool)"/>
//     public ModdedFlagsOption(string title, T defaultValue, string idPrefix, T[]? allowedValues = null, string[]? values = null, string? noneId = null, string? allId = null, bool includeInPreset = true)
//         : this(string.Empty, title, defaultValue, idPrefix, allowedValues, values, noneId, allId, includeInPreset)
//     {
//     }

//     /// <inheritdoc cref="ModdedFlagsOption(string, string, T, string, T[], string[], string, string, bool)"/>
//     public ModdedFlagsOption(string title, T defaultValue, T[]? allowedValues = null, string[]? values = null, string? noneId = null, string? allId = null, bool includeInPreset = true)
//         : this(string.Empty, title, defaultValue, string.Empty, allowedValues, values, noneId, allId, includeInPreset)
//     {
//     }

//     /// <inheritdoc/>
//     public override OptionBehaviour CreateOption(ToggleOption toggleOpt, NumberOption numberOpt, StringOption stringOpt, PlayerOption playerOpt, Transform container)
//     {
//         var multiSelectOption = UObject.Instantiate(GameOptionsMenuPatch.FlagOptionOrigin, container);
//         multiSelectOption.name = $"{ParentMod!.OptionsTitleText}.FlagsOption.{Title}";
//         multiSelectOption.gameObject.SetActive(true);

//         multiSelectOption.Option = this;

//         multiSelectOption.SetUpFromData(Data, 20);

//         multiSelectOption.OnValueChanged = (Action<OptionBehaviour>)ValueChanged;

//         OptionBehaviour = multiSelectOption;

//         return multiSelectOption;
//     }

//     /// <inheritdoc/>
//     public override float GetFloatData()
//     {
//         return AsUInt32(ref _value);
//     }

//     /// <inheritdoc/>
//     public override NetData GetNetData()
//     {
//         var buffer = new byte[Unsafe.SizeOf<T>()];
//         Unsafe.WriteUnaligned(ref buffer[0], _value);
//         return new(Id, buffer);
//     }

//     /// <inheritdoc/>
//     public override void HandleNetData(byte[] data)
//     {
//         SetValue(Unsafe.ReadUnaligned<T>(ref data[0]));
//     }

//     /// <inheritdoc/>
//     public override string GetDisplayValue()
//     {
//         var value = AsUInt32(ref _value);

//         if (value == 0)
//         {
//             return noneTranslationId.Translate();
//         }

//         if (value == All)
//         {
//             return allTranslationId.Translate();
//         }

//         var activeCount = 0;
//         var firstActiveName = string.Empty;
//         var foundFirst = false;

//         for (var i = 0; i < Flags.Length; i++)
//         {
//             var flag = Flags[i];

//             if ((value & flag) != flag)
//                 continue;

//             if (!foundFirst)
//             {
//                 firstActiveName = Values[i];
//                 foundFirst = true;
//             }

//             activeCount++;
//         }

//         if (activeCount == 0)
//         {
//             return noneTranslationId.Translate();
//         }

//         var firstNameString = firstActiveName.Translate();

//         if (activeCount == 1)
//         {
//             return firstNameString;
//         }

//         return "MiraApi.Compound".Translate(firstNameString, activeCount - 1);
//     }

//     /// <inheritdoc/>
//     public override T GetValueFromOptionBehaviour(OptionBehaviour optionBehaviour)
//     {
//         var number = optionBehaviour.GetInt();
//         var casted = Unsafe.As<int, uint>(ref number);
//         return AsEnum(ref casted);
//     }

//     /// <inheritdoc/>
//     protected override void OnValueChanged(T newValue)
//     {
//         if (OptionBehaviour && OptionBehaviour is FlagsOption opt)
//         {
//             opt.Value = AsUInt32(ref newValue);
//         }
//     }

//     /// <inheritdoc/>
//     protected override ConfigDescription? CreateDescription()
//     {
//         return new(string.Empty, new AcceptableFlagValues<T>(AllowedValues));
//     }

//     /// <inheritdoc/>
//     protected override T ModifyValue(T newValue, T oldValue)
//     {
//         var intNewValue = AsUInt32(ref newValue);
//         var result = intNewValue & All;
//         return AsEnum(ref result);
//     }

//     /// <summary>
//     /// Checks to see if a certain flag is enabled.
//     /// </summary>
//     /// <param name="flag">The flag to check.</param>
//     /// <returns>true if the flag is enabled; otherwise false.</returns>
//     public bool HasFlag(T flag)
//     {
//         var numValue = AsUInt32(ref _value);
//         var numFlag = AsUInt32(ref flag);
//         return (numValue & numFlag) == numFlag;
//     }

//     /// <summary>
//     /// Implicitly converts the option to a <see langword="uint"/>.
//     /// </summary>
//     /// <param name="option">The option.</param>
//     /// <returns>Integer value.</returns>
//     public static implicit operator uint(ModdedFlagsOption<T> option)
//     {
//         var value = option.Value;
//         return AsUInt32(ref value);
//     }

//     [MethodImpl(MethodImplOptions.AggressiveInlining)]
//     private static uint AsUInt32(ref T value)
//     {
//         if (Unsafe.SizeOf<T>() == 1)
//         {
//             return IsSignedUnderlyingType
//                 ? unchecked((uint)Unsafe.As<T, sbyte>(ref value))
//                 : Unsafe.As<T, byte>(ref value);
//         }

//         if (Unsafe.SizeOf<T>() == 2)
//         {
//             return IsSignedUnderlyingType
//                 ? unchecked((uint)Unsafe.As<T, short>(ref value))
//                 : Unsafe.As<T, ushort>(ref value);
//         }

//         return IsSignedUnderlyingType
//             ? unchecked((uint)Unsafe.As<T, int>(ref value))
//             : Unsafe.As<T, uint>(ref value);
//     }

//     [MethodImpl(MethodImplOptions.AggressiveInlining)]
//     private static T AsEnum(ref uint value)
//     {
//         if (Unsafe.SizeOf<T>() == 1)
//         {
//             if (IsSignedUnderlyingType)
//             {
//                 var castedValue = (sbyte)value;
//                 return Unsafe.As<sbyte, T>(ref castedValue);
//             }
//             else
//             {
//                 var castedValue = (byte)value;
//                 return Unsafe.As<byte, T>(ref castedValue);
//             }
//         }

//         if (Unsafe.SizeOf<T>() == 2)
//         {
//             if (IsSignedUnderlyingType)
//             {
//                 var castedValue = (short)value;
//                 return Unsafe.As<short, T>(ref castedValue);
//             }
//             else
//             {
//                 var castedValue = (ushort)value;
//                 return Unsafe.As<ushort, T>(ref castedValue);
//             }
//         }

//         if (IsSignedUnderlyingType)
//         {
//             var castedValue = (int)value;
//             return Unsafe.As<int, T>(ref castedValue);
//         }
//         else
//         {
//             return Unsafe.As<uint, T>(ref value);
//         }
//     }
// }
