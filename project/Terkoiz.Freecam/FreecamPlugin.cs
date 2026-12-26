using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Injection;
using Terkoiz.Freecam.Patches;
using UnityEngine;
using KeyboardShortcut = BepInEx.Configuration.KeyboardShortcut;

namespace Terkoiz.Freecam
{
    [BepInPlugin("com.terkoiz.freecam", "Terkoiz.Freecam", "1.4.9")]
    public class FreecamPlugin : BasePlugin
    {
        internal static ManualLogSource Logger { get; private set; }

        // General config entries
        private const string GeneralSectionName = "General";
        internal static ConfigEntry<string> Language;

        // Fall damage config entries
        private const string FallDamageSectionName = "Fall Damage";
        internal static ConfigEntry<bool> GlobalDisableFallDamage;
        internal static ConfigEntry<bool> SmartDisableFallDamage;

        // Keyboard shortcut config entries
        private const string KeybindSectionName = "Keybinds";
        internal static ConfigEntry<KeyboardShortcut> ToggleFreecamMode;
        internal static ConfigEntry<KeyboardShortcut> ToggleFreecamControls;
        internal static ConfigEntry<KeyboardShortcut> TeleportToCamera;
        internal static ConfigEntry<KeyboardShortcut> ToggleUi;

        // Camera settings config entries
        private const string CameraSettingsSectionName = "Camera Settings";
        internal static ConfigEntry<float> CameraMoveSpeed;
        internal static ConfigEntry<float> CameraFastMoveSpeed;
        internal static ConfigEntry<float> CameraLookSensitivity;
        internal static ConfigEntry<float> CameraZoomSpeed;
        internal static ConfigEntry<float> CameraFastZoomSpeed;

        // General toggles
        private const string TogglesSectionName = "Toggles";
        internal static ConfigEntry<bool> CameraHeightMovement;
        internal static ConfigEntry<bool> CameraMousewheelZoom;
        internal static ConfigEntry<bool> CameraRememberLastPosition;

        private readonly List<LocalizedConfigEntry> _localizedEntries = new();

        public static FreecamController FreecamControllerInstance;

        public override void Load()
        {
            Logger = Log;
            Localization.Initialize(Assembly.GetExecutingAssembly().Location);
            InitConfiguration();

            ClassInjector.RegisterTypeInIl2Cpp<Freecam>();
            ClassInjector.RegisterTypeInIl2Cpp<FreecamController>();

            new FreecamPatch().Enable();
            new FallDamagePatch().Enable();
            new ForceSetCameraPositionPatch().Enable();
        }

        private void InitConfiguration()
        {
            Language = Config.Bind(
                GeneralSectionName,
                "Language",
                Localization.AutoLanguage,
                CreateDescription(
                    "section.general",
                    GeneralSectionName,
                    "language",
                    "Language",
                    "Select the display language for configuration menus. 'Auto' detects your system language. Additional .json files can be placed in the locales folder.",
                    new AcceptableValueList<string>(Localization.GetLanguageOptions()),
                    order: 100));

            Localization.SetLanguage(Language.Value);
            Language.SettingChanged += (_, _) =>
            {
                Localization.SetLanguage(Language.Value);
                ApplyLocalization();
                Localization.RefreshConfigurationManager();
            };

            GlobalDisableFallDamage = Config.Bind(
                FallDamageSectionName,
                "Globally Disable Fall Damage",
                false,
                CreateDescription(
                    "section.fall_damage",
                    FallDamageSectionName,
                    "global_disable_fall_damage",
                    "Globally Disable Fall Damage",
                    "Completely disables fall damage. This is the safest option for using freecam. Will fully override the 'Smart Fall Damage Prevention' setting."));

            SmartDisableFallDamage = Config.Bind(
                FallDamageSectionName,
                "Smart Fall Damage Prevention",
                true,
                CreateDescription(
                    "section.fall_damage",
                    FallDamageSectionName,
                    "smart_disable_fall_damage",
                    "Smart Fall Damage Prevention",
                    "Fall damage will only be disabled after using teleport, until your player lands. Less cheat-y way to save yourself from fall damage, but might sometimes be unreliable."));

            ToggleFreecamMode = Config.Bind(
                KeybindSectionName,
                "Toggle Freecam",
                new KeyboardShortcut(KeyCode.KeypadPlus),
                CreateDescription(
                    "section.keybinds",
                    KeybindSectionName,
                    "toggle_freecam",
                    "Toggle Freecam",
                    "The keyboard shortcut that toggles Freecam"));

            ToggleFreecamControls = Config.Bind(
                KeybindSectionName,
                "Toggle Freecam Controls",
                new KeyboardShortcut(KeyCode.KeypadPeriod),
                CreateDescription(
                    "section.keybinds",
                    KeybindSectionName,
                    "toggle_freecam_controls",
                    "Toggle Freecam Controls",
                    "The keyboard shortcut that toggles Freecam Controls"));

            TeleportToCamera = Config.Bind(
                KeybindSectionName,
                "Teleport To Camera",
                new KeyboardShortcut(KeyCode.KeypadEnter),
                CreateDescription(
                    "section.keybinds",
                    KeybindSectionName,
                    "teleport_to_camera",
                    "Teleport To Camera",
                    "The keyboard shortcut that teleports the player to camera position"));

            ToggleUi = Config.Bind(
                KeybindSectionName,
                "Toggle UI",
                new KeyboardShortcut(KeyCode.KeypadMultiply),
                CreateDescription(
                    "section.keybinds",
                    KeybindSectionName,
                    "toggle_ui",
                    "Toggle UI",
                    "The keyboard shortcut that toggles the game UI"));

            CameraMoveSpeed = Config.Bind(
                CameraSettingsSectionName,
                "Camera Speed",
                10f,
                CreateDescription(
                    "section.camera_settings",
                    CameraSettingsSectionName,
                    "camera_speed",
                    "Camera Speed",
                    "The speed at which the camera will move normally",
                    new AcceptableValueRange<float>(0.01f, 100f)));

            CameraFastMoveSpeed = Config.Bind(
                CameraSettingsSectionName,
                "Camera Sprint Speed",
                100f,
                CreateDescription(
                    "section.camera_settings",
                    CameraSettingsSectionName,
                    "camera_sprint_speed",
                    "Camera Sprint Speed",
                    "The speed at which the camera will move when the Shift key is held down",
                    new AcceptableValueRange<float>(0.01f, 1000f)));

            CameraLookSensitivity = Config.Bind(
                CameraSettingsSectionName,
                "Camera Mouse Sensitivity",
                3f,
                CreateDescription(
                    "section.camera_settings",
                    CameraSettingsSectionName,
                    "camera_mouse_sensitivity",
                    "Camera Mouse Sensitivity",
                    "Camera free look mouse sensitivity",
                    new AcceptableValueRange<float>(0.1f, 10f)));

            CameraZoomSpeed = Config.Bind(
                CameraSettingsSectionName,
                "Camera Zoom Speed",
                10f,
                CreateDescription(
                    "section.camera_settings",
                    CameraSettingsSectionName,
                    "camera_zoom_speed",
                    "Camera Zoom Speed",
                    "Amount to zoom the camera when using the mouse wheel",
                    new AcceptableValueRange<float>(0.01f, 100f)));

            CameraFastZoomSpeed = Config.Bind(
                CameraSettingsSectionName,
                "Camera Zoom Sprint Speed",
                50f,
                CreateDescription(
                    "section.camera_settings",
                    CameraSettingsSectionName,
                    "camera_zoom_sprint_speed",
                    "Camera Zoom Sprint Speed",
                    "Amount to zoom the camera when using the mouse wheel while holding Shift",
                    new AcceptableValueRange<float>(0.01f, 1000f)));

            CameraHeightMovement = Config.Bind(
                TogglesSectionName,
                "Camera Height Movement Keys",
                true,
                CreateDescription(
                    "section.toggles",
                    TogglesSectionName,
                    "camera_height_movement",
                    "Camera Height Movement Keys",
                    "Enables or disables the camera height movement keys, which default to Q, E, R, F.\nUseful to disable if you want to let your character lean in Freecam mode"));

            CameraMousewheelZoom = Config.Bind(
                TogglesSectionName,
                "Camera Mousewheel Zoom",
                true,
                CreateDescription(
                    "section.toggles",
                    TogglesSectionName,
                    "camera_mousewheel_zoom",
                    "Camera Mousewheel Zoom",
                    "Enables or disables camera movement on mousewheel scroll. Just in case you find it annoying and want that disabled."));

            CameraRememberLastPosition = Config.Bind(
                TogglesSectionName,
                "Remember Last Camera Position",
                false,
                CreateDescription(
                    "section.toggles",
                    TogglesSectionName,
                    "remember_last_position",
                    "Remember Last Camera Position",
                    "If enabled, returning to Freecam mode will put the camera to it's last position which is saved when exiting Freecam mode."));

            ApplyLocalization();
        }

        private ConfigDescription CreateDescription(
            string sectionKey,
            string fallbackSection,
            string entryKey,
            string fallbackName,
            string fallbackDescription,
            AcceptableValueBase acceptableValues = null,
            int? order = null)
        {
            var attributes = new ConfigurationManagerAttributes
            {
                Order = order
            };

            var localizedEntry = new LocalizedConfigEntry(
                attributes,
                sectionKey,
                fallbackSection,
                $"{entryKey}.name",
                fallbackName,
                $"{entryKey}.description",
                fallbackDescription);

            _localizedEntries.Add(localizedEntry);
            localizedEntry.Apply();

            return new ConfigDescription(fallbackDescription, acceptableValues, attributes);
        }

        private void ApplyLocalization()
        {
            foreach (var entry in _localizedEntries)
            {
                entry.Apply();
            }
        }

        private sealed class LocalizedConfigEntry
        {
            private readonly ConfigurationManagerAttributes _attributes;
            private readonly string _sectionKey;
            private readonly string _fallbackSection;
            private readonly string _nameKey;
            private readonly string _fallbackName;
            private readonly string _descriptionKey;
            private readonly string _fallbackDescription;

            public LocalizedConfigEntry(
                ConfigurationManagerAttributes attributes,
                string sectionKey,
                string fallbackSection,
                string nameKey,
                string fallbackName,
                string descriptionKey,
                string fallbackDescription)
            {
                _attributes = attributes;
                _sectionKey = sectionKey;
                _fallbackSection = fallbackSection;
                _nameKey = nameKey;
                _fallbackName = fallbackName;
                _descriptionKey = descriptionKey;
                _fallbackDescription = fallbackDescription;
            }

            public void Apply()
            {
                _attributes.Category = Localization.Get(_sectionKey, _fallbackSection);
                _attributes.DispName = Localization.Get(_nameKey, _fallbackName);
                _attributes.Description = Localization.Get(_descriptionKey, _fallbackDescription);
            }
        }
    }
}
