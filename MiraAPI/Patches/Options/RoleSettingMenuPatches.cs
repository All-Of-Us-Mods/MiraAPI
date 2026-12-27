using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime;
using MiraAPI.GameModes;
using MiraAPI.GameOptions;
using MiraAPI.Networking;
using MiraAPI.PluginLoading;
using MiraAPI.Roles;
using MiraAPI.Translation;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using MiraAPI.Utilities.Components;
using Reactor.Networking.Rpc;
using Reactor.Utilities.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using static UnityEngine.UI.Button;

namespace MiraAPI.Patches.Options;

[HarmonyPatch(typeof(RolesSettingsMenu))]
[SuppressMessage("Critical Code Smell", "S2223:Non-constant static fields should not be visible", Justification = "Is internal code. Property-level protections are not required.")]
[SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1401:Fields should be private", Justification = "Read above.")]
public static class RoleSettingMenuPatches
{
    private static readonly Dictionary<RoleOptionsGroup, bool> RoleGroupHidden = [];

    internal static RoleBehaviour? CurrentRole;
    internal static (AbstractOptionGroup Group, IModdedOption[] Options)[]? CurrentRoleGroups;
    internal static readonly Dictionary<AbstractOptionGroup, CategoryHeaderMasked> CurrentRoleHeaders = [];
    internal static Vector2? VanillaOptionsEnd;
    private static readonly Dictionary<IModdedOption, (OptionBehaviour Role, OptionBehaviour? Original)> BorrowedOptions = [];

    private const string RoleGroupHeaderName = "RoleGroupHeader";

    private static float scrollerNum = 0.522f;

    [HarmonyPostfix]
    [HarmonyPatch(nameof(RolesSettingsMenu.Awake))]
    public static void OnAwake(RolesSettingsMenu __instance)
    {
        __instance.gameObject.AddComponent<RoleSettingsMenuUpdater>();
    }

    [HarmonyPostfix]
    [HarmonyPatch(nameof(RolesSettingsMenu.OnEnable))]
    public static void OpenPatch()
    {
        HudManager.Instance.PlayerCam.OverrideScreenShakeEnabled = false;
    }

    private static IEnumerator CoQuotaTabPatch(RolesSettingsMenu roleMenu)
    {
        CurrentRole = null;
        CurrentRoleGroups = null;
        ClearGroupHeaders(roleMenu);

        roleMenu.QuotaTabSelectables.Clear();
        roleMenu.roleChances.Clear();
        roleMenu.advancedSettingChildren.Clear();

        var maskBg = roleMenu.scrollBar.transform.Find("MaskBg");
        var hitbox = roleMenu.scrollBar.transform.Find("Hitbox");
        var dividerImage = roleMenu.transform.Find("HeaderButtons/DividerImage");

        if (MenuState.Instance.CurrentModIdx == 0)
        {
            roleMenu.AllButton.transform.parent.gameObject.SetActive(true);
            roleMenu.AllButton.gameObject.SetActive(true);
            roleMenu.scrollBar.transform.localPosition = new Vector3(-1.4957f, 0.657f, -4);
            maskBg.localPosition = new Vector3(1.5353f, -.5734f, -.1f);
            maskBg.localScale = new Vector3(6.6811f, 3.3563f, 0.5598f);
            hitbox.localPosition = new Vector3(0.3297f, -.2333f, 4f);
            hitbox.localScale = new Vector3(1, 1, 1);
            dividerImage.gameObject.SetActive(true);
        }
        else
        {
            roleMenu.AllButton.transform.parent.gameObject.SetActive(false);
            roleMenu.AllButton.gameObject.SetActive(false);
            roleMenu.scrollBar.transform.localPosition = new Vector3(-1.4957f, 1.5261f, -4);
            maskBg.localPosition = new Vector3(1.5353f, -1.0607f, -.1f);
            maskBg.localScale = new Vector3(6.6811f, 4.1563f, 0.5598f);
            hitbox.localPosition = new Vector3(0.3297f, -.6333f, 4f);
            hitbox.localScale = new Vector3(1, 1.2f, 1);
            dividerImage.gameObject.SetActive(false);
        }

        var queuedRefresh = false;
        if (MenuState.Instance.QueuedRoleMenuRefresh.TryGetValue(MenuState.Instance.CurrentModIdx, out var queued) && queued)
        {
            queuedRefresh = true;
            var roleOptionSettings = roleMenu.scrollBar.Inner.GetComponentsInChildren<RoleOptionSetting>(true);
            var headers = roleMenu.scrollBar.Inner.GetComponentsInChildren<CategoryHeaderMasked>(true);
            foreach (var child in roleOptionSettings)
            {
                UObject.Destroy(child.gameObject);
            }

            foreach (var child in headers)
            {
                UObject.Destroy(child.gameObject);
            }

            yield return null;
            MenuState.Instance.QueuedRoleMenuRefresh[MenuState.Instance.CurrentModIdx] = false;
        }

        if (!queuedRefresh && MenuState.Instance.FinishedRoleMenus.TryGetValue(MenuState.Instance.CurrentModIdx, out var finished) && finished)
        {
            var roleOptionSettings = roleMenu.scrollBar.Inner.GetComponentsInChildren<RoleOptionSetting>(true);
            foreach (var r in roleOptionSettings)
            {
                roleMenu.roleChances.Add(r);
                roleMenu.QuotaTabSelectables.AddRange(new CppCollections.IEnumerable<UiElement>(r.ControllerSelectable.Pointer));
            }

            Info($"Already created role options for {MenuState.Instance.CurrentModIdx}");
        }
        else
        {
            if (MenuState.Instance.CurrentModIdx == 0)
            {
                var num = 0.662f;

                var list = CustomRoleManager.AllRoles.Where(r =>
                    !r.IsCustomRole() && !r.IsRoleBlacklisted() && r.TeamType == RoleTeamTypes.Crewmate &&
                    r.Role != RoleTypes.Crewmate &&
                    r.Role != RoleTypes.CrewmateGhost).ToList();
                var list2 = CustomRoleManager.AllRoles.Where(r =>
                    !r.IsCustomRole() && !r.IsRoleBlacklisted() && r.TeamType == RoleTeamTypes.Impostor &&
                    r.Role != RoleTypes.Impostor &&
                    r.Role != RoleTypes.ImpostorGhost).ToList();

                if (roleMenu.roleTabs == null || roleMenu.roleTabs.Count == 0)
                {
                    var num2 = -1.928f;
                    roleMenu.roleTabs = new();
                    roleMenu.roleTabs.Add(roleMenu.AllButton);
                    foreach (var t in list.Concat(list2))
                    {
                        roleMenu.AddRoleTab(t, ref num2);
                        var role = t;
                        roleMenu.roleTabs[roleMenu.roleTabs.Count - 1].OnClick
                            .AddListener((Action)(() => AddVanillaRoleOptions(roleMenu, role)));
                    }
                }

                var categoryHeaderEditRole = UObject.Instantiate(
                    roleMenu.categoryHeaderEditRoleOrigin,
                    roleMenu.RoleChancesSettings.transform);
                categoryHeaderEditRole.SetHeader(StringNames.CrewmateRolesHeader, 20);
                categoryHeaderEditRole.transform.localPosition = new Vector3(4.986f, num, -2f);
                num -= 0.522f;
                var num3 = 0;
                foreach (var t in list)
                {
                    roleMenu.CreateQuotaOption(t, ref num, num3);
                    num3++;
                }

                num -= 0.22f;
                var categoryHeaderEditRole2 = UObject.Instantiate(
                    roleMenu.categoryHeaderEditRoleOrigin,
                    Vector3.zero,
                    Quaternion.identity,
                    roleMenu.RoleChancesSettings.transform);
                categoryHeaderEditRole2.SetHeader(StringNames.ImpostorRolesHeader, 20);
                categoryHeaderEditRole2.transform.localPosition = new Vector3(4.986f, num, -2f);
                num -= 0.522f;
                foreach (var t in list2)
                {
                    roleMenu.CreateQuotaOption(t, ref num, num3);
                    num3++;
                }

                Info($"Created {num3} role options for the default game.");
            }
            else
            {
                scrollerNum = 0.522f;

                var num4 = 0;
                var roleOptionSettings = roleMenu.scrollBar.Inner.GetComponentsInChildren<RoleOptionSetting>(false);
                var headers = roleMenu.scrollBar.Inner.GetComponentsInChildren<CategoryHeaderMasked>(false);
                foreach (var child in roleOptionSettings)
                {
                    UObject.Destroy(child.gameObject);
                }

                foreach (var child in headers)
                {
                    UObject.Destroy(child.gameObject);
                }

                yield return null;

                var roleGroups = MenuState.Instance.CurrentMod.InternalRoles.Values.OfType<ICustomRole>()
                    .ToLookup(x => x.RoleOptionsGroup);

                if (roleGroups.Count == 0)
                {
                    Error("No role groups found for the selected mod.");
                }
                else
                {
                    // sort the groups by priority
                    var sortedRoleGroups = roleGroups
                        .OrderBy(x => x.Key.Priority)
                        .ThenBy(x => x.Key.Name);

                    var quotaThing = roleMenu.categoryHeaderEditRoleOrigin.transform.Find("QuotaHeader");
                    var usingNewQuota = false;
                    var template = roleMenu.transform.parent.parent.GetComponent<GameSettingMenu>().GameSettingsTab
                        .categoryHeaderOrigin;

                    foreach (var grouping in sortedRoleGroups)
                    {
                        if (!grouping.Any() ||
                            grouping.All(x => x.Configuration.HideSettings || !x.VisibleInSettings() || !x.Configuration.AssociatedGameMode.IsInstanceOfType(CustomGameModeManager.ActiveMode)))
                        {
                            continue;
                        }

                        var group = grouping.Key;

                        RoleGroupHidden.TryAdd(group, false);

                        var name = MiraLocaleManager.GetOrCreateLocaleString(group.Name);

                        var categoryHeaderMasked = UObject.Instantiate(
                            template,
                            Vector3.zero,
                            Quaternion.identity,
                            roleMenu.RoleChancesSettings.transform);

                        categoryHeaderMasked.SetHeader(name, 20);

                        var quotaInst = UObject.Instantiate(quotaThing, categoryHeaderMasked.transform);
                        quotaInst.transform.localScale = new Vector3(1.3f, 1.3f, 1.3f);
                        quotaInst.transform.localPosition = new Vector3(0.7f, -0.82f, 0);

                        var chanceText = quotaInst.transform.Find("Chance Text");
                        chanceText.transform.localPosition = new Vector3(4.3f, 0.0993f, 0);

                        var countText = quotaInst.transform.Find("# Text");
                        countText.transform.localPosition = new Vector3(1.9f, 0.0993f, 0f);

                        if (!usingNewQuota)
                        {
                            var blankLabel = quotaInst.transform.Find("BlankLabel").gameObject;
                            var chanceLabel = quotaInst.transform.Find("Chance Label").gameObject;
                            var countLabel = quotaInst.transform.Find("# Label").gameObject;
                            blankLabel.Destroy();
                            chanceLabel.Destroy();
                            countLabel.Destroy();
                            usingNewQuota = true;
                            quotaThing = quotaInst;
                        }

                        categoryHeaderMasked.Background.sprite = MiraAssets.CategoryHeader.LoadAsset();
                        categoryHeaderMasked.Background.sprite.texture.filterMode = FilterMode.Bilinear;
                        categoryHeaderMasked.Background.sprite.texture.wrapMode = TextureWrapMode.Clamp;

                        categoryHeaderMasked.Background.transform.localPosition = new Vector3(0.5f, -0.1833f, 0);

                        switch (name)
                        {
                            case StringNames.CrewmateRolesHeader:
                                categoryHeaderMasked.Title.color = Palette.CrewmateRoleHeaderTextBlue;
                                categoryHeaderMasked.Background.color = Palette.CrewmateRoleHeaderBlue;
                                break;
                            case StringNames.ImpostorRolesHeader:
                                categoryHeaderMasked.Title.color = Palette.ImpostorRoleHeaderTextRed;
                                categoryHeaderMasked.Background.color = Palette.ImpostorRoleHeaderRed;
                                break;
                            default:
                                categoryHeaderMasked.Title.color = group.Color.Equals(MiraApiPlugin.DefaultHeaderColor)
                                    ? Color.white
                                    : group.Color.FindAlternateColor();
                                categoryHeaderMasked.Divider.color = group.Color;
                                categoryHeaderMasked.Background.color = group.Color;
                                break;
                        }

                        categoryHeaderMasked.Title.fontStyle = roleMenu.categoryHeaderEditRoleOrigin.Title.fontStyle;
                        categoryHeaderMasked.Title.font = roleMenu.categoryHeaderEditRoleOrigin.Title.font;
                        categoryHeaderMasked.Title.fontMaterial =
                            roleMenu.categoryHeaderEditRoleOrigin.Title.fontMaterial;

                        categoryHeaderMasked.Divider.color = categoryHeaderMasked.Background.color;
                        categoryHeaderMasked.Background.transform.localPosition = new Vector3(0.55f, -0.1833f, 0);
                        categoryHeaderMasked.Background.size = new Vector2(
                            categoryHeaderMasked.Background.size.x + 1.5f,
                            categoryHeaderMasked.Background.size.y);

                        categoryHeaderMasked.transform.localScale = Vector3.one * 0.63f;
                        categoryHeaderMasked.transform.localPosition = new Vector3(-0.44f, scrollerNum, -2f);
                        categoryHeaderMasked.gameObject.SetActive(true);
                        quotaInst.gameObject.SetActive(!RoleGroupHidden[group]);

                        var label = RoleGroupHidden[group]
                            ? $"({"MiraApi.GameSetting.Global.ClickToOpen".Translate()})"
                            : $"({"MiraApi.GameSetting.Global.ClickToClose".Translate()})";
                        var newText = UObject.Instantiate(categoryHeaderMasked.Title, categoryHeaderMasked.transform);
                        newText.text = $"<size=70%>{label}</size>";
                        newText.transform.localPosition = new Vector3(2.6249f, -0.165f, 0f);
                        newText.GetComponent<TextTranslatorTMP>().Destroy();

                        scrollerNum -= 0.422f;

                        if (!RoleGroupHidden[group])
                        {
                            yield return
                                grouping.CoLoopWithBudget(role =>
                                {
                                    if (role is not RoleBehaviour roleBehaviour)
                                    {
                                        return;
                                    }

                                    var option = CreateQuotaOption(roleMenu, roleBehaviour, num4);
                                    if (option is not null)
                                    {
                                        num4++;
                                    }
                                });
                        }

                        var boxCol = categoryHeaderMasked.gameObject.AddComponent<BoxCollider2D>();
                        boxCol.size = new Vector2(7, 0.7f);
                        boxCol.offset = new Vector2(1.5f, -0.3f);

                        var headerBtn = categoryHeaderMasked.gameObject.AddComponent<PassiveButton>();
                        headerBtn.ClickSound = roleMenu.BackButton.GetComponent<PassiveButton>().ClickSound;
                        headerBtn.OnMouseOver = new UnityEvent();
                        headerBtn.OnMouseOut = new UnityEvent();
                        headerBtn.OnClick.AddListener((Action)(() =>
                        {
                            if (RoleGroupHidden.TryGetValue(group, out var groupHidden))
                            {
                                RoleGroupHidden[group] = !groupHidden;
                            }

                            MenuState.Instance.QueuedRoleMenuRefresh[MenuState.Instance.CurrentModIdx] = false;
                            MenuState.Instance.FinishedRoleMenus[MenuState.Instance.CurrentModIdx] = false;

                            foreach (var child in roleMenu.RoleChancesSettings.transform)
                            {
                                var transform = child.Cast<Transform>();
                                UObject.Destroy(transform.gameObject);
                            }

                            roleMenu.OpenChancesTab();
                        }));
                        headerBtn.SetButtonEnableState(true);

                        if (RoleGroupHidden.TryGetValue(group, out var value) && !value)
                        {
                            scrollerNum -= 0.4f;
                        }
                    }
                }
            }

            MenuState.Instance.QueuedRoleMenuRefresh[MenuState.Instance.CurrentModIdx] = false;
            MenuState.Instance.FinishedRoleMenus[MenuState.Instance.CurrentModIdx] = true;
        }

        roleMenu.SetScrollBounds();
        _quotaTabCoroutine = null;
    }

    private static Coroutine? _quotaTabCoroutine;

    [HarmonyPrefix]
    [HarmonyPatch(nameof(RolesSettingsMenu.OpenChancesTab))]
    public static bool OpenChancesTabPatch(RolesSettingsMenu __instance, bool controllerSelected)
    {
        __instance.selectedRoleTab = 0;
        __instance.RoleChancesSettings.SetActive(true);
        __instance.AdvancedRolesSettings.SetActive(false);
        __instance.ControllerSelectable.Clear();
        if (_quotaTabCoroutine != null)
        {
            GameSettingMenu.Instance.StopCoroutine(_quotaTabCoroutine);
        }

        __instance.QuotaTabSelectables ??= new();
        __instance.roleChances ??= new();
        __instance.advancedSettingChildren ??= new();

        _quotaTabCoroutine = GameSettingMenu.Instance.StartCoroutine(CoOpenChancesTab().WrapToIl2Cpp());
        return false;

        IEnumerator CoOpenChancesTab()
        {
            yield return CoQuotaTabPatch(__instance);
            if (controllerSelected)
            {
                __instance.ControllerSelectable.AddRange(
                    new CppCollections.IEnumerable<UiElement>(
                        __instance.QuotaTabSelectables.Pointer));
            }

            if (controllerSelected)
            {
                ControllerManager.Instance.CurrentUiState.SelectableUiElements = __instance.ControllerSelectable;
                if (__instance.ControllerSelectable.Count != 0)
                {
                    ControllerManager.Instance.SetDefaultSelection(__instance.ControllerSelectable[0]);
                }
            }

            var passiveButton = __instance.currentTabButton;
            if (passiveButton)
            {
                passiveButton.SelectButton(false);
            }

            __instance.AllButton.SelectButton(true);
            __instance.currentTabButton = __instance.AllButton;
        }
    }

    private static void SetScrollBounds(this RolesSettingsMenu menu, bool isRolesConfig = false)
    {
        var scroller = menu.scrollBar;
        scroller.Inner = isRolesConfig ? menu.AdvancedRolesSettings.transform : menu.RoleChancesSettings.transform;

        if (MenuState.Instance.CurrentModIdx == 0)
        {
            scroller.CalculateAndSetYBounds(menu.roleChances.Count + 3, 1f, 6f, 0.43f);
            return;
        }

        scroller.SetYBoundsMax(-scrollerNum - 2);
    }

    // Completed: turn this into a fixed update
    [HarmonyPrefix]
    [HarmonyPatch(nameof(RolesSettingsMenu.Update))]
    public static bool UpdatePatch(RolesSettingsMenu __instance)
    {
        // See RoleSettingsMenuUpdater.FixedUpdate in Utilities/Components/RoleSettingsMenuUpdater.cs
        return false;
    }

    private static void ValueChanged(OptionBehaviour obj)
    {
        var roleSetting = obj.Cast<RoleOptionSetting>();
        var role = roleSetting.Role as ICustomRole;
        if (role is null or { Configuration.HideSettings: true })
        {
            return;
        }

        try
        {
            if (role.Configuration.MaxRoleCount != 0)
            {
                role.SetCount(roleSetting.RoleMaxCount);
            }

            if (role.Configuration.CanModifyChance)
            {
                role.SetChance(roleSetting.RoleChance);
            }
        }
        catch (Exception e)
        {
            Warning(e);
        }

        roleSetting.UpdateValuesAndText(GameOptionsManager.Instance.CurrentGameOptions.RoleOptions);
        HudManager.Instance.Notifier.AddRoleSettingsChangeMessage(
            roleSetting.Role.StringName,
            roleSetting.RoleMaxCount,
            roleSetting.RoleChance,
            roleSetting.Role.TeamType);

        if (AmongUsClient.Instance.AmHost)
        {
            Rpc<SyncRoleOptionsRpc>.Instance.Send(PlayerControl.LocalPlayer, new MiraOptionNetData(true, [role.GetNetData()]), true);
        }

        GameOptionsManager.Instance.GameHostOptions = GameOptionsManager.Instance.CurrentGameOptions;
    }

    private static void CreateAdvancedSettings(RolesSettingsMenu __instance, RoleBehaviour role)
    {
        foreach (var optBehaviour in __instance.AdvancedRolesSettings.GetComponentsInChildren<OptionBehaviour>())
        {
            optBehaviour.gameObject.Destroy();
        }

        ClearGroupHeaders(__instance);

        CurrentRole = role;
        VanillaOptionsEnd = null;
        __instance.advancedSettingChildren.Clear();

        var type = role.GetType();
        var groups = GetRoleGroups(type)
            .Where(x => x.Group.GroupVisible())
            .OrderBy(x => x.Group.OptionableType == type ? 0 : 1)
            .ThenBy(x => x.Group.GroupPriority)
            .ToArray();

        CreateRoleGroupOptions(
            __instance,
            groups,
            groups.Where((x, i) => i > 0 || x.Group.OptionableType != type).Select(x => x.Group));
    }

    private static void AddVanillaRoleOptions(RolesSettingsMenu menu, RoleBehaviour role)
    {
        if (menu.advancedSettingChildren.Count > 0)
        {
            var last = menu.advancedSettingChildren[menu.advancedSettingChildren.Count - 1].transform.localPosition;
            VanillaOptionsEnd = new Vector2(last.x, last.y - 0.45f);
        }
        else
        {
            VanillaOptionsEnd = null;
        }

        var groups = GetRoleGroups(role)
            .Where(x => x.Group.GroupVisible())
            .OrderBy(x => x.Group.GroupPriority)
            .ToArray();

        CurrentRole = role;
        CreateRoleGroupOptions(menu, groups, groups.Select(x => x.Group));

        if (groups.Length > 0)
        {
            var bg = menu.AdvancedRolesSettings.transform.Find("Background");
            bg.localPosition = new Vector3(1.4041f, -7.08f, 0);
            bg.GetComponent<SpriteRenderer>().size = new Vector2(89.4628f, 100);
        }

        menu.SetScrollBounds(true);
        menu.scrollBar.ScrollToTop();
        menu.RefreshChildren();
    }

    private static void CreateRoleGroupOptions(
        RolesSettingsMenu __instance,
        (AbstractOptionGroup Group, IModdedOption[] Options)[] groups,
        IEnumerable<AbstractOptionGroup> headerGroups)
    {
        foreach (var group in headerGroups)
        {
            CurrentRoleHeaders[group] = CreateGroupHeader(__instance, group);
        }

        foreach (var option in groups.SelectMany(x => x.Options))
        {
            var original = option.OptionBehaviour;
            var newOpt = option.CreateOption(
                __instance.checkboxOrigin,
                __instance.numberOptionOrigin,
                __instance.stringOptionOrigin,
                GameSettingMenu.Instance.GameSettingsTab.playerOptionOrigin,
                __instance.AdvancedRolesSettings.transform);

            newOpt.SetClickMask(__instance.ButtonClickMask);

            SpriteRenderer[] componentsInChildren = newOpt.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var renderer in componentsInChildren)
            {
                renderer.material.SetInt(PlayerMaterial.MaskLayer, 20);
            }

            foreach (var fontMat in newOpt.GetComponentsInChildren<TextMeshPro>(true).Select(x => x.fontMaterial))
            {
                fontMat.SetFloat(ShaderID.StencilComp, 3f);
                fontMat.SetFloat(ShaderID.Stencil, 20);
            }

            newOpt.LabelBackground.enabled = false;
            __instance.advancedSettingChildren.Add(newOpt);

            newOpt.gameObject.SetActive(false);
            newOpt.Initialize();
            BorrowedOptions[option] = (newOpt, original);
        }

        CurrentRoleGroups = groups;
    }

    internal static IEnumerable<(AbstractOptionGroup Group, IModdedOption[] Options)> GetRoleGroups(Type roleType)
    {
        return GetRoleGroups(type => type == roleType);
    }

    internal static IEnumerable<(AbstractOptionGroup Group, IModdedOption[] Options)> GetRoleGroups(RoleBehaviour role)
    {
        if (role.IsCustomRole())
        {
            return GetRoleGroups(role.GetType());
        }

        var roleName = role.GetIl2CppType().FullName;

        return GetRoleGroups(type => type != null &&
                                     typeof(RoleBehaviour).IsAssignableFrom(type) &&
                                     Il2CppType.From(type).FullName == roleName);
    }

    private static IEnumerable<(AbstractOptionGroup Group, IModdedOption[] Options)> GetRoleGroups(Func<Type?, bool> isRole)
    {
        var sharedOptionSources = MiraPluginManager.Instance.RegisteredPlugins
            .SelectMany(x => x.InternalOptionGroups)
            .Where(group => isRole(group.OptionableType))
            .SelectMany(group => group.SharedOptionSources)
            .ToHashSet();

        return MiraPluginManager.Instance.RegisteredPlugins
            .SelectMany(x => x.InternalOptionGroups)
            .Select(group =>
            {
                if (isRole(group.OptionableType) || group.SharedWith.Any(isRole))
                {
                    return (Group: group, Options: group.Options.ToArray());
                }

                if (group.SharedWith.Any(sharedOptionSources.Contains))
                {
                    return (Group: group, Options: group.Options.ToArray());
                }

                return (Group: group, Options: group.Options
                    .Where(x => x.SharedWith.Any(type => isRole(type) || sharedOptionSources.Contains(type)))
                    .ToArray());
            })
            .Where(x => x.Options.Length > 0);
    }

    internal static void LinkRoleOptions()
    {
        foreach (var (option, borrowed) in BorrowedOptions)
        {
            option.OptionBehaviour = borrowed.Role;
        }
    }

    internal static void RestoreRoleOptions()
    {
        foreach (var (option, borrowed) in BorrowedOptions)
        {
            var original = borrowed.Original;
            option.OptionBehaviour = original;

            if (original == null)
            {
                continue;
            }

            if (original.TryCast<ToggleOption>() is { } toggle)
            {
                toggle.CheckMark.enabled = option.GetFloatData() > 0;
            }
            else if (original.TryCast<NumberOption>() is { } number)
            {
                number.Value = option.GetFloatData();
            }
            else if (original.TryCast<StringOption>() is { } text)
            {
                text.Value = (int)option.GetFloatData();
            }
        }
    }

    private static void ClearGroupHeaders(RolesSettingsMenu menu)
    {
        RestoreRoleOptions();
        BorrowedOptions.Clear();

        foreach (var header in menu.AdvancedRolesSettings.GetComponentsInChildren<CategoryHeaderMasked>(true))
        {
            if (header.name == RoleGroupHeaderName)
            {
                header.gameObject.Destroy();
            }
        }

        CurrentRoleHeaders.Clear();
    }

    private static CategoryHeaderMasked CreateGroupHeader(RolesSettingsMenu menu, AbstractOptionGroup group)
    {
        var header = UObject.Instantiate(
            GameSettingMenu.Instance.GameSettingsTab.categoryHeaderOrigin,
            menu.AdvancedRolesSettings.transform);
        header.name = RoleGroupHeaderName;
        header.SetHeader(MiraLocaleManager.GetOrCreateLocaleString(group.GroupName), 20);
        var color = group.GroupColor;
        header.Background.color = color;
        header.Title.color = color.Equals(MiraApiPlugin.DefaultHeaderColor)
            ? Color.white
            : color.FindAlternateColor();
        header.Title.font = menu.roleHeaderText.font;
        header.Title.fontStyle = menu.roleHeaderText.fontStyle;
        var titleMaterial = header.Title.fontMaterial;
        titleMaterial.SetFloat(ShaderID.StencilComp, 3f);
        titleMaterial.SetFloat(ShaderID.Stencil, 20);
        header.Title.horizontalAlignment = HorizontalAlignmentOptions.Right;
        header.Divider.gameObject.SetActive(false);
        header.Background.flipX = true;
        header.Background.sprite = MiraAssets.CategoryHeader.LoadAsset();
        header.Background.transform.localPosition = new Vector3(0.5f, -0.1833f, 0);
        header.Background.size = new Vector2(header.Background.size.x + 1.5f, header.Background.size.y);
        header.transform.localScale = Vector3.one * 0.63f;

        header.gameObject.SetActive(true);
        var titleRect = header.Title.rectTransform;
        titleRect.pivot = new Vector2(1f, titleRect.pivot.y);
        var right = header.transform.InverseTransformPoint(header.Background.bounds.max).x;
        var titlePos = header.Title.transform.localPosition;
        header.Title.transform.localPosition = new Vector3(right - 0.3f, titlePos.y, titlePos.z);
        header.gameObject.SetActive(false);
        return header;
    }

    [HarmonyPrefix]
    [HarmonyPatch(nameof(RolesSettingsMenu.ChangeTab))]
    public static void ChangeTabPatch(RolesSettingsMenu __instance)
    {
        var categoryHeaderMasked = __instance.AdvancedRolesSettings.transform.Find("CategoryHeaderMasked").GetComponent<CategoryHeaderMasked>();
        categoryHeaderMasked.Title.text = TranslationController.Instance.GetString(StringNames.RoleSettingsLabel);
        var labelBg = __instance.AdvancedRolesSettings.transform.Find("InfoLabelBackground");

        // ReSharper disable once StringLiteralTypo (Justification: Actual name in-game.)
        var imgBg = __instance.AdvancedRolesSettings.transform.Find("Imagebackground");
        imgBg.gameObject.SetActive(true);
        __instance.roleScreenshot.gameObject.SetActive(true);
        __instance.roleDescriptionText.transform.parent.localPosition = new Vector3(2.5176f, -0.2731f, -1f);
        __instance.roleDescriptionText.transform.parent.localScale = new Vector3(0.0675f, 0.1494f, 0.5687f);
        labelBg.transform.localPosition = new Vector3(1.082f, 0.1054f, -2.5f);
        __instance.roleScreenshot.drawMode = SpriteDrawMode.Simple;
        foreach (var optBehaviour in __instance.AdvancedRolesSettings.GetComponentsInChildren<OptionBehaviour>())
        {
            optBehaviour.gameObject.Destroy();
        }

        ClearGroupHeaders(__instance);

        CurrentRole = null;
        CurrentRoleGroups = null;
        __instance.advancedSettingChildren?.Clear();
    }

    private static void ChangeTab(RoleBehaviour role, RolesSettingsMenu __instance)
    {
        if (role is not ICustomRole customRole)
        {
            Error($"Role {role.NiceName} is not a custom role.");
            return;
        }

        __instance.roleDescriptionText.text = customRole.RoleMedDescription;
        __instance.roleTitleText.text = role.GetRoleName();

        // ReSharper disable once StringLiteralTypo (Justification: Actual name in-game.)
        var imgBg = __instance.AdvancedRolesSettings.transform.Find("Imagebackground");
        var labelBg = __instance.AdvancedRolesSettings.transform.Find("InfoLabelBackground");
        if (role.RoleScreenshot == null)
        {
            imgBg.gameObject.SetActive(false);
            __instance.roleScreenshot.gameObject.SetActive(false);
            __instance.roleDescriptionText.transform.parent.localPosition = new Vector3(1.5f, -0.2731f, -1);
            __instance.roleDescriptionText.transform.parent.localScale = new Vector3(0.09f, 0.2f, 0.5687f);
            labelBg.localPosition = new Vector3(-0.7f, 0.1054f, -2.5f);
        }
        else
        {
            imgBg.gameObject.SetActive(true);
            __instance.roleScreenshot.gameObject.SetActive(true);
            __instance.roleDescriptionText.transform.parent.localPosition = new Vector3(2.5176f, -0.2731f, -1f);
            __instance.roleDescriptionText.transform.parent.localScale = new Vector3(0.0675f, 0.1494f, 0.5687f);
            labelBg.transform.localPosition = new Vector3(1.082f, 0.1054f, -2.5f);

            __instance.roleScreenshot.sprite = role.RoleScreenshot;
            __instance.roleScreenshot.drawMode = SpriteDrawMode.Simple;
        }

        __instance.roleHeaderSprite.color = customRole.OptionsMenuColor;
        __instance.roleHeaderText.color = customRole.OptionsMenuColor.FindAlternateColor();

        var categoryHeaderMasked = __instance.AdvancedRolesSettings.transform.Find("CategoryHeaderMasked").GetComponent<CategoryHeaderMasked>();

        if (categoryHeaderMasked.Title.TryGetComponent<TextTranslatorTMP>(out var comp))
        {
            comp.Destroy();
        }

        categoryHeaderMasked.Title.text = "MiraApi.ReturnToRoleSettings".Translate();

        if (!categoryHeaderMasked.TryGetComponent<PassiveButton>(out _))
        {
            var boxCol = categoryHeaderMasked.gameObject.AddComponent<BoxCollider2D>();
            boxCol.size = new Vector2(7, 0.7f);
            boxCol.offset = new Vector2(1.5f, -0.3f);

            var headerBtn = categoryHeaderMasked.gameObject.AddComponent<PassiveButton>();
            headerBtn.ClickSound = __instance.BackButton.GetComponent<PassiveButton>().ClickSound;
            headerBtn.OnMouseOver = new UnityEvent();
            headerBtn.OnMouseOut = new UnityEvent();
            headerBtn.OnClick.AddListener((Action)(() => GameSettingMenu.Instance.StartCoroutine(CoReturnToRoleSettings().WrapToIl2Cpp())));
            headerBtn.SetButtonEnableState(true);

            IEnumerator CoReturnToRoleSettings()
            {
                // set game objects
                __instance.RoleChancesSettings.SetActive(true);
                __instance.AdvancedRolesSettings.SetActive(false);

                // wait a frame
                yield return null;

                // re-enable page
                yield return CoQuotaTabPatch(__instance);

                // set controller selected button
                __instance.AllButton.SelectButton(true);
                __instance.currentTabButton = __instance.AllButton;
            }
        }

        var bg = __instance.AdvancedRolesSettings.transform.Find("Background");
        bg.localPosition = new Vector3(1.4041f, -7.08f, 0);
        bg.GetComponent<SpriteRenderer>().size = new Vector2(89.4628f, 100);

        CreateAdvancedSettings(__instance, role);

        foreach (var optionBehaviour in __instance.advancedSettingChildren)
        {
            if (optionBehaviour.IsCustom())
            {
                continue;
            }

            optionBehaviour.OnValueChanged = (Action<OptionBehaviour>)__instance.ValueChanged;
            if (AmongUsClient.Instance && !AmongUsClient.Instance.AmHost)
            {
                optionBehaviour.SetAsPlayer();
            }
        }

        __instance.RoleChancesSettings.SetActive(false);
        __instance.AdvancedRolesSettings.SetActive(true);
        __instance.SetScrollBounds(true);
        __instance.scrollBar.ScrollToTop();
        __instance.RefreshChildren();
    }

    private static RoleOptionSetting? CreateQuotaOption(RolesSettingsMenu __instance, RoleBehaviour role, int index)
    {
        if (role is not ICustomRole customRole)
        {
            Error($"Role {role.NiceName} is not a custom role.");
            return null;
        }

        if (customRole.Configuration.HideSettings)
        {
            return null;
        }

        var roleOptionSetting = UObject.Instantiate(
            __instance.roleOptionSettingOrigin,
            __instance.RoleChancesSettings.transform);
        roleOptionSetting.transform.localPosition = new Vector3(-0.1f, scrollerNum, -2f);

        roleOptionSetting.SetRole(GameOptionsManager.Instance.CurrentGameOptions.RoleOptions, role, 20);
        roleOptionSetting.titleText.text = role.GetRoleName();
        roleOptionSetting.labelSprite.color = customRole.OptionsMenuColor;
        roleOptionSetting.OnValueChanged = (Action<OptionBehaviour>)ValueChanged;
        roleOptionSetting.SetClickMask(__instance.ButtonClickMask);
        roleOptionSetting.ChanceMinusBtn.SetInteractable(true);
        roleOptionSetting.ChancePlusBtn.SetInteractable(true);
        roleOptionSetting.CountMinusBtn.SetInteractable(true);
        roleOptionSetting.CountPlusBtn.SetInteractable(true);
        __instance.roleChances.Add(roleOptionSetting);

        roleOptionSetting.titleText.transform.localPosition = new Vector3(-0.25f, -0.2923f, 0f);
        roleOptionSetting.titleText.color = customRole.OptionsMenuColor.FindAlternateColor();
        roleOptionSetting.titleText.horizontalAlignment = HorizontalAlignmentOptions.Left;

        if (customRole.Configuration.Icon != null)
        {
            var roleIcon = new GameObject("RoleIcon")
            {
                transform =
                {
                    parent = roleOptionSetting.transform,
                    localScale = new(.25f, .25f, 1),
                    localPosition = new Vector3(-1.3f, -0.3f, -2f),
                },
                layer = LayerMask.NameToLayer("UI"),
            };
            var rend = roleIcon.AddComponent<SpriteRenderer>();
            rend.sprite = customRole.Configuration.Icon.LoadAsset();

            rend.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        }

        if (GetRoleGroups(role.GetType())
                .Any(x => x.Group.GroupVisible() && x.Options.Any(y => y.Visible())))
        {
            var newButton = UObject.Instantiate(roleOptionSetting.buttons[0], roleOptionSetting.transform);
            newButton.name = "ConfigButton";
            newButton.transform.localPosition = new Vector3(0.4473f, -0.3f, -2f);
            newButton.transform.Find("Text_TMP").gameObject.Destroy();
            newButton.activeSprites.Destroy();

            var btnRend = newButton.transform.Find("ButtonSprite").GetComponent<SpriteRenderer>();
            btnRend.sprite = MiraAssets.Cog.LoadAsset();

            var passiveButton = newButton.GetComponent<GameOptionButton>();
            passiveButton.OnClick = new ButtonClickedEvent();
            passiveButton.interactableColor = btnRend.color = customRole.OptionsMenuColor.FindAlternateColor();
            passiveButton.interactableHoveredColor = Color.white;

            passiveButton.OnClick.AddListener((Action)(() => ChangeTab(role, __instance)));
        }

        if (customRole.Configuration is { MaxRoleCount: 0 })
        {
            roleOptionSetting.CountMinusBtn.gameObject.SetActive(false);
            roleOptionSetting.CountPlusBtn.gameObject.SetActive(false);
        }

        if (!customRole.Configuration.CanModifyChance)
        {
            roleOptionSetting.ChanceMinusBtn.gameObject.SetActive(false);
            roleOptionSetting.ChancePlusBtn.gameObject.SetActive(false);
        }

        if (index < MenuState.Instance.CurrentMod.InternalRoles.Count - 1)
        {
            scrollerNum -= 0.43f;
        }

        return roleOptionSetting;
    }
}
