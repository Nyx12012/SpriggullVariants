# Spriggull Variants

Spriggulls in new two colour plumage, and each one drops the feathers it wears.
Green and purple feathers now come from somewhere.

| Number | Bird | Drops | Default |
|---|---|---|---|
| 46380 | Spriggull Purple Green | purple, green | on |
| 46381 | Spriggull Green Red | green, red | on |
| 46382 | Spriggull Blue Purple | blue, purple | on |
| 46383 | Spriggull Green Purple | green, purple | off |
| 46384 | Spriggull Red Blue | red, blue | off |

The native blue and red bird is unchanged.

## Install

Put `SpriggullVariants.dll` in `Mods` on the server and on every PC client, and
`SpriggullVariantsQuest.dll` on every Quest client. A client without it can't see the variant birds.

## How it works

- Each variant is its own creature, so saved birds stay what they are.
- When the spriggull population hatches a bird, the server makes a share of them variants
  (`SpawnShare`, default 0.15). Console spawns and other mods are left alone.
- A variant drops 2 feathers: its body colour 70 percent of the time, its patch colour 30 percent.
- The client paints each variant from the game's own spriggull texture. No art ships with the mod.

## Config

`UserData/MelonPreferences.cfg`, one category per feature:

- `SpriggullVariants`: `Enabled`, `Mode`, `SpawnShare`, `Log`.
  - `Mode` starts as `live`: variants hatch in the wild as soon as the server starts.
  - `count` keeps natural spawns native and only counts how many would have been variants.
    `off` does nothing.
- `SpriggullVariants_<Colours>`: per variant `Enabled`, `Weight`, `FeatherRolls`,
  `BodyFeatherChance`, `PatchFeatherChance`, `DrumstickRolls`.
- `SpriggullVariants_Look` (client): `Recolour`, `TextureSize`, plus a hue, saturation and
  brightness for each plumage colour.

## Console

| Command | Does |
|---|---|
| `spriggullvariants status` | registration, mode, share, counts |
| `spriggullvariants list` | every variant with its settings |
| `spriggullvariants mode live` | `count`, `live` or `off`, saved to config |
| `spriggullvariants share 0.15` | the variant share, saved to config |
| `spriggullvariants table` | the populations that hatch spriggulls |
| `spriggullvariants roll 10000` | roll them and count what would hatch |
| `spriggullvariants kill <id>` | kill one spriggull; it drops as if hunted |

`spawn <player> 46380` spawns a variant directly.

## Build

`build.ps1` builds both DLLs into `build`.

- PC: needs the game (pass `-Game <folder>` if it isn't in `C:\Games\Alta\A Township Tale`)
  with MelonLoader installed.
- Quest: needs the .NET 8 SDK and, in a `lemon` folder next to `build.ps1`, LemonLoader's `net8`
  folder and the `Il2CppAssemblies` it generated for the Quest game. Skip it with `-NoQuest`.

## For other mods

`SpriggullVariants.SpriggullVariantsApi.SetShareMultiplier(2f)` doubles the share, for events.
