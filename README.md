# The Unseen Banner

**An accessibility mod for blind players of *Battle Brothers*.**

**Version 1.8**

*Battle Brothers* is a turn-based tactical RPG where you lead a medieval
mercenary company: hire and equip fighters, take contracts across an open world
map, and fight hex-grid battles where death is permanent.

Battle Brothers does not draw its interface as text a screen reader can read:
the whole game renders to a texture inside an embedded Chromium, with no
accessibility tree. The Unseen Banner adds a layer that reads the game's real
state and speaks it aloud through your screen reader (NVDA or a SAPI voice),
plus a set of keys to navigate the menus, the events and tactical combat
without a mouse.

It is the third mod in an accessibility series, after *Fear & Hunger 1* and
*Graveyard Keeper*, from which it inherits the speech and localization patterns.

---

## Language: English and Spanish

**This mod supports Battle Brothers in English, and ships a neutral Spanish
translation in `companion/lang/es.lang`.**

Everything the mod speaks is either text the game itself rendered — item names,
contract objectives, tooltips, combat log lines — or a short framing phrase of
its own. Both sides are English here: the mod is written, tested and verified
by ear against the game set to English.

**Spanish.** `companion/lang/es.lang` has every phrase of the mod in neutral
Spanish, following the glossary of the unofficial Battle Brothers Spanish
translation. The companion picks it by itself when the game's log shows that
translation pack loaded (`mod_battle_brothers_es`); `--lang <code>` and the
`UNSEEN_BANNER_LANG` environment variable override the choice, and English is
the fallback. The Spanish file is the contributor's to test and to keep working
across updates.

Running the game in any other language is not supported. The game's own text
would come through in that language while every framing word stays English, and
the readouts have only ever been verified in English, so nothing about that
mixture is guaranteed to work.

**Any other language is the responsibility of whoever wants it.** The pieces
are in place to make that possible without touching the code:

- The mod's own phrases live in `companion/L10n.cs`, with the English defaults
  compiled in. To translate them, create a plain-text file `lang/<code>.lang`
  next to the companion executable (for example `lang/es.lang`), with one
  `key = value` line per string. Missing keys fall back to English, so a partial
  translation is safe.
- The game's text is not the mod's to translate: it comes from whatever
  language Battle Brothers is set to.

Translations are neither maintained nor verified here. If you build one, it is
yours to test and to keep working across updates.

---

## Current status

Here is what is **already playable by ear** and what is **not yet**. Be realistic
before starting a serious campaign:

- ✅ **Main menu, options, load and save.** Navigable and narrated, both from
  the main menu and from the in-game pause menu. Confirmation dialogs — deleting
  a save, retiring the company — are read out with the game's own warning and
  focus Cancel first. In the main menu Escape dismisses just the dialog; in the
  pause menu Escape closes the whole menu, dialog included, because MSU claims
  that key there. The world-map pause menu starts on the current map seed;
  Enter copies it to the Windows clipboard. A campaign whose save contains no
  seed says so instead of silently skipping the row.
- ✅ **Text events** (the narrative part): title, body and options. Contracts
  and ambitions are offered through this same screen, so taking, tracking and
  turning them in works end to end.
- ✅ **Tactical combat.** The most complete part: tile cursor with terrain,
  height, enemy zone of control, fire, miasma or smoke on the hex and what a
  step there would cost in action points and fatigue, with the full tile
  tooltip on demand; occupants, corpses and ground items, skills with valid
  targets, hit chance and its reasons, who an area attack or a stray shot would
  reach, spoken combat log, brother status, turn order, enemy and ally cycling,
  character sheet, an inventory to equip, store, exchange or drop items with
  their action point cost, retreat dialogs, and a result screen where loot can
  be taken piece by piece and stash items given back to make room.
- ✅ **Before the battle**: the encounter report, the native engage/retreat
  actions and formation editing are keyboard-driven.
- ✅ **World map**: directional movement, arrivals, camping, the map explorer
  cursor with travel-to-tile, road, river and footprint reading, a summary of who
  has crossed the ground on screen and of the road segments on it, the nearby
  survey of settlements, locations, landmarks, contract objectives and visible
  parties, and a company readout covering day and time, brothers, crowns, wages,
  food and how long it lasts on the current ground, the active contract with its
  objectives, and the current ambition. Every march is measured before it is
  walked — length, road, rivers, the areas and towns it crosses, an estimated
  time, the nearest hostile beside it and whether the food outlasts it — and the
  same measurement can be asked of a trip without ordering it. The named regions
  can be listed with how much of each has been explored, and the towns around any
  place can be surveyed from that place instead of from the company.
  Settlements, locations and landmarks are announced the first time they come
  into sight, and enemy parties every time they do — and a hostile party already
  in sight says so again each time it closes the gap, so being run down is
  something you hear coming, and out of sight when it slips away. Every party
  says how many men it has, and who it is fighting if it is in a battle; battles
  fought between other parties are announced as well. `Ctrl+G` describes the
  terrain on screen, and the map's zoom is spoken. Day changes,
  speed changes, pauses and brothers ready to level up are announced as they
  happen, and the day the company settles its wages and rations says who went
  unpaid or hungry and what tomorrow will cost if nothing changes.
- ✅ **Settlements**: the town screen as a list of buildings, situations and
  contracts, plus accessible market, recruitment, tavern, temple, taxidermist,
  harbor, training hall and arena. Shops say how much room is left in the
  stash, and the company status can be checked without leaving them.
- ✅ **Company management**: the character screen — sheet, equipped items,
  backpack, stash, perks and formation — including both halves of a level up
  (attribute increases and perks), renaming, dismissing a brother, inventory and
  stash actions, and the game's own native details for backgrounds, statistics,
  skills, injuries, traits and items. The Retinue, the obituary and
  factions/relations are navigable lists.
- ✅ **End of campaign**: the victory/defeat screen is navigable.
- ✅ **Daily upkeep warnings**: food and wages are announced correctly when the
  company is in trouble; a well-supplied company remains quiet.
- ✅ **Company creation**: origin (each read in full, with its difficulty, while
  browsing), company name, banner, both difficulties, the late-game crisis, the
  seed and the remaining boxes, each explained with `V`. The banner is announced
  only by its number, having no name of its own to read.
- ✅ **Scenarios**: the nine prepared tactical battles are navigable from the
  menu cursor. Each row reads the battle's name and description; Play remains a
  separate entry after the scenarios, so reviewing one never starts it by accident.
- 🧪 **Tactical focus sonar**: focusing a visible ally or enemy plays a positional
  cue. Stereo pan grows by 10% per horizontal tile and pitch moves by three semitones
  per vertical tile relative to the active brother. Timbre identifies friend or
  foe, and rhythm identifies whether the unit acts in one, two, three, more than
  three turns, or has already acted. The hex has cues of its own — higher and
  lower ground, ground nobody can stand on, and a body lying on it — and the
  focused unit's morale sounds with them. Everything one hex reports is mixed
  into a single sound. `Ctrl+F1` opens a tutorial that plays each cue on its own,
  and chooses whether the cursor answers with sounds, speech, or both.
- 🧪 **World-map sonar**: settlements, camps and ruins, allied and hostile
  parties and battles each ping from where they lie, as far as the screen
  shows, with a switch and a cadence of their own in `Ctrl+F1` (see the world
  map section below).
- ⏭️ **Still to come**: priorities for a crowded map sonar, a beacon for the
  destination, and later key remapping. The map already gives direction and
  distance in words, and the fixed keys below cover the complete playable loop.

In short: a complete campaign is playable by ear from the main menu to the end
screen, and the practice battles provide a repeatable place to learn its tactical
combat. Since 1.0 the battlefield has gained a positional sonar and the world
map has gained a geography of its own — measured marches, named regions with their
fog of war, and the towns around any place. Rare, non-blocking verification gaps
are documented below, and so is what is still to come.

---

## Requirements

- **Battle Brothers** on **Steam**, **set to English** (the base game is not
  included). The Spanish translation loads over Rosetta with the game still in
  English.
- **Windows**.
- **A screen reader**: **NVDA** (recommended) or a system **SAPI** voice.
- Nothing else to install: the companion app is self-contained (no .NET runtime
  needed), and the **Tolk** speech engine and `nvdaControllerClient64.dll` ship
  with the mod.

---

## Installation

Download [TheUnseenBanner-1.8.0.zip](https://github.com/aefren/the-unseen-banner/releases/download/v1.8.0/TheUnseenBanner-1.8.0.zip)
for the installer, mod and companion.

**Upgrading from 1.7?** Close the game and the old companion, then follow
the steps below with `TheUnseenBanner-1.8.0.zip`. Run the new installer even
if you already have the mod. It tells the game where to find the companion
so you can launch directly from Steam. Your saved games are untouched.

1. Unzip this release anywhere you like — your Downloads folder is fine. Do not
   put it inside the game folder.
2. Run **`install.bat`**. It finds Battle Brothers in your Steam libraries and
   installs the mod. If it cannot find the game, it asks you to paste the full
   path to the game folder — the one that contains `data` and `win32`.
3. Start your screen reader, then start **Battle Brothers from Steam** as you
   normally do. The game starts the companion app (the voice) by itself as its
   main menu loads, and the companion closes when you quit the game.

Keep the release folder where you unzipped it: the game starts the companion
from there. If you move it, run `install.bat` again from the new place.

To remove the mod, run **`uninstall.bat`**. It deletes the mod files it
installed, and the link that lets the game start the companion, and leaves the
game as it was. Modern Hooks and MSU are only removed if the installer was the
one that added them, so other mods keep working.

### Two prompts you will get, and what they mean

Neither is an error. Both are Windows and the game doing their job, and a screen
reader user should know they are coming so they are not left guessing at a dialog
that stole the focus:

- **Windows asks for administrator permission** as soon as you run `install.bat`
  (and `uninstall.bat`). That is Windows' own User Account Control prompt —
  "Do you want to allow this app to make changes to your device?" — and it
  appears because the Steam folder normally lives under Program Files, where
  writing needs elevation. Answer **Yes**; if you answer No, nothing is installed
  and nothing is changed.
- **The game warns, the first time, that it is being modified.** That is Battle
  Brothers reporting that mods are loaded — Modern Hooks, MSU and this one.
  Expected, and the price of any mod: confirm it and carry on.

Windows may also warn, once, about running a file downloaded from the internet:
an "Open File – Security Warning" saying the publisher could not be verified,
or "Windows protected your PC". These scripts are not signed, so that warning is
normal for this kind of release; choose **Run** (or the option to run it anyway)
if you trust the download. It comes before the administrator prompt, and the
installer makes sure it never appears when the game starts the companion.

### If the voice does not start with the game

The companion app (`TheUnseenBanner.Companion.exe`, inside the `companion`
folder of this release) is a separate process from the game: it reads what the
mod emits and speaks it. On startup you will hear a confirmation through your
screen reader. If you start the game and hear nothing, you can start the two
yourself:

- run **`play-unseen-banner.bat`**, which the installer writes next to
  `install.bat`: it starts the companion and then the game through Steam; or
- start the companion yourself, before or after the game, and launch Battle
  Brothers however you normally do.

Either way only one voice speaks: when the game asks for the companion and one
is already running, the new one closes without a word.

If your screen reader or Tolk fail, the companion degrades to silence without
bringing the game down.

---

## Keys

Vanilla *Battle Brothers* is played mostly with the mouse (click to move and
attack, drag to deploy, real-time-with-pause on the world map). Those controls
are of no use without sight, so the mod replaces them with the keyboard scheme
below — you do not need to learn the native mouse controls.

The engine does not deliver the keyboard to the game's DOM, so the mod captures
keys and narrates the action. Where a mod key overlaps a native shortcut, the
mod acts on it and consumes the press. None of these keys are remappable yet.

### The pattern behind every list

Almost everything the mod opens is a list, and every list works the same way:

| Key | Action |
|---|---|
| Up / Down | Move one entry at a time |
| Home / End | Jump to the first / last entry |
| Enter | Activate the focused entry |
| V | Open the focused entry's native details; V again returns |
| Page Down / Page Up | Next / previous section, where a screen has sections |
| Escape | Back or cancel |

Learn that, and the rest of this section is only about which key opens what.

**F1 answers the same question from inside the game.** It opens the keys that are
live on whatever surface you are standing on — the battlefield, the map, the
market, a confirmation — as a list, one key per row, navigated like any other:
Up/Down/Home/End walk it, Escape or F1 again closes it. It reads the surface that
would receive your next keystroke, so it is never a menu of keys you cannot use.

**Ctrl+F1 opens the mod's own options**, in combat and on the world map: Up and
Down walk the settings, Left and Right change one, Escape closes. The first
setting chooses what the tile cursor answers with — sounds and speech, sounds
only, or speech only — for the facts the mod carries both ways; explicit
inspection with `V` and `Shift+V` is never affected by it. The second is a
switch for the hit chance and the roll at the end of each attack in the combat
log, for players who only want to hear whether it hit. The third, **Map tile
readout order**, picks what a hex on the world map says first — the terrain, the
road or the trails — for a player who sweeps the map looking for one of them.
The fourth, **Map sonar**,
is the world map's own audio (see below); it says whether the sonar is on, and
opens a screen whose first switch turns it on and off (the same as `Ctrl+S` on
the map) and whose other rows tune each kind of ping. It is independent of the
first setting, which is about the battlefield only. The fifth opens a sound
tutorial that plays each cue on its own, so the battlefield's and the map's
sounds can be learned away from a battle or the map: Up and Down walk them, Space plays the focused one.
Every choice made in this window is remembered when the game closes, and stays
the same whichever campaign you load. The same settings also appear in MSU's own
Mod Settings screen, which is not accessible; there is no need to open it.

> **One deliberate change to vanilla**: in combat, vanilla binds **End** to
> "wait turn", the same key every list here uses for "last entry". A blind
> player cannot see which of the two is in front of them, and spending a turn is
> irreversible, so the mod takes End away from vanilla during battle. **Space**
> keeps its native wait-turn behaviour.

### Menus and events

| Key | Action |
|---|---|
| Up / Down | Move through the menu or the event's options |
| Home / End | Jump to the first / last entry |
| Left / Right | Adjust sliders and resolution (Options only) |
| Enter | Activate the focused item |
| V | In New Campaign: explain the focused option, with the text the game shows on mouse hover |
| Escape | Back / cancel; in New Campaign, one page back |

On the **world-map pause menu**, the first entry is the current map seed. Enter
copies it to the Windows clipboard and confirms the copy aloud. Old or malformed
campaigns that were saved without a seed instead announce “Map seed unavailable”;
the mod cannot reconstruct a seed that the save itself does not contain.

On an **event screen** the arrows move through the options and Enter picks one
(the native number keys 1-6 still work). A first Enter with nothing focused
focuses the first option instead of activating it, so you don't close an event by
accident.

### World map

| Key | Action |
|---|---|
| Q W E / A S D | Move the company one neighbouring hex; hold Shift to keep marching; Space stops and pauses. Crossing into another region, or another sector of the current region, is announced automatically |
| Enter | Enter the settlement or location the company is standing on, or engage a hostile party at contact range. On a party you will not fight, picked from a list, the company marches to where it stands now, without following it; **Ctrl+Enter** attacks a party you are allied with, which breaks that alliance, except while a contract is active |
| G | What is left of the march under way: where the company is going, how far is left and roughly how long. It answers at any point of a journey |
| Shift+G | Measure a trip without ordering it — to the place or party a list has focused, or to the map explorer's cursor |
| X | The hex the company stands on, in one breath: terrain, any road or river and the way it runs, then each trail of footprints crossing it and the directions it runs. The quick version of V, meant to be tapped between marching steps. It also centres the map on the company at the current zoom |
| V | The same hex as a navigable list: terrain, roads and rivers, place, parties and trails, one row at a time, with Enter on a place or party |
| Z | Read the named region and the company's position within it — for example, “East of Glaucious Domain” |
| Shift+Z | The regions you have explored, as a list: what each one is known to hold, how much of it has been walked and which way the rest of it lies. V or Enter opens a region's known places, Page Down/Page Up switch between land and sea, Shift+Z closes |
| F2 | Two categories, switched with Page Down/Page Up. **Company status** has day and time, brothers, crowns with daily wages and days covered, food with what the company eats a day on the ground it stands on and how many days it lasts there, supplies with total repair time, medicine with total healing time and cost, how much more that ground makes the company eat when it costs more than flat ground, active contract with objectives, and ambition; Enter cancels the focused contract or ambition after its native confirmation. **Wounded brothers** lists each affected man with missing health, light-wound recovery and every temporary injury's remaining day or day range |
| F1 | The keys that work right here (see above); **Ctrl+F1** opens the mod options and the sound tutorial |
| B | Known places, in four categories: settlements, locations, landmarks and the objectives your contracts point at. Every row includes the place's position within its named region; a settlement row also names its owning faction and how that faction stands with you. Page Down/Page Up switch category, V opens details (V or Escape closes them), N opens what lies around the focused place, Enter travels there or enters, Shift+Enter measures the trip without ordering it, B closes |
| N | Inside `B` or `Shift+B`: the settlements around the focused place, measured from **it** and not from the company. Escape goes back a step, V opens a neighbour's details (see below) |
| Shift+B | The parties currently in sight, each with the number of troops its map label shows (“Brigand Raiders, 8 strong”) and, if it is in a battle, who it is fighting; same navigation |
| L / Shift+L | What the map sonar would ping from where it is listening, nearest first, one row per press (Shift+L goes back), each with its own short cue: settlements with how they stand with you (“Settlement, Jaderwall (Hostile)”), camps and ruins, allied and hostile parties, and battles. Works with the sonar off. V opens details, Enter travels there, Shift+Enter measures the trip |
| Shift+F | Name who has crossed the ground on screen that the company can see, and the directions each was found in; plain F keeps its native show/hide-tracking action |
| Shift+R | Count the explored road segments on screen and group them by direction; plain R still opens factions and relations |
| Ctrl+G | The terrain around the company in the six directions, as far as the screen shows, in a few words: “North: hills. Northeast: mountains. Southeast and south: plains. Southwest and northwest: sea.” |
| Page Up / Page Down | Zoom the map in and out (native; also numpad + and -) and say the level: “Zoom 1.5”, 1 being the normal view, with “closest” or “farthest” at either end |
| M | Map explorer on/off (see below) |
| Ctrl+F1 | Mod options, including **Map sonar**: what pings around the company, and how often |
| Ctrl+S | Map sonar on/off. It starts off the first time, and is remembered between sessions |
| T | Make or break camp (native); **Shift+T** explains the current camp state without changing it |
| C / I | Company management and character screen (see below) |
| P | The Retinue: seats, followers, requirements; Enter hires, replaces or upgrades the cart |
| O | The obituary: the fallen, with days served, battles, kills and cause of death |
| R | Factions and relations, in sections: noble houses, settlements and, when the campaign has them, city states (Page Down/Page Up switch). The first section opens with your renown, figure included, and moral reputation. A house row says its relation and what it rules; a settlement row names the house that rules it before its own relation. V opens the focused faction's details — motto, description, members with their titles, the places a house rules, who rules a settlement, and the recent reasons the relation changed — and V again goes back. R or Escape closes |
| 1 / 2 / 3 | Game speed (native; the change is now announced) |
| Space | Pause / unpause (native; announced) |

A hostile party you can already see is announced again each time it closes the
gap — at six, four and two tiles, the last with a warning that contact is a step
away — with the distance and bearing each time. It fires on the distance, not on
who moved, so marching at a camped party says it too.

Two parties that meet away from the company and fight it out are announced as
well — who fell upon whom, and how far off it is — since nothing else would tell
you the road ahead has just been cleared, or that the caravan you were escorting
is under attack. A party allied with the company is named as the ally it is.

**The map can ping what is around the company.** The sonar starts off the first
time you play; `Ctrl+S` on the map, or its switch in `Ctrl+F1`, turns it on and
off, and the game remembers your choice the next time it starts. Settlements, camps and ruins,
allied parties, hostile parties and battles between parties each have a recorded cue, repeated while the
company is on the map and placed where the thing is: panned left or right by how far east or west
it lies, pitched slightly up or down by how far north or south, and quieter the
further off it is. Several sound at once, which is what makes a town to the west
and a warband to the east two places rather than two rows of a list.

It keeps pinging while the game is paused, because standing still is when a map
is listened to. `Ctrl+F1` carries a switch and a cadence for each of the five —
250, 500, 1000, 2000 or 5000 milliseconds — and all five start on, one ping a
second, so turning the sonar on is enough to hear all of them. `L` keeps naming
what is around even with the sonar off. Only what the company can see pings: a discovered town or camp, a party
in sight, the same fog of war the spoken surveys respect. And only what is on
screen: moving the map explorer's cursor or panning with the arrow keys brings
things into the sonar and takes them out of it, and zooming out with `Page Down`
makes it reach further, the way `Ctrl+G` does. Your own company is the
exception, and keeps pinging while the explorer's cursor is away from it. The camps and ruins are
`B`'s locations category; its landmarks — the farms and mines attached to towns —
stay out, because there are dozens of them and the real camps would be lost among
them.

**Map explorer (M)** is a cursor that walks the map without moving the company,
so you can survey what is around before committing to a march:

| Key | Action |
|---|---|
| Q W E / A S D | Move the cursor one hex (same directions as the company and the battlefield cursor) and read it: terrain, any road or river with the way it runs, place, parties, and each trail of footprints with the directions it runs |
| X | Centre the cursor and camera on the company at the current zoom, read its hex and follow it as it marches until you move the cursor again. **Shift+X** reports the company's bearing and distance from the cursor |
| Z | Read the named region under the cursor and the cursor's position within it; a hex the company has never explored answers that instead |
| Ctrl+G, Shift+F, Shift+R | The terrain, the footprints and the roads around the cursor, the same way as around the company |
| V | Read the cursor's tile as a list instead, one row at a time. Enter acts on the focused place or party |
| G | Send the company to the cursor tile, with the route measured aloud; **Shift+G** measures that same trip without ordering it |
| M | Leave the mode |

**Roads and rivers are read like a trail**, with the directions they run — "2 to
8 o'clock road" — because a road is only worth knowing
about once you know which way it goes. They are the map's two travel-speed
modifiers, a road moving the company half as fast again and a river slowing it by
a quarter, and neither changes the terrain, so nothing else would tell you. `X`
and the `V` list also report one on a neighbouring hex, which is how you find the
road in the first place; while marching, stepping onto one is announced with its
directions and stepping off it in a word.

Footprints keep the game's own asymmetry: the family of whoever passed is always
read, but the exact party type only if you have hired a Lookout — the same thing
a sighted player gets from the sprite. `Shift+F` is the quick overview: it scans
what is on screen and inside the company's current vision — including night,
terrain, camp and Lookout modifiers — and names who crossed it, with the
directions each was found in: "Tracks: brigands to the north and southeast, and a
caravan at your position." With the map explorer on, the directions are measured
from the cursor. It groups by who passed rather than counting prints, because a count
cannot tell one party crossing three hexes from three parties crossing one, and
here it is the identity that decides whether to march or to wait.

`Shift+R` applies the same quick-overview pattern to roads: it scans everything
the screen shows, as `Ctrl+G` does, so it reaches farther the more you zoom out,
respects fog of war and groups explored road hexes by direction. It also says
whether the company is standing on a road, or the cursor with the map explorer
on. Plain `R` keeps opening the factions and relations screen.

`Ctrl+G` describes the lie of the land: the terrain in each of the six directions
the company walks, over everything the screen shows (so it reaches farther the
more you zoom out), the way a sighted player takes in a coastline
or a mountain range at a glance. Each direction gets a word or two, and
neighbouring directions that look the same are said together, so a whole answer
is usually a handful of words. Sea and mountains are named even when they cover
only a third of a direction, because they are what stops a march; ground you
have not explored is never described, only called unexplored. With the map
explorer on, it describes the land around the cursor instead.

**Every march is measured (G, Shift+G).** Ordering the company to a town twenty
tiles off used to say one word and then nothing until it arrived. Every travel
order now carries its route, in the order a sighted player reads it off the path
the game draws:

> *Travelling to Ravensburg. 23 tiles to walk, 14 of them by road, 2 of them
> through rivers, about a day and 4 hours away. Through Glaucious Domain and the
> Windward Reach. Passing Kirchdorf on the way. The route passes 3 tiles from a
> band of brigands. One more is close to it. Your food runs out before you
> arrive.*

The tile figure says "to walk" because it is the length of the marched path,
while every list row beside it counts tiles as the crow flies; a road bending
around a lake makes the two differ by a third. The time is spoken as an estimate:
the sun sets on a long march, and following the clock through it would mean
simulating it. The named areas are given only when the route leaves the one the
company already stands in, the towns are the ones the road actually goes by
and the food warning estimates consumption from the time spent on each known
terrain along the route. `F2` and the daily warning use the current ground's
daily rate, rounded up as in the game's provisions tooltip. Only the nearest hostile is named and the rest are
counted: walking past three warbands is not the news that walking past one is.

`G` asks the same question at any point of a march — where the company is going,
how far is left, how long — and says the company is not going anywhere when it is
standing still. While chasing a party it reports the pursuit and the current gap
instead, since a party walks out from under any route measured to it.

`Shift+G`, or `Shift+Enter` on a list row, measures a trip **without** ordering
it, which is the question worth asking before spending two game days on the
answer; in the map explorer it measures to the cursor. Unexplored ground has no
route to measure — the engine marches straight at it rather than routing through
— so the straight-line distance is given instead, and a destination with no route
over explored ground says so outright.

Regions are generated separately from settlements: one can contain no towns, one
town or several. `Z` therefore reads the region stored on the current map tile,
not a region inferred from the nearest settlement. Its position is relative to
the centre where the game prints the region name, in eight compass directions.
While the company travels, the same reading is announced only when either the
region or that compass sector changes, rather than on every hex. In `B`, every
settlement, location and landmark appends this regional position after its name
(and, for a settlement, after its owning faction), so a place can be placed on
the map before travelling to it.

A region is only ever named on ground the company has already explored. The map
tiles keep their region under fog of war, so without this the `M` cursor could
name an area the map has not yet shown; an unexplored hex now answers
“Unexplored ground, no region known.” instead.

**The regions you have explored (Shift+Z).** `Z` answers where the company stands
inside one named area; `Shift+Z` answers which areas the campaign knows at all.
It is also the mod's only readout of fog of war — the one thing a sighted player
takes off the map at a glance and a blind one had no equivalent for:

> *Regions explored: 7. The company is in the northwest of the known world. Use
> Up and Down to review; Page Up and Page Down switch between land and sea; V
> lists the places known in the focused region, and Enter opens the same list.
> Press Shift plus Z to close.*
> *Glaucious Domain. You are here, in its south. 2 settlements and 1 location
> known. 64 percent explored, unexplored ground to the northeast.*

A row names the area, places it — the company's own region says where inside it,
the rest give distance and bearing — says what it is known to hold, and closes
with how much of it has been walked and which way the rest of it lies. The header
says where in the world the company is before it says what the keys do, because
region names are local by nature and never answer that question.

`V` or `Enter` opens a region's known settlements and locations as a sub-list,
where `Enter` travels to one and `Shift+Enter` measures the trip instead. Page
Down and Page Up switch between land and sea, since ocean regions are named
regions too and hold no places at all.

Fog of war is honoured throughout: a region with not one explored tile is not
listed, the places counted are the ones `B` would already list, and attached
farms and mines stay out of the counts exactly as they do there. The percentage
is the mod's own arithmetic rather than the figure vanilla stores, which most
campaigns never recompute at all.

**What the map is pointing at, and how a town stands with you.** `B` has a fourth
category beside settlements, locations and landmarks: the objectives your
contracts are pointing you at. It holds the destination a contract has marked —
whatever kind of place that is — and the party you are escorting, which is an
objective that moves.

A settlement's details used to read out two unlabelled "Relations: Friendly"
lines, because vanilla prints the standing alone and leaves whose standing it is
to the banner drawn beside it. Those rows now name the faction, say whether it is
the people living in the town or the house that rules it, and carry the same 0 to
100 figure the factions screen shows. The one word also rides on the settlement's
own row in `B` and in the neighbours list below, since how a faction stands with
you is what decides whether the gate opens at all.

The details header names what is being inspected and counts its rows: several
keystrokes down a sub-list, "Details" answered neither whose nor how many.

**Which towns lie near which (N).** Everything above is measured from where the
company is standing, and so it is true only until the next march. A sighted
player also reads something off the map that never changes: that these two towns
sit beside each other, and that the road between them runs through that third
one. `N`, on any row of `B` or `Shift+B`, answers that question about the focused
place instead of about the company:

> *Around Ravensburg. 6 settlements nearby. Up and Down to review, N to move on
> to one of them, V for details, Escape to go back.*
> *Kirchdorf, Northern Kingdom. To the west of Ravensburg. 9 tiles, 7 of them by
> road, about 6 hours away.*

Bearings are compass directions here, not the clock face the rest of the mod uses,
because there is nobody standing between two towns to face anything. The tile
count is the length of the real route, not a straight line, so a town behind a
mountain range reads as far even when it looks close — and two towns with no land
route between them say so outright.

`N` again on one of those neighbours moves the list onto **that** town and lists
what surrounds it, which is how a chain of towns is followed across the map
without ever moving the company; `Escape` walks back out the same way, one town at
a time, and says "Neighbours closed." when there is no town left to go back to.
`V` keeps the meaning it has everywhere else — the focused town's details — and
doubles as the way out only on the header row, which is the one row with no town
under it. `Enter` still travels to the focused town and `Shift+Enter` still
measures that trip from the company, so a bridge town found this way can be
marched to on the spot.

`Escape` inside these sub-lists is not free: the world map's Escape belongs to
MSU, whose key handling wraps the mod's from the outside. It is claimed by
declining the one call MSU makes before deciding — and only for the single
keystroke, so the pause menu still opens from `Escape` anywhere else, including
the top level of `B`.

The anchor does not have to be a town: `N` on a bandit camp or a roaming warband
answers "which town is that near", which is how a sighted player would describe
where it is. Only settlements are ever listed, and only ones already discovered;
the road is counted only where the company has been, so nothing here shows more
of the map than the screen does.

### Settlements

The town screen is one list: the town's name and how many situations it has, then
each situation, each building, each contract, and Leave. Enter opens the focused
one, V explains a situation, and Escape leaves the town. Each open contract says
who offers it — the noble house or the town whose banner it carries — and how
many skulls the game shows beside it, one, two or three, so you know who you
would be working for and how hard it is before opening it. The contract's own
screens say the skulls too, after their title, wherever the game draws them.

Situations are the icons vanilla draws in the corner of that screen — a good
harvest that halves food prices, ambushed trade routes, a siege, a tournament.
On the world map they are gated behind the Agent follower, and `V` in the `B`
survey honours that gate, exactly as the game does.

| Building | Keys |
|---|---|
| **Market** | Page Down/Page Up switch overview, stock and stash. Every row carries the price this town is asking or offering **and what the item is worth**, so a deal can be judged without opening anything; in your own stash, provisions and trading goods also say what you paid for them, which is the only place the game records it. Enter opens the actions for the focused item (buy, sell, repair, sort, filter), V reads its native tooltip and compares it against what a brother has equipped, and A/D (or Left/Right, or Tab) change which brother that comparison uses. Selling something unique or valuable asks for confirmation, with Cancel selected by default |
| **Recruitment** | Up/Down walk the candidates with their live hiring and wage costs and the equipment they come with, V opens the native background, item and revealed-trait tooltips, and Enter offers hiring or paying for a tryout |
| **Tavern** | Two paid actions — a round for the patrons, a round for your men — Enter performs the focused one, V re-reads the rumor or report it produced |
| **Temple** | Up/Down walk the wounded, Enter opens that brother's treatable injuries, a second Enter pays for the treatment, V or Escape backs out |
| **Taxidermist** | Up/Down walk the recipes with their cost and, when one cannot be made, why not; V opens its description and ingredients, each with how many are still missing; Enter opens the craft action and a second Enter pays for it |
| **Kennel** | A shop like any other, and driven by the market keys above |
| **Harbor** | Up/Down walk the destinations with the fare for each and whether you can afford it, V opens the destination's own description, Enter asks to confirm the passage and a second Enter pays and sails. When the harbor refuses (you are escorting a caravan) the reason is spoken |
| **Training hall** | Up/Down walk your men, Enter opens the three paid lessons for one of them, a second Enter pays, and V reads what a lesson teaches. Men who cannot train are still listed, with the reason — too experienced, already training, or a slave the manhunters will not school |
| **Arena** | Opens as it does for a mouse; when it refuses (night, cooldown, another contract, no stash room) the reason is spoken instead of nothing happening |
| **Barber** | Not described. It only changes a man's sprite — no cost, no effect in play — so there is nothing to read out; the mod says so instead of staying silent |

**Item rows** in the market and in the character screen give what the tooltip
gives — "Condition 52 of 80", the ammunition left, how much food there is and
how long it keeps, "Spoils in 3 days" — so an item can be judged without
opening it. Stash rows also say when an item is marked for repair or cannot be
sold, and what you paid for it when the game recorded the price. In the market,
trade goods add the profit or loss of selling them in this town: "Profit if
sold here: 120 crowns".

**Stash space.** Entering the stash with Page Up or Page Down, in the market or
the character screen, first says how many of its slots are free. Home on the
commands row repeats it, and in the market every purchase and sale says it
along with your new balance. Only the items that match the current filter are
numbered, and the commands row stays on top without a number.

**F2 inside a shop** opens the company status and the wounded brothers as a
read-only list — food, supplies, crowns, injuries — so they can be checked
without leaving the trade. Page Down/Page Up switch between the two, Enter
repeats a row, and F2 or Escape returns to the same item, comparison, action or
sale confirmation you left.

### Character screen (C / I)

The same screen in battle and on the world map, as a navigable list — but with
different depth in each. In battle only `C` opens it, since `I` opens the
active brother's inventory there (see Tactical combat); `I` still closes it.

**On the world map**, Page Down and Page Up move between six sections:

| Section | Contents |
|---|---|
| Sheet | Identity, background, XP, mood, health, fatigue, resolve, initiative, melee and ranged skill and defence, weapon damage, effectiveness against armour, chance to hit the head, sight distance, armour, injuries, traits. The eight attributes that grow on level up also report their talent stars, so a brother can be judged without waiting for a level up |
| Equipment | Each worn item; Enter opens its actions |
| Backpack | Each bag slot; Enter opens its actions (equip, use, move, mark for repair) |
| Stash | The company stash, with the same action menu |
| Perks | Every perk, taken and available; Enter buys the focused one when the brother has a point to spend |
| Formation | The battle order walked as a field rather than as a list, and oriented as it will stand on the ground: the front line on the right, the back line and the reserve to its left, nine positions running north to south in each. **Q, W, E, A, S and D** are the same six hex neighbours the tile cursor uses in battle — W and S walk one line, E and D cross toward the front line, Q and A toward the back, with E and A keeping the position and D and Q sliding one along. Each slot says who stands there, his level and the four pieces that decide a line — both hands, head and body, named without slot labels — and then where that is; the line is named only when you cross into another one. Up/Down still walk all 27 slots in order. Enter picks a brother up and places them, Escape cancels an armed move |

**In battle** it is a single flat list — the sheet, ending with the backpack
slots. Enter on an occupied slot opens its equip action, and a second Enter
performs it through the game's own combat rules, Action Point cost included.

Everywhere: Up/Down and Home/End navigate, V opens the focused row's native
details (a row with several details becomes its own sub-list), Enter on the
identity row renames the brother, and A/D — or Left/Right, or Tab — switch
brother while keeping your position in the list, so attributes can be compared
quickly. In the Formation section A and D walk the field instead; Left/Right and
Tab still switch brother there. C, I or Escape close the screen. While the screen
is up it also swallows Q, W, E and S, so the map behind it never pans.

**Delete**, on the identity row, dismisses that brother from the company — the
mouse-only button next to the portrait in vanilla. It opens a confirmation with
three choices, **Cancel focused first**: cancel, dismiss, or dismiss and pay the
compensation vanilla offers (10 crowns per day served), which spares the rest of
the company the mood hit. Up/Down choose, Enter confirms, Escape or V cancel.
Dismissing is refused, with the reason spoken, for your last brother, for the
player character, and during a battle — exactly the cases where vanilla hides
the button.

### Tactical combat

| Key | Action |
|---|---|
| Q W E / A S D | Move the tile cursor to the 6 neighbours (Q=NW, W=N, E=NE, A=SW, S=S, D=SE); visible units are announced with health and morale |
| X | Recenter the cursor on the active brother |
| Alt+V | Read the selected tile in full, including terrain description, height, movement costs, modifiers, concealment and retreat edges. Visible effects such as fire, miasma and smoke also lead the regular cursor announcement |
| Ctrl+X | With a skill armed: the hit chance on the cursor tile and why — every factor the mouse tooltip lists for and against it (height, surrounded, shield, distance, line of fire…) |
| Shift+X | With a skill armed: the allies the attack on the cursor tile could hit — inside an area attack, or in the way of a ranged shot — each with current/maximum health |
| Z / Shift+Z | Cycle living, visible enemies by distance (Z farther, Shift+Z nearer); an armed enemy is named with its weapon |
| H / Shift+H | Cycle living allies by distance, excluding the active brother |
| V | Inspect the unit under the cursor: identity, health, morale, armour, equipment, effects and when it acts; an armed enemy is named with its weapon |
| Shift+V | Open that same inspection as a navigable list, one fact per row (equipment included); V on a row opens its native tooltip (status effects and each worn item included) — on the equipment row with several pieces, V opens a second list to browse them and V again backs out; Shift+V or Escape closes (Escape backs out of that nested list first) |
| Shift+E | Read the equipment of the unit under the cursor |
| Shift+F | Read all effects on the unit under the cursor |
| Shift+S | Active brother's usable skills — the numbered bar read aloud, with costs and whether each can be used right now |
| Shift+D | Read that unit's damage range, armour damage, head-hit chance and vision |
| Shift+A | Read every unlocked bag slot of that unit, including empty slots and the extra slots from Bags and Belts |
| Shift+W | Read that unit's body and head armour, including item names and current/maximum durability |
| G | Confirm on the cursor tile: move there, or use the armed skill |
| P / I | Open ground items under the active brother (P) or equipment (I). Page Down/Page Up cycle equipment, backpack and ground. Up/Down or Home/End select a row. V reads the item and T reports action points and fatigue. Enter opens actions, Up/Down reads costs and Enter confirms. Escape backs out, I closes |
| T | Active brother's live resources: action points and fatigue |
| Shift+T | Unit under the cursor: whether it is acting now, has finished its turn or acts in N turns, plus current/maximum fatigue |
| Tab | Read the remaining turn order. Caravan guards and other friendly troops count as allies. Enemies are named with their weapons |
| B | Visible enemies sorted by distance, with range and each enemy's equipped weapon |
| Shift+B | Enemies adjacent to the cursor tile, each with its equipped weapon and clock direction (would I be surrounded if I moved there?) |
| Ctrl+B | Allies adjacent to the cursor tile, each with its equipped weapon and clock direction; the active man is left out |
| Number row / numpad | Use skill 1-10 (the game's native shortcut) |
| C | Character sheet (see above) |
| R | End round (native; its confirmation dialog is navigable) |
| Space | Wait turn (native) |
| F1 | The keys that work right here (see above); **Ctrl+F1** opens the mod options and the sound tutorial |

When a visible enemy is a champion, you hear “Champion” before their name
as you move the cursor, cycle enemies, inspect a unit or review the enemy list
and turn order. Movement announcements use the same wording.

Whenever these controls focus a visible ally or enemy, the tactical sonar starts
alongside the spoken tile readout. The unit's own ten cues combine five timing
patterns with two musical identities; the hex it is standing on, and the state it
is in, have cues of their own:

- **Ally:** the chord G3+D4. One 250 ms pulse means one turn; two pulses occupy
  400 ms; three occupy 600 ms; one continuous 400 ms pulse means more than three.
  A unit which already acted plays D4-G4-D4-G4 as four separate notes.
- **Enemy:** the same rhythms use the chord B-flat3+C-sharp4. A unit which already
  acted plays C-sharp4-B-flat3-C-sharp4-B-flat3.
- **Position:** northwest/southwest pan left, north/south stay centred and
  northeast/southeast pan right. Each tile of distance adds 10% pan in a lateral
  direction and transposes the complete cue three semitones in a vertical direction;
  diagonal sectors apply both. Transposition does not change the rhythm's duration.
- **Height:** a 200 ms violin glide, sounding in two octaves at once, reports the
  ground itself. It rises C to G where the hex stands above the active brother and
  falls G to C where it lies below; level ground is silent. Unlike the cues above
  this one plays on any hex, occupied or not, and it is never transposed by the
  vertical position — that shift means distance up the screen, and only this glide
  means height.
- **Impassable ground:** a 250 ms rasp, buzzing and chopped into grains, whose
  pitch wobbles up from A to C and back instead of settling. It marks a hex nobody
  can stand on — a tree, a boulder, a wall, deep water. Its texture is what
  identifies it, so it is recognisable before any note is, and it too plays on any
  hex.
- **A body on the ground:** its own cue, on any hex holding a corpse, whether or
  not a unit is standing on it, so skills that consume bodies can be aimed by
  ear.
- **Morale:** the focused unit's morale sounds with its cue, one recording per
  state. These and the corpse cue are the sonar's only recordings, in
  `companion/sounds/` beside the executable; a file that is missing or unreadable
  costs the recording and never the cue.

Where a hex reports several of these at once — a unit acting in three turns, on
high ground, beside an obstacle — they are mixed into a single waveform and
therefore start at the same instant rather than queueing. The previous cue is
stopped when the cursor moves, so a long sound can never keep describing a hex
which no longer has focus. Hidden units are silent, and so is empty level ground
that can be walked on.

Every cue is synthesized on the fly at 48 kHz, 16-bit stereo, so a transposed or
panned cue is rendered at its final pitch rather than resampled. `sonar.json`
holds the volume, rhythms, MIDI notes, pan and pitch per tile, the notes,
duration, timbre envelope and vibrato of the height glide, and the notes, wobble
rate, grain rate and depth of the impassable rasp.

Every tile the cursor lands on also reports three things a sighted player reads
off the screen. **Height opens the readout**, in the same breath as the terrain;
the other two close it, after everything the readout already said, so a fast
sweep stays fast:

- **Height**, relative to the active brother — "one level higher" — and silence
  when you are level with it. High ground is hit chance and reach in this game.
- **Zone of control**, when enemies hold a tile you can see: standing there
  means each of them gets a free attack the moment you walk away.
- **What walking there costs** in action points and fatigue, or that it is out of
  reach this turn, or that there is no path at all. These are the game's own
  numbers, from the same navigator the mouse hover prices its path with.

Fire, miasma or smoke on a hex you can see comes before all of it, since
standing in them is the first thing to know. `Alt+V` reads the rest of what the
mouse tooltip says about the hex: its height, what crossing it costs, whether it
hides whoever stands in it from sight at a distance, whether it is a retreat
edge, and what the terrain does to those on it.

With a **targeted skill armed**, the hit chance leads the tile readout and leads
it alone — "62 percent to hit" before the ground, the unit and everything else on
the hex — because it is the one number the skill was armed to ask about, and the
rest is what you interrupt through once you have heard it. A tile that cannot be
targeted says so, and says it first; a legal target the skill can report no chance
for stays quiet, and you learn it is legal by hearing no refusal. Right after the
hit chance comes what else the attack reaches: an area attack such as Swing,
Round Swing, Split or a bomb says how many allies and enemies it would affect —
"Affects 1 ally and 2 enemies", because these attacks do not spare your own men — and
a ranged shot says who stands where the arrow could go astray, "In the line of
fire: 1 ally". `Shift+X` names those allies with their health, and `Ctrl+X`
reads the reasons behind the hit chance. `G` uses the
skill there, and the walking cost steps aside, since the question has already been
answered. Arming and cancelling a skill are both announced.

The cursor also reads corpses, cover, decorations and every item lying on a tile,
so skills that consume bodies can be aimed by ear and recoverable weapons or
shields can be found. Ground items are the live `tile.Items` collection shown as
icons by the game; armour retained inside a corpse for the post-battle loot roll
is not described as something that can be picked up during combat.

**The active brother's inventory (P / I).** `P` and `I` open one list with three
pages — equipment, backpack and the ground under him — `P` on the ground and `I`
on his equipment, with Page Down/Page Up turning the pages. To pick something
up, first move him onto its hex. `V` reads the item on the row and `T` his
action points and fatigue. Enter on a row lists what the game allows with that
item there: equip it, move it to the backpack, exchange it with an item in a bag
slot, or drop it on the ground. Up/Down walk those choices, each with its cost —
"Equip Arming Sword. 4 action points. Enter to confirm." — and Enter confirms.
Every action goes through the game's own inventory rules, so action points,
Quick Hands, free bag space and every ordinary restriction are unchanged.
Escape steps back, `I` closes the list and `P` jumps to the ground page.

Every unit you do not command — enemies, hired sellswords, war dogs — reports its
own movement as it happens: "Brigand Raider with Short Sword moves 3 tiles toward
Hans." The count is the ground gained — how far it ended from where it set out, so a
charge stopped after two tiles reports two — and the name at the end is the
nearest unit on the other side, with *toward* or *away
from* according to whether the move closed or opened that distance. The game
itself logs only what a unit does when it arrives, so an advancing line used to be
silent until it struck. Units hidden from you neither report nor are named, and
these lines share the combat log's queue. Moving the cursor clears the backlog.

When an attack lands, the hit announcement interrupts speech and clears pending
messages. Misses, damage, injuries and deaths wait their turn in the queue.

### Before and after the battle

**Encounter dialog** (the scout report before a fight): Up/Down/Home/End walk
the report, Enter runs the focused native action — engage, or review the
formation, which opens the character screen straight on its Formation section —
and Escape retreats when the encounter allows it.

**Result screen** (victory or defeat):

| Key | Action |
|---|---|
| Up / Down / Home / End | Walk the outcome, the fallen, the survivors (kills, XP, damage dealt and received, injuries) and loot |
| Page Down / Page Up | Jump between the outcome, statistics, loot and company stash when available |
| Enter | Take a loot item, move a stash item back to the pile, or activate the focused button |
| Escape | Back out of details or focus Leave. If items moved out of the stash remain in the pile, Cancel is selected. Down then Enter leaves them behind |
| V | On a brother, walk every tooltip of his card (portrait, level up, wounds, each injury, the four figures; V again goes back). On a loot item, read its native tooltip |
| L | Loot everything |
| R | Repeat the current row |

**Confirmation dialogs** (end round, retreat, quit battle, Retinue purchases) are
plain lists: Up/Down/Home/End, Enter to choose, Escape for the secondary option.

---

## Roadmap

Status by phase. Nothing is considered done until it is verified by ear with NVDA
in the real game.

### Done

- **Phase 0 — The bridge.** Voice bridge by tailing `log.html`, frozen message
  protocol, the game decompiled for reference, and reversible install scripts.
- **Phase 1 — Pure text.** Event screen; main menu, Options and starting a new
  campaign; load and save from both the main menu and the world-map pause menu;
  current map seed with clipboard copy.
- **Phase 2 — Tooltips and company management.**
  - Generic on-demand native-tooltip reader: the game renders its localized
    tooltip first, then the mod reads the final DOM and announces it.
  - The character screen as a full keyboard surface: sheet, equipped items,
    backpack, stash, perks and formation, with perk acquisition, brother
    renaming, dismissal with its compensation choice, and quick
    brother-to-brother comparison.
  - Inventory, stash and market actions: equip, use, move, mark for repair,
    sort, filter, buy, sell and repair, with localized results and errors.
  - Recruitment, tavern, temple, the taxidermist's crafting, the harbor's
    passage by ship and the training hall's paid lessons.
- **Phase 3 — Tactical combat.** Spoken combat log; tile cursor with terrain,
  occupants, corpses, recoverable ground items, height, zone of control, tile
  effects and the cost of walking there, with the full tile tooltip on demand;
  the active brother's inventory, to equip, store, exchange or drop items;
  enemy and ally cycling; skills with valid targets, hit chance and its reasons, and who an
  area attack or a stray shot would reach; on-demand
  readouts; adjacency by clock direction; turn and round announcements;
  in-battle equipment changes; retreat and confirmation dialogs; result screen
  with per-item looting and stash items given back to the pile.
- **Phase 4 — World map.** Directional movement and arrivals; camping; the
  perception-safe survey of places, contract objectives and parties; the company
  and objectives readout, with abandoning an ambition; the map explorer cursor
  with travel-to-tile, roads, rivers and footprints; summaries of who crossed the
  ground on screen and of the roads on it; threats announced again as they close
  in, and battles between other parties; keyboard entry into settlements and the
  town screen; measured routes for every march and for trips not yet ordered;
  named regions, the list of those explored with their fog of war, and the towns
  around any place.
- **Phase 5 — Special screens.** Obituary, factions and relations, the Retinue
  with accessible confirmations, and the end-of-campaign screen.
- **Contextual key help (F1)** on every surface the mod drives.

### Pending

- Verify with NVDA that a visible champion's name is announced with the
  “Champion” prefix during a real battle.
- Verify a real taxidermist craft and the river wording if a river can be found;
  both paths are implemented but could not be reproduced for the final audit.
- **Name the banner by its emblem** rather than by its number, the one thing
  company creation still leaves unsaid.
- **A keyboard-navigation review** for any event whose focus the generic event
  screen does not cover.
- **The map sonar's priorities**: when the map is crowded, threats should be
  heard first and the least important pings should give way.
- **A beacon for the destination**: a ping of its own for the place the company
  is travelling to, which keeps sounding however far away it is.
- **A long field test of the map sonar**, to tune its density and how tiring it
  is to listen to over a full session.
- **Compatibility with the Legends mod.**
- **Key remapping** and further verbosity options, once a key clash with another
  mod or a player request calls for them. `Ctrl+F1` already chooses what the tile
  cursor answers with and whether the combat log reads the rolls, and the sonar's
  sound settings live in `companion/sonar.json` next to the executable.

Releases and their notes are available on [GitHub Releases](https://github.com/aefren/the-unseen-banner/releases).

### Known limitations

- A campaign saved without a map seed cannot have one reconstructed. Its pause
  menu explicitly reports the seed as unavailable and does not copy anything.
- The mod is verified on the Steam build of the game.

---

## How it works (technical summary)

The game has two scriptable layers: the **logic** in Squirrel (combat, world,
events) and the **UI** in HTML/JS inside Chromium. The problem is that Chromium
renders to a texture, with nothing a screen reader can see. The solution is three
pieces:

```
Squirrel hooks (read the game state)  →  bridge (tail of log.html)  →  C# companion app → Tolk → NVDA
```

The bridge writes one JSON line per message (`UB_MSG:{...}`) from a single point
in the mod; the companion tails the log and parses it. There are two speech
channels: an *interrupt* one (last wins) for focus, cursor and successful attacks,
and a *FIFO queue* for other combat events. A third, pure-audio `sonar` channel bypasses
Tolk and drives the companion's positional tactical synthesizer.

The bulk of the code lives in:

- `mod/` — the mod itself (Squirrel hooks + injected JS).
- `companion/` — the .NET 8 companion app (speech, localization and positional
  tactical audio). `sonar.json` holds its runtime-tunable volume, pan per tile,
  pitch per tile, rhythm, MIDI voicing, height glide and impassable rasp.
- `installer/` — the PowerShell the install and uninstall scripts run.
- `packaging/` — `build-release.bat` builds the downloadable release into
  `dist/`: it repacks the mod zip, publishes the companion self-contained and
  assembles this exact folder layout.
- `plugin/` — everything installable (zips and DLLs), from which the scripts copy
  it into the game.

## License

MIT. See [LICENSE](LICENSE), which also credits the third-party pieces this mod
depends on: Modern Hooks, MSU, Tolk and the NVDA controller client.
