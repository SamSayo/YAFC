# YAFC — Yet Another Fantasy Console

YAFC is a small retro-inspired fantasy console and game runtime built with C# and .NET 8.

Games are written in Lua and run inside a lightweight virtual console with pixel graphics, a scrolling background layer, keyboard input, synthesized chiptune audio, XM tracker music, tile-based collision, persistent save memory and self-contained game cartridges.

The project is built around a simple idea: writing a small game should only require a Lua script and a few assets, without having to build a complete engine around it.

## Contents

- [Quick start](#quick-start)
- [Console specification](#console-specification)
- [Writing a game](#writing-a-game)
- [Lua API reference](#lua-api-reference)
- [Game cartridges](#game-cartridges)
- [Controls and runtime behavior](#controls-and-runtime-behavior)
- [Building and releases](#building-and-releases)
- [Dependencies](#dependencies)
- [Project layout](#project-layout)
- [Project status](#project-status)
- [License](#license)

## Quick start

Requirements:

- .NET 8 SDK
- A desktop platform supported by Raylib with OpenGL 3.3 or newer (the menu shader uses `#version 330`)

```bash
git clone https://github.com/SamSayo/YAFC
cd yafc
dotnet run --project YAFC                    # open the cartridge menu
dotnet run --project YAFC path/to/game.yafc  # run a cartridge directly
dotnet run --project YAFC path/to/game_dir   # run a cartridge from a folder
```

A minimal cartridge is a folder (or a ZIP renamed to `.yafc`) with two files:

```text
mygame/
├── main.lua
└── spritesheet.png
```

## Console specification

| Property            | Value                                                                           |
| ------------------- | ------------------------------------------------------------------------------- |
| Screen              | `256×192` logical pixels, integer scaling, nearest-neighbor filtering           |
| Window              | `850×600` by default, resizable, `F` toggles fullscreen                         |
| Sprite size         | `16×16` (default) or `8×8`, chosen per cartridge with `tile_size` in `meta.json`|
| Palette             | Fixed 56-color palette applied to the spritesheet                               |
| Update rate         | Fixed 60 Hz logic step (`deltaTime` is always `1/60`)                           |
| Background layer    | `32×16` tile map with wrap-around scrolling, per-tile flip flags                |
| Input               | 8 virtual buttons                                                               |
| Synth audio         | 44100 Hz, 16-bit mono, 4 channels (2 pulse, 1 triangle, 1 noise)                |
| Tracker music       | XM modules streamed through Raylib                                              |
| Save memory         | Up to 64 KiB per cartridge, stored in a `.sav` file                             |
| Scripting           | Lua 5.2-style via MoonSharp, soft-sandboxed                                     |
| Cartridge limits    | 2.5 MiB (`2 621 440` bytes), up to 512 files                                    |

### Graphics

The final image is rendered to a `256×192` texture and scaled to the window by the largest integer factor that fits, so pixels stay sharp while the window can be resized freely.

Sprites come from a single PNG spritesheet and are addressed by index, left to right and top to bottom, as `tile_size × tile_size` cells. The spritesheet must be at least `8×8` pixels.

When a cartridge is loaded, every non-transparent pixel of the spritesheet is converted to the closest color of the built-in 56-color palette (alpha is preserved). Fully transparent pixels are left untouched. Note that `cls` and `print_text` take arbitrary RGB values and are not limited to the palette.

The palette consists of a 16-color base (black, grays, white and the saturated primaries/secondaries) followed by five groups of 8 colors: slate and neutral tones, browns and skin tones, yellows and greens, blues and cyans, and purples and pinks.

### Background layer

Besides immediate-mode `spr`/`tile` drawing, YAFC has a dedicated background tile map:

- `32×16` cells; each cell stores a sprite index and flip flags
- cell coordinates wrap around, so the map is `32 * tile_size` by `16 * tile_size` pixels (`512×256` with 16×16 tiles, `256×128` with 8×8 tiles)
- scrolling is in pixels and wraps in both directions
- `bg_draw(y0, y1)` draws only a horizontal band of the screen, which makes split-screen and per-band scrolling effects possible (change `bg_scroll`, then draw the next band)

The background is cleared when a cartridge is loaded and is **not** drawn automatically: call `bg_draw()` from `draw()`.

### Input

Eight virtual buttons are available:

|  ID | Key         |
| --: | ----------- |
| `0` | Left        |
| `1` | Right       |
| `2` | Up          |
| `3` | Down        |
| `4` | Z           |
| `5` | X           |
| `6` | Enter       |
| `7` | Right Shift |

`btn(id)` is `true` while a button is held. `btnp(id)` is `true` for exactly one logic step after the button was pressed; presses between steps are queued, so a quick tap is never lost.

### Audio

YAFC has two independent audio paths:

**Synthesizer.** A software synthesizer mixes four channels into a single 16-bit mono stream at `44100 Hz`:

| Channel | Type     | Default duty |
| ------: | -------- | -----------: |
| `1`     | Pulse    | `0.5`        |
| `2`     | Pulse    | `0.25`       |
| `3`     | Triangle | —            |
| `4`     | Noise    | —            |

A channel keeps playing its last frequency and volume until `sound` is called again; set the volume to `0` to silence it. Frequency is clamped to `0–22050` Hz, volume and duty to `0–1`.

**Tracker music.** `.xm` modules (for example from MilkyTracker) can be loaded from the cartridge and played through the `music` API. Music plays independently of the synthesizer, so both can be used at the same time.

### Tile collision

YAFC includes a small collision system for simple 2D games.

- Solid tiles are stored in a sparse, chunked map that is independent of the background layer.
- `move_and_slide` performs axis-separated rectangle-vs-tile checks, X first, then Y.
- The tile size used for collision is the cartridge's `tile_size`.

YAFC does not provide a complete character controller or physics simulation. Gravity, acceleration, jumping and other movement logic are implemented in Lua.

## Writing a game

A game is built around three entry points:

```lua
function init()
    -- Called once when the game starts.
end

function update()
    -- Called once per fixed 60 Hz logic step.
end

function draw()
    -- Called once per rendered frame.
end
```

All three are optional. `deltaTime` is a global that always contains the fixed step length (`1/60` s). If the window is slow, `update()` may be called up to 5 times per frame to catch up (extra time is dropped after that), while `draw()` is called once per frame.

Minimal example:

```lua
local playerX = 120
local playerY = 88

function update()
    local speed = 60

    if btn(0) then playerX = playerX - speed * deltaTime end
    if btn(1) then playerX = playerX + speed * deltaTime end
    if btn(2) then playerY = playerY - speed * deltaTime end
    if btn(3) then playerY = playerY + speed * deltaTime end
end

function draw()
    cls(0, 0, 0)
    spr(0, playerX, playerY)
end
```

### Error handling convention

Functions that can fail for ordinary reasons (missing file, bad save range, unknown music id, wrong sound channel) do not raise an error. They return `nil, message`:

```lua
local data, err = fs.read("/levels/1.txt")
if not data then
    -- err contains the reason, e.g. "file not found"
end
```

Wrong argument types or out-of-range values (for example a negative sprite index) raise a Lua error. Any uncaught Lua error stops the cartridge, returns to the menu and shows the message in red.

### Modules

```lua
local util = require("lib.util")   -- loads /lib/util.lua from the cartridge
```

Module names may contain letters, digits, underscores and dots (`a.b.c` maps to `/a/b/c.lua`). Modules are cached after the first load, circular requires are detected, and a module that returns `nil` is stored as `true`.

## Lua API reference

Unless noted otherwise, sprite indices and tile coordinates must be non-negative integers.

### Graphics

| Function                                | Description                                                                                          |
| --------------------------------------- | ---------------------------------------------------------------------------------------------------- |
| `spr(id, x, y [, scale [, flipX [, flipY]]])` | Draw sprite `id` at pixel position `x, y` (floored). `scale` defaults to `1`.                  |
| `tile(id, tileX, tileY)`                | Draw sprite `id` at tile coordinates (`tileX * tile_size`, `tileY * tile_size`).                     |
| `cls(r, g, b)`                          | Clear the screen with an RGB color (`0–255`, integers).                                              |
| `print_text(text, x, y, size, r, g, b)` | Draw text with Raylib's default font. `x`, `y` and `size` are non-negative integers.                 |

### Background layer

| Function                    | Description                                                                                                  |
| --------------------------- | ------------------------------------------------------------------------------------------------------------ |
| `bg_set(tx, ty [, id [, flags]])` | Set a cell of the `32×16` map. Omitting `id` or passing a negative `id` clears the cell. `flags`: `1` = flip X, `2` = flip Y (combine with `3`). |
| `bg_clear()`                | Clear all cells (scroll position is kept).                                                                   |
| `bg_scroll(x, y)`           | Set the scroll offset in pixels. Wraps in both directions.                                                   |
| `bg_draw([y0 [, y1]])`      | Draw the background for screen rows `y0` to `y1 - 1` (defaults: the whole screen).                           |

### Input

| Function    | Description                                                        |
| ----------- | ------------------------------------------------------------------ |
| `btn(id)`   | `true` while button `id` is held.                                  |
| `btnp(id)`  | `true` on the logic step in which button `id` was newly pressed.   |

### Synthesizer

| Function                            | Description                                                                 |
| ----------------------------------- | --------------------------------------------------------------------------- |
| `sound(channel, freq, volume [, duty])` | Set a synthesizer channel (`1–4`). Returns `nil, message` for a wrong channel. |

```lua
sound(1, 440, 0.5, 0.5)   -- A4 on pulse channel 1
sound(1, 0, 0)            -- silence it
```

### Tracker music

All functions take the track id returned by `music.load`. Unknown ids return `nil, message`.

| Function                    | Description                                                              |
| --------------------------- | ------------------------------------------------------------------------ |
| `music.load(path)`          | Load an `.xm` file from the cartridge. Returns a track id.               |
| `music.unload(id)`          | Free a track.                                                            |
| `music.play(id)`            | Start playback from the beginning.                                       |
| `music.stop(id)`            | Stop playback.                                                           |
| `music.pause(id)` / `music.resume(id)` | Pause and resume a playing track.                             |
| `music.volume(id [, v])`    | Get the volume, or set it (`0.0–1.0`) when `v` is given.                 |
| `music.loop(id [, flag])`   | Get the looping flag, or set it when `flag` is given.                    |
| `music.playing(id)`         | `true` if the track is playing and not paused.                           |
| `music.paused(id)`          | `true` if the track is paused.                                           |

```lua
local bgm

function init()
    bgm = music.load("/music/theme.xm")
    music.loop(bgm, true)
    music.play(bgm)
end
```

### Physics

| Function                                       | Description                                                                   |
| ---------------------------------------------- | ----------------------------------------------------------------------------- |
| `set_tile_solid(tileX, tileY, solid)`          | Mark a tile as solid or empty.                                                |
| `get_tile_solid(tileX, tileY)`                 | Return whether a tile is solid.                                               |
| `solid_rect(tileX, tileY, w, h [, solid])`     | Fill a rectangle of tiles (`solid` defaults to `true`). Area is limited to `1 048 576` tiles. |
| `clear_solids()`                               | Remove every solid tile.                                                      |
| `move_and_slide(x, y, w, h, vx, vy)`           | Move a rectangle by `vx, vy` pixels and resolve collisions.                   |

`vx` and `vy` are the displacement for this call, in pixels; multiply by `deltaTime` yourself if you work with speeds. The call returns a result object:

```lua
local r = move_and_slide(x, y, 12, 14, vx, vy)
x, y = r.FinalX, r.FinalY

r.HitWallLeft    -- blocked while moving left
r.HitWallRight   -- blocked while moving right
r.IsGrounded     -- blocked while moving down
r.HitCeiling     -- blocked while moving up
```

The collision map holds at most 4096 chunks (each `16×16` tiles); exceeding that raises an error.

### Cartridge file system

The cartridge is exposed as a read-only file system rooted at `/`.

| Function              | Description                                                                                          |
| --------------------- | ---------------------------------------------------------------------------------------------------- |
| `fs.read(path [, "b"])` | Read a file as UTF-8 text (BOM stripped). With `"b"` the raw bytes are returned as a Lua string.   |
| `fs.exists(path)`     | `true` if a file exists at `path`.                                                                   |
| `fs.list(dir)`        | Sorted table of entry names in a directory; directories end with `/`.                                |
| `fs.json(path)`       | Read and parse a JSON file into Lua values. Comments and trailing commas are allowed, depth ≤ 32.    |

Paths are limited to 255 characters and 16 levels. Backslashes, `:`, `.` and `..` segments are rejected. Hidden files and folders (names starting with `.`) are not included in the cartridge snapshot.

### Save memory

Available when `meta.json` defines an `id` and a `save_size` greater than zero.

| Function                     | Description                                                              |
| ---------------------------- | ------------------------------------------------------------------------ |
| `save.size()`                | Size of the save memory in bytes (`0` if the cartridge has none).        |
| `save.read(offset, length)`  | Read bytes as a Lua string. Returns `nil, message` if out of range.      |
| `save.write(offset, data)`   | Write a string of byte values (`0–255`). Returns `true` or `nil, message`.|

Save data is written to `saves/<id>.sav` next to the executable. It is flushed every 5 seconds when modified, and again when the cartridge exits.

### Editor support

`YAFC/library/api.lua` contains [Lua Language Server](https://github.com/LuaLS/lua-language-server) annotations for part of the API, which can be used for autocompletion while writing cartridges.

## Game cartridges

A cartridge is either a folder or a `.yafc` file, which is a regular ZIP archive with the same layout. Any path that does not end in `.yafc` is treated as a folder.

```text
game.yafc
├── main.lua          (required)
├── spritesheet.png   (required)
├── meta.json         (optional)
└── ...               (any other scripts, levels, music, data)
```

### `main.lua`

The entry script executed by the runtime. Other files in the cartridge can be loaded with `require`, `fs.read` and `fs.json`.

### `spritesheet.png`

The sprite sheet, split into `tile_size × tile_size` cells. See [Graphics](#graphics) for the palette conversion.

### `meta.json`

Describes the cartridge. All fields are optional; the file may contain comments and trailing commas.

```json
{
  "id": "my.game",
  "name": "My Game",
  "description": "A tiny example.",
  "version": "1.0.0",
  "save_size": 1024,
  "tile_size": 16
}
```

| Field         | Description                                                                                             |
| ------------- | ------------------------------------------------------------------------------------------------------- |
| `id`          | Unique id, `a–z`, `0–9` and `.`, `_`, `-` separators, up to 64 characters. Names reserved by Windows (`con`, `nul`, `com1`…) are rejected. Required for save memory. |
| `name`        | Display name, shown in the window title.                                                                |
| `description` | Free-form description.                                                                                  |
| `version`     | Version string.                                                                                         |
| `save_size`   | Save memory size in bytes, `0` to `65536`. Default `0` (no saves).                                      |
| `tile_size`   | Sprite and tile size in pixels: `8` or `16`. Default `16`.                                              |

If `meta.json` is missing, defaults are used (`tile_size = 16`, no save memory). An invalid file produces an error message in the menu.

### Limits

| Limit                               | Value                          |
| ----------------------------------- | ------------------------------ |
| Cartridge file size when picked in the menu | `2 621 440` bytes (2.5 MiB) |
| Total unpacked size                 | `2 621 440` bytes              |
| Number of files                     | 512                            |
| Path length / depth                 | 255 characters / 16 levels     |
| Save memory                         | 64 KiB                         |

The cartridge is copied into memory when it is opened, so changes to the files on disk have no effect on a running game.

## Controls and runtime behavior

| Key              | Action                                               |
| ---------------- | ---------------------------------------------------- |
| `Esc` (in menu)  | Quit YAFC                                            |
| `Esc` (in game)  | Return to the menu                                   |
| `F` (in game)    | Toggle fullscreen                                    |
| `Space`, `Enter` or left click (on the logo) | Skip the startup logo    |

The runtime is a small state machine with three screens:

1. **Menu** — an animated noise background and a **Load GameCart** button that opens a native file dialog. Errors from loading or running a cartridge are shown here.
2. **Logo** — a short startup screen shown while the cartridge is opened and validated.
3. **Run** — the game itself.

When a cartridge is started, YAFC:

1. Opens the cartridge and takes an in-memory snapshot of its files.
2. Reads `main.lua`, `spritesheet.png` and `meta.json`.
3. Applies the tile size and converts the spritesheet to the fixed palette.
4. Creates a sandboxed MoonSharp Lua state and registers the console API.
5. Runs `main.lua`, then calls `init()` if it is defined.
6. Runs the main loop: input polling, up to 5 fixed `1/60 s` calls to `update()` per frame, audio update, then `draw()` into the `256×192` framebuffer, which is scaled to the window.

When the game exits, pending save data is written and graphics resources are released.

## Building and releases

```bash
dotnet restore YAFC.slnx
dotnet build YAFC.slnx -c Release
```

The GitHub Actions workflow (`.github/workflows/ci_release.yml`) builds on Ubuntu and Windows for pushes and pull requests to `master`. Pushing a tag that starts with `v` (for example `v0.2.0`) publishes self-contained builds for `win-x64` (`.zip`) and `linux-x64` (`.tar.gz`) and creates a GitHub Release with generated notes and `SHA256SUMS.txt`. Tags that contain a `-` are published as draft pre-releases.

## Dependencies

- [Raylib-cs](https://github.com/ChrisDill/Raylib-cs) — graphics, windowing and audio
- [MoonSharp](https://www.moonsharp.org/) — Lua scripting
- [rlImGui-cs](https://github.com/NotNotTech/rlImGui-cs) — the cartridge selection interface
- [NativeFileDialogSharp](https://github.com/mohamadfouladgar/NativeFileDialogSharp) — native file dialogs
- [Zio](https://github.com/xoofx/Zio) — a unified file system abstraction for cartridge folders and archives

## Project layout

```text
YAFC/
├── ConsoleRuntime.cs   state machine: menu, logo, game loop
├── Audio/              synthesizer and XM tracker playback
├── GameCarts/          cartridge loading, virtual file system, metadata, save RAM
├── Input/              virtual buttons
├── LuaApi/             Lua bindings (cart, graphics, background, input, music, physics, synth)
├── Physics/            tile collision and move_and_slide
├── Video/              sprite sheet, palette, background tile map
├── library/            Lua Language Server annotations
└── resources/          shaders
```

## Project status

YAFC is a compact experimental runtime rather than a complete game development suite.

The current codebase covers the virtual console itself:

- Lua execution with a fixed 60 Hz update step
- pixel graphics with a fixed 56-color palette and 8×8 or 16×16 sprites
- a wrapping, scrollable background layer
- keyboard input
- synthesized chiptune audio and XM music
- basic tile collision
- cartridge loading from folders and `.yafc` archives, with metadata and save memory

There is no dedicated visual editor, level editor, asset pipeline or full-featured debugger in the repository, and the repository does not contain automated tests yet.

The public API is deliberately small and may change as the console specification develops.

## License

YAFC is distributed under the MIT License. See [LICENSE.txt](LICENSE.txt) for the full license text.
