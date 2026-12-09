using System;
using System.Diagnostics.CodeAnalysis;
using MiraAPI.Utilities;
using MiraAPI.Utilities.Assets;
using Reactor.Utilities.Attributes;
using Reactor.Utilities.Extensions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// TODO: for the love of fucking god please add a namespace on the asset bundle AND here - Atony.
/*
namespace MiraAPI.Presets;
*/

/// <summary>
/// A mono script manager for the save preset popups.
/// </summary>
/// <param name="cppPtr">The pointer to the C++ object.</param>
[RegisterInIl2Cpp]
[SuppressMessage("Style", "IDE0051:Remove unused private members", Justification = "Unity convention.")]
[SuppressMessage("Design", "CA1050:Declare types in namespaces", Justification = "Unity script.")]
public class SavePresetPopup(nint cppPtr) : Minigame(cppPtr)
{
    private TextMeshPro textBoxText;

    private Action<string> onSave;

    // Cleanup holder object
    private void OnDestroy()
    {
        transform.parent.gameObject.Destroy();
    }

    /// <inheritdoc/>
    public override void Close()
    {
        // no-op
    }

    private void Awake()
    {
        var textboxHolder = transform.GetChild(1).GetChild(1);
        var saveButton = transform.Find("SaveButton").GetComponent<PassiveButton>();
        var closeButton = transform.Find("CloseButton").GetComponent<PassiveButton>();
        var textBox = textboxHolder.GetChild(0).GetComponent<TextBoxTMP>();
        textBoxText = textBox.transform.GetChild(0).GetComponent<TextMeshPro>();

        saveButton.OnClick = new Button.ButtonClickedEvent();
        saveButton.OnClick.AddListener((Action)(() =>
        {
            onSave.Invoke(textBoxText.text);
            this.BaseClose();
        }));

        closeButton.OnClick = new Button.ButtonClickedEvent();
        closeButton.OnClick.AddListener((Action)(() => this.BaseClose()));

        textBox.OnChange = new Button.ButtonClickedEvent();
        textBox.OnChange.AddListener((Action)(() => textBoxText.text = textBoxText.text.Replace(" ", string.Empty)));

        textBox.GetComponent<PassiveButton>().OnClick.AddListener((Action)textBox.GiveFocus);

        foreach (var tmp in gameObject.GetComponentsInChildren<TextMeshPro>())
        {
            if (tmp.transform.parent.name == "Textbox")
            {
                continue;
            }

            var text = tmp.text;
            tmp.text = $"<font=\"LiberationSans SDF\" material=\"LiberationSans SDF RadialMenu Material\">{text}</font>";
        }
    }

    /// <summary>
    /// Creates a popup with the provided saving action.
    /// </summary>
    /// <param name="saveAction">The action to perform when saving presets.</param>
    public static void CreatePopup(Action<string> saveAction)
    {
        // Because innerscuff doesn't account for Z value in Close animation
        var holder = new GameObject("PopupHolder")
        {
            transform =
            {
                parent = Camera.main!.transform,
                localPosition = new Vector3(0, -1f, -500),
            },
        };

        var gameObject = Instantiate(MiraAssets.PresetSavePopup.LoadAsset(), holder.transform);
        var popup = gameObject.GetComponent<SavePresetPopup>();
        popup.onSave = saveAction;
        popup.Begin(null);
    }
}
