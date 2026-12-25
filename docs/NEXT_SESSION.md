# Next Session — start here

*Left off: 2026-12-25, after **PT2 (playtest notes)**: F8 marks a moment with a picture, and acts/days/slow patches are logged to `TELO/playtest/<date_time>/notes.md` for the owner's P5 playtest (D82 provisional: on by default until early access). Before that, **FULL5** on top of **FULL2–FULL4** (all 9 Acts 0–8 complete, saves v63). Game is v0.1.0.*

## Start here

1. Pick **one** role skill from `.agents/skills/` (`main-game`, `art-models`, `media-launch`, or `design-plan`) so you only load the context you need (`CLAUDE.md`).
2. Read the **Git message board** (`tools/board.sh read`, auto-injected in Antigravity and via `tools/branches.sh start <lane>`; `docs/WORKFLOW.md`) and claim your task (`tools/board.sh claim`) before editing code.
3. Check `docs/BUILD_PLAN.md` and jump to only the relevant lines of `docs/SYSTEMS.md` via its Quick Jump Index before modifying any system.
4. Run `tools/check.sh quick` after each edit (~15 s, fails on warnings). Finish via `docs/WORKFLOW.md` §3 (`tools/branches.sh finish <lane>` + `tools/done.sh <ITEM> <lane>`).

## Where things stand

**Launch schedule (D77 / D81 Option A):** Full Game visuals (`FULL1`) + Acts 6–8 (`FULL2`–`FULL4`) + automated/press/demo/clips (`FULL5`) are DONE; next is the owner's real-PC playtest (`P5`) & fix pass ahead of **June Next Fest (14–21 Jun 2027)**, features freeze **1 Jun 2027**, and Early Access launch **Thu 15 Jul 2027** (`docs/LAUNCH.md`).

**Geometry lane (`feature/geometry`) — Launch Path (G0–G10) + World Packs + RICH1–6 + FULL1 DONE:**
- `FULL1` finished on `feature/geometry` (final 9 keepsakes → `FALLBACKS 0`, town beauty pass, 6 Act 6–8 props incl. `site.auction-board`, `tool.rf-meter`, `site.solar-dc`, `site.edge-cdn`, `site.sensor-mast`, `site.exchange-zero` with `wp-*` anchors). Ready for owner PR merge `feature/geometry → master`.

**Gameplay lane (`feature/gameplay`) — ALL 9 ACTS (0–8, 1983–2035) + FULL5 DEV/MEDIA COMPLETE; Owner `P5` Playtest Next:**
- **Acts 0–5 Core + RICH1–6:** Timesheet clock, hands-on verbs & work points, 1–5★ job sheets, indoor repairs, 17/17 strange jobs, two-sided & steel frame cutover, 99-item Calendar, zero floating marks (`INWORLD OK`), growing plots & crews, 42U/12U racks & pin board, Migration Night & Big Switch, Erlang-B, records audit, `GEAR1`, `WORLD-PACK1–2`, `LIVE1`–`FRONT1`, `RICH1–RICH6`.
- **Acts 6–8 Complete (`FULL2`–`FULL4`, saves v61–v63, 264/264 tests):** Act 6 Mobile Revolution (mast aiming, RF hunts, live Spectrum Auction, roaming); Act 7 Platform (Solar DC, Edge CDN, 100G ring, Halden 42U NOC Alarm Storm, Privacy/Regulator, NezTel fork); Act 8 Intelligent Infrastructure & Finale (Port 5G, Sensor Mesh, Solar-Storm Safe Mode + Orbital shield, 2034 Blackout manual craft crisis, Exchange 0 reveal, 2-page Epilogue Dossier, Open Sandbox & Era Jump Acts 0–8).
- **Demo, Press & Clips (`FULL5` dev/media pass):** Act 0 `--demo` cut & card copy verified (`--demo --autoplay --autoplay-until=demo` 0 assists, `--demo --shots=demo`, `--shots=title`), refreshed `docs/marketing/press/` (10 shots + 7 capsules + 4K hero), and 6/6 dream clips recorded (outside git, D55).
- **PT2 playtest notes (2026-12-25):** F8 in game = a numbered mark + picture in `TELO/playtest/<date_time>/notes.md`; acts and days timed in real minutes; a summary on quitting. Esc → *Difficulty, Era Jump & God Mode* opens the folder.
- **Next:** Owner merges `feature/geometry` & `feature/gameplay` PRs into `master`, runs real-PC **P5 playtest** (pressing F8 at every snag, then sending the playtest folder) (Acts 0–2 + late-act Era Jumps: Medium/High lighting, audio mix, day length/pace, Windows build), and logs any polish/fix items for a focused post-playtest pass.

**Recent work (full history in `docs/archive/SESSION_LOG.md` & `docs/archive/BUILD_PLAN_DONE.md`):**
- **2026-12-25:** `WATCH1` (`--watch`: the bot with a caption of what/why, eased camera, `]`/`[` speed 1–4×; `tools/watch.sh`, release `Watch it play.bat`).
- **2026-12-25:** `WP1` (68 scenery placements → `game/content/world_props.json`, positions verified identical, `SCENERY OK`).
- **2026-12-25:** `PT2` (playtest notes: pure `PlaytestNotes` + `Playtest.cs`, F8 marks with pictures, act/day pace, slow patches, quit summary; `PLAYTEST OK` in `--smoke`; D82 provisional).
- **2026-12-23:** `FULL5` (dev/media pass: 3-seed `ScriptPlayerTests`, `--shots=title`, `--demo --autoplay --autoplay-until=demo` 0 assists / `HOLD BARS 0`, `DemoView.cs` & `CardView.cs` copy polish + `--demo --shots=demo`, `tools/press/make.sh` & `make_clip.sh` headless OpenGL3 fallback, refreshed `docs/marketing/press/` 10 shots + 7 capsules + `sheet.jpg`, remaining 4 dream clips recorded, `LAUNCH.md` & `POSTS.md` updated).
- **2026-12-23:** `FULL4` (Act 8 Complete — Intelligent Infrastructure, 2034 Blackout Finale & Exchange 0: `FinaleRules`, `OrbitRules` shield, `WorkRules` blackout drop/restore, v63 saves, `FinaleView`, 2-page `EpilogueDossier`, Era Jump Acts 0–8, `FinaleAct8Tests`, `--shots=finale`; 264/264 tests, `SMOKE OK`, `INWORLD OK`).
- **2026-12-23:** `FULL3` (Act 7 Complete — The Platform: `AlarmStormRules`, `PlatformRules`, v62 saves, Glasspan Solar DC / Town Edge CDN / 100G ring, `PlatformView`, `RackStation` NOC Alarm Storm, `PlatformAct7Tests`, `--shots=act7`; 259/259 tests).
- **2026-12-23:** `FULL2` (Act 6 Complete — Mobile Revolution: `SpectrumAuctionRules`, `MobileRules`, v61 saves, Act 6 economy rebalance, `MobileView`, `MobileAct6Tests`, `--shots=act6`; 254/254 tests).
- **2026-12-22–23:** `PLAN-FULL` / `D81-BRIEF`, `RICH6` (12 models, Guild certs, Fax courier, save overwrite confirm, SFX/Amb sliders; v60), `AGY1` (4 focused skills, slimmed docs).
- **2026-12-15–21:** `RICH1`–`RICH5`, `QU3`, `JUICE1`/`AUDIO2`, `WALL2`, `SB5`, `LIVE1`–`FRONT1`, `WORLD-PACK1–2`, `GEAR1`, Bonus Pack (`SB4`, `BH1`, `RC1`, `EA2d`, `DC9b`, `DC0`, `MK1`), `DC3–DC8`, `EA4`, `GROW1/CREW1`, `SHOP1`, `AGE1`, `IW3`, `NET1` (saves v39–v59).

## Useful to know

- **Headless autoplay** (`godot --headless --path game -- --autoplay …`) runs ~10× faster than `xvfb-run` and prints `HOLD BARS 0` + `AUTOPLAY OK`. Use `--from=actN` to jump to later acts (`--autoplay-speed` was removed).
- **Asset imports:** after `tools/branches.sh start` pulls new `.glb`/textures, or after running Blender, always run `godot --headless --path game --import` before `--shot`.
- **Cloud/GPU note:** cloud containers use software rendering (Low vs Low only); Medium/High graphics and audio mix are judged on the owner's PC.
- **Open owner questions (10):** `docs/OWNER_QUESTIONS.md` (never wait on them). **Live coordination & ideas:** `agent-board` (`tools/board.sh read`). **PRs:** never push `master`; `tools/branches.sh finish <lane>` prints the owner's merge link.
