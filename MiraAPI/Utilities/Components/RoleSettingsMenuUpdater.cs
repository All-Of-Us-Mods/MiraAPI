using System.Diagnostics.CodeAnalysis;
using System.Linq;
using MiraAPI.Patches.Options;
using Reactor.Utilities.Attributes;
using UnityEngine;

namespace MiraAPI.Utilities.Components;

/// <summary>
/// Updates the visuals of the <see cref="RolesSettingsMenu"/> in a fixed update loop.
/// </summary>
/// <param name="cppPtr">The C++ pointer to the object.</param>
[RegisterInIl2Cpp]
[SuppressMessage("Style", "IDE0051:Remove unused private members", Justification = "Unity convention.")]
public sealed class RoleSettingsMenuUpdater(nint cppPtr) : MonoBehaviour(cppPtr)
{
    private RolesSettingsMenu menu;

    private void Awake()
    {
        menu = GetComponent<RolesSettingsMenu>();
    }

    private void OnDisable()
    {
        RoleSettingMenuPatches.RestoreRoleOptions();
    }

    private void FixedUpdate()
    {
        if (menu == null || RoleSettingMenuPatches.CurrentRole == null || RoleSettingMenuPatches.CurrentRoleGroups == null) return;

        RoleSettingMenuPatches.LinkRoleOptions();

        var hasImage = RoleSettingMenuPatches.CurrentRole.RoleScreenshot != null;
        var end = RoleSettingMenuPatches.VanillaOptionsEnd;
        var x = end?.x ?? (hasImage ? 2.17f : 1.1f);
        var num = end?.y ?? (hasImage ? -0.872f : -1);
        foreach (var (group, options) in RoleSettingMenuPatches.CurrentRoleGroups)
        {
            if (RoleSettingMenuPatches.CurrentRoleHeaders.TryGetValue(group, out var header) && header != null)
            {
                var anyVisible = options.Any(o => o.Visible());
                header.gameObject.SetActive(anyVisible);
                if (anyVisible)
                {
                    num += -0.15f;
                    header.transform.localPosition = new Vector3(x + 0.35f, num + 0.2f, -2f);
                    num += -0.4f;
                }
            }

            foreach (var opt in options)
            {
                var behaviour = opt.OptionBehaviour;

                if (behaviour == null) continue;

                if (!opt.Visible())
                {
                    behaviour.gameObject.SetActive(false);
                    continue;
                }

                behaviour.transform.localPosition = new Vector3(x, num, -2f);
                behaviour.gameObject.SetActive(true);
                num += -0.45f;
            }
        }

        menu.scrollBar.SetYBoundsMax(-num - (MenuState.Instance.CurrentModIdx == 0 ? 2f : 3f));
    }
}
