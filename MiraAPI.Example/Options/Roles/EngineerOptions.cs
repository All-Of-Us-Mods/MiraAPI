using System;
using MiraAPI.GameOptions;
using MiraAPI.GameOptions.Attributes;
using UnityEngine;

namespace MiraAPI.Example.Options.Roles;

public class EngineerOptions : AbstractOptionGroup
{
    public override string GroupName => "ApiExample.Role.Engineer.Settings";
    public override Type OptionableType => typeof(EngineerRole);
    public override Color GroupColor => Color.green;

    [ModdedToggleOption("ApiExample.Role.Engineer.Settings.CanVent")]
    public bool CanVent { get; set; } = true;
}
