# Kai Item Modifier

Ever wanted to change just one item without installing an entire overhaul? Give your favorite attachment a little more ergonomics, lighten a backpack, or make it bigger on the inside.

**Pick your item. Pick your property. Set your value. Have fun.**

KIM is a small server mod for people who prefer editing JSON directly. Bring your own item template IDs and property names. No GUI, item browser, client plugin or extra mod dependencies.

## Installation and upgrades

1. Close the game and server. Back up your profile and any existing KIM config.
2. Extract the release ZIP into your SPT root folder.
3. Edit `SPT_Runtime/user/mods/KaiItemModifier/config.json` before starting the server. If upgrading from 0.1.0, you can restore your old config unchanged.
4. Start the server and check the `[KIM]` messages. Restart after editing.

**The bundled GP-25 recoil pad example is active by default.** Use `{}` to apply no changes. The backpack example below is opt-in.

## Configuration

Each item ID maps to a set of paths and absolute numeric values. Start inside the item's outer `_props`. Use the exact JSON names, including capitalization. Separate steps with dots and count array entries from zero.

The following example combines the original recoil pad settings with a 6 × 9 internal grid for the Transformer Backpack.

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

Read `Grids.0._props.cellsH` as “open Grids, select its first entry, open that entry’s _props, then set cellsH.” Keep the inner `_props` in the path. Each path is one quoted key. Pasting the entire Grids array will fail validation. The two changes affect the first compartment's width and height. Other compartments and the bag’s external dimensions are left alone.

## Before resizing or uninstalling

**Back up your profile and empty every affected container before shrinking it, disabling KIM or removing a resize rule.** Items stored outside the restored grid may become inaccessible. The same risk applies if an invalid config prevents your resize rules from loading. Check the server log before opening your profile.

To uninstall, empty resized containers while the mod is still active, close the game and server, remove the KaiItemModifier folder and restart.

## Compatibility and limits

Tested on SPT 5.0.0 with the GP-25 recoil pad and Transformer Backpack. Fika compatibility unknown.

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

Install the .NET 10 SDK. Run `BUILD.cmd` for an installation at `C:\SPT`, or run `BUILD.cmd "D:\YourSPT"` from Command Prompt. The script references your local SPT assemblies. It stages the mod under `release/SPT_Runtime/user/mods/KaiItemModifier/`. Zip the staged SPT_Runtime folder for distribution. Keep the existing LICENSE.md in the repository.
