# Neon Tactical — Cyberpunk HUD & Menu Kit (v1.1)

Cyberpunk HUD parts, menu controls and a playable menu flow for Unity (uGUI), plus PNG/SVG art for any engine.

## Quick start (Unity 2022.3 LTS – Unity 6)

1. Import `NeonTactical_v1.0.unitypackage`.
2. Open **Assets/NeonTactical/Demo/NT_Demo.unity** and press **Play**:
   - Main menu → **Continue** → loading screen → gameplay HUD.
   - **Esc** / gamepad **Start** (or **P**) pauses. From pause: Settings, Restart checkpoint, Quit to menu (with a confirm dialog).
   - While playing: **K** = game over, **L** = mission complete (demo hotkeys, turn off on *NT Menu Controller*).
   - Mouse, keyboard (arrows / Enter / Esc / Q E / R) and gamepad all work.
3. Open **NT_PlatformerDemo.unity** for the side-scroller HUD (two layouts, hearts or segment bar) with its own demo buttons.
4. Open **NT_IconGallery.unity** to browse all 221 icons in colour and mono.

Full guide: `Documentation/NeonTactical_Guide.pdf`.

To add the kit to your own scene: **Tools → Neon Tactical → Build Menu Demo** (HUD + menus, saved as prefabs), **Build Demo HUD** for the FPS HUD alone, or **Build Platformer HUD (Corners / Bar)** for the side-scroller HUD. **Create Demo Scene** / **Create Icon Gallery Scene** rebuild the demo scenes.

## Menu controls

| Component | What it does |
|---|---|
| `NTButton` | Button with the kit's focus visuals. Styles: MenuItem, Primary, Secondary, Danger, Ghost. Hover moves focus, so there is only ever one highlight. |
| `NTOption` | A settings row: **Switch**, **Slider**, **Selector** (‹ value ›) or **Segmented**. Up/down moves between rows, left/right changes the value, **R** / North button resets to default. Mouse can click, drag and pick segments. |
| `NTTabBar` | Tabs with pages. **Q / E** or the shoulder buttons switch tabs; tabs are clickable. |
| `NTScreen` | A menu screen or modal with a fade + slide (unscaled time, works while paused). |
| `NTMenuController` | Screen stack, pause (timeScale 0), back handling, loading → play, results / game over, confirm dialogs. Every flow method takes no arguments so it can be wired from a button's OnClick. |
| `NTSettings` | Loads, applies and saves every option (`PlayerPrefs`, key `nt.<key>`). |
| `NTLoading` | Progress bar, status lines and rotating tips. Call `SetProgress` / `Complete` from your own scene loading. |
| `NTConfirmDialog`, `NTInfoPanel`, `NTClick` | Yes/no modal; description panel for the focused option; mouse-only click target. |

### Settings that really apply

`window_mode`, `vsync`, `quality` (mapped onto your project's quality levels), `frame_limit` (max = uncapped), `fov` (Camera.main), `master` (AudioListener.volume), `colorblind` (swaps to `NT_Deutan` / `NT_Protan` / `NT_Tritan`), `hud_scale`, `reduce_motion`.
Window, v-sync, quality and frame cap only apply in builds unless you tick *Apply Display Settings In Editor*, so testing never changes your editor settings.
Every other key (music, sfx, subtitles, aim assist…) is saved and broadcast: read it with `NTSettings.Get("music")` or listen to `NTOption.AnyChanged`.

**Reduce motion** stops menu slides, pulses and decorative spins everywhere in the kit (`NTMotion.Reduced`).

### Using it in your game

- Replace `NTMenuController.EnterGame` / `QuitToMenu` with your own scene loading, or listen to `NTMenuController.StateChanged`.
- Add a row: duplicate a row under `Screen_Settings/Page_*`, give it a new **key**, title and description.
- Add a screen: add a full-screen object with `CanvasGroup` + `NTScreen`, then call `controller.Push(screen)`.

## HUD parts

- **Health bar** — `NTHealthBar.Damage(x)`, `Heal(x)`, `SetShield(x)`. Chip drains after a delay; below 25 % it turns critical.
- **Ammo** — `NTAmmoCounter.Fire()`, `Reload()`. Low and empty states, reload ring, reload prompt.
- **Ability slot** — `NTCooldownSlot.Trigger()`: radial cooldown, countdown, ready pulse.
- **Minimap** — tiled grid, radar sweep (`NTSpin`), pulsing blips (`NTPulse`).
- **Numbers** — `NTNumber.Ghost(value, digits, colour)`: fixed-width readouts with faded leading zeros.
- **Theming** — `NTThemeProvider` on a canvas + `NTThemeTarget` on any Image/Text (roles: Accent, Danger, Warn, Positive, Rare, Text, Muted, Surface). Themes: `NT_Cyan`, `NT_Amber`, `NT_Synthwave` and three colour-blind variants. Make your own via **Create → Neon Tactical → Theme**.

## Platformer HUD (new in 1.1)

A second HUD for 2D action-platformers, in the same style. Two layouts share every part — pick the prefab you like:

| Prefab | Layout |
|---|---|
| `NT_PlatformerHUD_Corners` | Vitals + abilities bottom-left, weapon bottom-right, sector/timer top-left, score/combo/collectibles top-right, boss bar top-centre |
| `NT_PlatformerHUD_Bar` | Everything player-related in one bottom strip; only score, timer and boss bar at the top — keeps the play field clear |

`NTPlatformerHUD` on the root is the one script you talk to: `Damage(x)`, `Heal(x)`, `SetShield(x)`, `Dash()`, `UseEnergy(x)`, `Ability(i)`, `Hit(points)` (bumps the combo and scores by tier), `AddScore`, `Collect`, `AddCredits`, `Checkpoint(name, i, n)`, `EnterArea(sector, name)`, `SetWeapon(name, icon, slot)`, `SetWeaponCharge(pct)`, `SetWeaponCount(n)`, `ResetTimer()`. Tick **Use Hearts** to swap the segment bar for a row of hearts (half units, lives counter); both show the same value.

| Part | What it does |
|---|---|
| `NTSegmentBar` | Discrete health segments; colour steps text → warn → danger, lost segments flash, optional shield bar and critical vignette |
| `NTHearts` | Lives-style hearts with half units and an `x3` lives readout |
| `NTCharges` | Dash / jump charges: pips plus a recharge bar for the next charge; `Use()`, `Refill()`, `paused` |
| `NTCombo` | Multiplier with a drop timer; tiers recolour it (text → warn → rare) and change the label (COMBO → OVERDRIVE) |
| `NTCounter` | Score, currency or `n/m` collectibles; rolls towards the value, punches, floats a `+n`; optional pip row |
| `NTBossBar` | Phases (bar refills per phase, pips count down), damage chip, shake; `Show(name, phases)`, `Damage(x)`, `Hide()` |
| `NTToastQueue` | One toast, many messages: `Checkpoint()`, `Objective()`, `Unlocked()`, `Warning()` each with its own colour |
| `NTAreaBanner` | "SECTOR 03 / NEON DISTRICT" slide-in title on area entry |

Everything is themed through the same `NTThemeProvider`, so all six themes work on the platformer HUD unchanged.

## What's inside

| Folder | Contents |
|---|---|
| `Sprites/UI` | 37 UI sprites at @2x (200 px per unit) with 9-slice borders set, incl. menu backdrop |
| `Sprites/Icons/Color` | 221 icons, white + accent detail |
| `Sprites/Icons/Mono` | The same 221 icons in pure white, tint to any colour |
| `Scripts/Runtime` | HUD parts, menu controls, menu flow, settings, theming |
| `Scripts/Editor` | Builders (demo scene, icon gallery, menus, HUD, control prefabs), inspectors, capture tools |
| `Demo` | `NT_Demo` (playable), `NT_PlatformerDemo` and `NT_IconGallery` scenes |
| `Prefabs` | `NT_MenuDemo`, `NT_DemoHUD`, `NT_PlatformerHUD_Corners`, `NT_PlatformerHUD_Bar` and single controls in `Controls/` |
| `Documentation` | PDF guide |
| `Themes` | Six colour themes |
| `Fonts` | Chakra Petch + Martian Mono (SIL Open Font License, licences included) |

## Other engines

The store zip also has every sprite at @1x/@2x/@4x, the SVG masters and `slices_manifest.json` with each sprite's 9-slice border (left, bottom, right, top, in @1x pixels).

## Notes

- Input: works with the new Input System, the old Input Manager, or both.
- Rendering: Built-in, URP and HDRP (uGUI, Screen Space – Overlay; no shaders). Tested in 2022.3 LTS on Built-in and HDRP, Unity 6.3 on URP.
- All names in the demo are invented. Generated with the help of AI (Claude) from original designs; no third-party artwork is included.
