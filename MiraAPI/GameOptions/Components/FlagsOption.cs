// using System;
// using System.Collections.Generic;
// using System.Diagnostics.CodeAnalysis;
// using System.Linq;
// using System.Runtime.CompilerServices;
// using Il2CppInterop.Runtime.InteropTypes.Arrays;
// using MiraAPI.GameOptions.OptionTypes;
// using MiraAPI.Patches.Stubs;
// using MiraAPI.Translation;
// using Reactor.Utilities.Attributes;
// using TMPro;
// using UnityEngine;
// using UnityEngine.UI;

// namespace MiraAPI.GameOptions.Components;

// // TODO: Add documentation once completed
// #pragma warning disable CS1591 // Missing XML comment for publicly visible type or member

// /// <summary>
// /// An option behaviour that acts as a container for dynamically generated flag toggles.
// /// </summary>
// /// <param name="cppPtr">The pointer to the C++ object.</param>
// [SuppressMessage("Style", "IDE0051:Remove unused private members", Justification = "Unity convention.")]
// [RegisterInIl2Cpp]
// public class FlagsOption(nint cppPtr) : OptionBehaviour(cppPtr)
// {
//     public TextMeshPro TitleText;
//     public TextMeshPro ValueText;
//     public GameOptionButton Button;
//     public bool Expanded;

//     public uint Value;
//     public Il2CppStructArray<uint> Flags;
//     public Il2CppStructArray<StringNames> Values;
//     public IFlagsOption Option;

//     private uint oldValue;

//     private void Awake()
//     {
//         TitleText = transform.Find("Title Text").GetComponent<TextMeshPro>();
//         ValueText = transform.Find("Value_TMP (1)").GetComponent<TextMeshPro>();
//         Button = transform.Find("PlusButton").GetComponent<GameOptionButton>();
//         buttons = new PassiveButton[] { Button };

//         Button.OnClick.RemoveAllListeners();
//         Button.OnClick = new();
//     }

//     private void Start()
//     {
//         Initialize();
//     }

//     public override int GetInt()
//     {
//         return Unsafe.As<uint, int>(ref Value);
//     }

//     public override void SetUpFromData(BaseGameSetting data, int maskLayer)
//     {
//         OptionBehaviourStubs.SetUpFromData(this, data, maskLayer);
//         var flagsGameSetting = data.TryCast<FlagsGameSetting>();

//         if (flagsGameSetting == null)
//         {
//             return;
//         }

//         Title = flagsGameSetting.Title;
//         Value = flagsGameSetting.Value;
//         Flags = flagsGameSetting.Flags;
//         Values = flagsGameSetting.Values;
//         ValueText.text = Option.GetDisplayValue();
//     }

//     public override void Initialize()
//     {
//         TitleText.text = TranslationController.Instance.GetString(Title);
//         Button.AddOnClickListeners((Action)UpdateList);
//         AdjustButtonState();
//     }

//     private void UpdateList()
//     {
//         Expanded = !Expanded;
//         AdjustButtonState();
//     }

//     private void AdjustButtonState()
//     {
//         Button.ChangeButtonText(Expanded ? "⏶" : "⏷");
//     }
// }
