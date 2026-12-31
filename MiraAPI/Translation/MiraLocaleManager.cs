using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml;
using AmongUs.Data;
using BepInEx;
using MiraAPI.Utilities;
using Reactor.Localization.Utilities;
using UnityEngine;

namespace MiraAPI.Translation;

/// <summary>
/// The locale manager to handle translations and more.
/// </summary>
public static class MiraLocaleManager
{
    private const string StringNamesPrefix = "StringNames";
    private const string LangDirectory = "mira_languages";
    private const string VanillaPrefix = "@vanilla:";
    private const string RefPrefix = "@ref:";
    private const int MaxDepth = 10;

    // Language, XML Name, then Value

    /// <summary>
    /// Gets the dictionary containing all loaded localization strings, organized by language and XML name.
    /// </summary>
    public static Dictionary<MiraLanguage, Dictionary<string, string>> Locale { get; } = [];

    /// <summary>
    /// Gets the list of mod GUIDs that have been registered with the localization manager.
    /// </summary>
    public static readonly HashSet<string> RegisteredModIds = [];

    /// <summary>
    /// Gets a dictionary mapping registered string keys to their corresponding <see cref="StringNames"/> enum values.
    /// </summary>
    public static readonly Dictionary<string, StringNames> RegisteredStringNames = new(StringComparer.Ordinal);
    internal static readonly Dictionary<StringNames, string> StringNamesLookup = [];

    private static readonly Dictionary<string, StringNames> VanillaKeyMap = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets a dictionary mapping <see cref="MiraLanguage"/> values to their standard language codes.
    /// </summary>
    public static IReadOnlyDictionary<MiraLanguage, string> LangList { get; } = new ReadOnlyDictionary<MiraLanguage, string>(new Dictionary<MiraLanguage, string>()
    {
        // Vanilla
        { MiraLanguage.English, "en_US" },
        { MiraLanguage.Latam, "es_419" },
        { MiraLanguage.Brazilian, "pt_BR" },
        { MiraLanguage.Portuguese, "pt_PT" },
        { MiraLanguage.Korean, "ko_KR" },
        { MiraLanguage.Russian, "ru_RU" },
        { MiraLanguage.Dutch, "nl_NL" },
        { MiraLanguage.Filipino, "fil_PH" },
        { MiraLanguage.French, "fr_FR" },
        { MiraLanguage.German, "de_DE" },
        { MiraLanguage.Italian, "it_IT" },
        { MiraLanguage.Japanese, "ja_JP" },
        { MiraLanguage.Spanish, "es_ES" },
        { MiraLanguage.SChinese, "zh_CN" },
        { MiraLanguage.TChinese, "zh_TW" },
        { MiraLanguage.Irish, "ga_IE" },

        // Custom
        { MiraLanguage.Polish, "pl_PL" },
        { MiraLanguage.Turkish, "tr_TR" },
        { MiraLanguage.Swedish, "sv_SE" },
        { MiraLanguage.Lithuanian, "lt_LT" },
        { MiraLanguage.Czech, "cs_CZ" },
        { MiraLanguage.LChinese, "lzh_CN" },
        { MiraLanguage.Greek, "el_GR" },
        { MiraLanguage.Arabic, "arb" },
        { MiraLanguage.Hebrew, "heb" },
    });
    private static readonly Dictionary<string, MiraLanguage> ReverseLangLookup =
        LangList.ToDictionary(x => x.Value, x => x.Key, StringComparer.Ordinal);

    /// <summary>
    /// Gets a dictionary mapping <see cref="MiraLanguage"/> values to their standard language codes.
    /// </summary>
    public static IReadOnlyDictionary<MiraLanguage, string> LangCultureList { get; } =
        new ReadOnlyDictionary<MiraLanguage, string>(LangList.ToDictionary(x => x.Key, x => x.Value.Replace('_', '-')));

    /// <summary>
    /// Gets the current language from Among Us settings.
    /// </summary>
    public static MiraLanguage CurrentLanguage
    {
        get
        {
            try
            {
                var langName = DataManager.Settings.Language.CurrentLanguage;
                return (MiraLanguage)langName;
            }
            catch
            {
                return MiraLanguage.English;
            }
        }
    }

    /// <inheritdoc cref="Register(string, string, Assembly)"/>
    public static void Register(string modGuid, Assembly assembly)
    {
        LoadInternalStrings(assembly, modGuid);
    }

    /// <summary>
    /// Registers translations for a mod.
    /// Call once per mod during plugin Load().
    /// </summary>
    /// <param name="modGuid">The mod GUID (e.g., "mira.example").</param>
    /// <param name="internalName">The mod's root namespace (e.g., "mira.api").</param>
    /// <param name="assembly">The <see cref="Assembly"/> to load the strings from.</param>
    public static void Register(string modGuid, string internalName, Assembly assembly)
    {
        LoadInternalStrings(assembly, internalName, modGuid);
    }

    /// <summary>
    /// Translates a key into the current language.
    /// </summary>
    /// <inheritdoc cref="Get(MiraLanguage, string, string)"/>
    public static string Get(string key, string fallback = "")
    {
        return Get(CurrentLanguage, key, fallback);
    }

    /// <summary>
    /// Translates a key into the specified language.
    /// </summary>
    /// <param name="language">The specific language to prioritize.</param>
    /// <param name="key">The string id to find.</param>
    /// <param name="fallback">Fallback string to use if no translation is found.</param>
    /// <returns>A <see cref="string"/> based on the key provided.</returns>
    public static string Get(MiraLanguage language, string key, string fallback = "")
    {
        if (VanillaKeyMap.TryGetValue(key, out var stringName) && TranslationController.InstanceExists)
            return TranslationController.Instance.GetString(stringName);

        var text = Locale.GetValueOrDefault(language)?.GetValueOrDefault(key);

        if (language != MiraLanguage.English)
            text ??= Locale.GetValueOrDefault(MiraLanguage.English)?.GetValueOrDefault(key);

        return text ?? (string.IsNullOrEmpty(fallback) ? key : fallback);
    }

    /// <summary>
    /// Translates a key into the current language and replaces tokens using a dictionary of replacements.
    /// </summary>
    /// <inheritdoc cref="GetParsed(MiraLanguage, string, Dictionary{string, string}, string)"/>
    public static string GetParsed(
        string key,
        Dictionary<string, string> parseList,
        string fallback = "")
    {
        return GetParsed(CurrentLanguage, key, parseList, fallback);
    }

    /// <summary>
    /// Translates a key into the specified language and replaces tokens using a dictionary of replacements.
    /// </summary>
    /// <param name="language">The specific language to prioritize.</param>
    /// <param name="key">The string id to find.</param>
    /// <param name="parseList">Dictionary of tokens and their replacement text.</param>
    /// <param name="fallback">Fallback string to use if no translation is found.</param>
    /// <returns>A formatted <see cref="string"/> based on the key provided.</returns>
    public static string GetParsed(
        MiraLanguage language,
        string key,
        Dictionary<string, string> parseList,
        string fallback = "")
    {
        var text = Get(language, key, fallback);

        foreach (var (toReplace, value) in parseList)
        {
            text = text.Replace(toReplace, value);
        }

        return text;
    }

    /// <summary>
    /// Translates a key into the current language and replaces tokens using a list of key-value pairs.
    /// </summary>
    /// <inheritdoc cref="GetParsed(MiraLanguage, string, ValueTuple{string, string}[], string)"/>
    public static string GetParsed(
        string key,
        (string, string)[] parseList,
        string fallback = "")
    {
        return GetParsed(CurrentLanguage, key, parseList, fallback);
    }

    /// <summary>
    /// Translates a key into the specified language and replaces tokens using a list of key-value pairs.
    /// </summary>
    /// <param name="language">The specific language to prioritize.</param>
    /// <param name="key">The string id to find.</param>
    /// <param name="parseList">List of tokens to replace with other text.</param>
    /// <param name="fallback">Fallback string to use if no translation is found.</param>
    /// <returns>A formatted <see cref="string"/> based on the key provided.</returns>
    public static string GetParsed(
        MiraLanguage language,
        string key,
        (string, string)[] parseList,
        string fallback = "")
    {
        var text = Get(language, key, fallback);

        foreach (var (toReplace, value) in parseList)
        {
            text = text.Replace(toReplace, value);
        }

        return text;
    }

    /// <summary>
    /// Translates a key into the current language and formats it with the provided arguments.
    /// </summary>
    /// <inheritdoc cref="GetParsed(MiraLanguage, string, object[])"/>
    public static string GetParsed(
        string key,
        params object[] parseList)
    {
        return GetParsedWithFallback(CurrentLanguage, key, string.Empty, parseList);
    }

    /// <summary>
    /// Translates a key into the specified language and formats it with the provided arguments.
    /// </summary>
    /// <param name="language">The specific language to prioritize.</param>
    /// <param name="key">The string id to find.</param>
    /// <param name="parseList">The arguments to format the translated string with.</param>
    /// <returns>A formatted <see cref="string"/> based on the key provided.</returns>
    public static string GetParsed(
        MiraLanguage language,
        string key,
        params object[] parseList)
    {
        return GetParsedWithFallback(language, key, string.Empty, parseList);
    }

    /// <summary>
    /// Translates a key into the current language and formats it with the provided arguments, using a fallback string if no translation is found.
    /// </summary>
    /// <inheritdoc cref="GetParsedWithFallback(MiraLanguage, string, string, object[])"/>
    public static string GetParsedWithFallback(
        string key,
        string fallback,
        params object[] parseList)
    {
        return GetParsedWithFallback(CurrentLanguage, key, fallback, parseList);
    }

    /// <summary>
    /// Translates a key into the specified language and formats it with the provided arguments, using a fallback string if no translation is found.
    /// </summary>
    /// <param name="language">The specific language to prioritize.</param>
    /// <param name="key">The string id to find.</param>
    /// <param name="fallback">Fallback string to use if no translation is found.</param>
    /// <param name="parseList">The arguments to format the translated string with.</param>
    /// <returns>A formatted <see cref="string"/> based on the key provided.</returns>
    public static string GetParsedWithFallback(
        MiraLanguage language,
        string key,
        string fallback,
        params object[] parseList)
    {
        var text = Get(language, key, fallback);

        if (parseList == null || parseList.Length == 0)
        {
            return text;
        }

        try
        {
            return string.Format(MiraApiPlugin.Culture ?? CultureInfo.InvariantCulture, text, parseList);
        }
        catch (FormatException e)
        {
            Error($"Failed to format translation '{key}' for {language}: {e.Message}");
            return text;
        }
    }

    /// <summary>
    /// Builds a formatted translation ID string using a mod ID, a specific ID part, and a suffix.
    /// </summary>
    /// <param name="modId">The mod GUID.</param>
    /// <param name="idPart">The core part of the ID. If it starts with '#', the character is stripped.</param>
    /// <param name="suffix">The suffix to append to the ID.</param>
    /// <returns>A formatted translation ID <see cref="string"/>.</returns>
    public static string BuildTranslationId(string modId, string idPart, string suffix)
    {
        return idPart.StartsWith('#') ? idPart[1..] : $"{modId}.{idPart}.{suffix}";
    }

    /// <inheritdoc cref="BuildTranslationId(string, string, string)"/>
    public static string BuildTranslationId(string modId, string idPart)
    {
        return idPart.StartsWith('#') ? idPart[1..] : $"{modId}.{idPart}";
    }

    private static string GetModLangDir(string modGuid)
    {
        return Path.Combine(Application.persistentDataPath, LangDirectory, modGuid);
    }

    /// <summary>
    /// Retrieves the <see cref="StringNames"/> value for a given locale string name, creating and registering a new one if it does not already exist.
    /// </summary>
    /// <param name="name">The name of the locale string.</param>
    /// <returns>The corresponding <see cref="StringNames"/> value.</returns>
    public static StringNames GetOrCreateLocaleString(string name)
    {
        if (RegisteredStringNames.TryGetValue(name, out var stringName))
        {
            return stringName;
        }

        if (VanillaKeyMap.TryGetValue(name, out stringName))
        {
            return stringName;
        }

        var newString = CustomStringName.CreateAndRegister(name);
        RegisteredStringNames.Add(name, newString);
        StringNamesLookup.Add(newString, name);
        return newString;
    }

    /// <summary>
    /// Attempts to get a <see cref="StringNames"/> value associated with the provided translation id.
    /// </summary>
    /// <param name="name">The id to fetch the name for.</param>
    /// <param name="stringName">If the method returns true, contains the fetched string names value.</param>
    /// <returns>true if the translation id had an associated string name; otherwise false.</returns>
    public static bool TryGetStringName(string name, out StringNames stringName)
        => RegisteredStringNames.TryGetValue(name, out stringName) || VanillaKeyMap.TryGetValue(name, out stringName);

    /// <summary>
    /// Loads external locale XML files by checking predefined directories, including the plugin path, BepInEx root, game root, and registered mod directories.
    /// </summary>
    public static void LoadExternalLocale()
    {
        CheckExternalDirectory("mira.api", Paths.PluginPath);
        CheckExternalDirectory("mira.api", Paths.BepInExRootPath);
        CheckExternalDirectory("mira.api", Paths.GameRootPath);
        foreach (var mod in RegisteredModIds)
        {
            CheckExternalDirectory(mod, GetModLangDir(mod));
        }
    }

    /// <summary>
    /// Checks a specific directory for XML language files and parses their contents into the <see cref="Locale"/> dictionary.
    /// </summary>
    /// <param name="modGuid">The mod GUID associated with the directory.</param>
    /// <param name="dir">The directory path to search for XML files.</param>
    public static void CheckExternalDirectory(string modGuid, string dir)
    {
        Directory.CreateDirectory(dir);

        foreach (var filePath in Directory.GetFiles(dir, "*.xml"))
        {
            var fileName = Path.GetFileNameWithoutExtension(filePath);

            if (!ReverseLangLookup.TryGetValue(fileName, out var lang))
            {
                continue;
            }

            try
            {
                using var fileStream = File.OpenRead(filePath);
                ParseXmlFile(fileStream, lang, false);
            }
            catch (Exception e)
            {
                Error($"Failed to load external translation {filePath} for mod {modGuid}: {e.Message}");
            }
        }
    }

    private static void LoadInternalStrings(Assembly assembly, string modGuid)
    {
        LoadInternalStrings(assembly, assembly.GetName().Name!, modGuid);
    }

    private static void LoadInternalStrings(Assembly assembly, string internalName, string modGuid)
    {
        var resourcePrefix = $"{internalName}.Resources.Locale.";

        RegisteredModIds.Add(modGuid);

        var atLeastOneLoaded = false;

        foreach (var (lang, name) in LangList)
        {
            using var resourceStream = assembly.GetManifestResourceStream(resourcePrefix + name + ".xml");

            if (resourceStream == null)
            {
                // Silently skipped
                continue;
            }

            try
            {
                ParseXmlFile(resourceStream, lang, true);
                atLeastOneLoaded = true;
            }
            catch (Exception e)
            {
                Error($"Failed to load translation {resourcePrefix}{name}: {e.Message}");
            }
        }

        if (!atLeastOneLoaded)
        {
            Error($"No internal strings were found for {internalName}!");
        }
    }

    /// <summary>
    /// Parses the provided xml file into translation keys and values and registers them to the locale manager.
    /// </summary>
    /// <param name="xmlContent">The xml file being parsed.</param>
    /// <param name="language">The language that the xml file corresponds to.</param>
    /// <param name="loadingInternal">Flag that indicates if the xml being parsed is internal or not.</param>
    public static void ParseXmlFile(string xmlContent, MiraLanguage language, bool loadingInternal)
    {
        using var stringReader = new StringReader(xmlContent);
        using var xmlReader = XmlReader.Create(stringReader);
        ParseXml(xmlReader, language, loadingInternal);
    }

    /// <summary>
    /// Parses the provided xml stream into translation keys and values and registers them to the locale manager.
    /// </summary>
    /// <param name="xmlStream">The stream to the xml content.</param>
    /// <param name="language">The language that the xml file corresponds to.</param>
    /// <param name="loadingInternal">Flag that indicates if the xml being parsed is internal or not.</param>
    public static void ParseXmlFile(Stream xmlStream, MiraLanguage language, bool loadingInternal)
    {
        using var reader = XmlReader.Create(xmlStream);
        ParseXml(reader, language, loadingInternal);
    }

    private static void ParseXml(XmlReader reader, MiraLanguage language, bool loadingInternal)
    {
        var dict = Locale.GetOrAdd(language, () => new Dictionary<string, string>(StringComparer.Ordinal));
        var total = 0;

        var pendingRefs = new Dictionary<string, string>(StringComparer.Ordinal);

        try
        {
            while (reader.ReadToFollowing("string"))
            {
                var name = reader.GetAttribute("name");

                if (string.IsNullOrEmpty(name))
                    continue;

                if (loadingInternal && dict.ContainsKey(name))
                {
                    Error($"String for \"{name}\" in {language} was overwritten by a duplicate!");
                }

                var value = reader.ReadElementContentAsString();

                if (value.StartsWith(RefPrefix, StringComparison.Ordinal))
                {
                    pendingRefs[name] = value[RefPrefix.Length..];
                }
                else if (value.StartsWith(VanillaPrefix, StringComparison.Ordinal))
                {
                    var enumString = value[VanillaPrefix.Length..].TrimStart('.');

                    if (enumString.StartsWith(StringNamesPrefix, StringComparison.Ordinal))
                        enumString = enumString[StringNamesPrefix.Length..];

                    if (Enum.TryParse<StringNames>(enumString, true, out var stringName))
                    {
                        VanillaKeyMap[name] = stringName;
                        total++;
                    }
                    else
                    {
                        Error($"Failed to parse vanilla StringNames enum: {enumString}");
                    }
                }
                else
                {
                    dict[name] = FormatTranslationValue(value);
                    total++;
                }
            }

            foreach (var unresolved in pendingRefs)
            {
                var originalKey = unresolved.Key;
                var currentTarget = unresolved.Value;
                var depth = 0;
                var resolved = false;

                while (depth < MaxDepth)
                {
                    if (dict.TryGetValue(currentTarget, out var resolvedValue))
                    {
                        dict[originalKey] = resolvedValue;
                        total++;
                        resolved = true;
                        break;
                    }

                    if (pendingRefs.TryGetValue(currentTarget, out var nextTarget))
                    {
                        currentTarget = nextTarget;
                        depth++;
                    }
                    else
                    {
                        Error($"Translation reference '{unresolved.Value}' for '{originalKey}' not found.");
                        break;
                    }
                }

                if (!resolved && depth >= MaxDepth)
                {
                    Error($"Circular translation reference or max depth exceeded for '{originalKey}'.");
                }
            }

            Info($"Loaded {language.ToDisplayString()} translation with ({total} keys)");
        }
        catch (XmlException ex)
        {
            Error($"XML parsing error: {ex.Message}");
        }
    }

    private static string FormatTranslationValue(string value)
    {
        var sb = new StringBuilder(value.Length);
        var i = 0;

        while (i < value.Length)
        {
            var c = value[i];

            if (c == '\\' && i + 1 < value.Length && value[i + 1] is '[' or ']')
            {
                sb.Append(value[i + 1]);
                i += 2;
                continue;
            }

            sb.Append(c switch
            {
                '[' => '<',
                ']' => '>',
                _ => c,
            });
            i++;
        }

        return sb.Replace("<nl>", "\n")
                 .Replace("<and>", "&")
                 .ToString();
    }
}
