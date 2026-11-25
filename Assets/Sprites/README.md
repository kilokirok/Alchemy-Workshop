# Art asset folders

- `Cards/Frames`: the extra purple card frame concept.
- `Cards/Backs`: card back designs.
- `WorkshopScreens/Concepts`: full screen composition references, kept outside `Resources` so unused concepts are not packed into game builds.
- `Duplicates`: the second identical copy of `WorkshopScreen_02` is preserved here.
- `Incoming`: untouched source files are kept here as a backup; the organized files elsewhere are copies.

Runtime sprites are in `Assets/Sprites/Resources/Alchemy`. Keeping `Resources` inside `Sprites` makes them easy to find while retaining Unity's `Resources.Load` support:

- `CardArt`: 21 standalone alchemy illustrations used by the starter cards.
- `Icons`: the five standard resource tokens and WildShard.
- `Patrons`: the five patron portraits used by the starter tiles.
- `Frames`: the three tier card frames and patron tile frame used by the game screen.
- `Backgrounds/WorkshopBackground`: the selected forge board composition, with a resource bar, central market table, token wells, and reserve-card bays.
- Tier 3 uses the portrait `Frames/CardFrame_Tier3` sprite so its frame and cost row match the other tiers.

The editor importer sets PNG artwork to Sprite mode. Small runtime sprites are capped at 1024 pixels; the full-screen background imports at 2048 pixels so it stays sharp. Original PNG files are kept intact.
