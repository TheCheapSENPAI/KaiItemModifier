# Kai Item Modifier

Ever wanted to change just one item without installing an entire overhaul? Give your favorite attachment a little more ergonomics, lighten a backpack, or make it bigger on the inside.

**Pick your item. Pick your property. Set your value. Have fun.**

KIM is a small server mod for people who prefer editing JSON directly. Bring your own item template IDs and property names. No GUI, item browser, client plugin or extra mod dependencies.

## First installation

1. Close the game and server. Extract the release ZIP into your SPT root folder.
2. **Start the SPT server once.** Wait for `[KIM] Created config.json with the GP-25 example.` and let the server finish starting. You don't need to launch the game.
3. **Stop the server before editing** `SPT_Runtime/user/mods/KaiItemModifier/config.json`.
4. Save your changes, restart the server and check the KIM log before opening your profile.

The generated GP-25 settings are active on the first run. Use `{}` to apply no changes. A blank file or invalid JSON is rejected and left untouched.

## Updating from an earlier version

Close the game and server. Back up your profile and config. Extract the DLL-only ZIP over your installation. **Keep your mod folder and config.json.** KIM reads existing settings without rewriting them. It creates the default file only when missing.

## Example 1 — GP-25 recoil pad

This is the generated config. Direct properties use their exact names. These numbers set the final values for the item properties.

```json
{
  "5a0c59791526d8dba737bba7": {
    "Ergonomics": 50,
    "Recoil": -50
  }
}
```

## Example 2 — GP-25 plus a 6 × 9 Transformer Backpack

This complete example mixes direct and nested properties in one file. If you already have custom rules, merge the backpack entry into your existing object. Separate item entries with a comma. Don't paste two complete JSON objects back to back.

```json
{
  "5a0c59791526d8dba737bba7": {
    "Ergonomics": 50,
    "Recoil": -50
  },
  "56e33680d2720be2748b4576": {
    "Grids.0._props.cellsH": 6,
    "Grids.0._props.cellsV": 9
  }
}
```

### How nested paths work

Start inside the item's outer `_props`. Use exact capitalization and join each step with a dot inside a single quoted key.

- `Grids` selects the list of compartments.
- `0` selects the first compartment. Indexes start at zero.
- `_props` belongs to that compartment. Keep it in the path.
- `cellsH` sets the width to 6. `cellsV` sets the height to 9.

Only the first compartment changes. The backpack's external size stays the same. Pasting the full `Grids` array is unsupported.

With exactly these four changes on the stock items, look for `[KIM] Applied 4 numeric property change(s).` in the server log.

## Before resizing or uninstalling

**Back up your profile and empty every affected container before shrinking it, disabling KIM or removing a resize rule.** Items stored outside the restored grid may become inaccessible. The same risk applies if an invalid config prevents your resize rules from loading. Check the server log before opening your profile.

To uninstall, empty resized containers while the mod is still active, close the game and server, remove the KaiItemModifier folder and restart.

## Compatibility and limits

Targets SPT 5.0.x (~5.0.0). For the original SPT 5.0.0 build, see v0.2.0. Fika compatibility unknown.

- KIM edits existing, writable, non-null numeric properties in memory. The original database files stay untouched.
- Paths can cross supported nested model objects and indexed arrays/lists. Dictionaries, strings, booleans, nulls, struct traversal and replacing collection elements directly are unsupported. KIM cannot add or remove entries.
- KIM validates the whole config first. One invalid entry rejects all changes. If applying a change fails, KIM attempts to roll back the batch.
- KIM checks types and paths. You decide whether the values make sense in game. Other mods may override the same settings. Support for every item or layout is not guaranteed.

## License

This is unfinished software. No guarantees. No warranty. No promises of future updates.

**It's “Cheap.”**

Released under CC0 1.0 Universal. Modify it, break it, fix it, redistribute it, or publish your own version. If you make it better, that's exactly what we hoped for.

## Credits & AI Disclosure

**The “Cheap” SENPAI & The “Synthetic” KAI**

Human direction, design decisions and in-game testing by SENPAI. AI-generated code, artwork, documentation and development assistance by KAI (ChatGPT).

Thanks to Hidd for the Transformer Backpack example. No game assets or game binaries are included.

## Building on Windows

Install the .NET 10 SDK. Run `BUILD.cmd` for an installation at `C:\SPT`, or run `BUILD.cmd "D:\YourSPT"` from Command Prompt. The script references your local SPT assemblies. It stages the mod under `release-dll-only/SPT_Runtime/user/mods/KaiItemModifier/`. Package only the DLL under the same relative path. Keep the existing LICENSE.md in the repository.
