# Freecam

A BepInEx plugin for SPT-AKI that allows you to detach the camera and fly around freely in Escape From Tarkov.

### Controls

The default controls are as follows:
- Keypad Plus - toggle free camera mode
- Keypad Enter - teleport player to camera position
- Keypad Multiply - toggle UI
- Keypad Decimal - toggle player control while freecam is active

If you need to change them, press F12 in-game and expand the `Freecam #.#.#` section and configure your keybinds there.
Alternatively, you can find the `com.terkoiz.freecam.cfg` file in your `BepInEx/config/` folder after you've started up the game at least once with Freecam installed, and change the keybinds there.

### Localization

Configuration menu labels and descriptions support JSON localization files stored in `BepInEx/plugins/Terkoiz.Freecam/locales/` (ships with `en.json` and `zh-CN.json`).

- Set `General -> Language` in the F12 menu to `Auto` (detects your system UI language) or pick a specific locale.
- To add another language, copy `locales/en.json` to `locales/<lang>.json` (for example `ja.json` or `ru.json`), translate the values, and restart the game.


### How to install

1. Use a release archive marked for SPT 5.0, or build one from source using the instructions below.
2. Extract the archive into your SPT 5.0 root folder, next to `EscapeFromTarkov.exe`, so its `BepInEx` folder merges with the existing one.
3. Verify that `BepInEx/plugins/Terkoiz.Freecam/Terkoiz.Freecam.dll` is present. If upgrading, check for an older copy elsewhere in `BepInEx/plugins` to avoid loading the plugin twice.
4. Start SPT and enter a raid. Press Keypad Plus to toggle freecam.

### Known issues

1. When teleporting to camera position, the camera rotation gets copied exactly, potentially causing the player model to tilt
2. Game version UI element is not hidden when toggling UI
3. When flying to distant parts of the map in freecam mode, LODs are not triggered (these seem to follow the player)

### How to build from source

Install the .NET 10 SDK. Install 7-Zip at `C:\Program Files\7-Zip\7z.exe` for the packaging step. The build restores the SPT 5.0 client packages and IL2CPP analyzer using the package sources in `project/NuGet.Config`.

From the repository root, run the following in PowerShell. Replace the example path with your SPT 5.0 root and keep the trailing slash.

```powershell
dotnet build .\project\Terkoiz.Freecam\Terkoiz.Freecam.csproj -c Release "-p:TarkovDir=C:/Games/SPT 5.0/"
```

The SPT client packages supply the main compile-time assemblies. Keybinds also require the `BepInEx.KeyboardShortcut.dll` bundled with Configuration Manager in the SPT 5.0 installation specified by `TarkovDir`. The build copies the DLL into the installation’s plugin folder and creates `project/Terkoiz.Freecam/release/Terkoiz.Freecam.7z` for distribution.
