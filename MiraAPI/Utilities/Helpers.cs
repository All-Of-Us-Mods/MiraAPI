using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MiraAPI.GameOptions;
using MiraAPI.Modifiers;
using MiraAPI.Patches.Options;
using MiraAPI.Roles;
using MiraAPI.Translation;
using MiraAPI.Utilities.Assets;
using Reactor.Utilities.Extensions;
using Rewired;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace MiraAPI.Utilities;

internal readonly record struct AdvancedSettingsRow(string Title, string Value, AbstractOptionGroup? Group);

/// <summary>
/// A class that contains helper methods.
/// </summary>
public static class Helpers
{
    [SuppressMessage(
        "Major Code Smell",
        "S3011:Reflection should not be used to increase accessibility of classes, methods, or fields",
        Justification = "Dynamic singleton initialization requires reflection to bypass the private field access modifier because the type is only known at runtime.")]
    private const BindingFlags StaticInstanceFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    internal const float MatchInfoGuideBaseScale = 1.3f;
    private const int WikiColumnLength = 36;
    private const int WikiMinLineSize = 75;
    private const int WikiSmallGroupSize = 4;
    private static NumberOption? _advancedSettingsRowPrefab;

    /// <summary>
    /// Gets all of the options stored within the provided type.
    /// </summary>
    /// <param name="classType">The type to get the options of.</param>
    /// <returns>A readonly list of options from the provided type.</returns>
    public static ReadOnlyCollection<IModdedOption>? GetModdedOptionsForType(Type classType)
    {
        var group = ModdedOptionsManager.Groups.FirstOrDefault(x => x.OptionableType == classType);

        return group?.Children;
    }

    /// <summary>
    /// Gets the option text of the provided type.
    /// </summary>
    /// <param name="classType">The type to get the text for.</param>
    /// <returns>The options text of the provided type.</returns>
    public static string GetOptionsText(Type classType)
    {
        return BuildOptionsText(RoleSettingMenuPatches.GetRoleGroups(classType), classType);
    }

    internal static string GetOptionsText(RoleBehaviour role, IEnumerable<string>? extraLines = null)
    {
        return BuildOptionsText(
            RoleSettingMenuPatches.GetRoleGroups(role),
            role.IsCustomRole() ? role.GetType() : null,
            extraLines);
    }

    private static string BuildOptionsText(
        IEnumerable<(AbstractOptionGroup Group, IModdedOption[] Options)> sections,
        Type? ownType,
        IEnumerable<string>? extraLines = null)
    {
        var left = new List<string>(extraLines ?? []);
        var right = new List<string>();
        var ordered = sections
            .Where(x => x.Group.GroupVisible())
            .OrderBy(x => x.Group.OptionableType == ownType ? 0 : 1)
            .ThenBy(x => x.Group.GroupPriority)
            .ToArray();

        for (var i = 0; i < ordered.Length; i++)
        {
            var (group, options) = ordered[i];
            var groupHeaderNeeded = i > 0 || ownType == null || group.OptionableType != ownType;
            var allHiddenKeys = new HashSet<StringNames>();
            var summaryGroups = new Dictionary<StringNames, WikiSummaryGroup>();

            if (options.Length == group.Options.Count)
            {
                if (group is IWikiSummaryProvider provider && provider.SummaryGroups != null)
                {
                    foreach (var (header, summaryGroup) in provider.SummaryGroups)
                    {
                        summaryGroups[header] = summaryGroup;
                        allHiddenKeys.UnionWith(summaryGroup.HiddenKeys);
                    }
                }
                else if (group is ISummarizedOptions summariser && summariser.WikiHiddenOptionKeys?.Count is > 0)
                {
                    summaryGroups[summariser.WikiHiddenOptionKeys.First()] = new(summariser.WikiHiddenOptionKeys, summariser.GetWikiOptionSummaryLines);
                    allHiddenKeys.UnionWith(summariser.WikiHiddenOptionKeys);
                }
            }

            allHiddenKeys.UnionWith(summaryGroups.Keys);

            var isExtraGroup = groupHeaderNeeded;
            var column = isExtraGroup ? [] : left;

            void EnsureHeader()
            {
                if (!groupHeaderNeeded)
                {
                    return;
                }

                var color = group.GroupColor.Equals(MiraApiPlugin.DefaultHeaderColor) ? Color.white : group.GroupColor;
                column.Add($"<b><color=#{ColorUtility.ToHtmlStringRGB(color)}>{MiraLocaleManager.Get(group.GroupName, group.GroupName)}</color></b>");
                groupHeaderNeeded = false;
            }

            foreach (var option in options)
            {
                if (!option.Visible())
                    continue;

                var key = option.StringName;

                if (summaryGroups.TryGetValue(key, out var summaryGroup))
                {
                    foreach (var line in summaryGroup.SummaryLines())
                    {
                        if (string.IsNullOrWhiteSpace(line))
                            continue;

                        EnsureHeader();
                        column.AddRange(line.TrimEnd().Split('\n'));
                    }
                }

                if (allHiddenKeys.Contains(key))
                    continue;

                EnsureHeader();

                column.Add($"{TranslationController.Instance.GetString(key)}: {option.GetDisplayValue()}");
            }

            if (!isExtraGroup || column.Count == 0)
            {
                continue;
            }

            var isBig = column.Count - 1 > WikiSmallGroupSize;
            var target = isBig && left.Count > 0 && right.Count <= left.Count ? right : left;

            if (target.Count > 0)
            {
                target.Add(string.Empty);
            }

            target.AddRange(column);
        }

        if (left.Count == 0)
        {
            return string.Empty;
        }

        var builder = new StringBuilder();
        builder.Append("\n<size=50%> \n</size>");
        left.Insert(0, $"<b><color=#29D7B5>{MiraLocaleManager.Get("Options")}</color></b>");

        if (right.Count > 0)
        {
            left = [.. left.SelectMany(WrapColumnLine).Select(ShrinkColumnLine)];
            right = [.. right.SelectMany(WrapColumnLine).Select(ShrinkColumnLine)];
        }

        for (var i = 0; i < Math.Max(left.Count, right.Count); i++)
        {
            builder.Append(i < left.Count ? left[i] : string.Empty);

            if (i < right.Count && right[i].Length > 0)
            {
                builder.Append("<pos=50%>").Append(right[i]);
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static IEnumerable<string> WrapColumnLine(string line)
    {
        if (line.StartsWith("<b>", StringComparison.Ordinal))
        {
            yield return line;
            yield break;
        }

        var current = string.Empty;

        foreach (var word in line.Split(' '))
        {
            var next = current.Length == 0 ? word : $"{current} {word}";

            if (current.Trim().Length > 0 && Regex.Replace(next, "<.*?>", string.Empty).Length > WikiColumnLength * 100 / WikiMinLineSize)
            {
                yield return current;
                current = word;
            }
            else
            {
                current = next;
            }
        }

        yield return current;
    }

    private static string ShrinkColumnLine(string line)
    {
        var length = Regex.Replace(line, "<.*?>", string.Empty, default, Regex.InfiniteMatchTimeout).Length;

        return length > WikiColumnLength
            ? $"<size={Math.Max(WikiColumnLength * 100 / length, WikiMinLineSize)}%>{line}</size>"
            : line;
    }

    /// <summary>
    /// Get all living players.
    /// </summary>
    /// <returns>A list of alive players.</returns>
    public static List<PlayerControl> GetAlivePlayers()
    {
        return [.. GameData.Instance.AllPlayers.ToArray().Where(x => !x.IsDead && !x.Disconnected && x.Object).Select(x => x.Object)];
    }

    internal static GameObject CreateKeybindIcon(GameObject button, KeyboardKeyCode keyCode, Vector3 localPos)
    {
        var keybindIcon = UObject.Instantiate(HudManager.Instance.AbilityButton.usesRemainingSprite.gameObject, button.transform);
        keybindIcon.GetComponent<SpriteRenderer>().sprite = MiraAssets.KeybindButton.LoadAsset();
        keybindIcon.GetComponentInChildren<TextMeshPro>().text = keyCode.ToString();
        keybindIcon.name = "KeybindIcon";
        keybindIcon.transform.localPosition = localPos;
        return keybindIcon;
    }

    /// <summary>
    /// Gets the move next of an <see cref="IEnumerator"/> on <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">Where the <see cref="Scroller"/> should be parented to.</typeparam>
    /// <param name="methodName">The name of the method being searched for.</param>
    /// <returns>THe corresponding method to patch.</returns>
    public static MethodBase? GetStateMachineMoveNext<T>(string methodName)
    {
        var stateMachine = typeof(T).GetNestedTypes().FirstOrDefault(x => x.Name.Contains(methodName, StringComparison.Ordinal));

        if (stateMachine == null)
        {
            Error($"Failed to find {methodName} state machine for {typeof(T).FullName}");
            return null;
        }

        var moveNext = AccessTools.Method(stateMachine, "MoveNext");

        if (moveNext == null)
            Error($"Failed to find MoveNext method for {typeof(T).FullName}.{methodName}");
        else
            Info($"Found {methodName}.MoveNext");

        return moveNext;
    }

    /// <summary>
    /// Creates a draggable <see cref="Scroller"/>. Add items into the <see cref="Scroller.Inner"/> transform. This does not automatically position children.
    /// </summary>
    /// <param name="parent">Where the <see cref="Scroller"/> should be parented to.</param>
    /// <param name="hitBoxCollider">The collider of the <see cref="Scroller"/>. Used to drag.</param>
    /// <returns>The created <see cref="Scroller"/> object.</returns>
    public static Scroller CreateScroller(Transform parent, BoxCollider2D hitBoxCollider)
    {
        var scrollObj = new GameObject("Scroller");
        scrollObj.transform.SetParent(parent);
        scrollObj.transform.localScale = new Vector3(1, 1, 1);

        var inner = new GameObject("Inner");
        inner.transform.SetParent(scrollObj.transform);
        inner.transform.localScale = new Vector3(1, 1, 1);
        inner.transform.localPosition = new Vector3(0, 0, 2);

        var scroller = scrollObj.AddComponent<Scroller>();
        scroller.allowX = false;
        scroller.allowY = true;
        scroller.DragScrollSpeed = 1f;
        scroller.Colliders = new Il2CppReferenceArray<Collider2D>([hitBoxCollider]);
        scroller.Inner = inner.transform;

        return scroller;
    }

    /// <summary>
    /// Divides a button/etc by a certain amount by resizing colliders and renderer sizes.
    /// </summary>
    /// <param name="obj">The <see cref="GameObject"/> you want to divide.</param>
    /// <param name="amount">How much you want to divide by.</param>
    public static void DivideSize(GameObject obj, float amount)
    {
        foreach (var col in obj.GetComponentsInChildren<BoxCollider2D>(true))
        {
            col.size = new Vector2(col.size.x / amount, col.size.y);
        }

        foreach (var rend in obj.GetComponentsInChildren<SpriteRenderer>(true))
        {
            rend.size = new Vector2(rend.size.x / amount, rend.size.y);
        }
    }

    /// <summary>
    /// Gets the keybind for an action with ReInput.
    /// </summary>
    /// <param name="actionId">The action ID.</param>
    /// <returns>The keyboard key code.</returns>
    public static KeyboardKeyCode GetKeybindByActionId(int actionId)
    {
        var player = ReInput.players.GetPlayer(0);
        return player.controllers.maps.GetFirstElementMapWithAction(ControllerType.Keyboard, actionId, false)
            .keyboardKeyCode;
    }

    /// <summary>
    /// Determines whether a given probability check succeeds.
    /// </summary>
    /// <param name="probability">An integer value representing the success probability (0-100).</param>
    /// <returns><see langword="true"/> if the number falls in the range, <see langword="false"/> if not.</returns>
    public static bool CheckChance(int probability)
    {
        return probability switch
        {
            0 => false,
            100 => true,
            _ => Random.RandomRangeInt(1, 100) <= probability,
        };
    }

    /// <summary>
    /// Retrieves a <see cref="Vent"/> from the ID.
    /// </summary>
    /// <param name="id">The vent ID.</param>
    /// <returns>The <see cref="Vent"/>.</returns>
    public static Vent? GetVentById(int id)
    {
        return ShipStatus.Instance.AllVents.FirstOrDefault(vent => vent.Id == id);
    }

    /// <summary>
    /// Creates an <see cref="ArrowBehaviour"/>.
    /// </summary>
    /// <param name="parent">The arrow <see cref="GameObject"/>'s parent.</param>
    /// <param name="color">The color of the arrow.</param>
    /// <returns>The created <see cref="ArrowBehaviour"/>.</returns>
    public static ArrowBehaviour CreateArrow(Transform parent, Color color)
    {
        var prefab = UObject.FindObjectOfType<ArrowBehaviour>(true);
        var arrow = UObject.Instantiate(prefab, parent);
        arrow.image = arrow.GetComponent<SpriteRenderer>();
        arrow.image.color = color;
        arrow.gameObject.layer = 5;
        arrow.gameObject.SetActive(true);
        return arrow;
    }

    /// <summary>
    /// Get the closest <typeparamref name="T"/>.
    /// </summary>
    /// <param name="objectList">A list of all <typeparamref name="T"/>s you'd like to check the distance for.</param>
    /// <param name="position">The position of where you want to check from. For example: <c>PlayerControl.LocalPlayer.transform.position</c>.</param>
    /// <typeparam name="T">The object type.</typeparam>
    /// <returns>The closest object.</returns>
    public static T? FindClosestObjectOfType<T>(List<T> objectList, Vector3 position)
        where T : MonoBehaviour
    {
        T? closest = null;
        var closestDistanceSqr = float.PositiveInfinity;

        foreach (var obj in objectList)
        {
            if (obj == null)
            {
                continue;
            }

            var sqrDistance = (obj.transform.position - position).sqrMagnitude;
            if (!(sqrDistance < closestDistanceSqr)) continue;
            closestDistanceSqr = sqrDistance;
            closest = obj;
        }

        return closest;
    }

    /// <summary>
    /// Creates and shows a notification.
    /// </summary>
    /// <param name="text">The text you want to display.</param>
    /// <param name="color">The <see cref="Color"/> of the text and image.</param>
    /// <param name="clip">The sound you want to play with the notification.</param>
    /// <param name="spr">The <see cref="Sprite"/> beside the notification.</param>
    /// <returns>The created notification.</returns>
    public static LobbyNotificationMessage CreateAndShowNotification(string text, Color color, AudioClip? clip = null, Sprite? spr = null)
    {
        return CreateAndShowNotification(text, color, new Vector3(0f, 0f, -2f), clip, spr);
    }

    /// <summary>
    /// Creates and shows a notification.
    /// </summary>
    /// <param name="text">The text you want to display.</param>
    /// <param name="color">The <see cref="Color"/> of the text and image.</param>
    /// <param name="localPos">The position of the notification.</param>
    /// <param name="clip">The sound you want to play with the notification.</param>
    /// <param name="spr">The <see cref="Sprite"/> beside the notification.</param>
    /// <returns>The created notification.</returns>
    public static LobbyNotificationMessage CreateAndShowNotification(string text, Color color, Vector3 localPos, AudioClip? clip = null, Sprite? spr = null)
    {
        var popper = HudManager.Instance.Notifier;
        var newMessage = UObject.Instantiate(popper.notificationMessageOrigin, popper.transform);
        newMessage.transform.localPosition = localPos;
        newMessage.SetUp(text, spr ? spr : null, color, (Action)(() => popper.OnMessageDestroy(newMessage)));
        popper.lastMessageKey = -1;
        popper.ShiftMessages();
        popper.AddMessageToQueue(newMessage);

        if (clip == null) return newMessage;
        SoundManager.Instance.StopSound(clip);
        SoundManager.Instance.PlaySound(clip, false, 2f);

        return newMessage;
    }

    /// <summary>
    /// Returns an empty coroutine.
    /// </summary>
    /// <returns>Empty coroutine.</returns>
    public static IEnumerator EmptyCoroutine()
    {
        yield break;
    }

    /// <summary>
    /// Creates a <see cref="ContactFilter2D"/> from a layer mask.
    /// </summary>
    /// <param name="layerMask">The layer mask.</param>
    /// <returns>A new <see cref="ContactFilter2D"/> that represents the layer mask.</returns>
    public static ContactFilter2D CreateFilter(int layerMask)
    {
        return ContactFilter2D.CreateLegacyFilter(layerMask, float.MinValue, float.MaxValue);
    }

    /// <summary>
    /// Get the room at a specific position.
    /// </summary>
    /// <param name="pos">The position.</param>
    /// <returns>The ship room if its found.</returns>
    public static PlainShipRoom? GetRoom(Vector3 pos)
    {
        return ShipStatus.Instance.AllRooms.FirstOrDefault(room => room.roomArea.OverlapPoint(pos));
    }

    /// <summary>
    /// Gets a list of <see cref="DeadBody"/>s within a radius.
    /// </summary>
    /// <param name="source">The source location.</param>
    /// <param name="radius">The radius to search in.</param>
    /// <param name="filter">The contact filter.</param>
    /// <returns>A <see cref="List{T}"/> of <see cref="DeadBody"/>s.</returns>
    public static List<DeadBody> GetNearestDeadBodies(Vector2 source, float radius, ContactFilter2D filter)
    {
        var results = new CppCollections.List<Collider2D>();
        Physics2D.OverlapCircle(source, radius, filter, results);
        return
        [
            .. results.ToArray()
                .Where(collider2D => collider2D.CompareTag("DeadBody"))
                .Select(collider2D => collider2D.GetComponent<DeadBody>()),
        ];
    }

    /// <summary>
    /// Gets a list of <typeparamref name="T"/> within a radius.
    /// </summary>
    /// <param name="source">The source point.</param>
    /// <param name="radius">The radius to search in.</param>
    /// <param name="filter">The contact filter.</param>
    /// <param name="colliderTag">An optional collider tag.</param>
    /// <typeparam name="T">The type of the object.</typeparam>
    /// <returns>A <see cref="List{T}"/> of <typeparamref name="T"/>s.</returns>
    public static List<T> GetNearestObjectsOfType<T>(Vector2 source, float radius, ContactFilter2D filter, string? colliderTag = null)
        where T : Component
    {
        var results = new CppCollections.List<Collider2D>();
        Physics2D.OverlapCircle(source, radius, filter, results);
        return
        [
            .. results.ToArray()
                .Where(collider2D => colliderTag == null || collider2D.CompareTag(colliderTag))
                .Select(collider2D => collider2D.GetComponent<T>()),
        ];
    }

    /// <summary>
    /// Gets the closest <see cref="PlayerControl"/>s to a specific point.
    /// </summary>
    /// <param name="source">The source point.</param>
    /// <param name="radius">The radius to search in.</param>
    /// <param name="ignoreColliders">Whether colliders should be ignored.</param>
    /// <returns>A <see cref="List{T}"/> of <see cref="PlayerControl"/>s in the radius.</returns>
    public static List<PlayerControl> GetClosestPlayersInCircle(
        Vector2 source,
        float radius,
        bool ignoreColliders = true)
    {
        var newList = GetNearestObjectsOfType<PlayerControl>(source, radius, CreateFilter(Constants.NotShipMask));

        if (ignoreColliders)
            return newList;

        for (var i = newList.Count - 1; i >= 0; i--)
        {
            var vector = newList[i].GetTruePosition() - source;
            var magnitude = vector.magnitude;

            if (magnitude > 0f && PhysicsHelpers.AnyNonTriggersBetween(
                source,
                vector / magnitude,
                magnitude,
                Constants.ShipAndObjectsMask))
            {
                newList.RemoveAt(i);
            }
        }

        return newList;
    }

    private static readonly Comparer<PlayerControl, Vector2> PlayerPosComparer = Comparer<PlayerControl, Vector2>.Create((a, b, source) =>
    {
        var magnitude2 = (a!.GetTruePosition() - source).sqrMagnitude;
        var magnitude3 = (b!.GetTruePosition() - source).sqrMagnitude;
        return magnitude2 > magnitude3
            ? 1
            : magnitude2 < magnitude3
                ? -1
                : 0;
    });

    /// <summary>
    /// Gets the closest <see cref="PlayerControl"/>s to a specific <see cref="PlayerControl"/>.
    /// </summary>
    /// <param name="source">The source <see cref="PlayerControl"/>.</param>
    /// <param name="distance">Distance to search in.</param>
    /// <param name="ignoreColliders">Whether to ignore colliders.</param>
    /// <param name="ignoreSource">Whether to ignore the <paramref name="source"/> player.</param>
    /// <returns>A <see cref="List{T}"/> of <see cref="PlayerControl"/>s.</returns>
    public static List<PlayerControl> GetClosestPlayers(
        PlayerControl source,
        float distance = 2f,
        bool ignoreColliders = true,
        bool ignoreSource = true)
    {
        if (!ShipStatus.Instance)
        {
            return [];
        }

        var myPos = source.GetTruePosition();
        var players = GetClosestPlayers(myPos, distance, ignoreColliders);

        return ignoreSource ? [.. players.Where(plr => plr.PlayerId != source.PlayerId)] : players;
    }

    /// <summary>
    /// Gets the closest <see cref="PlayerControl"/>s to a specific point.
    /// </summary>
    /// <param name="source">The source point.</param>
    /// <param name="distance">The distance to search in.</param>
    /// <param name="ignoreColliders">Whether to ignore colliders.</param>
    /// <returns>A <see cref="List{T}"/> of <see cref="PlayerControl"/>s.</returns>
    public static List<PlayerControl> GetClosestPlayers(
        Vector2 source,
        float distance = 2f,
        bool ignoreColliders = true)
    {
        if (!ShipStatus.Instance || !GameData.Instance || distance < 0f)
            return [];

        var allPlayers = GameData.Instance.AllPlayers;
        var outputList = new List<PlayerControl>(allPlayers.Count);
        var sqrDistance = distance * distance;

        for (var i = 0; i < allPlayers.Count; i++)
        {
            var playerControl = allPlayers[i]?.Object;

            if (!playerControl || !playerControl!.Collider.enabled)
                continue;

            var vector = playerControl.GetTruePosition() - source;
            var sqrMagnitude = vector.sqrMagnitude;

            if (sqrMagnitude > sqrDistance)
                continue;

            if (!ignoreColliders && sqrMagnitude > 0f)
            {
                var magnitude = MathF.Sqrt(sqrMagnitude);

                if (PhysicsHelpers.AnyNonTriggersBetween(
                    source,
                    vector / magnitude,
                    magnitude,
                    Constants.ShipAndObjectsMask))
                {
                    continue;
                }
            }

            outputList.Add(playerControl);
        }

        outputList.Sort(PlayerPosComparer, source);
        return outputList;
    }

    /// <summary>
    /// Creates a <see cref="TextMeshPro"/> with the specified parameters.
    /// </summary>
    /// <param name="name">The name of the object.</param>
    /// <param name="parent">The object's parent.</param>
    /// <param name="alignment">The alignment of the <see cref="TextMeshPro"/>.</param>
    /// <param name="distance">The distance from the edge.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="textAlignment">The text alignment.</param>
    /// <returns>A new <see cref="TextMeshPro"/>.</returns>
    public static TextMeshPro CreateTextLabel(
        string name,
        Transform parent,
        AspectPosition.EdgeAlignments alignment,
        Vector3 distance,
        float fontSize = 2f,
        TextAlignmentOptions textAlignment = TextAlignmentOptions.Center)
    {
        var textObj = new GameObject(name)
        {
            transform =
            {
                parent = parent,
            },
            layer = LayerMask.NameToLayer("UI"),
        };

        var textMeshPro = textObj.AddComponent<TextMeshPro>();
        textMeshPro.fontSize = fontSize;
        textMeshPro.alignment = textAlignment;
        textMeshPro.font = HudManager.Instance.TaskPanel.taskText.font;
        textMeshPro.fontMaterial = HudManager.Instance.TaskPanel.taskText.fontMaterial;

        var aspectPosition = textObj.AddComponent<AspectPosition>();
        aspectPosition.Alignment = alignment;
        aspectPosition.DistanceFromEdge = distance;
        aspectPosition.AdjustPosition();

        return textMeshPro;
    }

    /// <summary>
    /// Gets a <see cref="DeadBody"/> by its parent ID.
    /// </summary>
    /// <param name="id">The player ID.</param>
    /// <returns>A <see cref="DeadBody"/> or <see langword="null"/> if it's not found.</returns>
    public static DeadBody? GetBodyById(byte id)
    {
        return UObject.FindObjectsOfType<DeadBody>().FirstOrDefault(body => body.ParentId == id);
    }

    /// <summary>
    /// Gets the suffix for a <see cref="MiraNumberSuffixes"/> <see langword="enum"/>.
    /// </summary>
    /// <param name="suffix">The <see cref="MiraNumberSuffixes"/> <see langword="enum"/>.</param>
    /// <returns>A suffix based on the <see langword="enum"/>.</returns>
    public static string GetSuffix(MiraNumberSuffixes suffix)
    {
        return suffix switch
        {
            MiraNumberSuffixes.Percent => "%",
            MiraNumberSuffixes.Degrees => "°",
            MiraNumberSuffixes.Multiplier => "x",
            MiraNumberSuffixes.Distance => MiraLocaleManager.GetParsed("MiraApi.AbbreviatedDistance", string.Empty, string.Empty),
            MiraNumberSuffixes.Seconds => TranslationController.Instance.GetString(StringNames.AbbreviatedSecond, string.Empty),
            MiraNumberSuffixes.Minutes => TranslationController.Instance.GetString(StringNames.AbbreviatedMinute, string.Empty),
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Converts the first letter of a string to uppercase.
    /// </summary>
    /// <param name="str">The string.</param>
    /// <returns>The fixed string.</returns>
    public static string FirstLetterToUpper(string str)
    {
        return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(str.ToLower(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Gets a random string based on characters.
    /// </summary>
    /// <param name="length">The length of the string.</param>
    /// <param name="chars">The characters in the random string.</param>
    /// <returns>The random string.</returns>
    public static string RandomString(int length, string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")
    {
        return new string([.. Enumerable.Repeat(chars, length).Select(s => s[Random.RandomRangeInt(0, s.Length)])]);
    }

    /// <summary>
    /// Returns the formatted value using the specified suffix and format string.
    /// </summary>
    /// <param name="value">The value to format.</param>
    /// <param name="suffix">The suffix to add.</param>
    /// <param name="formatString">The format string to use to format.</param>
    /// <returns>The formatted value.</returns>
    public static string FormatValue(float value, MiraNumberSuffixes suffix = MiraNumberSuffixes.None, string formatString = "0.0")
    {
        var part = value.ToString(formatString, NumberFormatInfo.InvariantInfo);
        return part + GetSuffix(suffix);
    }

    /// <summary>
    /// Returns the string of a <see cref="RoleBehaviour"/>.
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/> to find.</param>
    /// <returns>The <see cref="RoleBehaviour"/>'s name.</returns>
    public static string GetRoleName(this RoleBehaviour role)
    {
        return role is ICustomRole custom ? custom.RoleName : role.NiceName;
    }

    /// <summary>
    /// Returns the string of a <see cref="RoleBehaviour"/>.
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/> to find.</param>
    /// <returns>The <see cref="RoleBehaviour"/>'s intro blurb.</returns>
    public static string GetRoleIntroBlurb(this RoleBehaviour role)
    {
        return role is ICustomRole custom ? custom.RoleDescription : role.Blurb;
    }

    /// <summary>
    /// Returns the string of a <see cref="RoleBehaviour"/>.
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/> to find.</param>
    /// <returns>The <see cref="RoleBehaviour"/>'s medium description.</returns>
    public static string GetRoleMedDescription(this RoleBehaviour role)
    {
        return role is ICustomRole custom ? custom.RoleDescription : role.BlurbMed;
    }

    /// <summary>
    /// Returns the string of a <see cref="RoleBehaviour"/>.
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/> to find.</param>
    /// <returns>The <see cref="RoleBehaviour"/>'s long description.</returns>
    public static string GetRoleLongDescription(this RoleBehaviour role)
    {
        return role is ICustomRole custom ? custom.RoleLongDescription : role.BlurbLong;
    }

    /// <summary>
    /// Returns the TextMeshPro sprite tag for a role, matching how role names are shown in-game.
    /// Uses the role's <see cref="CustomRoleConfiguration.IconTmp"/> if set, otherwise falls back to the faction icon.
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/>.</param>
    /// <returns>A <c>&lt;sprite&gt;</c> rich text tag.</returns>
    public static string GetTmpIcon(this RoleBehaviour role)
    {
        return role is ICustomRole custom ? custom.GetTmpIcon() : $"<sprite name=\"AmongUs.Role.{role.Role}\">";
    }

    /// <summary>
    /// Returns the TextMeshPro sprite tag for a custom role, matching how role names are shown in-game.
    /// Uses the role's <see cref="CustomRoleConfiguration.IconTmp"/> if set, otherwise falls back to the faction icon.
    /// </summary>
    /// <param name="role">The <see cref="ICustomRole"/>.</param>
    /// <returns>A <c>&lt;sprite&gt;</c> rich text tag.</returns>
    public static string GetTmpIcon(this ICustomRole role)
    {
        return role.Configuration.IconTmp
            ? $"<sprite name=\"{role.Configuration.IconTmp.name}\">"
            : $"<sprite name=\"AmongUs.Role.{role.Team}\">";
    }

    /// <summary>
    /// Returns the TextMeshPro sprite tag for a modifier, or an empty string if it has no <see cref="BaseModifier.IconTmp"/>.
    /// </summary>
    /// <param name="modifier">The <see cref="BaseModifier"/>.</param>
    /// <returns>A <c>&lt;sprite&gt;</c> rich text tag, or <see cref="string.Empty"/>.</returns>
    public static string GetTmpIcon(this BaseModifier modifier)
    {
        return modifier.IconTmp ? $"<sprite name=\"{modifier.IconTmp.name}\">" : string.Empty;
    }

    /// <summary>
    /// Returns whether the <see cref="RoleBehaviour"/> is blacklisted from appearing and spawning. (Only applicable to vanilla roles).
    /// </summary>
    /// <param name="role">The <see cref="RoleBehaviour"/> to check.</param>
    /// <returns>The <see cref="RoleBehaviour"/>'s blacklist status.</returns>
    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Intentionally unused because the main intent is for it to be used by dependent mods to add to a blacklist.")]
    public static bool IsRoleBlacklisted(this RoleBehaviour role)
    {
        // This should be patchable by mods when a vanilla role is meant to be replaced by a custom role.
        return false;
    }

    /// <summary>
    /// Creates a tab in the advanced wiki.
    /// </summary>
    /// <param name="guide">The guide panel to attach the tab to.</param>
    /// <param name="objName">The name of the tab.</param>
    /// <param name="title">The title of the tab.</param>
    /// <param name="icon">The icon of the page.</param>
    /// <param name="description">The description of the tab.</param>
    /// <param name="titleTmp">The <see cref="TextMeshPro"/> instance of the title.</param>
    /// <param name="titleIcon">The <see cref="SpriteRenderer"/> instance for the title.</param>
    /// <param name="descriptionTmp">The <see cref="TextMeshPro"/> instance of the description.</param>
    /// <returns>The <see cref="GameObject"/> of the tab.</returns>
    public static GameObject CreateAdvancedWikiTab(MatchInfoGuide guide, string objName, string title, Sprite icon, string description, TextMeshPro titleTmp, SpriteRenderer titleIcon, out TextMeshPro descriptionTmp)
    {
        var obj = new GameObject(objName);
        titleTmp.richText = true;
        titleTmp.text = title;
        titleIcon.sprite = icon;
        titleIcon.SetSizeLimit(0.55f);
        descriptionTmp = UObject.Instantiate(guide.MatchInfoRolePanelPrefab.roleCount, obj.transform);
        descriptionTmp.fontSizeMin = descriptionTmp.fontSizeMax = descriptionTmp.fontSize = 2f;
        var sourceTmp = HudManager.Instance.TaskPanel.taskText;
        descriptionTmp.font = sourceTmp.font;
        descriptionTmp.fontMaterial = sourceTmp.fontMaterial;
        descriptionTmp.EnableStencilMasking();
        descriptionTmp.text = description;
        descriptionTmp.rectTransform.sizeDelta = new Vector2(7.5f, 0.3f);
        descriptionTmp.alignment = TextAlignmentOptions.TopLeft;
        descriptionTmp.transform.localPosition = new Vector3(0, 1.125f, 0);
        descriptionTmp.ForceMeshUpdate();
        return obj;
    }

    /// <summary>
    /// Creates a full advanced wiki page with a title, a description, and an optional grid of ability panels.
    /// </summary>
    /// <param name="guide">The guide object.</param>
    /// <param name="titleTmp">The <see cref="TextMeshPro"/> instance of the title.</param>
    /// <param name="titleIcon">The <see cref="SpriteRenderer"/> instance for the title.</param>
    /// <param name="parent">The <see cref="Scroller"/> the page should be parented to.</param>
    /// <param name="objName">The name of the page object.</param>
    /// <param name="title">The title of the page.</param>
    /// <param name="icon">The icon of the page.</param>
    /// <param name="description">The description of the page.</param>
    /// <param name="abilities">The abilities to display in a grid below the description.</param>
    /// <param name="variableTextSizing">Whether to use variable text sizing for ability descriptions (allows different heights).</param>
    /// <returns>The <see cref="GameObject"/> of the wiki page.</returns>
    public static GameObject CreateAdvancedWikiPage(
        MatchInfoGuide guide,
        TextMeshPro titleTmp,
        SpriteRenderer titleIcon,
        Scroller parent,
        string objName,
        string title,
        Sprite icon,
        string description,
        IReadOnlyCollection<AdvancedWikiAbilityDescription> abilities,
        bool variableTextSizing = false)
    {
        parent.ScrollToTop();
        var obj = CreateAdvancedWikiTab(
            guide,
            objName,
            title,
            icon,
            description,
            titleTmp,
            titleIcon,
            out var desc);
        var num = 0;
        var maxTextSize = 0f;
        if (abilities.Count != 0)
        {
            var grid = UObject.Instantiate(parent.Inner, obj.transform);
            var layoutGroup = grid.GetComponent<GridLayoutGroup>();
            layoutGroup.startAxis = GridLayoutGroup.Axis.Vertical;
            layoutGroup.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layoutGroup.spacing = new Vector2(0.75f, 0.4f);
            grid.DestroyChildren();
            foreach (var ability in abilities)
            {
                num++;
                var panel = UObject.Instantiate(guide.MatchInfoRolePanelPrefab, grid);
                SetupAbilityPanel(panel, ability, variableTextSizing);
                if (variableTextSizing)
                {
                    var descSize = panel.roleDescription.textBounds.size.y;
                    if (maxTextSize < descSize)
                    {
                        maxTextSize = descSize;
                    }
                }
            }

            grid.localPosition = new Vector3(-3.9f, 1.1f - desc.textBounds.size.y, 0f);
            grid.localScale = new Vector3(1.3f, 1.3f, 1);
        }

        obj.transform.SetParent(parent.Inner.transform, false);
        obj.transform.localScale = Vector3.one / MatchInfoGuideBaseScale;
        obj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        var scrollHeight = variableTextSizing
            ? desc.textBounds.size.y - 2.5f + maxTextSize + 0.475f
            : desc.textBounds.size.y - 2.5f + MathF.Ceiling(num / 2f) * 1.45f;
        parent.SetYBoundsMax(Math.Clamp(scrollHeight, 0f, 999f));
        return obj;
    }

    /// <summary>
    /// Caches a persistent clone of the vanilla settings row for use in the Match Info Guide.
    /// </summary>
    /// <param name="rowPrefab">The vanilla settings row prefab.</param>
    internal static void CacheAdvancedSettingsRowPrefab(NumberOption? rowPrefab)
    {
        if (!rowPrefab)
        {
            foreach (var candidate in Resources.FindObjectsOfTypeAll(Il2CppType.Of<GameSettingMenu>()))
            {
                var menu = candidate.TryCast<GameSettingMenu>();
                var settingsTab = menu ? menu!.GameSettingsTab : null;
                if (settingsTab && settingsTab!.numberOptionOrigin)
                {
                    rowPrefab = settingsTab.numberOptionOrigin;
                    break;
                }
            }
        }

        if (!rowPrefab)
        {
            foreach (var candidate in Resources.FindObjectsOfTypeAll(Il2CppType.Of<NumberOption>()))
            {
                var option = candidate.TryCast<NumberOption>();
                if (!option)
                {
                    continue;
                }

                if (option!.TitleText && option.ValueText && option.PlusBtn && option.MinusBtn)
                {
                    rowPrefab = option;
                    break;
                }
            }
        }

        if (_advancedSettingsRowPrefab || !rowPrefab)
        {
            return;
        }

        var cachedPrefab = UObject.Instantiate(rowPrefab!.gameObject, null, false);
        cachedPrefab.name = "MiraAPIAdvancedSettingsRowPrefab";
        cachedPrefab.transform.localPosition = Vector3.zero;
        cachedPrefab.transform.localRotation = Quaternion.identity;
        cachedPrefab.SetActive(false);
        cachedPrefab.DontDestroyOnLoad();
        _advancedSettingsRowPrefab = cachedPrefab.GetComponent<NumberOption>();
    }

    /// <summary>
    /// Creates a page of vanilla settings rows inside a roles-style scroller.
    /// </summary>
    /// <param name="parent">The <see cref="Scroller"/> the page is parented to.</param>
    /// <param name="settings">The rows to show: key is the label, value is the displayed value.</param>
    /// <returns>The <see cref="GameObject"/> that holds all the rows. Destroy it to remove the page.</returns>
    public static GameObject CreateAdvancedSettingsPage(
        Scroller parent,
        IReadOnlyList<KeyValuePair<string, string>> settings)
    {
        return CreateAdvancedSettingsPage(
            parent,
            [.. settings.Select(setting => new AdvancedSettingsRow(setting.Key, setting.Value, null))]);
    }

    internal static GameObject CreateAdvancedSettingsPage(
        Scroller parent,
        List<AdvancedSettingsRow> settings,
        int columns = 2,
        bool groupsAsColumns = false)
    {
        const float contentTop = 0.95f;
        const float horizontalOffset = -0.2f;
        const float groupHeaderContentGap = 0.05f;
        const int contentSortingOrder = 151;

        columns = Math.Clamp(columns, 1, 6);
        var inner = parent.Inner;
        var layout = inner.GetComponent<GridLayoutGroup>();
        if (layout)
        {
            layout.enabled = false;
        }

        var columnGap = layout ? Math.Clamp(layout.spacing.x, 0.1f, 0.6f) : 0.3f;
        const int baseColumnCount = 2;
        var baseColumnWidth = layout ? Math.Clamp(layout.cellSize.x, 2f, 3.2f) : 2.7f;
        var availableWidth = baseColumnWidth * baseColumnCount + columnGap * (baseColumnCount - 1);
        var columnWidth = Math.Clamp(
            (availableWidth - (columns - 1) * columnGap) / columns,
            1f,
            3.2f);
        var layer = inner.gameObject.layer;
        var page = new GameObject("AdvancedSettingsPage") { layer = layer };
        page.transform.SetParent(inner, false);
        page.transform.localPosition = Vector3.zero;
        page.SetActive(false);

        var gameSettingsMenu = GameSettingMenu.Instance;
        CacheAdvancedSettingsRowPrefab(gameSettingsMenu ? gameSettingsMenu.GameSettingsTab.numberOptionOrigin : null);
        var rowPrefab = _advancedSettingsRowPrefab;
        if (!rowPrefab)
        {
            Error("Could not render MiraAPI settings rows because the vanilla NumberOption prefab was not cached.");
            return page;
        }

        var spriteBounds = rowPrefab!.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(renderer =>
                renderer.enabled &&
                renderer.sprite &&
                renderer.transform != rowPrefab.PlusBtn.transform &&
                !renderer.transform.IsChildOf(rowPrefab.PlusBtn.transform) &&
                renderer.transform != rowPrefab.MinusBtn.transform &&
                !renderer.transform.IsChildOf(rowPrefab.MinusBtn.transform))
            .Select(renderer => renderer.bounds)
            .ToArray();
        if (spriteBounds.Length == 0)
        {
            Error("Could not render MiraAPI settings rows because the vanilla NumberOption prefab has no sprites.");
            return page;
        }

        var prefabBounds = spriteBounds.Skip(1).Aggregate(
            spriteBounds[0],
            (bounds, next) =>
            {
                bounds.Encapsulate(next);
                return bounds;
            });
        var rowScale = columnWidth / prefabBounds.size.x * 1.22f;
        var rowHeight = prefabBounds.size.y * rowScale;
        var rowPitch = 0.45f * rowScale;
        var groupedSettings = groupsAsColumns
            ? settings
                .Where(setting => setting.Group != null)
                .GroupBy(setting => setting.Group!)
                .ToList()
            : [];
        groupsAsColumns = groupedSettings.Count > 1;
        if (groupsAsColumns)
        {
            rowScale = columnWidth / prefabBounds.size.x * (columns > 2 ? 1.15f : 1f);
            rowHeight = prefabBounds.size.y * rowScale;
            rowPitch = 0.45f * rowScale;
        }

        var groupColumns = new Dictionary<AbstractOptionGroup, int>();
        var groupTopOffsets = new Dictionary<AbstractOptionGroup, float>();
        var groupRows = new Dictionary<AbstractOptionGroup, int>();
        if (groupsAsColumns)
        {
            var bandCount = MathUtilities.CeilToInt(groupedSettings.Count / (float)columns);
            var bandHeights = new float[bandCount];
            for (var i = 0; i < groupedSettings.Count; i++)
            {
                var group = groupedSettings[i].Key;
                var band = i / columns;
                groupColumns[group] = i % columns;
                bandHeights[band] = Math.Max(
                    bandHeights[band],
                    rowPitch * (groupedSettings[i].Count() + 1) + groupHeaderContentGap + 0.25f);
            }

            var bandOffset = 0f;
            for (var band = 0; band < bandCount; band++)
            {
                for (var i = band * columns; i < Math.Min((band + 1) * columns, groupedSettings.Count); i++)
                {
                    groupTopOffsets[groupedSettings[i].Key] = bandOffset;
                    groupRows[groupedSettings[i].Key] = 0;
                }

                bandOffset += bandHeights[band];
            }
        }

        var previousGroup = (AbstractOptionGroup?)null;
        var rowIndex = 0;
        var column = 0;
        var groupSpacing = 0f;

        for (var i = 0; i < settings.Count; i++)
        {
            if (settings[i].Group != previousGroup && settings[i].Group is { } group)
            {
                if (groupsAsColumns)
                {
                    column = groupColumns[group];
                }
                else
                {
                    if (previousGroup != null)
                    {
                        groupSpacing += 0.2f;
                    }

                    if (column != 0)
                    {
                        rowIndex++;
                        column = 0;
                    }
                }

                var headerSource = group.Header;
                if (!headerSource && gameSettingsMenu && gameSettingsMenu.GameSettingsTab)
                {
                    headerSource = gameSettingsMenu.GameSettingsTab.categoryHeaderOrigin;
                }

                if (!headerSource)
                {
                    foreach (var candidate in Resources.FindObjectsOfTypeAll(Il2CppType.Of<CategoryHeaderMasked>()))
                    {
                        var candidateHeader = candidate.TryCast<CategoryHeaderMasked>();
                        if (candidateHeader && candidateHeader!.Background && candidateHeader.Title)
                        {
                            headerSource = candidateHeader;
                            break;
                        }
                    }
                }

                if (headerSource)
                {
                    const float groupHeaderScale = 0.42f;
                    var headerWidth = groupsAsColumns
                        ? columnWidth / groupHeaderScale
                        : (columns * columnWidth + (columns - 1) * columnGap) / groupHeaderScale;
                    var header = UObject.Instantiate(headerSource!, page.transform, false);
                    header.transform.localScale = Vector3.one * groupHeaderScale;
                    if (groupsAsColumns)
                    {
                        var totalWidth = columns * columnWidth + (columns - 1) * columnGap;
                        var groupColumn = groupColumns[group];
                        var groupLeft = -totalWidth / 2f + horizontalOffset +
                                        groupColumn * (columnWidth + columnGap);
                        header.transform.localPosition = new Vector3(
                            groupLeft + (columnWidth / 2f) - 0.25f,
                            contentTop - groupTopOffsets[group],
                            -1f);
                    }
                    else
                    {
                        header.transform.localPosition = new Vector3(
                            horizontalOffset - 0.5f,
                            contentTop - (rowIndex * rowPitch) - groupSpacing,
                            -1f);
                    }

                    header.SetHeader(MiraLocaleManager.GetOrCreateLocaleString(group.GroupName), 20);
                    if (header.Title)
                    {
                        if (header.Title.TryGetComponent<TextTranslatorTMP>(out var titleTranslator))
                        {
                            titleTranslator.TargetText = MiraLocaleManager.GetOrCreateLocaleString(group.GroupName);
                        }

                        header.Title.color = Color.white;
                        header.Title.horizontalAlignment = HorizontalAlignmentOptions.Left;
                        var titleTransform = header.Title.rectTransform;
                        var titlePosition = titleTransform.localPosition;
                        titlePosition.x = 0.5f;
                        titleTransform.localPosition = titlePosition;
                        titleTransform.SetSizeWithCurrentAnchors(
                            RectTransform.Axis.Horizontal,
                            headerWidth - 0.3f);
                    }

                    if (header.Background)
                    {
                        header.Background.sprite = MiraAssets.CategoryHeader.LoadAsset();
                        header.Background.drawMode = SpriteDrawMode.Sliced;
                        header.Background.color = group.GroupColor;
                        header.Background.transform.localPosition = new Vector3(0.5f, -0.1833f, 0f);
                        header.Background.size = new Vector2(headerWidth, header.Background.size.y);
                    }

                    if (header.Divider)
                    {
                        header.Divider.color = group.GroupColor;
                    }

                    header.gameObject.SetActive(true);
                    foreach (var renderer in header.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                        renderer.material.SetInt(PlayerMaterial.MaskLayer, 50);
                        renderer.sortingOrder = contentSortingOrder;
                    }

                    foreach (var text in header.GetComponentsInChildren<TextMeshPro>(true))
                    {
                        text.fontMaterial.SetFloat(ShaderID.StencilComp, 3f);
                        text.fontMaterial.SetFloat(ShaderID.Stencil, 50f);
                        text.renderer.sortingOrder = contentSortingOrder;
                        if (text.enabled)
                        {
                            text.ForceMeshUpdate();
                        }
                    }

                    if (!groupsAsColumns)
                    {
                        rowIndex++;
                    }
                }

                previousGroup = group;
            }

            var originX = -((columns * columnWidth) + ((columns - 1) * columnGap)) / 2f +
                          (column * (columnWidth + columnGap)) +
                          horizontalOffset;
            var centerY = groupsAsColumns && settings[i].Group is { } rowGroup
                ? contentTop - groupTopOffsets[rowGroup] -
                  (rowPitch * (groupRows[rowGroup] + 1)) - groupHeaderContentGap - (rowHeight / 2f)
                : contentTop - (rowHeight / 2f) - (rowIndex * rowPitch) - groupSpacing;
            var row = UObject.Instantiate(rowPrefab, page.transform);
            row.enabled = false;
            row.PlusBtn.gameObject.SetActive(false);
            row.MinusBtn.gameObject.SetActive(false);

            foreach (var button in row.GetComponentsInChildren<PassiveButton>(true))
            {
                button.enabled = false;
            }

            foreach (var collider in row.GetComponentsInChildren<Collider2D>(true))
            {
                collider.enabled = false;
            }

            row.transform.localScale = rowPrefab.transform.localScale * rowScale;
            row.transform.localPosition = new Vector3(
                originX + (columnWidth / 2f) - (prefabBounds.center.x * rowScale),
                centerY - (prefabBounds.center.y * rowScale),
                0f);
            row.TitleText.text = settings[i].Title;
            row.ValueText.text = settings[i].Value;

            foreach (var text in row.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (text.TryGetComponent<TextTranslatorTMP>(out var translator))
                {
                    translator.enabled = false;
                    UObject.Destroy(translator);
                }

                text.fontMaterial.SetFloat(ShaderID.StencilComp, 3f);
                text.fontMaterial.SetFloat(ShaderID.Stencil, 50f);
                text.renderer.sortingOrder = contentSortingOrder;
                if (text.enabled)
                {
                    text.ForceMeshUpdate();
                }
            }

            foreach (var renderer in row.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                renderer.material.SetInt(PlayerMaterial.MaskLayer, 50);
                renderer.sortingOrder = contentSortingOrder;
            }

            row.gameObject.SetActive(true);
            if (groupsAsColumns && settings[i].Group is { } renderedGroup)
            {
                groupRows[renderedGroup]++;
            }
            else
            {
                column++;
                if (column == columns)
                {
                    column = 0;
                    rowIndex++;
                }
            }
        }

        page.SetActive(true);
        var contentBottom = float.PositiveInfinity;
        foreach (var text in page.GetComponentsInChildren<TextMeshPro>(true))
        {
            if (text.enabled && text.gameObject.activeInHierarchy)
            {
                text.ForceMeshUpdate();
            }
        }

        foreach (var renderer in page.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer.enabled && renderer.gameObject.activeInHierarchy)
            {
                contentBottom = Math.Min(
                    contentBottom,
                    inner.InverseTransformPoint(renderer.bounds.min).y);
            }
        }

        var maskTransform = parent.transform.Find("MaskArea");
        var maskArea = maskTransform ? maskTransform.GetComponent<SpriteRenderer>() : null;
        var maskBottom = maskArea
            ? inner.InverseTransformPoint(maskArea!.bounds.min).y
            : -0.75f;
        var contentOverflow = float.IsPositiveInfinity(contentBottom)
            ? 0f
            : maskBottom - contentBottom;
        var scrollRange = contentOverflow > 0.05f
            ? contentOverflow + 0.05f
            : 0f;
        parent.SetYBoundsMax(Math.Clamp(scrollRange, 0f, 999f));
        return page;
    }

    private static void SetupAbilityPanel(MatchInfoRolePanel panel, AdvancedWikiAbilityDescription ability, bool variableTextSizing = false)
    {
        panel.roleCount.text = ability.AbilityType;
        panel.roleCount.transform.localPosition += new Vector3(-0.04f, 0);
        panel.roleName.text = ability.Name;
        panel.roleName.transform.localPosition += new Vector3(-0.04f, 0);
        panel.roleDescription.text = ability.Description;
        panel.roleDescription.rectTransform.sizeDelta = new Vector2(2.601f, 0.8f);
        panel.roleDescription.transform.localPosition += new Vector3(0, -0.1f);
        if (variableTextSizing)
        {
            panel.roleDescription.alignment = TextAlignmentOptions.Top;
            panel.roleDescription.fontSizeMin = 1.5f;
            panel.roleDescription.ForceMeshUpdate();
        }

        panel.roleIcon.sprite = ability.Icon.LoadAsset();
        panel.roleIcon.SetSizeLimit(0.13f);

        panel.roleIcon.material.SetInt(PlayerMaterial.MaskLayer, 50);
        panel.roleName.fontMaterial.SetFloat(panel.STENCIL_NAME, 50f);
        panel.roleDescription.fontMaterial.SetFloat(panel.STENCIL_NAME, 50f);
        panel.roleCount.fontMaterial.SetFloat(panel.STENCIL_NAME, 50f);
        panel.roleIcon.transform.localScale = new Vector3(3.5f, 3.5f, 1f);
    }

    internal static void SetInstance(Type openGeneric, Type typeParam, object value)
    {
        openGeneric.MakeGenericType(typeParam)
            .GetField("_instance", StaticInstanceFlags)! // Suppression message refers to this
            .SetValue(null, value);
    }

    /// <summary>
    /// Converts a signed integer value to an enum value.
    /// </summary>
    /// <typeparam name="T">The type of the enum.</typeparam>
    /// <param name="value">The value to convert.</param>
    /// <returns>The converted enum value.</returns>
    public static T ToEnum<T>(int value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 4 && EnumDetails<T>.IsSigned
            ? Unsafe.As<int, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts an unsigned integer value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(uint value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 4 && !EnumDetails<T>.IsSigned
            ? Unsafe.As<uint, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts a signed short value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(short value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 2 && EnumDetails<T>.IsSigned
            ? Unsafe.As<short, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts an unsigned short value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(ushort value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 2 && !EnumDetails<T>.IsSigned
            ? Unsafe.As<ushort, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts an unsigned byte value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(byte value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 1 && !EnumDetails<T>.IsSigned
            ? Unsafe.As<byte, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts a signed byte value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(sbyte value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 1 && EnumDetails<T>.IsSigned
            ? Unsafe.As<sbyte, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts an unsigned long value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(ulong value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 8 && !EnumDetails<T>.IsSigned
            ? Unsafe.As<ulong, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    /// <summary>
    /// Converts a signed long value to an enum value.
    /// </summary>
    /// <inheritdoc cref="ToEnum{T}(int)"/>
    public static T ToEnum<T>(long value)
        where T : struct, Enum
    {
        return Unsafe.SizeOf<T>() == 8 && EnumDetails<T>.IsSigned
            ? Unsafe.As<long, T>(ref value)
            : (T)Enum.ToObject(typeof(T), value);
    }

    internal static class EnumDetails<T>
        where T : struct, Enum
    {
        [SuppressMessage("Major Code Smell", "S2743:Static fields should not be used in generic types", Justification = "Internal code.")]
        public static readonly bool IsSigned;

        static EnumDetails()
        {
            var underlyingType = Enum.GetUnderlyingType(typeof(T));
            IsSigned = underlyingType == typeof(sbyte) ||
                       underlyingType == typeof(short) ||
                       underlyingType == typeof(int) ||
                       underlyingType == typeof(long);
        }
    }

    internal static T RunInNoGcRegion<T>(Func<T> action, long totalSize = 4096)
    {
        var inNoGc = GC.TryStartNoGCRegion(totalSize, true);

        if (!inNoGc)
            Error($"Could not start NoGCRegion of size {totalSize} bytes, there is the possibility of injected unmanaged classes being garbage collected as per BepInEx/Il2CppInterop/issues/40");

        try
        {
            return action();
        }
        finally
        {
            if (inNoGc)
                TryEndNoGCRegion();
        }
    }

    internal static void TryEndNoGCRegion()
    {
        try
        {
            GC.EndNoGCRegion();
        }
        catch (InvalidOperationException)
        {
            // Region already ended early, calling it just resets whatever internal state for a future region
        }
    }
}
