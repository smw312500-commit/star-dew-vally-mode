# Stardew Bundle Refactor Notes

## Purpose

This project should move from a single hardcoded bus bundle implementation to a reusable 3-gift bundle system.

The intended structure came from the user requirement:

- one bundle screen has 3 gift boxes
- each gift box opens its own collection page
- the quest is complete only when all 3 gift boxes are complete
- later locations like railroad and dock should reuse the same system
- only required items and preview content should differ by location

## What "Refactor" Means Here

In this project, "refactor" means changing the current bus-only implementation into a reusable structure for:

- bus
- railroad
- dock

So yes: the refactor is exactly the structure the user described.

## Recommended Bundle Data Shape

Do not nest everything inside one `busbundle` object.

Use flat bundle IDs instead:

- `bus_top`
- `bus_left`
- `bus_right`
- `railroad_top`
- `railroad_left`
- `railroad_right`
- `dock_top`
- `dock_left`
- `dock_right`

Then treat each set of three as one quest group in code.

## Completion Rule

Example for bus:

- `bus_top` complete
- `bus_left` complete
- `bus_right` complete

Only when all three are complete should the full bus quest be completed.

The same rule should apply later to railroad and dock.

## Current State

The current menu started as a bus-only bundle screen and now has:

- a selection screen with 3 gift boxes
- center gift opens the bus bundle page
- left gift opens a placeholder page
- right gift opens a placeholder page
- bottom donation area uses 6 slot backgrounds

This is only a partial step toward the final reusable structure.

## Needed Refactor Work

### 1. Make bundle loading dynamic

Current code still relies on a single bus bundle ID.

Target:

- current selected gift/page decides which bundle ID to load
- example: `bus_top`, `bus_left`, `bus_right`

### 2. Generalize save data

Current save data is bus-specific, with fields like:

- `BusStopBundleWoodDelivered`
- `BusStopBundleStoneDelivered`
- etc

Target:

- use a generic progress structure keyed by bundle/progress ID
- avoid adding hardcoded fields for every future location

### 3. Separate "page complete" and "quest complete"

Need two levels of completion:

- gift page complete
- full location quest complete after top/left/right are all complete

### 4. Reuse one menu system

The same menu class should support:

- bus
- railroad
- dock

Differences should come from data, not copied menu code.

## Files Likely Involved

- `StardewTourism/Menus/BusStopRepairMenu.cs`
- `StardewTourism/assets/bundles.json`
- `StardewTourism/Models/TourismSaveData.cs`
- possibly `StardewTourism/ModEntry.cs` depending on how location quest completion is triggered

## Recommended Direction For Future Sessions

When continuing this work, do not keep adding more bus-only hardcoded branches.

The correct next step is:

1. convert the menu from "bus-only page logic" into "bundle-group page logic"
2. add flat bundle IDs for top/left/right
3. generalize progress saving
4. apply the same system later to railroad and dock

## Short Version

The user's intended system is:

- one location
- three gift boxes
- three separate collection pages
- all three must be complete
- same system reused for bus, railroad, and dock

That is the refactor target.
