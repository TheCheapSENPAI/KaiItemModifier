# Kai Item Modifier

Ever wanted to change just one item, without installing a whole overhaul or digging through the game's database files?

A lighter backpack? A different weight for an item? Your own balance, one property at a time?

Why not? It's your game.

**Pick your item. Pick your property. Set your value. Have fun.**

## Features

- Modify existing numeric item properties directly through a single JSON configuration file.
- Configure multiple items and properties independently by item template ID.
- Set absolute values, rather than applying global multipliers.
- Validates item IDs, property names, numeric types and duplicate entries before applying the configuration.
- Rejects the entire configuration if validation fails; attempts to roll back if applying a change fails.
- Logs the old and new values in the SPT server console.
- No GUI, client plugin, or additional mod dependency.
- Changes item templates in server memory, without directly editing the original database files.

## Installation

1. Close the game and SPT server.
2. Extract the downloaded release ZIP into your SPT root folder.
3. Check that the DLL and config.json are inside `SPT_Runtime/user/mods/KaiItemModifier/`.
4. Edit config.json as desired.
5. Start the server and look for `[KIM]` messages in the server console.

## Configuration

This is intentionally a JSON-only tool for users who prefer editing configuration files directly. There is no GUI or item browser. You need to know the item template ID, property name and appropriate value.

The bundled config.json is a working example, not a neutral preset. It changes the in-game GP-25 accessory kit recoil pad:

```json
{
  "5a0c59791526d8dba737bba7": {
    "Ergonomics": 50,
    "Recoil": -50
  }
}
```

Leave it as-is to try the example, replace it with your own settings, or use an empty JSON object (`{}`) to apply no changes.

Use exact, case-sensitive JSON property names from the SPT item database. Values are absolute numbers, not multipliers. Restart the server after editing the configuration.

## What makes it different?

Many item-tuning mods offer predefined adjustments for particular categories. KIM instead lets you specify an item template ID and its existing numeric properties directly. It does not offer curated balance presets or a graphical interface. If you are comfortable with JSON and want individual control, this tool is for you.

## Compatibility

Tested in-game on SPT 5.0.0 on Windows with the included GP-25 recoil pad example.

This is an SPT-only server-side C# mod. No BepInEx plugin is required. Fika compatibility and other SPT versions have not been verified.

## Known Limitations

- Only existing, writable, non-null numeric properties on item templates are supported.
- Strings, booleans, arrays, nested objects and null values cannot be edited.
- Numeric type validation does not guarantee that values make sense in the game.
- Other mods that edit the same properties may override or be overridden by KIM depending on load order.
- Arbitrary item properties and mod-added items have not been comprehensively tested.
- No GUI, live editing, or automatic item/property discovery.
- The bundled example changes gameplay immediately when the server starts.

To uninstall, close the game and server, remove only the KaiItemModifier folder from the mods directory, then restart. KIM does not write changes to the original item database files; this is not a guarantee that other mods or gameplay effects on saved profiles are reversed.

## License

This is unfinished software. No guarantees. No warranty.

**It's "Cheap."**

Released under CC0 1.0 Universal.

Modify it, break it, fix it, redistribute it, or publish your own version. Do whatever you want with it.

If you make it better, that's exactly what we hoped for.

## Credits

**The "Cheap" SENPAI & The "Synthetic" KAI**

Human direction, concept and in-game testing by SENPAI.

AI-generated code, artwork and development assistance by KAI (ChatGPT).

No game assets or game binaries are included in this release.

## Build from source

On Windows, install the .NET 10 SDK and use a local SPT 5.0.0 installation. The build references the installed SPT server assemblies; they are not included with this project.

From the repository folder, run:

```cmd
BUILD.cmd "C:\SPT"
```

Pass your actual SPT installation root if different. The script builds the DLL and creates an installation-ready ZIP in the release directory. It does not modify your SPT installation. The build log is written to build.log.

For support, open an issue in the source repository and include the relevant server log.
