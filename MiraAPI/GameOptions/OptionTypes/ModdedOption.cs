using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using BepInEx.Configuration;
using MiraAPI.Networking;
using MiraAPI.PluginLoading;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using Reactor.Networking.Rpc;
using UnityEngine;

namespace MiraAPI.GameOptions.OptionTypes;

/// <summary>
/// Represents a modded option.
/// </summary>
/// <typeparam name="T">The value type.</typeparam>
public abstract class ModdedOption<T> : IModdedOption
{
    /// <inheritdoc/>
    public uint Id { get; } = ModdedOptionsManager.NextId;

    /// <inheritdoc/>
    public string Title { get; set; }

    /// <inheritdoc/>
    public StringNames StringName { get; }

    /// <summary>
    /// Gets or sets the value of the option.
    /// </summary>
    public T Value
    {
        get => Getter != null ? Getter(_value) : _value;
        protected set
        {
            value = ModifyValue(value, _value);

            if (Setter != null)
                value = Setter(value, _value);

            _value = value;
        }
    }

    /// <summary>
    /// The backing value field. Use only for raw and quick comparisons, otherwise use <see cref="Value"/>.
    /// </summary>
    [SuppressMessage("Design", "CA1051:Do not declare visible instance fields", Justification = "Useful for raw checks that do not need modifications upon read or write.")]
    [SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1401:Fields should be private", Justification = "Read above.")]
    protected T _value;

    /// <summary>
    /// Gets the default value of the option.
    /// </summary>
    public T DefaultValue { get; }

    /// <inheritdoc/>
    public Func<bool> Visible { get; set; } = DelegateUtilities.AlwaysTrue;

    /// <inheritdoc/>
    public IReadOnlyList<Type> SharedWith { get; set; } = [];

    /// <inheritdoc/>
    public bool IncludeInPreset { get; set; }

    /// <inheritdoc/>
    public bool ShowNotification { get; set; } = true;

    /// <inheritdoc/>
    public BaseGameSetting Data { get; protected set; } = null!;

    /// <inheritdoc cref="IModdedOption.Getter"/>
    public Func<T, T>? Getter { get; set; }

    /// <inheritdoc cref="IModdedOption.Setter"/>
    public Func<T, T, T>? Setter { get; set; }

    /// <inheritdoc cref="IModdedOption.ChangedEvent"/>
    public Action<T>? ChangedEvent { get; set; }

    /// <inheritdoc/>
    public OptionBehaviour? OptionBehaviour { get; set; }

    /// <inheritdoc/>
    public ConfigDefinition? ConfigDefinition { get; set; }

    /// <inheritdoc/>
    public AbstractOptionGroup ParentGroup { get; set; }

    /// <inheritdoc/>
    public IMiraPlugin? ParentMod
    {
        get;
        set
        {
            if (field != null || value == null) return;
            field = value;

            var entry = field.GetConfigFile().Bind(ConfigDefinition, DefaultValue, CreateDescription());
            Value = entry.Value;
        }
    }

    /// <inheritdoc/>
    Delegate? IModdedOption.Getter
    {
        get => Getter;
        set => Getter = value as Func<T, T>;
    }

    /// <inheritdoc/>
    Delegate? IModdedOption.Setter
    {
        get => Setter;
        set => Setter = value as Func<T, T, T>;
    }

    /// <inheritdoc/>
    Delegate? IModdedOption.ChangedEvent
    {
        get => ChangedEvent;
        set => ChangedEvent = value as Action<T>;
    }

    /// <inheritdoc/>
    public virtual OptionNotifConfiguration Configuration => new(ParentGroup);

    /// <summary>
    /// Initializes a new instance of the <see cref="ModdedOption{T}"/> class.
    /// </summary>
    /// <param name="groupPrefix">The translation ID prefix of the group containing this option.</param>
    /// <param name="title">The option title.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="includeInPreset">Whether to include the option in the preset.</param>
    protected ModdedOption(string groupPrefix, string title, T defaultValue, bool includeInPreset = true)
    {
        var translationId = groupPrefix + title;

        Title = translationId;
        StringName = MiraLocaleManager.GetOrCreateLocaleString(translationId);
        DefaultValue = _value = defaultValue;
        IncludeInPreset = includeInPreset;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ModdedOption{T}"/> class.
    /// </summary>
    /// <param name="title">The option title.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="includeInPreset">Whether to include the option in the preset.</param>
    protected ModdedOption(string title, T defaultValue, bool includeInPreset = true)
        : this(string.Empty, title, defaultValue, includeInPreset)
    {
    }

    internal void ValueChanged(OptionBehaviour optionBehaviour)
    {
        SetValue(GetValueFromOptionBehaviour(optionBehaviour));
    }

    /// <summary>
    /// Sets the value of the option.
    /// </summary>
    /// <param name="newValue">The new value.</param>
    /// <param name="sendRpc">Whether to send the value to other players.</param>
    public void SetValue(T newValue, bool sendRpc = true)
    {
        var oldVal = _value;
        Value = newValue;

        if (!EqualityComparer<T>.Default.Equals(_value, oldVal))
        {
            ChangedEvent?.Invoke(_value);
        }

        if (sendRpc && AmongUsClient.Instance.AmHost)
        {
            if (ParentMod?.GetConfigFile().TryGetEntry<T>(ConfigDefinition, out var entry) == true)
            {
                entry.Value = _value;
            }

            Rpc<SyncGameOptionsRpc>.Instance.Send(PlayerControl.LocalPlayer, new MiraOptionNetData(true, [GetNetData()]), true);
        }

        if (ShowNotification && HudManager.InstanceExists)
            ShowNotif();

        OnValueChanged(_value);
        ShowNotification = true;
    }

    /// <inheritdoc/>
    public void SaveToPreset(ConfigFile presetConfig, bool saveDefault = false)
    {
        if (ConfigDefinition is null)
        {
            Error($"Attempted to save {Title} to preset, but ConfigDefinition is null.");
            return;
        }

        Bind(presetConfig);
        presetConfig[ConfigDefinition].BoxedValue = saveDefault ? DefaultValue : Value;
    }

    /// <inheritdoc/>
    public void Bind(ConfigFile config)
    {
        config.Bind(ConfigDefinition, DefaultValue, CreateDescription());
    }

    /// <inheritdoc/>
    public void LoadFromPreset(ConfigFile presetConfig)
    {
        if (presetConfig.TryGetEntry(ConfigDefinition, out ConfigEntry<T> entry))
        {
            SetValue(entry.Value, false);
        }
        else
        {
            Error($"Attempted to load {Title} from preset, but ConfigDefinition is not found in preset.");
        }
    }

    /// <inheritdoc/>
    public Type GetValueType()
    {
        return typeof(T);
    }

    /// <inheritdoc/>
    public abstract float GetFloatData();

    /// <inheritdoc/>
    public abstract NetData GetNetData();

    /// <inheritdoc/>
    public abstract void HandleNetData(byte[] data);

    /// <summary>
    /// Handles the value changed event.
    /// </summary>
    /// <param name="newValue">The new value.</param>
    protected abstract void OnValueChanged(T newValue);

    /// <summary>
    /// Gets the value from the option behaviour.
    /// </summary>
    /// <param name="optionBehaviour">The OptionBehaviour.</param>
    /// <returns>The value.</returns>
    public abstract T GetValueFromOptionBehaviour(OptionBehaviour optionBehaviour);

    /// <inheritdoc/>
    public abstract OptionBehaviour CreateOption(
        ToggleOption toggleOpt,
        NumberOption numberOpt,
        StringOption stringOpt,
        PlayerOption playerOpt,
        Transform container);

    /// <inheritdoc/>
    public virtual string GetDisplayValue()
    {
        return Data.GetValueString(GetFloatData());
    }

    /// <summary>
    /// Modifies the incoming value with respect to the previous value. This is invoked before the <see cref="ModdedOption{T}.Setter"/> (if it's set).
    /// </summary>
    /// <param name="newValue">The new value.</param>
    /// <param name="oldValue">The old value.</param>
    /// <returns>The modified value.</returns>
    protected virtual T ModifyValue(T newValue, T oldValue)
    {
        return newValue;
    }

    /// <summary>
    /// Creates a <see cref="ConfigDescription"/> instance for the option's backing config.
    /// </summary>
    /// <returns>The option's config description, or null if there is none.</returns>
    protected virtual ConfigDescription? CreateDescription()
    {
        return null;
    }

    /// <summary>
    /// Pops the notification modifier.
    /// </summary>
    protected virtual void ShowNotif()
    {
        ModdedOptionsManager.AddSettingsChangeMessage(
            HudManager.Instance.Notifier,
            StringName,
            GetDisplayValue(),
            Configuration.PopUpTextColor,
            Configuration.PopUpIconTmp,
            false);
    }

    /// <summary>
    /// Implicitly converts the option to type of <typeparamref name="T"/>.
    /// </summary>
    /// <param name="option">The option.</param>
    /// <returns>Value of type <typeparamref name="T"/>.</returns>
    public static implicit operator T(ModdedOption<T> option)
    {
        return option.Value;
    }
}
