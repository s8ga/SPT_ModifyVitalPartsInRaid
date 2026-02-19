# ModifyVitalPartsInRaid

Unlock and modify vital weapon parts during SPT raids, provided you have a multitool.

## Project Overview

* GUID: `com.s8.modifyvitalpartsinraid`
* Version: `1.0.0`
* Framework: `.NET Standard 2.1`
* Author: s8

## Features

In EFT, certain weapon parts (barrel, receiver, handguard, and so on) are marked as "vital parts" and get locked during raids. You cannot remove or swap them, even though you could back in the hideout. On top of that, some items have `RaidModdable=false` set, which blocks moving them during a raid. This plugin bypasses those restrictions, but only when you carry a Multitool in your inventory. No multitool, no bypass. The rules still apply.

## Architecture

The plugin uses three Harmony patches and a utility layer to keep everything running smoothly.

### InteractionsHandlerPatch

This is the core patch. It runs a postfix on `InteractionsHandlerClass.smethod_3(Item item, ItemAddress to)`, which handles item-move validation in EFT. When the game returns a `GClass1556` (vital part error) or `GClass1554` (RaidModdable error), the patch swaps the failure result for success, but only if you have a multitool.

### ModCanBeMovedPatch

A secondary gate that patches `Mod.CanBeMoved(IContainer toContainer)` with a postfix. This method runs when EFT checks whether a weapon mod piece can be moved. The same multitool check and bypass logic applies here.

### ItemSpecificationPanelPatch

This one handles the UI. It patches `ItemSpecificationPanel.method_21(Slot slot)` with a postfix to control the lock icon shown on weapon mod slots. When a slot would show `EModLockedState.RaidLock`, the patch changes it to `EModLockedState.Unlocked` so you can actually interact with it. This only fires for Weapon ancestors, not armor plates or slots with a genuine `slot.Locked` property.

### Config and Utils

Configuration lives in `Config/ConfigManager.cs`, which binds BepInEx config entries and reads them at runtime. The `Utils/MultitoolChecker.cs` handles the inventory scan for multitools with a 2-second cache to avoid scanning on every frame. Logging is wrapped in `Utils/ModLogger.cs` and respects the `EnableDebugLogging` config flag.

## Installation

Extract the `s8_ModifyVitalPartsInRaid-v1.7.0.7z` archive to your SPTarkov root directory. The archive contains `BepInEx/plugins/ModifyVitalPartsInRaid/ModifyVitalPartsInRaid.dll`. BepInEx loads the plugin automatically on launch.

## Building

You need a few things to build the plugin from source.

### Prerequisites

* .NET SDK
* 7-Zip (`7z.exe`) in your PATH
* SPTarkov installation (for reference DLLs)

### Build Commands

First, copy the reference DLLs. You only need to do this once.

```powershell
.\CopyReferences.ps1 -SptPath "C:\Path\To\SPTarkov"
```

Then build and package.

```powershell
.\Package.ps1
```

You can pass `-SkipBuild` to use an existing artifact, or `-SkipClean` to keep the previous `Package/` directory around. The script builds in Release mode, packages the DLL into the correct archive structure, and creates `s8_ModifyVitalPartsInRaid-v1.7.0.7z`.

## Usage

The plugin creates a config file at `BepInEx/config/com.s8.modifyvitalpartsinraid.cfg`. Most settings work out of the box, but you can tweak them to your liking.

```ini
[General]
EnableVitalPartsBypass = true
AllowModdingEquippedWeapon = false
MultitoolItemIds = 5d1b3a5d86f774252167ba22

[Performance]
CacheDurationSeconds = 2.0

[Debug]
EnableDebugLogging = false
```

### Configuration Options

| Section | Key | Default | Description |
|---|---|---|---|
| General | EnableVitalPartsBypass | true | Master on/off switch. When false, all restrictions remain. |
| General | AllowModdingEquippedWeapon | false | If false (default), bypass only works when the weapon is NOT in an equipment slot like primary/secondary/holster. You need to move it to backpack or pockets first. If true, you can mod the weapon while it is equipped. **WARNING: modding a weapon while it is held in-hand can produce bizarre broken animation poses and may prevent you from firing. Enable at your own risk — no bug reports accepted for issues caused by this option.** |
| General | MultitoolItemIds | 5d1b3a5d86f774252167ba22 | Comma-separated MongoDB ObjectIds of items that count as a "multitool". The default is the vanilla EFT Multitool. Add modded item IDs here to support custom multitools. |
| Performance | CacheDurationSeconds | 2.0 | How long (in seconds) to cache the multitool inventory check per player. Range: 0.1–10. |
| Debug | EnableDebugLogging | false | Enables verbose debug logging to BepInEx console. |

## Credits

This plugin is built for the SPT (Single Player Tarkov) project. If you haven't tried SPT yet, you should. It gives you the full EFT experience in a private server environment.

* [SPT GitHub](https://github.com/SPT-AKI/Server)
* [SPT Website](https://www.sp-tarkov.com)

## License

MIT License

Copyright (c) 2026 s8

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

## Technical Implementation Details

**Runtime and Lock Systems.** EFT runs on a legacy Mono Unity runtime, and vital part locks are enforced by two interlocking systems. The first is `InteractionsHandlerClass.smethod_3`, which validates every item move transaction. The second is `Mod.CanBeMoved`, checked per-mod-piece. On top of that, the UI layer (`ItemSpecificationPanel.method_21`) independently reads lock state to render the lock icon. All three must be patched for a seamless in-game experience. If you only patch one or two, you end up with either ghost locks in the UI or silent rejections at the transaction layer.

**Multitool Detection.** The multitool check scans the player's full inventory using `GetPlayerItems(EPlayerItems.All)` and checks each item's `StringTemplateId` against the configured ID set. The 2-second cache prevents per-frame inventory scans, which would murder performance in a game that already taxes the CPU. Realistically, you are not going to lose or gain a multitool between frames, so the cache is a reasonable tradeoff.

**Ancestor Traversal.** The depth-guarded ancestor traversal (the `while` loop with `ancestorDepth++ < 30`) walks up `item.Parent.Container.ParentItem` to find the enclosing Weapon. The guard is required because EFT's post-move event callbacks (ChildrenChanged) can re-fire the patch when the item is no longer inside a weapon, and certain EFT root container chains do not terminate with null. Real weapon-mod depth is usually 5 or less, so the limit of 30 is just a safety net against runaway loops in edge cases.
