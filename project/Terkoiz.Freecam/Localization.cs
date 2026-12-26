using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using BepInEx.Unity.IL2CPP;

namespace Terkoiz.Freecam
{
    internal static class Localization
    {
        public const string AutoLanguage = "Auto";
        public const string DefaultLanguage = "en";

        private static readonly Dictionary<string, string> FallbackStrings = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> ActiveStrings = new(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> AvailableLanguagesList = new();
        private static string _localesDirectory = string.Empty;

        public static string ActiveLanguage { get; private set; } = DefaultLanguage;

        public static string[] GetLanguageOptions()
        {
            var options = new List<string> { AutoLanguage };
            foreach (var lang in AvailableLanguagesList)
            {
                if (!options.Contains(lang, StringComparer.OrdinalIgnoreCase))
                {
                    options.Add(lang);
                }
            }

            if (!options.Contains(DefaultLanguage, StringComparer.OrdinalIgnoreCase))
            {
                options.Add(DefaultLanguage);
            }

            return options.ToArray();
        }

        public static void Initialize(string pluginAssemblyPath)
        {
            var pluginDir = Path.GetDirectoryName(pluginAssemblyPath) ?? string.Empty;
            _localesDirectory = Path.Combine(pluginDir, "locales");

            DiscoverLanguages();
            LoadLocaleDictionary(DefaultLanguage, FallbackStrings);
        }

        public static void SetLanguage(string configuredLanguage)
        {
            var resolved = ResolveLanguage(configuredLanguage);
            ActiveLanguage = resolved;

            ActiveStrings.Clear();
            if (!string.Equals(resolved, DefaultLanguage, StringComparison.OrdinalIgnoreCase))
            {
                LoadLocaleDictionary(resolved, ActiveStrings);
            }
        }

        public static string Get(string key, string fallback)
        {
            if (ActiveStrings.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            if (FallbackStrings.TryGetValue(key, out var defaultValue) && !string.IsNullOrWhiteSpace(defaultValue))
            {
                return defaultValue;
            }

            return fallback;
        }

        public static void RefreshConfigurationManager()
        {
            try
            {
                var plugins = IL2CPPChainloader.Instance?.Plugins;
                if (plugins == null)
                {
                    return;
                }

                foreach (var pluginInfo in plugins.Values)
                {
                    var instance = pluginInfo?.Instance;
                    if (instance == null)
                    {
                        continue;
                    }

                    var type = instance.GetType();
                    if (!string.Equals(type.FullName, "ConfigurationManager.ConfigurationManager", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var buildMethod = type.GetMethod("BuildSettingList", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    buildMethod?.Invoke(instance, null);
                    return;
                }
            }
            catch (Exception ex)
            {
                FreecamPlugin.Logger?.LogDebug($"Could not refresh ConfigurationManager UI: {ex.Message}");
            }
        }

        private static void DiscoverLanguages()
        {
            AvailableLanguagesList.Clear();

            if (!Directory.Exists(_localesDirectory))
            {
                AvailableLanguagesList.Add(DefaultLanguage);
                return;
            }

            foreach (var file in Directory.GetFiles(_localesDirectory, "*.json", SearchOption.TopDirectoryOnly))
            {
                var code = Path.GetFileNameWithoutExtension(file);
                if (!string.IsNullOrWhiteSpace(code) &&
                    !string.Equals(code, AutoLanguage, StringComparison.OrdinalIgnoreCase))
                {
                    AvailableLanguagesList.Add(code);
                }
            }

            AvailableLanguagesList.Sort(StringComparer.OrdinalIgnoreCase);
            if (!AvailableLanguagesList.Contains(DefaultLanguage, StringComparer.OrdinalIgnoreCase))
            {
                AvailableLanguagesList.Insert(0, DefaultLanguage);
            }
        }

        private static string ResolveLanguage(string configuredLanguage)
        {
            if (!string.IsNullOrWhiteSpace(configuredLanguage) &&
                !string.Equals(configuredLanguage, AutoLanguage, StringComparison.OrdinalIgnoreCase))
            {
                var matched = FindAvailableLanguage(configuredLanguage);
                if (matched != null)
                {
                    return matched;
                }
            }

            var culture = CultureInfo.CurrentUICulture;
            var candidates = new List<string>();
            if (!string.IsNullOrWhiteSpace(culture.Name))
            {
                candidates.Add(culture.Name);
            }

            if (culture.Name.StartsWith("zh-Hans", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.Equals("zh-SG", StringComparison.OrdinalIgnoreCase) ||
                culture.Name.Equals("zh", StringComparison.OrdinalIgnoreCase))
            {
                candidates.Add("zh-CN");
            }

            if (!string.IsNullOrWhiteSpace(culture.TwoLetterISOLanguageName))
            {
                candidates.Add(culture.TwoLetterISOLanguageName);
                if (culture.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase))
                {
                    candidates.Add("zh-CN");
                }
            }

            foreach (var candidate in candidates)
            {
                var matched = FindAvailableLanguage(candidate);
                if (matched != null)
                {
                    return matched;
                }
            }

            return DefaultLanguage;
        }

        private static string FindAvailableLanguage(string code)
        {
            return AvailableLanguagesList.FirstOrDefault(lang => string.Equals(lang, code, StringComparison.OrdinalIgnoreCase));
        }

        private static void LoadLocaleDictionary(string languageCode, Dictionary<string, string> target)
        {
            target.Clear();

            if (string.IsNullOrWhiteSpace(_localesDirectory))
            {
                return;
            }

            var path = Path.Combine(_localesDirectory, $"{languageCode}.json");
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(path);
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (parsed == null)
                {
                    return;
                }

                foreach (var kvp in parsed)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value != null)
                    {
                        target[kvp.Key] = kvp.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                FreecamPlugin.Logger?.LogWarning($"Failed to load locale '{languageCode}' from '{path}': {ex.Message}");
            }
        }
    }
}
