// using System.Linq;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using MiraAPI.LocalSettings;
using Reactor.Localization;
// using Reactor.Localization.Providers;

namespace MiraAPI.Translation;

/// <summary>
/// Provides customized localization support, integrating MiraAPI translations into Reactor's localization system.
/// </summary>
public class MiraLocalizationProvider : LocalizationProvider
{
    // private static LocalizationProvider? _reactorProvider;
    private static bool _loadedStrings;

    /// <inheritdoc/>
    public override bool TryGetText(StringNames stringName, [NotNullWhen(true)] out string? result)
    {
        if (MiraLocaleManager.StringNamesLookup.TryGetValue(stringName, out var key))
        {
            result = MiraLocaleManager.Get(key);
            return true;
        }

        result = null;
        return false;
    }

    /// <inheritdoc/>
    public override void OnLanguageChanged(SupportedLangs newLanguage)
    {
        // _reactorProvider ??= LocalizationManager.Providers.First(x => x is HardCodedLocalizationProvider);

        if (MiraLocaleManager.LangCultureList.TryGetValue((MiraLanguage)newLanguage, out var culture))
        {
            try
            {
                MiraApiPlugin.Culture = new(culture);
            }
            catch (CultureNotFoundException)
            {
                MiraApiPlugin.Culture = CultureInfo.InvariantCulture;
            }
        }

        if (!_loadedStrings)
        {
            MiraLocaleManager.LoadExternalLocale();
            _loadedStrings = true;
        }

        foreach (var tab in LocalSettingsTab.TabGroups)
        {
            if (tab.Key)
                tab.Key.text = $"<b>{LocalSettingsTab.GetShortName(tab.Value.Translate())}</b>";
        }

        /*
        Warning($"<?xml version='1.0' encoding='UTF-8'?>");
        Warning($"<resources>");

        foreach (var stringName in TranslationController.Instance.currentLanguage.AllStrings)
        {
            var value = stringName.Value.Replace("[", "\\[")
                                        .Replace("]", "\\]")
                                        .Replace('<', '[')
                                        .Replace('>', ']')
                                        .Replace("\n", "[nl]")
                                        .Replace("&", "[and]");
            Warning($"<string name=\"{stringName.Key}\">{value}</string>");
        }

        Warning($"</resources>");
        */
    }
}
