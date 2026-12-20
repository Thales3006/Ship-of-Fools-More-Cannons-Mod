# Ship of Fools - More Cannons

A [BepInEx](https://github.com/BepInEx/BepInEx) mod that adds **four cannons**
to the boat.

The boat already has four cannon pedestals, but the game only fills two of them. This
plugin fills the other two using the game's own cannon-spawning code.

## Behavior

- **Four cannons** on the boat instead of two.
- **Each player owns two cannons.** Player 1 owns the first and the third, player 2 the
  second and the fourth. When a player picks another cannon type (Assault, Grapeshot,
  Powershot, Double Barrel, Sentry), both of their cannons change together.
- **Solo runs** also get four cannons. By default the lone player owns all four: the
  second cannon is no longer an automatic Sentry and all cannons follow the player's
  chosen type (turn this off with `SoloPlayerOwnsAllCannons = false`).

## Install

You need BepInEx 6 (IL2CPP) first, then the plugin.

1. **Install BepInEx.** Download **BepInEx 6.0.0-pre.2**, the file
   `BepInEx-Unity.IL2CPP-win-x64-6.0.0-pre.2.zip`, from the
   [BepInEx releases](https://github.com/BepInEx/BepInEx/releases/tag/v6.0.0-pre.2) and
   extract **everything** into the game folder, next to `ShipOfFools.exe`
   (in Steam: right-click Ship of Fools, *Manage*, *Browse local files*).
   You should now see `winhttp.dll` and a `BepInEx` folder beside the game.
   Newer [bleeding-edge builds](https://builds.bepinex.dev/projects/bepinex_be) also
   work (`be.789` was used for the full testing), but you do not need the latest one.
   **Do not use `6.0.0-pre.1` or BepInEx 5:** they cannot load this plugin.
2. **Linux / Steam Deck (Proton) only, if BepInEx does not load.** Open the game's
   *Properties*, *Launch options*, and set:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command%
   ```
3. **Run the game once** and close it. BepInEx generates its files (this takes a minute
   the first time).
4. **Install the plugin.** Download `MoreCannons.dll` from the
   [Releases](../../releases) page and put it in
   `BepInEx/plugins/MoreCannons/` (create the folder if needed).
5. Start the game and play with two or more players, or solo.

To uninstall, delete `BepInEx/plugins/MoreCannons/`. To disable it without removing it,
set `ExtraCannons = 0` in the config.

## Configuration

`BepInEx/config/dev.thales3006.shipoffools.morecannons.cfg` is created on first launch.

| Option | Default | Meaning |
|---|---|---|
| `ExtraCannons` | `2` | Extra cannons to add, `0`–`2`. `0` is vanilla. |
| `SoloPlayerOwnsAllCannons` | `true` | In solo runs, make the second/fourth cannon follow player 1's type instead of being a Sentry. |

## Compatibility and limits

- Tested in local solo and two-player co-op. Online play is **untested**: every player
  should run the same version and settings, and only the host creates the cannons.
- The plugin does not patch `GameAssembly.dll`, so it can be used alongside mods that
  do, such as the community
  [3 Player Mod](https://github.com/centech/Ship-of-Fools-3-Player-Mod), as long as they
  do not hook the same functions. This plugin only hooks `CannonManager.SelectCannon`.
- Player types are shared per player slot, so the extra cannons cannot yet be set
  individually.

## Build

Requires the .NET SDK (it targets `net6.0`) and a game folder where BepInEx has
generated its interop assemblies.

```sh
dotnet build -c Release -p:GameDir="/path/to/Ship of Fools"
```

The result is copied to `BepInEx/plugins/MoreCannons/` automatically. To avoid passing
the path each time, create a `GameDir.props` file at the repo root (it is git-ignored):

```xml
<Project>
  <PropertyGroup>
    <GameDir>/path/to/Ship of Fools</GameDir>
  </PropertyGroup>
</Project>
```

You can also set the `SOF_GAME_DIR` environment variable. Pass `-p:NoDeploy=true` to
build without copying into the game folder.

## License

[MIT](LICENSE).

## Disclaimer

Unofficial mod, not affiliated with the game's developers or publisher.
