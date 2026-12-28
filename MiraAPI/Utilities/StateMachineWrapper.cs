using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes;
using Object = Il2CppSystem.Object;

namespace MiraAPI.Utilities;

/// <summary>
/// A wrapper for state machine objects to access their parent instance and state.
/// </summary>
/// <typeparam name="T">The type of the parent class that owns the state machine.</typeparam>
public class StateMachineWrapper<T>
    where T : Il2CppObjectBase
{
    private readonly Il2CppObjectBase _stateMachine;
    private readonly Type _stateMachineType;

    // normally it is fields, but IL2CPP turns them into properties
    private readonly StateMachineCache.CoreProperties _core;

    /// <summary>
    /// Gets the instance of the <typeparamref name="T"/>.
    /// </summary>
    public T Instance => field ??= (T)_core.This.GetValue(_stateMachine)!;

    /// <summary>
    /// Initializes a new instance of the <see cref="StateMachineWrapper{T}"/> class.
    /// </summary>
    /// <param name="stateMachine">The state machine instance to wrap.</param>
    public StateMachineWrapper(Il2CppObjectBase stateMachine)
    {
        ArgumentNullException.ThrowIfNull(stateMachine);
        _stateMachine = stateMachine;
        _stateMachineType = _stateMachine.GetType();
        _core = StateMachineCache.GetCore(_stateMachineType);
    }

    /// <summary>
    /// Gets the current state of the state machine.
    /// </summary>
    /// <returns>The current state as an integer.</returns>
    public int GetState()
    {
        return (int)_core.State.GetValue(_stateMachine)!;
    }

    /// <summary>
    /// Sets the current state of the state machine.
    /// </summary>
    /// <param name="newState">The new state to use.</param>
    public void SetState(int newState)
    {
        _core.State.SetValue(_stateMachine, newState);
    }

    /// <summary>
    /// Gets the newest yield return of the state machine.
    /// </summary>
    /// <returns>The most recent return value.</returns>
    public Object? GetRecentReturn()
    {
        return (Object?)_core.Current.GetValue(_stateMachine)!;
    }

    /// <summary>
    /// Sets the newest yield return of the state machine.
    /// </summary>
    /// <param name="newReturn">The new return to use.</param>
    public void SetRecentReturn(Object newReturn)
    {
        _core.Current.SetValue(_stateMachine, newReturn);
    }

    /// <summary>
    /// Gets a parameter of type <typeparamref name="TField"/> from the state machine by its name.
    /// </summary>
    /// <param name="parameterName">The name of the parameter to retrieve.</param>
    /// <typeparam name="TField">The type of the parameter to retrieve.</typeparam>
    /// <returns>The value of the specified parameter.</returns>
    /// <exception cref="MissingFieldException">Thrown if the specified parameter does not exist.</exception>
    public TField? GetParameter<TField>(string parameterName)
    {
        var property = StateMachineCache.GetParameter(_stateMachineType, parameterName);
        return (TField?)property.GetValue(_stateMachine);
    }

    /// <summary>
    /// Sets a parameter of type <typeparamref name="TField"/> from the state machine by its name.
    /// </summary>
    /// <typeparam name="TField">The type of the parameter to set.</typeparam>
    /// <param name="parameterName">The name of the parameter to set.</param>
    /// <param name="value">The new value of the parameter.</param>
    /// <exception cref="MissingFieldException">Thrown if the specified parameter does not exist.</exception>
    public void SetParameter<TField>(string parameterName, TField value)
    {
        var property = StateMachineCache.GetParameter(_stateMachineType, parameterName);
        property.SetValue(_stateMachine, value);
    }

    /// <summary>
    /// Implicitly converts a state machine wrapper into its <typeparamref name="T"/> instance.
    /// </summary>
    /// <param name="wrapper">The wrapper.</param>
    public static implicit operator T(StateMachineWrapper<T> wrapper) => wrapper.Instance;
}

internal static class StateMachineCache
{
    private static readonly Dictionary<Type, CoreProperties> CoreCache = [];
    private static readonly Dictionary<(Type, string), PropertyInfo> ParameterCache = [];

    public sealed record CoreProperties(PropertyInfo This, PropertyInfo State, PropertyInfo Current);

    public static CoreProperties GetCore(Type stateMachineType) =>
        CoreCache.GetOrAdd(stateMachineType, static type =>
        {
            var thisProp = AccessTools.Property(type, "__4__this");
            var stateProp = AccessTools.Property(type, "__1__state");
            var currentProp = AccessTools.Property(type, "__2__current");

            if (thisProp == null || stateProp == null || currentProp == null)
                throw new MissingMemberException($"Could not find required properties in type {type.Name}.");

            return new CoreProperties(thisProp, stateProp, currentProp);
        });

    public static PropertyInfo GetParameter(Type stateMachineType, string parameterName) =>
        ParameterCache.GetOrAdd((stateMachineType, parameterName), static key =>
            AccessTools.Property(key.Item1, key.Item2)
            ?? throw new MissingFieldException(
                $"Could not find parameter {key.Item2} in state machine of type {key.Item1.Name}."));
}
