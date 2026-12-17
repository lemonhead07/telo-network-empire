---
id: 2026-12-17T13-52-33Z-idea-pre-playtest-front-door-esc-handset-03ba
time: 2026-12-17T13:52:33Z
kind: idea
title: Pre-playtest Front Door & Esc Handset pass: Difficulty Modes (Easy/Standard/Hard/Sandbox), Era/Age Selector & God Mode Assist (FRONT1)
author: antigravity
branch: weekly_limit_warning
lane: gameplay
---

Owner prompt (2026-12-17):
"whats next before gameplay test? can you do a pass of the esc page and opening scene and can we have an age selector and god mode so i can complete tasks quickly without fully completing everying, like an eazy mode, think about how we could add difficulty to this? ooooooooo sounds fun"

Design commentary & trade-offs:
- Every Early Access launch item plus GEAR1, WORLD-PACK1-2, LIVE1, PROG1, IW4, and CONTRACTS is shipped — the highest-value pre-playtest polish before P5 (Owner Playtest) is making the Opening Title Letter and Esc Pause Handset welcoming, informative, and effortless to playtest across any era.
- Difficulty design: 4 distinct modes (Easy / Cosy, Standard 1983, Hard / Real Trade, Sandbox / God Mode) that tune real gameplay levers (hold-to-work speed, payout & monthly bill multipliers, starting cash, sleep debt impact, van fuel drain, steady-hand window, and fault pressure) while keeping Standard 100% identical to existing balance so ScriptPlayerTests and Act 6 economy caps stay completely untouched.
- Age / Era Selector (Acts 0-6): lets the owner jump straight into 1983 (Act 0), 1985 (Act 1), 1988 (Act 2), 1993 (Act 3), 1999 (Act 4), 2003 The Core DC (Act 5), or 2005 Mobile Masts (Act 6) directly from the Title Letter OR from the Esc Pause Handset using the existing StartFrom world-setup logic (prior projects built, decade AGE1 models synced, cash & modems ready).
- God Mode / Playtest Assist: available right inside Esc -> Difficulty & God Mode (even in non-debug playtest builds!): toggle Instant Work (0.15s quick-tap holds + ignore shop hours & kit checks), Quick-Complete Current Stage (GodNextStage), +$2,000 Cash & +25 Archive, Fix All Faults / Refill Fuel, and Era Jump.
- Trade-off to guard: keep TitleShots (--shots=title) 100% compatible by preserving Continue / New game / Load / Settings on TitleHome and Resume / Save / Load / Settings on PauseHome at slots 1..4, placing the new Era/Difficulty & God Mode pages right below Settings (slot 5) and staying 100% D51/INWORLD OK.

Chosen build order (FRONT1):
1. Pure C# sim (src/Telo.Sim/Town/DifficultyRules.cs, GameState v53 Difficulty + GodAssist, SaveCodec migration, Simulation.MonthBills & payout/fault hooks, DifficultyTests.cs).
2. GameRoot & FrontDoor pass: warm opening TitleLamp, upgraded Title Letter + Era & Difficulty setup page, richer Esc Pause Handset (shows chapter, guidance, difficulty badge) + Difficulty & God Mode toolkit page, Hold() / Fuel / KitEverywhere / IgnoreHours integration.
3. Verify with tools/check.sh (all sim tests + --smoke + docs), tools/inworld-check.sh, and --shots=title (visually inspect -title and -pause screenshots!).
