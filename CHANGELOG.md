# Changelog

## 1.8

### Allies in turn order

`Tab` now recognises allies controlled by the game. Caravan guards and
friendly troops no longer sound like enemies in the turn order.

### Map zoom

Pressing X centres the view on your company and keeps your current zoom,
whether the map explorer is on or off.

### Combat speech

Successful attacks now interrupt speech so you hear each hit immediately.
Misses and follow-up damage reports stay in the queue.

### Champions in battle

The cursor, unit inspection, enemy lists, turn order and movement announcements
now identify visible champions by reading the game's champion badge before
their name. This announcement still needs an in-game check with NVDA.

### Start the game from Steam, and the voice comes with it

The companion app no longer needs a launcher. After running `install.bat`,
start Battle Brothers from Steam as you would any other game: the game starts
the companion by itself as its main menu loads, so you hear the mod's
confirmation and the first menu without opening anything else, and the
companion closes when you quit. `play-unseen-banner.bat` still works, and
starting the companion by hand still works; only one voice speaks either way.

### Installation on Windows

If Windows shows a security warning for downloaded files, the installer and
uninstaller now avoid triggering it a second time when requesting administrator
access. The separate User Account Control prompt still appears.

## 1.7

Version 1.7 puts the company's gear within reach. In battle, `P` and `I` open
an inventory where a brother can equip, store, exchange or drop his items, each
action with its action point cost, and the loot screen can give items back from
a full stash. Item rows now say their condition, ammunition and how long food
keeps, trade goods say whether they sell at a profit in this town, and every
trade says how much room is left in the stash. `Alt+V` reads the combat
cursor's hex in full. On the world map the sonar, `Shift+F` and `Shift+R` cover
what is on screen, `X` makes the map explorer follow the company, `Shift` no
longer resets the zoom, and food is counted by the ground you march on. Saves
remain compatible with 1.6.

### In battle: an inventory at hand, with P and I

`P` used to list only what lay under the active brother, and it could do one
thing with it: put it in his backpack. Now `P` and `I` open one list with three
pages: equipment, backpack and ground. `P` opens it on the ground and `I` on his
equipment; `Page Up` and `Page Down` turn the pages. `V` reads the item you are
on, and `T` gives his action points and fatigue.

`Enter` on a row lists what the game allows with that item: equip it, move it
to the backpack, exchange it with an item in a bag slot, or drop it on the
ground. Each choice says its cost before you take it, "Equip Arming Sword. 4
action points. Enter to confirm.", and `Enter` again confirms. Swapping a broken
weapon for the spare in the bag, dropping a shield or taking something from the
ground with a full bag no longer needs the mouse. `Escape` steps back, and `I`
closes the list.

Since `I` now opens this inventory in battle, only `C` opens the character
sheet there.

### In battle: give back loot from a full stash

The screen after a battle could only take loot, so a full stash meant leaving
better items behind. Its list now includes the company stash. `Page Up` and
`Page Down` jump between the results, the statistics, the loot and the stash,
and `Enter` on a stash item moves it back to the loot pile to make room, saying
how many stash slots are now free. If you leave with items from your stash
still in the pile, you are asked first, since they would be lost: Cancel is
selected, and `Down` then `Enter` leaves them behind.

### In battle: the whole hex, with Alt+V

The combat cursor named a hex's terrain and nothing else, while the mouse
tooltip also gives its height, what it costs to cross, whether it hides whoever
stands in it, whether it is a retreat edge and what the terrain does to those
on it. `Alt+V` now reads all of that for the cursor's hex.

Fire, miasma or smoke on a hex you can see now comes first in the normal
readout, since standing in them is the thing to know first. Zone of control is
no longer reported on hexes you cannot see.

### In battle: every bag slot, with Shift+A

`Shift+A` read only a unit's first two bag slots and missed the extra ones that
Bags and Belts unlocks. It now reads every unlocked slot, empty ones included.

### Fixed: G stopped moving after a turn ended with a skill selected

If a brother's turn ended with a skill still selected, without using or
cancelling it, `G` stopped walking the brothers who came after him, without a
word. If the next brother had that same skill, `G` could even use it on the
cursor tile. Now `G` walks unless the brother whose turn it is has a skill
selected, and it says so when the selected skill can't be used right now.

### In the stash and the market: what each item is

Item rows in the stash and the market used to give an item's condition as a
percentage. They now give what the tooltip gives: "Condition 52 of 80", the
ammunition left, and how long food keeps, "Spoils in 3 days". Stash rows also
say when an item is marked for repair or cannot be sold, and what you paid for
it when the game recorded the price. In the market, trade goods add the profit
or loss of selling them in this town, "Profit if sold here: 120 crowns", which
used to take a `V` on every row.

The stash counted its commands row as the first item, so the first real item
was "2 of" and the total was one too high. Now only the items that match the
current filter are numbered, and the commands row stays at the top without a
number.

### In the stash and the market: how much room is left

Buying and selling gave no sign of how full the stash was until a purchase
failed. Now entering the stash with `Page Up` or `Page Down`, in the character
screen or the market, first says how many of its slots are free. `Home` on the
commands row repeats it, and every purchase and sale says it along with your
new balance.

### In the market: the company's status with F2

`F2` now works inside a shop. It opens the company status and the wounded
brothers, with food, supplies and crowns, as a list you can read without
leaving the trade. `F2` or `Escape` brings you back to the same item or
confirmation you left.

### On the map: food counts the ground you march on

`F2` and the daily warning used to divide your food by the plain daily cost,
but the company eats more on some ground, so on hills or in the desert they
promised days you did not have. They now use what the company eats on the
ground it stands on, rounded as the game's own provisions tooltip does: "Food:
120. Daily use here: 15." The warning before a journey also counts each stretch
of the route by its own terrain, where you have seen it.

### On the map: the sonar hears what is on screen

The map sonar now pings only what a sighted player would see on screen. Walk
the map explorer's cursor with `Q`, `W`, `E`, `A`, `S` or `D`, or pan the view
with the arrow keys, and towns, camps, parties and battles start pinging as
they come into view and fall silent as they leave it. The zoom counts too: pull
the view back with `Page Down` and the sonar reaches further; bring it closer
and it covers less. Before, it reached a fixed distance, which at the normal
zoom took in things well past the top and bottom of the screen.

Your own company is the one exception: while the map explorer's cursor is away
from it, it keeps pinging wherever it is, so you never lose track of where you
left it. `L` follows the same rule and names only what is on screen. If
panning or zooming changes what is in view, it starts again from there.

### On the map: Shift+F and Shift+R cover the screen, like Ctrl+G

`Shift+R` now counts the roads over everything the screen shows, as `Ctrl+G`
does with the terrain, so it reaches farther the more you zoom out. `Shift+F`
names the footprints on screen that the company can see. With the map explorer
on, both are measured from the cursor instead of the company, and a road or a
trail on the cursor's own hex is said to be on the cursor tile. If the view has
been left behind and the company is not on screen, both say so, as `Ctrl+G`
does; `X` brings it back.

`Shift+F` could also name footprints at the very edge of sight that were still
under the drawn fog. It now stops where the fog begins, as the rest of the map
readouts do.

### On the map: X follows the company, and Shift keeps your zoom

With the map explorer on, `X` now does more than bring the cursor back to the
company: the cursor and the view stay with the company as it marches, the way
they do with the explorer off. Moving the cursor with `Q`, `W`, `E`, `A`, `S`
or `D` stops the following, and `X` starts it again. The explorer starts out
following the company.

Pressing `Shift` on the map no longer resets the zoom. Every combination with
`Shift`, such as `Shift+B` or `Shift+F`, used to undo the zoom you had chosen
with `Page Up` and `Page Down`. `X` still brings the normal zoom back.

### Installing over 1.6

Run `install.bat` from this release; it replaces the files installed by 1.6.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.6

Version 1.6 is mostly about the world map. You now hear how many men a party
has, who it is fighting and when it slips out of sight, how the land lies
around you, how far the map is zoomed, and how a settlement in the `L` list
stands with you. Battles between other parties get a sonar cue of their own,
and `Enter` on a caravan or a friendly patrol walks to it. In battle, an armed
attack says what else it would hit and why it hits. Starting a campaign is
easier too: origins read in full while you browse them, `V` explains every
option, and `Escape` steps back one page. Saves remain compatible with 1.5.

### In battle: what an attack reaches, and why it hits

With a skill armed, the cursor used to give only the hit chance on the hex you
aim at. Now it also says what else the attack reaches, right after the
percentage:

- An area attack such as Swing, Round Swing, Split, Thresh or a bomb says how
  many allies and enemies it would affect: "Affects 1 ally and 2 enemies".
  These attacks do not spare your own men, and now you hear it before you
  strike.
- A ranged shot says who stands where the arrow could go astray: "In the line
  of fire: 1 ally". Nothing is added when the way is clear.

`Shift+X` names those allies, each with his health. `Ctrl+X` reads why the hit
chance is what it is: every reason the game lists for and against it, such as
height, being surrounded, a shield or the distance.

### On the map: how many they are, and when they slip away

The map writes the number of men next to every party's name, and now you hear
it too: "Brigand Raiders, 8 strong". It is said in the `Shift+B` and `L` lists,
on the map explorer's hexes, and in the warnings when a party comes into sight
or closes in.

A hostile party that drops out of sight is now announced, briefly: "Brigand
Raiders, 8 strong, out of sight." A party that only flickers at the edge of
your vision for a moment is not reported. If it is the party you are chasing,
you also hear that the company is heading to where it was last seen, which is
what the game does: it walks on to that spot and stops, and takes up the chase
again if the party shows itself. `G` says the same during such a chase.

A step with `Q`, `W`, `E`, `A`, `S` or `D` now ends a chase, as a click on
open ground does. Before, the company kept turning back towards the party you
had been chasing.

### On the map: the lie of the land, with Ctrl+G

`Ctrl+G` describes the terrain around the company, over everything the screen
shows, in each of the six directions you walk: "North: hills. Northeast: mountains. Southeast and
south: plains. Southwest and northwest: sea." Directions that look the same are
said together, so the answer stays short. Sea and mountains are named even
when they cover only part of a direction, since they are what stops a march,
and ground you have not explored is only called unexplored. Since it covers
what is on screen, it reaches farther the more you zoom out. With the map
explorer on, `Ctrl+G` describes the land around the cursor instead. If the view
has been left behind and the company is not on screen, `Ctrl+G` says so; `X`
or `Shift` brings it back.

### On the map: the zoom, with Page Up and Page Down

`Page Up` and `Page Down`, and `+` and `-` on the numpad, zoom the map in and
out, and now you hear where they leave it: "Zoom 1.5". 1 is the normal view,
and the number grows as the map pulls back. At either end you also hear
"closest" or "farthest". Holding the key down says the zoom once, when you let
go.

`X` now brings the view home as well: besides putting the explorer's cursor
back on the company, it centres the map on it at the normal zoom, the way
`Shift` does in the game. Without the explorer, `X` does the same while it
reads the company's hex.

### On the map: the fog is where you see it

The game marks ground as explored a couple of hexes before it clears the fog
it draws there, and the mod used to go by that mark. So the map explorer could
name the terrain of a hex that a sighted player still sees under the cloud,
and `Ctrl+G` could name mountains no one can see yet. Now the edge of the
explored land is where the fog is drawn: the explorer says only "Unexplored"
for a hex under the fog, without its terrain, and `Ctrl+G`, roads and rivers,
`Z` and the explored share in `Shift+Z` all stop at that same edge.

### On the map: who a party is fighting

When two parties clash on the map, the game draws crossed swords over them and
a sighted player sees at a glance who is fighting whom. Now every party locked
in a battle says it after its name: "Brigand Raiders, 8 strong, fighting
Caravan". You hear it in the `Shift+B` and `L` lists, on the map
explorer's hexes and when a new enemy comes into sight, and `V` on such a party
starts with who it is fighting.

### On the map: battles have their own sonar cue

The map sonar has a new kind of ping: clashing swords where two parties are
fighting, one ping per battle however many parties are in it. It has its own
switch and cadence in the **Map sonar** screen of `Ctrl+F1`, its own entry in
the sound tutorial, and its own row in the `L` list, which names both sides.
The parties in the fight keep their usual allied or hostile pings as well.

### On the map: a settlement's standing in the L list

A settlement in the `L` list now says how it stands with you right after its
name: "Settlement, Jaderwall (Hostile)". It is the same word the `B` list
gives, from Hostile to Allied, and it tells you whether the gates will open
before you set off.

### On the map: shorter roads and trails, in the order you choose

The map explorer says the road, river and trails on every hex it crosses, and
they used to take a long sentence each. They are now short: a road reads "6 to
12 o'clock road", a junction "6 to 12 and 4 o'clock road", and footprints
"Trails of men at 12 and 6 o'clock".

A new setting in `Ctrl+F1`, **Map tile readout order**, picks what each hex
says first: the terrain, the road or the trails. If you sweep the map looking
for a road, put the road first and you hear it before anything else.

### On the map: Enter on a caravan or a friendly patrol

`Enter` on a party you are not going to fight used to be refused. Now it does
what a click does in the game: the company marches to where that party stands
right now. It does not follow the party, which walks on. If you are already
beside it, you are told so. This works in the `Shift+B` and `L` lists and on
the map explorer.

`Ctrl+Enter` still attacks an allied party, which breaks the alliance. While a
contract is active the game does not allow that, and the mod now tells you so
instead of quietly walking there.

### In town: contracts while one is under way

The game crashed when you opened, from the town list, an escort contract you
had already accepted. It now tells you the contract is under way and there is
nothing to settle yet. While you have a contract, the others in the list are
called locked, as the game greys them out, and opening one says you have to
finish the current one first, instead of showing an offer you cannot accept.
The list also catches up at once when you accept or decline a contract.

### New campaign: origins in full, and V on every option

While you browse the company origins, each one now says its name, whether it
is selected, its difficulty and its whole description. Before, you only heard
the description after choosing it, so comparing them meant choosing each in
turn. `Enter` chooses the origin you are on.

`V` in New Campaign explains the option you are on, with the same text the game
shows when you hover the mouse over it: each difficulty and starting-funds
level, each late-game crisis, permanent destruction, Ironman (which turns off
manual saving), the unexplored map, the seed and the company name.

`Escape` now goes back one page in New Campaign, as the game's own Previous
button does, and only leaves for the main menu from the first page. Before, it
always went straight back to the main menu, and a seed you had typed was lost.

### Menus: Home and End

`F1` in the menus has always said that `Home` and `End` jump to the first and
last entry, but they did nothing. They now work in the main menu, New
Campaign, Scenarios, Load and Save, Options, and their pop-up windows.

### Installing over 1.5

Run `install.bat` from this release; it replaces the files installed by 1.5.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.5

Version 1.5 makes the map sonar yours to switch on, and remembers how you
left it. The options window now keeps every choice between sessions, and its
sound tutorial teaches the map's sounds as well as the battlefield's. Contracts
say who pays and how hard they are, the factions screen is organised by house,
`Ctrl+B` names the allies around the cursor, and the screen after a battle now
reads everything a sighted player sees on it. Saves remain compatible with 1.4.

### The map sonar starts off, and Ctrl+S switches it

In 1.4 the map started pinging the moment a campaign loaded. Now it waits to
be asked: `Ctrl+S` on the map switches the whole sonar on or off, and the same
switch heads the **Map sonar** screen in `Ctrl+F1`, whose entry also tells you
whether it is on. The switches and cadences for each kind of ping are still
there underneath.

`L` does not depend on it. The list keeps naming what is around you, with its
own short cue, whether the pings are running or not.

If you are coming from 1.4, press `Ctrl+S` once on the map to hear it again.

### Your settings are remembered

Everything chosen in `Ctrl+F1` used to last only until the game closed. Now it
is kept: the battlefield feedback, the hit chance and roll, the map sonar's
switch, and each kind of ping with its cadence. The settings belong to you, not
to a campaign, so loading an old save never changes them.

### The sound tutorial teaches the map

The tutorial in `Ctrl+F1` used to stop at the battlefield. It now ends with the
map's six sounds: a settlement, a camp or ruin, an allied party, a hostile
party, your own company while the map explorer is away from it, and the cue
that places the row you choose in the `L` list. Each plays exactly as it does
on the map, and you can listen to them with the map sonar switched off.

### Contracts say who pays and how hard they are

A sighted player reads two things off every contract before opening it: the
banner of whoever is paying, and the skulls that rate its difficulty. Both are
now said after the contract's name in the town's list, and the contract's own
screens say the skulls after their title. The contract you are already on says
neither, as on screen.

### The factions screen is organised by house

The factions screen used to read every faction one after another, motto,
description and members included. It is now split into sections with
`Page Up` and `Page Down`: noble houses, settlements and, when the campaign has
them, city states. Each row is one faction and how it stands with you. A
settlement names the house that rules it, which the game otherwise only shows
as a banner on the map, and a house says how much it rules.

`V` opens what the game keeps in its side panel or behind the mouse: motto,
description, members with their titles, the places a house rules with how
their people feel about you, who rules a settlement, and the latest reasons the
relation went up or down. The renown row also says the figure the game shows
when you hover over it.

### In battle: allies around the cursor, and quieter rolls

`Ctrl+B` lists the allies standing next to the cursor's hex, each with his
weapon and clock direction: the companion of `Shift+B`, which lists the
enemies. Between them they cover everyone, so nothing is missed and nothing is
named twice. The man whose turn it is is left out.

`Ctrl+F1` has a new switch, **Hit chance and roll**, for players who only want
to hear whether an attack hit. With it off, the combat log drops the numbers,
and each blow of a multi-hit attack is still said on its own.

### The screen after a battle says everything on it

Each brother now says all four figures the game shows: kills, experience,
damage dealt and damage received. He also names any injury he took in the
fight, such as a broken nose or a cut arm.

`V` on a brother walks everything a sighted player can hover on his card: his
full portrait card, the level-up and light-wound marks with the days left to
heal, each injury and what it does, and each figure, with the damage split into
hitpoints and armour. `V` again goes back to the list.

The fallen are now said once, at the top, each with his figures. They used to
be named twice, the second time as if they had survived.

After a retreat or a defeat the list no longer offers loot you cannot take: it
says once that the battle yields none. And the exit button is called **Leave**,
as on screen.

### Fixed: V and Enter in the B list

If `L` had just pointed at something, opening the `B` list did not let go of
it: `V` described the radar's row instead of the place under the `B` cursor,
and `Enter` set off towards it. The open list now owns both keys.

### Installing over 1.4

Run `install.bat` from this release; it replaces the files installed by 1.4.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.4.1

A small addition to 1.4: recruits now say what they are wearing. Nothing else
changes, and saves remain compatible with 1.4 and 1.3.

### Recruits name the gear they come with

On the recruitment screen, a sighted player sees each candidate's weapons and
armor drawn on his portrait and weighs a recruit by them as much as by his
price. Now each candidate says the same thing out loud, after his wages:
"Equipment: Spear, Padded Surcoat." A man with nothing on him says so.

`V` now covers the gear too. Between the background and the traits, every item
he wears has its own entry with the game's full description: damage, armor,
weight, and so on. Only what the portrait shows is read; whatever he carries
in his backpack stays as unknown as it is to anyone looking at the screen.

The line you hear on opening the screen also changes order: the crowns and the
first candidate come first, and the keys to use come last.

### Installing over 1.4

Run `install.bat` from this release; it replaces the files installed by 1.4.0.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.4

Version 1.4 gives the world map a sound of its own. Towns, camps, allies and
hostiles ping from where they stand, so the map can be heard continuously
instead of asked about one keypress at a time; `L` names whatever is sounding,
and the camera now follows the cursor so that what is heard and what is on
screen are the same place. The companion app also stops asking to be looked
after: it has no window, and it opens and closes with the game. Saves remain
compatible with 1.3.

### The map has a sound of its own

Settlements, camps and ruins, allied parties and hostile parties now ping. Each
has its own recorded cue, and each is placed where the thing actually is: left or right of
the company by how far east or west it lies, a little higher or lower by how far
north or south, and quieter the further off it is. Several can sound at once, so
a town to the west and a warband to the east arrive as two sounds in two places
rather than as a list to be read. Each ping is given a quarter of a second to
itself before the next one starts, so a busy patch of map can still be counted
one sound at a time instead of running together.

The pings keep going while the game is paused. Standing still and listening is
how a map gets read by ear, and it was the one moment the company could afford
to spend on it.

`Ctrl+F1` has a new entry, **Map sonar**, with a switch and a cadence for each of
the four: 250, 500, 1000, 2000 or 5000 milliseconds between pings. All four start
on, one ping a second. The settings last for the session, as every other option
does.

What pings is what the company can see. A town or a camp has to have been
discovered, and a party has to be in sight — the same rule the spoken surveys
follow, so nothing is heard that could not be asked about. The camps and ruins
are the ones `B` lists as locations; the farms and mines hanging off every town
are not among them, since there are dozens of those and a ping each would bury
the one orc camp in scenery.

Towns, camps and ruins carry further than parties do. Once a place has been
found it stays on the map whether or not the company can see it from where it
happens to be standing, so it keeps pinging out to about twenty tiles, while a
party — which has to be in sight to ping at all — stops at twelve. In settled
country you will not notice, because only the nearest four of each kind ever
sound at once. On an empty frontier it is the difference between silence and a
bearing towards somewhere worth walking to.

### The camera goes where you are looking

While the map explorer is on, the camera follows the cursor. Walk it north and
the view walks north with it, so anyone watching sees the hex you are reading
instead of a company standing still while the keyboard clicks. The sonar comes
with it: what you hear is measured from the cursor rather than from the
company, so the pings describe the place you are looking at.

That leaves one thing the pings could no longer tell you — where you left the
company. It now has a ping of its own, with a cue of its own, heard only while
the cursor is away from it, and it stays audible however far you wander.

### The map says what it is pinging

A sonar can tell you that something is out there and roughly which way. `L`
names it. It walks whatever is sounding right now, nearest first, and
`Shift+L` walks back towards you. Each one is placed by a short cue in its own
direction as it is named, `V` reads its details the way `B` does — the
description, the buildings, how it stands with your company — and `Enter`
sends the company there, exactly as travelling from `B` does.

The list is built from what you can hear, measured from wherever you are
listening, so it never names something the sonar is not sounding and never
leaves out something it is.

### Fixed: the game could freeze on load, and sound like it had gone silent

If the mouse pointer happened to be outside the game's window when a campaign
loaded, the game stopped dead on its very first frame. No music, no ambience,
no sonar, no time passing — and yet the keyboard still answered, which made it
look like a sound problem rather than a frozen world. Moving the mouse once
over the window unfroze it.

It cannot happen now: a game that has never seen the mouse simply has no
tooltip to show, and carries on.

### The companion closes with the game, and has no window

Start it whenever you like: it waits for the game to appear, and it closes
when the game closes. Nothing is left running afterwards, so a second session
can no longer end up with two copies talking over each other. Starting it a
second time while one is already running only tells you so, and closes.

It also no longer opens a console window. There was nothing in it worth
reading, and it was the only way to shut the thing down. What it used to print
goes to `companion.log`, kept beside the record the uninstaller uses.

### Installing over 1.3

Run `install.bat` from this release; it replaces the files installed by 1.3.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.3

Version 1.3 is about the ground the company crosses. A march is now measured
before it is ordered — how far it is to walk, how much of it is road, the lands
and towns it passes, the hostiles beside it, and whether the food outlasts it —
and the map can be read inwards as well as outwards: the regions the campaign
holds, how much of each has been walked, and which towns lie near which. In
battle, the enemy is heard coming rather than only heard arriving. Saves remain
compatible with 1.2.

### Every march is measured

Ordering the company to a town twenty tiles off said one word and then nothing
until it arrived. Every travel order now carries its route: how far it is to
walk, how much of that is road, the rivers it crosses, the named lands it passes
through in the order it enters them, the towns it goes by, roughly how long it
takes, and the nearest known hostile the line of march runs past. If the larder
gives out before the road does, it says so.

`G` answers the same question at any point of a march — where the company is
going, how far is left, how long. `Shift+G`, or `Shift+Enter` on a list row,
measures a trip without ordering it, which is the question worth asking before
spending two game days on the answer. The time is spoken as an estimate.

The tile figure says "to walk", because a road bending around a lake is a third
longer than the straight line every list row counts.

### The regions you have explored, on Shift+Z

`Shift+Z` opens the campaign's named areas as a list. A row names the area, then
places it — the company's own region says where inside it, the rest give distance
and bearing — then what it is known to hold, then how much of it has been
explored and which way the rest of it lies. Fog of war had no readout at all
before this, and it is the one thing a sighted player takes off the map at a
glance.

`V` or `Enter` opens a region's known settlements and locations as a sub-list,
where `Enter` travels. Page Down/Page Up switch between land and sea. A region
without a single explored tile is not listed, and the places counted are the ones
`B` would already list.

### Which towns lie near which, on N

Everything the mod said about the map was measured from where the company is
standing, and so it was true only until the next march. `N`, on any row of `B` or
`Shift+B`, anchors the list on the focused place instead: the settlements nearest
to *it*, each with a compass bearing and the length of the real road between
them. Two towns with no land route between them say so.

`N` again on a neighbour moves the list onto that town, which is how a chain of
towns is followed across the map without moving the company; `Escape` walks back
out one town at a time. The anchor need not be a town — `N` on a bandit camp
answers "which town is that near". Only discovered settlements are listed, and
the road is counted only where the company has been.

### A settlement says how it stands with you

A town's details used to read out two unlabelled "Relations: Friendly" lines,
because vanilla leaves whose standing it is to the banner drawn beside it. They
now name the faction, say whether it is the people living there or the house that
rules them, and carry the same 0 to 100 figure the factions screen shows. The one
word also rides on the row itself in `B` and in the neighbours list, since the
standing is what decides whether the gate opens at all.

The details header also names what is being inspected and counts its rows;
several keystrokes down a sub-list, "Details" answered neither whose nor how
many.

### Tracks name who left them

`Shift+F` reported a number that summed sprites, so one party crossing three hexes
and three parties crossing one both said "3 tracks to the northeast" — a figure
nothing could be decided on, when the identity decides everything. It now groups
the tracks by party and reports the directions each was found in. The Lookout
still decides whether you hear the exact party or only its family.

### Attacking a party you are allied with, on Ctrl+Enter

Robbing the caravan of a faction on good terms with you was a mouse-only action.
`Ctrl` held with `Enter` now orders it, and the cue names whose goodwill is being
spent — it is the one order on this map that cannot be taken back. It is refused
while a contract runs, exactly as the mouse is.

### The map's own objectives are listed

`B` has a fourth category: what the map is pointing at. It holds the destination
of the active contract, whatever kind of place that is, and the party being
escorted.

### Company status names the ground's price in rations

The company eats more in the mountains and more again in the desert, and the days
of food remaining ignore it. The ground now gets a row of its own, and only when
it costs more.

### The formation is walked as a field

The battle order was a single list of 27 slots, and a slot said where it was
before it said who was standing there. It is a field now, oriented as the ground
it turns into: the front line on the company's right, the back line and the
reserve to its left, nine positions running north to south in each. `Q`, `W`,
`E`, `A`, `S` and `D` are the same six hex neighbours the tile cursor walks in
battle, and a step off the edge is refused rather than half-taken.

A slot says who stands in it, his level and what he carries in both hands, on his
head and on his body, before it says where that is; the line is named only when
the cursor crosses into another one. Up/Down still walk all 27 slots in order.
While the character screen is open it also swallows `Q`, `W`, `E` and `S`, so the
world map behind it can never pan.

### The armed skill answers first

With a skill armed, the hit chance was the last thing the tile readout said,
after the ground, the unit, its health, its morale and its bearing — the one
number the skill was armed to ask about, arriving after everything the player was
going to interrupt through. It leads now, and it leads alone: "valid target" in
front of a percentage added nothing to the percentage. A target that cannot be
hit still says so, and says it first.

### The enemy is heard coming

The game logs what a unit does when it gets there and nothing about crossing half
the field to do it, so a line of brigands closing in was silent until it struck.
Every unit you do not command now reports its own move as it ends: "Brigand
Raider with Short Sword moves 3 tiles toward Hans." The count is the ground
gained, so a charge stopped after two tiles by a spear wall reports two. The name
is the nearest unit on the other side, with *toward* or *away from* according to
whether the move closed or opened that distance.

Units hidden from you neither report nor are named, and the lines share the combat
log's queue, so any cursor key clears a backlog when a whole warband moves at
once.

### Fixed

`Shift+T` took the game down with it instead of reading the state of the camp.

### Installing over 1.2

Run `install.bat` from this release; it replaces the files installed by 1.2.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.2

Version 1.2 has two headline changes. The battlefield now answers with sound as
well as with words: the unit under the cursor, the ground it stands on and the
dead lying on it each have a cue of their own, and a new window inside the game
teaches them and lets you choose how much of them you want. And the world map
names the ground itself — the region the company is crossing, and where in that
region it stands — so a campaign can be navigated by place names rather than by
counting tiles. Saves remain compatible with 1.1.

### The cursor sounds the unit under it

Focusing a visible combatant now also plays a positional tactical-sonar cue. It
places the unit, says whether it is an ally or an enemy, and says when it acts.
Hidden units are never revealed.

The ground has its own cues: higher ground, lower ground, hexes nobody can stand
on, and bodies lying on the field. They sound whether or not a unit is standing
there, and everything one hex has to report is heard as a single sound.

Sound arrives while the cursor is still moving, which is what makes it worth
having next to speech: a line of enemies, a slope or a wall can be swept and
understood without waiting for a sentence per hex. Every parameter of the cues can
be adjusted in `companion/sonar.json` without rebuilding, and the new options
window can turn the spoken half of the doubled facts off.

### The map is named, not just measured

`Z` reads the region the company stands in and where it stands within it, using
eight compass directions — for example, "East of Glaucious Domain." In the `M` map
explorer it reads the cursor tile instead, so a region remains useful for
orientation even where it holds no settlements. Regions are only named on explored
ground.

Travel announces the same reading when the company crosses into another region or
into another sector of the one it is in, so the map is heard as a set of named
areas that the company moves through rather than as a distance from the last
town. Every row in `B` names the region and sector of the place it lists, which
places settlements, locations and landmarks on that same map by name.

### Morale is played, not synthesized

The five morale states are now recordings, in `companion/sounds/`. A file that is
missing or unreadable costs the recording and never the cue.

### Mod options and a sound tutorial, on Ctrl+F1

`Ctrl+F1` opens a mod options window in combat and on the world map: Up and Down
walk the settings, Left and Right change one, Escape closes.

The first setting chooses what the tile cursor answers with — sounds and speech,
sounds only, or speech only — for the facts that are carried both ways. Explicit
inspection with `V` and `Shift+V` is never affected.

The window also opens a sound tutorial that plays each cue on its own, so they can
be learned away from a battle. Up and Down walk the sounds, Space plays one.

Every in-game list now says that `F1` answers "which keys work here".

### The turn order names what each enemy carries

`Tab` now names each enemy's weapon along with his place in the queue. Unarmed
enemies keep their bare name.

### A shop's comparison brother answers in one breath

Left and Right (and `A`/`D`, `Tab`) in a shop used to re-read the whole focused
row to deliver one changed name. They now speak the new brother and what he
already wears in the focused item's slot, and nothing else. Up and Down still
speak the full row.

### Battles between other parties are announced

Two parties that meet away from the company and fight it out were shown by nothing
audible at all. Such a battle is now announced: who fell upon whom, and how far
off it is. A party allied with the company is named as the ally it is.

### Installing over 1.1

Run `install.bat` from this release; it replaces the files installed by 1.1.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.1

Version 1.1 makes battlefield decisions faster and adds two practical
world-map tools. Saves remain compatible with 1.0.0.

### Faster, focused combat inspection

The tactical cursor now includes morale when announcing visible units. Armed
enemies are named with their main-hand weapon when moving the cursor, cycling
enemies, listing nearby threats, or inspecting a unit. Unarmed enemies remain
identified without a misleading weapon label.

New shortcuts read individual parts of the unit under the cursor without opening
the full inspection list:

- `Shift+E`: equipment.
- `Shift+F`: active effects.
- `Shift+D`: damage range, armour damage, head-hit chance and vision.
- `Shift+A`: bag slots 1 and 2, including empty slots.
- `Shift+W`: body and head armour, with item names and current/maximum durability.
- `Shift+T`: turn timing and current/maximum fatigue.

`Shift+S` now reads the active brother's usable skills, their costs and whether
each can currently be used, replacing the former `K` shortcut. The unmodified
Q/W/E/A/S/D movement cluster is unchanged.

### Roads can be surveyed at a glance

`Shift+R` counts discovered road segments inside the company's current vision,
groups them by direction and says whether the company is standing on a road. The
scan respects fog of war, while plain `R` continues to open factions and
relations.

### The current map seed can be copied

The world-map pause menu now starts on the campaign's map seed. Pressing Enter
copies it to the Windows clipboard and confirms the copy aloud.

Campaigns whose saves contain no seed explicitly announce “Map Seed:
Unavailable” instead of silently omitting the information.

### Installing over 1.0.0

Run `install.bat` from this release; it replaces the files installed by 1.0.0.
Saved games are never touched, and `uninstall.bat` still leaves the game as it
came.

## 1.0

Version 1.0 marks the complete campaign milestone: company creation, management,
contracts, travel, tactical combat, rewards, saving and loading on the surfaces
the game provides, and the end of a campaign can all be played by ear without a
mouse. The nine practice battles provide a safe, repeatable place to learn the
tactical controls.

### Ground items can be found and recovered during battle

The tactical cursor now names every item physically lying on a discovered hex.
These are the game's live `tile.Items`: weapons, shields and other objects that a
brother standing there can equip or put in his bag during battle. Items retained
only inside `Corpse.Items` remain post-combat loot candidates and are not falsely
described as recoverable from the ground.

`P` opens the pickable objects under the active brother as a short list. Up/Down
selects one and Enter moves it to the backpack through the native ground-inventory
endpoint, preserving Action Point costs, Quick Hands, capacity checks and rollback.
F1 includes both the battlefield shortcut and the controls of the open list.

Verified in game with NVDA.

### The world map warns, guides and respects what is still hidden

A hostile party already in sight now announces again when it crosses the closing
distance bands at six, four and two tiles. The alerts have hysteresis, speak only
the most urgent party per scan and use the FIFO event channel, so a threat cannot
disappear into silence or repeatedly shout while pacing one threshold.

Roads are read with the directions they run from X, the map explorer and its V
list, and when the company walks onto or off one. The same implementation covers
rivers. Roads were verified in every readout; no river could be found during the
final audit, so its equivalent wording remains an explicitly non-blocking
verification gap. Undiscovered road segments stay hidden.

`Shift+F` counts the tracks inside the company's current vision and groups them by
north, northeast, southeast, south, southwest and northwest. Plain `F` retains
the game's show/hide-tracking action. Known landmarks accept Enter as an ordinary
approach order, while landmarks attached to undiscovered settlements remain out of
the lists and every other readout. Place rows now start with the useful rendered
name instead of repeating a category the list header already announced.

All reproducible paths above were verified in game with NVDA.

### The map speaks upkeep, confirmations and the numbers behind a deal

The daily settlement of food and wages now says who went hungry or unpaid, how
many days of food remain when supplies are low, and whether tomorrow's payroll is
covered. Both failure paths were forced and verified by ear.

F2 now has Company Status and Wounded Brothers categories. It reports payroll
coverage, total repair time and tools, total treatment time and medicine, and the
individual recovery time of every wounded man. Enter on an active contract or
ambition follows the game's own confirmation and consequence path; abandoning an
ambition and the expanded F2 readouts were verified in play.

Every otherwise unknown `dialog_screen` now owns the keyboard and is announced,
instead of sounding like a frozen game. Market rows carry both the town's price
and the item's base worth; provisions and trade goods in the company stash also
name their recorded purchase price when one exists.

### Practice battles and shorter tactical checks

The Scenarios screen is now a keyboard list of the nine prepared battles with
their names and descriptions, followed by separate Play and Cancel entries.
Selecting a row never starts it by accident. Starting a scenario also clears the
hidden menu cursor before tactical input begins.

Repeated battlefield checks are shorter: V keeps identity, health, armour,
equipment, morale, timing and effects; T reports only Action Points and fatigue;
and the combat log preserves the rendered sentence while compressing its standard
chance-and-roll suffix. The shorter place lists, scenarios and tactical hand-off
were verified in game with NVDA.

### Scope deliberately left after 1.0

The taxidermist cursor, ingredient list, guards and craft action are implemented,
including the Blazing Deserts building variant, but a real craft could not be
reproduced for final auditory confirmation. It remains documented rather than
holding back the complete campaign. Saving and loading during battle are not
offered by Battle Brothers itself.

Key remapping, configurable verbosity, positional sonar and a persistent
destination beacon are quality-of-life and orientation work scheduled after 1.0.
Accepting a settlement contract still requires leaving and re-entering the town to
refresh the accessible contract list.

### Installing over 0.9

Run `install.bat` as before; it replaces what 0.9 installed. Saves are never
touched, and `uninstall.bat` still leaves the game as it came.

## 0.9

Three of the four buildings that still answered "not accessible yet" now have a
cursor, the tile cursor reads the ground it lands on, `F1` answers "which keys
work here" from inside the game, and the attribute half of every level up stops
being lost in silence.

### New: harbor, training hall and taxidermist

The **harbor** is the one whose absence changed how a campaign had to be played:
booking passage is the map's only fast travel and it was mouse-only. Up/Down walk
the destinations, `V` opens the destination's own description, and `Enter` asks to
confirm before a second `Enter` pays and sails — sailing cannot be undone and
lands the company somewhere else. Each row also carries the owning faction and the
bearing and distance, both of which a sighted player has from the map, and which
together make the fare legible: it is distance times company size. A destination
still under fog says so instead of giving a bearing. When the harbor refuses —
you are escorting a caravan — the reason is spoken.

The **training hall** lists your whole roster, not just the men who can train.
Vanilla quietly drops the ones who cannot, and a short list read aloud sounds like
men gone missing, so those men are listed with the reason: too experienced, already
training, or a slave the manhunters will not school. `Enter` opens the three paid
lessons, a second `Enter` pays, `V` reads what a lesson teaches. Your purse is
checked before the game is called, because the game's own guard was the greyed-out
button and nothing else.

The **taxidermist** was unreadable: its ingredients are icons whose only text
lives in a mouse-over tooltip, and a greyed-out recipe gave no reason. Up/Down now
walk the recipes with their cost and, when one cannot be made, why not; `V` opens
the description and the ingredients, each with how many are still missing; `Enter`
opens the craft action and a second `Enter` pays for it. As with the temple,
crowns and ingredients are enforced before the game is called.

The **barber** is answered honestly rather than promised for later: it only swaps a
man's sprite — no cost, no effect in play — so there is nothing to describe, and
the mod says that instead of staying silent.

### New: F1 lists the keys that are live where you are standing

The mod owns some thirty keys across a dozen surfaces, and they lived only in the
README — unreachable from inside the game, which is exactly where one is
forgotten. `F1` opens the keys for the surface you are on as an ordinary
navigable list: the battlefield, the map, the market, a confirmation dialog, 21
contexts in all, resolved in the same order the key handling itself uses, so the
help always describes the surface that would receive your next keystroke. It
closes on any other key, which then goes on to do its job. The rows are
translatable strings like every other, so a translation covers the help too.

### New: the tile cursor reads height, zone of control and what a step costs

Three things the game always knew and only ever showed on screen. For every hex
the tactical cursor lands on:

- **Height** relative to the active brother. High ground is hit chance and reach
  in this game, and it was the one property of the ground that was unavailable by
  ear. It opens the readout, in the same breath as the terrain, and stays silent
  when you are level with the tile.
- **Enemy zone of control** — the same count the AI reads before deciding whether
  disengaging is safe. Standing there means a free attack for each of them the
  moment you walk away.
- **What walking there would cost** in action points and fatigue, the same preview
  a mouse hover draws. It says nothing with a skill already armed, where the
  target preview answers the question, and nothing on an occupied or undiscovered
  tile. The cursor can never cancel an armed skill.

Zone of control and cost close the readout, after everything it already said, so
sweeping hexes by ear stays as fast as it was.

### New: spending the attribute half of a level up

A level grants two things, spent separately: the attribute increases and the perk
point. Only the perk half had a keyboard route — the other half lived in a popup
behind the portrait's level label, reachable with the mouse alone. Every attribute
increase the company earned was therefore lost, and `F2` could report a man as
waiting to level up with an empty perk tree and nothing left to do.

**This changes a key you learned in 0.8.** `Enter` on the character screen's
identity row no longer renames the man directly; it opens a short menu — where
vanilla draws its star, next to the name and the level — with the level up first
and renaming second. The level-up entry appears only while the man really has
increases to spend, and never in battle or for a guest, the two exclusions vanilla
makes.

Choosing the increases is a modal list, like the dismissal confirmation and for
the same reason: it cannot be undone by anything short of loading a save. `Enter`
chooses or unchooses a row and nothing is spent until you activate the entry that
applies them, which reads the three attributes back and says it is permanent
before you commit. `Escape` discards. That is more permissive than vanilla, which
kills its `+` button on the first click.

### The character sheet grows weapon rows and talent stars

Two readouts a sighted player gets for free: the four weapon-dependent rows
vanilla prints under ranged defense, and the **talent stars** on the eight
attributes that grow on level up. The stars decide who to hire, arm, train and
spend perks on, and until now they were spoken only inside a level up — too late
for any of those.

### Settlements speak their situations

A good harvest that halves food prices, a siege, ambushed trade routes: vanilla
draws these in the corner of the town screen for everyone to see and they had no
voice at all. The town screen now names how many there are and reads each one. On
the world map they are gated behind the Agent follower, and `V` in the `B` survey
honours that gate exactly as the game does. The survey also names each
settlement's owning faction — the banner, in words.

### F2 says what each man owes, and lost two rows

The company status now names which half of a level each man still owes — the
attribute increases or the perk point — instead of one ambiguous sentence that
could never reach zero.

`Enter` on the **ambition** row abandons the ambition, through the same path and
the same guards as the mouse-only click on the banner.

Two rows are gone. The speed row answered "what speed is it now?", but pausing
and the `1`, `2` and `3` keys have announced every speed change as it happens
since the release that added the row. And "no one is waiting to level up" was the
empty case of the level-up rows — an empty list says that best by not being there.

### Menus and towns answer on the key press

Every cursor over the main and pause menus, the settlement screen and its
building dialogs used to wait for the key *release* before announcing the row it
had moved to, so a long building or item list was "press, lift, then hear it" —
dead time on surfaces that are nothing but list navigation. Those cursors now
speak on the press, debounced so that holding a direction key walks the list at a
deliberate cadence instead of doing nothing.

`Enter` deliberately stays on the release: it opens text fields — the company
name, the name prompt when saving — and once a field has focus the engine routes
the keyboard straight to it, so acting on the press opened and closed the field
inside a single tap and nothing could be typed. The movement keys are where the
latency actually was.

### Fix: Retire's confirmation dialog was a trap

Retire was reachable and its end screen already worked, but its confirmation
announced nothing, the cursor kept driving the buttons behind it, and a second
`Enter` stacked a second popup. `Escape` was worse than useless: it closed the
pause menu underneath and left the dialog hanging on screen — a live "Ok" one
keystroke away from ending a campaign you had just backed out of. The dialog is
now announced, owns the keyboard while it is up, and `Escape` cancels it properly.

### Fix: the loot tooltip told you to right-click

`V` on a piece of loot on the post-combat result screen ended with "right mouse
button: take item" — an instruction that is false there, where loot is taken with
`Enter`. The mod has stripped those mouse-hint rows from tooltips for a while, but
the result screen was missing from the list of places it did so. Rows carrying a
meaningful icon, like the lock or the warning, are untouched.

### Fix: direction keys walked the company under a confirmation dialog

With a confirmation dialog on screen, the world map's direction keys still moved
the company underneath it. They now stay quiet until the dialog is answered.

### Installing over 0.8

Run `install.bat` as before; it replaces what 0.8 installed. Saves are never
touched, and `uninstall.bat` still leaves the game as it came.

## 0.8

Four changes on top of 0.7: three world-map improvements, one item-loss fix.

### New: places and enemies announced as they come into sight

Until now the only way to learn that a city, camp or landmark existed was to open
the B survey and re-check it by hand — a sighted player sees it the moment it
scrolls into view. The mod now watches the same fog-of-war tests the survey uses
and speaks a sighting as it crosses that line, with no list open.

- Settlements, locations and landmarks announce **once**, the first time they are
  seen.
- **Enemy parties** re-announce every time they come back into sight, the way a
  sighted player watches them reappear. Allies and neutrals stay silent, matching
  the vanilla discovery sound, which never plays for them either.
- Several sightings in the same scan collapse into a short count instead of
  reading every row.

### Footprint headings on every cursor readout

`X` and the `Q/W/E/A/S/D` cursor steps used to read footprints by family only;
the direction a trail ran cost opening the `V` list — too slow between marching
steps or while sweeping hexes. Every cursor readout now carries the trail
directions: `X` in either explorer mode, and each directional step. `X` also
works with the map explorer **off**, reading terrain and trails on the company's
own hex; it did nothing of ours there before.

### Company status moved from G to F2

**This changes a key you learned in 0.7.** The map explorer's own `G` (send the
company to the cursor tile) made the company readout unreachable while the
explorer was on. `F2` carries no native binding and no ambiguity in either mode.

### Worn equipment in Shift+V

`Shift+V`'s per-unit inspection was missing worn equipment — the one sheet fact
you could not get for an enemy or ally without the character screen, which is
player-only. The new equipment row uses the character sheet's own wording, and
`V` on it opens a nested list to browse each piece.

### Fix: moving an item from a brother's bag to the stash could destroy it

"Move to stash" on a backpack row emptied the bag slot but never stored the item,
and still reported success — anything moved that way was silently lost. Vanilla
never hits this path, because a mouse drag always names the stash slot it dropped
on. Now routed through the null-tolerant path the game already uses for
equipment-to-stash.

### Installing over 0.7

Run `install.bat` as before; it replaces what 0.7 installed. Saves are never
touched, and `uninstall.bat` still leaves the game as it came.

The installer also refuses to install a mod and a companion app from different
releases — the mismatch that would otherwise leave you with an older voice — and
says which half is stale instead of installing the pair.

## 0.7

First public release: the installer, the packaged companion app and the
documentation. See the README for everything the mod covers.
