using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using AmongUs.Data;
using MiraAPI.Utilities.Assets;
using UnityEngine;

namespace MiraAPI.Hud;

/// <summary>
/// Custom Player Menu using the <see cref="ShapeshifterPanel"/> as a base.
/// </summary>
[SuppressMessage("Design", "CA1051:Do not declare visible instance fields", Justification = "Unity Convention.")]
[SuppressMessage("StyleCop.CSharp.MaintainabilityRules", "SA1401:Fields should be private", Justification = "Read above.")]
[SuppressMessage("StyleCop.CSharp.NamingRules", "SA1307:Accessible fields should begin with upper-case letter", Justification = "Read above.")]
public class CustomPlayerMenu : CustomMultiSelectMenu<PlayerControl>
{
    [SuppressMessage("Minor Code Smell", "S1104:Fields should not have public accessibility", Justification = "Read above.")]
#pragma warning disable CS1591 // Missing XML comment for publicly visible type or member
    public List<ShapeshifterPanel> potentialVictims;
#pragma warning restore CS1591 // Missing XML comment for publicly visible type or member

    /// <summary>
    /// Creates a <see cref="CustomPlayerMenu"/>.
    /// </summary>
    /// <returns>New <see cref="CustomPlayerMenu"/> object.</returns>
    public static CustomPlayerMenu Create()
    {
        return Create<CustomPlayerMenu>();
    }

    /// <summary>
    /// Creates a <see cref="CustomPlayerMenu"/>.
    /// </summary>
    /// <returns>New <see cref="CustomPlayerMenu"/> object.</returns>
    /// <param name="activeColor">The <see cref="Color"/> to use when an entry is selected but not hovered over.</param>
    /// <param name="hoverSelectSprite">The <see cref="Sprite"/> to use when an entry is hovered over while not selected.</param>
    /// <param name="hoverSelectColor">The <see cref="Color"/> to use when an entry is hovered over while not selected.</param>
    /// <param name="hoverDeselectSprite">The <see cref="Sprite"/> to use when an entry is hovered over while selected.</param>
    /// <param name="hoverDeselectColor">The <see cref="Color"/> to use when an entry is hovered over while selected.</param>
    /// <param name="onMouseOut">Function that can optionally be run when the mouse is moved outside a menu panel.</param>
    /// <param name="onMouseOver">Function that can optionally be run when the mouse is moved over a menu panel.</param>
    public static CustomPlayerMenu Create(
        Color? activeColor,
        LoadableAsset<Sprite>? hoverSelectSprite = null,
        Color? hoverSelectColor = null,
        LoadableAsset<Sprite>? hoverDeselectSprite = null,
        Color? hoverDeselectColor = null,
        PanelButtonOnMouse? onMouseOut = null,
        PanelButtonOnMouse? onMouseOver = null)
    {
        return Create<CustomPlayerMenu>(
            activeColor,
            hoverSelectSprite,
            hoverSelectColor,
            hoverDeselectSprite,
            hoverDeselectColor,
            onMouseOut,
            onMouseOver);
    }

    /// <summary>
    /// Begins/opens the custom player menu.
    /// </summary>
    /// <param name="playerMatch">Function to determine if player should show in the custom menu.</param>
    /// <param name="onClick"><see cref="PassiveButton.OnClick"/> action for player.</param>
    /// <param name="shouldConfirm">Whether the set of both selections should be confirmed manually.</param>
    public void Begin(Func<PlayerControl, bool> playerMatch, Action<PlayerControl?> onClick, bool shouldConfirm = false)
    {
        Begin(PlayerControl.AllPlayerControls.ToArray().Where(playerMatch), onClick, shouldConfirm);
        potentialVictims = EntryPanels;
    }

    /// <summary>
    /// Begins/opens the custom player menu.
    /// </summary>
    /// <param name="playerMatch">Function to determine if player should show in the custom menu.</param>
    /// <param name="onClick"><see cref="PassiveButton.OnClick"/> action for the two-player selection.</param>
    /// <param name="shouldConfirm">Whether the set of both selections should be confirmed manually.</param>
    /// <param name="canRepeat">If the same entry can be selected both times, else unselect entry on click.</param>
    public void Begin(Func<PlayerControl, bool> playerMatch, Action<PlayerControl?, PlayerControl?> onClick, bool shouldConfirm = false, bool canRepeat = false)
    {
        Begin(PlayerControl.AllPlayerControls.ToArray().Where(playerMatch), onClick, shouldConfirm, canRepeat);
        potentialVictims = EntryPanels;
    }

    /// <inheritdoc/>
    protected override void SetupPanelEntry(ShapeshifterPanel panel, int i, PlayerControl entry, Action onClick)
    {
        bool inLobby = LobbyBehaviour.Instance;
        var flag = !inLobby && PlayerControl.LocalPlayer.Data.Role && PlayerControl.LocalPlayer.Data.Role.NameColor == entry.Data.Role.NameColor;
        SetUpPlayer(panel, i, entry.Data, !inLobby, (Il2CppSystem.Action)onClick);
        var outfit = inLobby ? entry.CurrentOutfit : entry.Data.DefaultOutfit;

        if (!inLobby && entry.Data.IsDead)
        {
            var currentOutfit = entry.CurrentOutfit;

            if (!string.IsNullOrEmpty(currentOutfit.SkinId))
            {
                outfit = currentOutfit;
            }
        }

        panel.PlayerIcon.cosmetics.SetSkin(outfit.SkinId, outfit.ColorId);
        panel.PlayerIcon.cosmetics.SetHat(outfit.HatId, outfit.ColorId);
        panel.PlayerIcon.cosmetics.SetVisor(outfit.VisorId, outfit.ColorId);

        panel.NameText.color = flag ? entry.Data.Role.NameColor : Color.white;
    }

    /// <summary>
    /// Sets up a shapeshifter panel.
    /// </summary>
    /// <param name="panel">The panel to set up.</param>
    /// <param name="index">The index of the panel.</param>
    /// <param name="playerInfo">The player to set up.</param>
    /// <param name="cacheReady">Indicates if the nameplate cache is ready.</param>
    /// <param name="onShift">The action to perform on click.</param>
    public static void SetUpPlayer(
        ShapeshifterPanel panel,
        int index,
        NetworkedPlayerInfo playerInfo,
        bool cacheReady,
        Il2CppSystem.Action onShift)
    {
        panel.shapeshift = onShift;
        panel.PlayerIcon.SetFlipX(false);
        panel.PlayerIcon.ToggleName(false);
        SpriteRenderer[] componentsInChildren = panel.GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < componentsInChildren.Length; i++)
        {
            componentsInChildren[i].material.SetInt(PlayerMaterial.MaskLayer, index + 2);
        }

        panel.PlayerIcon.SetMaskLayer(index + 2);
        panel.PlayerIcon.UpdateFromEitherPlayerDataOrCache(
            playerInfo,
            PlayerOutfitType.Default,
            PlayerMaterial.MaskType.ComplexUI,
            false);
        panel.LevelNumberText.text = ProgressionManager.FormatVisualLevel(playerInfo.PlayerLevel);
        if (cacheReady)
        {
            panel.Background.sprite = ShipStatus.Instance.CosmeticsCache
                .GetNameplate(playerInfo.DefaultOutfit.NamePlateId).Image;
        }

        panel.NameText.text = playerInfo.PlayerName;
        DataManager.Settings.Accessibility.OnColorBlindModeChanged += (Action)panel.SetColorblindText;
        panel.SetColorblindText();
    }
}
