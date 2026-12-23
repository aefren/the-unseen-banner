using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace TheUnseenBanner.Companion
{
    /// <summary>
    /// Every string added by the mod lives here. Game text is passed in already
    /// localized from the rendered DOM and is only interpolated into these phrases.
    /// English defaults are compiled in; a translation is a plain-text file
    /// <c>lang/&lt;code&gt;.lang</c> next to the exe ("key = value" per line, "#"
    /// comments, UTF-8), selected by <see cref="Init"/>. Missing keys fall back to
    /// English, so partial translations are safe. Game text itself is always read
    /// already-localized from the DOM/Squirrel and never passes through this class.
    /// </summary>
    internal static class L10n
    {
        internal const string DefaultLanguage = "en";

        private static Dictionary<string, string>? _overrides;

        internal static void Init(string languageCode)
        {
            _overrides = null;
            if (string.IsNullOrEmpty(languageCode) ||
                string.Equals(languageCode, DefaultLanguage, StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                string? dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string path = Path.Combine(Path.Combine(dir ?? ".", "lang"), languageCode + ".lang");
                if (!File.Exists(path))
                {
                    Console.WriteLine($"[L10n] Language file not found: {path}. Using English.");
                    return;
                }

                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (string rawLine in File.ReadAllLines(path))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line[0] == '#') continue;

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    if (key.Length > 0 && value.Length > 0)
                        map[key] = value;
                }

                _overrides = map;
                Console.WriteLine($"[L10n] Loaded {map.Count} strings from lang/{languageCode}.lang.");
            }
            catch (Exception e)
            {
                _overrides = null;
                Console.WriteLine($"[L10n] Could not load language '{languageCode}': {e.Message}. Using English.");
            }
        }

        /// <summary>Translated string for <paramref name="key"/>; the key itself when
        /// unknown, so a typo is audible instead of silent.</summary>
        internal static string T(string key)
        {
            if (string.IsNullOrEmpty(key)) return key;

            if (_overrides != null && _overrides.TryGetValue(key, out string? value))
                return value;
            return English.TryGetValue(key, out value) ? value : key;
        }

        /// <summary>The string for a key, or null when neither the translation nor the
        /// English default defines one. For callers that have a second key to try
        /// before giving up; <see cref="T"/> is the right choice everywhere else,
        /// because falling back to the key itself keeps a line audible.</summary>
        internal static string? Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            if (_overrides != null && _overrides.TryGetValue(key, out string? value))
                return value;
            return English.TryGetValue(key, out value) ? value : null;
        }

        /// <summary>As <see cref="T"/> plus <see cref="string.Format(string,object[])"/>.
        /// A malformed translation degrades to the unformatted string, never throws.</summary>
        internal static string F(string key, params object[] args)
        {
            string format = T(key);
            try { return string.Format(format, args); }
            catch (FormatException) { return format; }
        }

        private static readonly Dictionary<string, string> English = new(StringComparer.Ordinal)
        {
            ["companion.loaded"] = "The Unseen Banner, version {0}, loaded.",
            ["companion.already_running"] = "The Unseen Banner is already running.",
            ["menu.main"] = "Main menu. {0}.",
            ["menu.screen"] = "{0}. {1}.",
            ["menu.option.selected"] = "{1}: {0}, selected.",
            ["menu.option.not_selected"] = "{1}: {0}, not selected.",
            // A company origin in New Campaign: name and state, then its difficulty, then
            // the game's own description. The difficulty is drawn as one to three skulls
            // with no text, so these words are the mod's; Random shows none and gets none.
            ["menu.origin.selected"] = "{0}, selected.",
            ["menu.origin.not_selected"] = "{0}, not selected.",
            ["menu.origin.difficulty.easy"] = "Difficulty: easy.",
            ["menu.origin.difficulty.medium"] = "Difficulty: medium.",
            ["menu.origin.difficulty.hard"] = "Difficulty: hard.",
            ["menu.checked"] = "{0}, checked.",
            ["menu.not_checked"] = "{0}, not checked.",
            ["menu.value"] = "{1}: {0}.",
            ["menu.editing"] = "{1}: {0}. Editing.",
            ["menu.previous_banner"] = "Previous banner.",
            ["menu.next_banner"] = "Next banner.",
            ["menu.banner"] = "Banner {0}.",
            ["menu.map_seed"] = "Map seed: {0}. Press Enter to copy the seed to the clipboard.",
            ["menu.map_seed.unavailable"] = "Map seed unavailable. This campaign does not contain a stored map seed.",
            ["menu.map_seed.copied"] = "Map seed {0} copied to the clipboard.",
            ["menu.map_seed.copy_failed"] = "The map seed could not be copied to the clipboard.",
            // Scenarios: the main menu's prepared tactical battles. The description is
            // what the row is for — it says what the battle teaches and how hard it is —
            // so it is spoken with the name, the way a company origin is. Selecting a row
            // is what the cursor does by standing on it; Play is a button of its own,
            // past the last scenario, so no single keystroke starts a fight.
            ["menu.scenario.screen"] = "Scenarios. {1} entries. Use Up and Down to review; the last two entries are Play and Cancel.",
            ["menu.scenario"] = "{0}.",
            ["menu.scenario.detail"] = "{0}. {2}",
            // Load / Save campaign screens.
            ["menu.button.disabled"] = "{0}, unavailable.",
            ["menu.campaign.screen"] = "{0}. {1}",
            ["menu.campaign.screen.one"] = "1 save game.",
            ["menu.campaign.screen.count"] = "{0} save games.",
            ["menu.campaign.screen.empty"] = "No save games.",
            ["menu.campaign"] = "{0}",
            ["menu.campaign.selected"] = "Selected.",
            ["menu.campaign.disabled"] = "Unavailable.",
            ["menu.popup.delete"] = "Delete {0}? Choose Cancel or Ok.",
            // Retiring ends the campaign for good, so the warning read out is the
            // game's own wording ({0}), not a paraphrase. {1} is the dialog title.
            ["menu.popup.retire"] = "{1}. {0} Cancel is focused. Use Up and Down to choose Cancel or Ok, Enter to take it, Escape to cancel.",
            ["menu.save.name_prompt"] = "Type a name for the save, then press Enter to confirm or Escape to cancel.",
            // Options screen. Game-owned labels (tabs and setting names) arrive
            // from the rendered DOM; only the connective speech lives here.
            ["menu.options.screen"] = "{0}. {1} tab. Up and down move, left and right adjust, Enter activates, Escape goes back.",
            ["menu.options.tab"] = "{0} tab, selected.",
            ["menu.options.value"] = "{0}: {1}.",
            ["menu.options.percent"] = "{0}: {1} percent.",
            ["menu.options.applied"] = "Options applied.",
            ["event.screen"] = "{0}. {1}",
            ["event.screen.skulls"] = "{0}, {2}. {1}",
            ["event.option"] = "Option {1} of {2}: {0}",
            // Generic native tooltips (phase 2.1). Their visible game text arrives
            // verbatim from the rendered DOM; only labels for known image-only
            // semantics belong to the mod and therefore live in L10n.
            ["tooltip.content"] = "{0}",
            ["tooltip.detail"] = "{0} Detail {1} of {2}.",
            ["tooltip.details.group"] = "Details",
            ["tooltip.details.one"] = "1 detail available. Press V.",
            ["tooltip.details.many"] = "{0} details available. Press V.",
            ["tooltip.unavailable"] = "No details available.",
            ["tooltip.icon.action_points"] = "Action points",
            ["tooltip.icon.ambition"] = "Ambition",
            ["tooltip.icon.ammunition"] = "Ammunition",
            ["tooltip.icon.armor_body"] = "Body armor",
            ["tooltip.icon.armor_damage"] = "Armor damage",
            ["tooltip.icon.armor_head"] = "Head armor",
            ["tooltip.icon.bonus"] = "Bonus",
            ["tooltip.icon.brothers"] = "Brothers",
            ["tooltip.icon.camp"] = "Camp",
            ["tooltip.icon.cancel"] = "Cancel",
            ["tooltip.icon.chance_to_hit_head"] = "Chance to hit the head",
            ["tooltip.icon.condition"] = "Condition",
            ["tooltip.icon.contract"] = "Contract",
            ["tooltip.icon.crowns"] = "Crowns",
            ["tooltip.icon.daily_wages"] = "Daily wages",
            ["tooltip.icon.damage"] = "Damage",
            ["tooltip.icon.days_wounded"] = "Days wounded",
            ["tooltip.icon.direct_damage"] = "Damage ignoring armor",
            ["tooltip.icon.documents"] = "Documents",
            ["tooltip.icon.experience"] = "Experience",
            ["tooltip.icon.fatigue"] = "Fatigue",
            ["tooltip.icon.food"] = "Food",
            ["tooltip.icon.health"] = "Health",
            ["tooltip.icon.height"] = "Height",
            ["tooltip.icon.hit_chance"] = "Hit chance",
            ["tooltip.icon.initiative"] = "Initiative",
            ["tooltip.icon.kills"] = "Kills",
            ["tooltip.icon.left_mouse_button"] = "Left mouse button",
            ["tooltip.icon.level"] = "Level",
            ["tooltip.icon.locked"] = "Locked",
            ["tooltip.icon.medical_supplies"] = "Medical supplies",
            ["tooltip.icon.melee_defense"] = "Melee defense",
            ["tooltip.icon.melee_skill"] = "Melee skill",
            ["tooltip.icon.morale"] = "Morale",
            ["tooltip.icon.negative"] = "Negative",
            ["tooltip.icon.positive"] = "Positive",
            ["tooltip.icon.ranged_defense"] = "Ranged defense",
            ["tooltip.icon.ranged_skill"] = "Ranged skill",
            ["tooltip.icon.relations"] = "Relations",
            ["tooltip.icon.resolve"] = "Resolve",
            ["tooltip.icon.right_mouse_button"] = "Right mouse button",
            ["tooltip.icon.ctrl_right_mouse_button"] = "Control plus right mouse button",
            ["tooltip.icon.shield_damage"] = "Shield damage",
            ["tooltip.icon.sight"] = "Sight",
            ["tooltip.icon.special"] = "Special",
            ["tooltip.icon.tools"] = "Tools and supplies",
            ["tooltip.icon.warning"] = "Warning",
            // Narrative body as a re-readable list entry above the options
            // (phase 4.5): read verbatim when the player navigates onto it.
            ["event.body"] = "{0}",
            ["event.body.skulls"] = "{1}. {0}",
            // Tactical tile readout (phase 3.2). Terrain names keyed by the
            // engine's TerrainType enum (see config/tactical.nut).
            ["tile.unexplored"] = "Unexplored tile.",
            ["tile.level"] = "Height level {0}.",
            ["tile.concealment"] = "Hides anyone inside from sight at a distance.",
            ["tile.retreat"] = "Retreat edge. A character here can leave the battle immediately.",
            ["tile.crossing"] = "Terrain cost: {0} action points and {1} fatigue.",
            ["tile.terrain.0"] = "Impassable",
            ["tile.terrain.1"] = "Paved ground",
            ["tile.terrain.2"] = "Flat ground",
            ["tile.terrain.3"] = "Rough ground",
            ["tile.terrain.4"] = "Forest",
            ["tile.terrain.5"] = "Rocks",
            ["tile.terrain.6"] = "Swamp",
            ["tile.terrain.7"] = "Sand",
            ["tile.terrain.8"] = "Shallow water",
            ["tile.terrain.9"] = "Deep water",
            ["tile.empty"] = "empty",
            ["tile.self"] = "{0}, your active man",
            ["tile.ally"] = "ally {0}",
            ["tile.enemy"] = "enemy {0}",
            ["tile.object"] = "{0}",
            ["tile.health"] = "health {0} of {1}",
            ["tile.morale"] = "Morale: {0}",
            ["tile.corpse"] = "Corpse: {0}",
            ["tile.ground.one"] = "Ground item: {0}",
            ["tile.ground.many"] = "Ground items: {0}",
            ["combat.ground.item"] = "{0}. Move to backpack: {1} Action Points.",
            ["combat.ground.position"] = "Item {0} of {1}.",
            ["combat.ground.opened"] = "Ground items. {0} Use Up and Down to choose; Enter takes the focused item; P or Escape closes.",
            ["combat.ground.none"] = "Ground empty. Page Up for backpack, Page Down for equipment.",
            ["combat.pack.ground"] = "Ground, {0}. Item {1} of {2}.",
            ["combat.pack.equip"] = "Equip {0}. {1} action points. Enter to confirm.",
            ["combat.pack.store"] = "Move {0} to backpack. {1} action points. Enter to confirm.",
            ["combat.pack.swap"] = "Exchange with {0} in bag slot {2}. {1} action points. Enter to confirm.",
            ["combat.pack.drop"] = "Drop {0} on the ground. {1} action points. Enter to confirm.",
            ["combat.pack.done.equip"] = "Equipped {0}. {1} action points left.",
            ["combat.pack.done.store"] = "{0} moved to backpack. {1} action points left.",
            ["combat.pack.done.swap"] = "Exchanged items. {0} is in the backpack. {1} action points left.",
            ["combat.pack.done.drop"] = "Dropped {0}. {1} action points left.",
            ["combat.ground.skill_armed"] = "Deselect the active skill before picking up an item.",
            ["combat.ground.closed"] = "Inventory closed.",
            ["combat.ground.taken"] = "{0} moved to backpack. {1} Action Points remaining.",
            ["tile.edge"] = "Edge of the battlefield.",
            ["tile.position"] = "{0} tiles, {1} o'clock",
            ["tile.position.one"] = "1 tile, {0} o'clock",
            ["tile.no_enemies"] = "No enemies in sight.",
            ["tile.no_allies"] = "No other allies on the battlefield.",
            // Target preview appended to the tile readout while a skill is armed
            // (phase 3.3).
            // A hit chance is the question the player armed the skill to ask, so it
            // opens the readout and says nothing else: "valid target" in front of a
            // number is a word that adds no information to the number. A target that
            // cannot be hit at all still has to say so, and a legal target with no
            // chance to report says nothing rather than announcing its own legality.
            ["tile.target.invalid"] = "Not a valid target.",
            ["tile.target.hit"] = "{0} percent to hit.",
            // What else the attack reaches, right after the hit chance: the units an
            // area attack strikes (whatever their side), or those a ranged shot can go
            // astray into. Allies first, because they are the risk.
            ["tile.reach.aoe"] = "Affects {0}.",
            ["tile.reach.aoe.none"] = "Affects no one.",
            ["tile.reach.lof"] = "In the line of fire: {0}.",
            ["tile.reach.allies"] = "{0} allies",
            ["tile.reach.allies.one"] = "1 ally",
            ["tile.reach.enemies"] = "{0} enemies",
            ["tile.reach.enemies.one"] = "1 enemy",
            // Shift+X: the allies the armed skill puts at risk on the cursor tile.
            // {0} is the skill's name.
            ["combat.area.aoe"] = "{0} affects {1} allies: {2}.",
            ["combat.area.aoe.one"] = "{0} affects 1 ally: {1}.",
            ["combat.area.lof"] = "{0}: {1} allies in the line of fire: {2}.",
            ["combat.area.lof.one"] = "{0}: 1 ally in the line of fire: {1}.",
            ["combat.area.entry"] = "{0}, health {1} of {2}",
            ["combat.area.safe"] = "{0}: no allies at risk.",
            ["combat.area.noskill"] = "No skill armed.",
            // Ctrl+X: why the hit chance is what it is. The factor names are the
            // game's own tooltip lines (Height advantage, Armed with shield...).
            ["combat.factors"] = "{0}: {1} percent to hit.",
            ["combat.factors.for"] = "In favour: {0}.",
            ["combat.factors.against"] = "Against: {0}.",
            ["combat.factors.other"] = "Also: {0}.",
            ["combat.factors.none"] = "No modifiers.",
            ["combat.factors.skillbonus"] = "the skill's own accuracy bonus",
            ["combat.factors.nobody"] = "No one to hit on this tile.",
            // Height, zone of control and movement cost, spoken last of all so they
            // never delay the part of the readout the player already navigates by.
            // Height is relative to the active man and silent when level with him.
            ["tile.elevation.higher.one"] = "One level higher.",
            ["tile.elevation.lower.one"] = "One level lower.",
            ["tile.elevation.higher"] = "{0} levels higher.",
            ["tile.elevation.lower"] = "{0} levels lower.",
            ["tile.zoc.one"] = "Held by 1 enemy zone of control.",
            ["tile.zoc"] = "Held by {0} enemy zones of control.",
            ["tile.move.cost"] = "Walk: {0} action points, {1} fatigue.",
            ["tile.move.partial"] = "Walk: {0} action points, {1} fatigue, stopping short.",
            ["tile.move.far"] = "Out of walking reach this turn.",
            ["tile.move.none"] = "No path there.",
            // Skill selection and acting on the focused tile (phase 3.3).
            ["combat.skill.selected"] = "{0}. {1} action points, {2} fatigue.",
            ["combat.skill.choose_target"] = "Choose a target.",
            ["combat.skill.deselected"] = "{0}, deselected.",
            ["combat.skill.unusable"] = "{0} can't be used right now.",
            ["combat.move"] = "Moving {0} tiles.",
            ["combat.move.one"] = "Moving 1 tile.",
            ["combat.move.here"] = "Already there.",
            ["combat.move.blocked"] = "Can't reach that tile.",
            ["combat.move.no_ap"] = "Not enough action points to move.",
            ["combat.move.rooted"] = "You are rooted and can't move.",
            // A unit the player does not command finished a walk. Who moved comes
            // first with the weapon in its hand — on a battlefield that is the same
            // question as "how dangerous is it that this reached me" — then how far,
            // then whom it closed on or left behind. The reference unit is the
            // nearest one on the other side, which is what a sighted player reads off
            // the screen without being told the AI's intent.
            ["combat.move.unit"] = "{0} moves {1}.",
            ["combat.move.unit.toward"] = "{0} moves {1} toward {2}.",
            ["combat.move.unit.away"] = "{0} moves {1} away from {2}.",
            ["combat.move.unit.armed"] = "{0} with {1}",
            ["combat.move.unit.tile"] = "1 tile",
            ["combat.move.unit.tiles"] = "{0} tiles",
            ["combat.log.rolls"] = "(rolls {0}, {1})",
            // On-demand readouts (phase 3.4).
            ["combat.status"] = "{0} of {1} action points. Fatigue {2} of {3}.",
            ["combat.morale.0"] = "Fleeing",
            ["combat.morale.1"] = "Breaking",
            ["combat.morale.2"] = "Wavering",
            ["combat.morale.3"] = "Steady",
            ["combat.morale.4"] = "Confident",
            ["combat.morale.5"] = "Unbreakable",
            ["combat.turnorder"] = "Turn order: {0}.",
            ["combat.turnorder.self"] = "{0}, you",
            ["combat.turnorder.ally"] = "{0}",
            ["combat.turnorder.enemy"] = "enemy {0}",
            ["combat.turnorder.empty"] = "No turn order available.",
            ["combat.enemies"] = "{0} enemies. {1}.",
            ["combat.enemies.one"] = "1 enemy. {0}.",
            ["combat.enemies.entry"] = "{0} at {1} tiles",
            ["combat.enemies.entry.one"] = "{0} at 1 tile",
            ["combat.enemies.empty"] = "No enemies in sight.",
            ["combat.enemy.with_weapon"] = "{0} with {1}",
            ["combat.engaged"] = "{0} enemies around. ({1})",
            ["combat.engaged.one"] = "1 enemy around. ({0})",
            ["combat.engaged.entry"] = "{0} at {1} o'clock",
            ["combat.engaged.none"] = "No enemies around.",
            // Ctrl+B: the allies next to the cursor tile.
            ["combat.neighbours"] = "{0} allies around. ({1})",
            ["combat.neighbours.one"] = "1 ally around. ({0})",
            ["combat.neighbours.none"] = "No allies around.",
            // Active man's usable skills, the numbered action bar (Shift+S).
            ["combat.skills"] = "{0} skills. {1}.",
            ["combat.skills.one"] = "1 skill. {0}.",
            ["combat.skills.entry"] = "{0}: {1}, {2} action points, {3} fatigue",
            ["combat.skills.unavailable"] = "(unavailable)",
            ["combat.skills.empty"] = "No skills available.",
            // Turn and round events (phase 3.5).
            ["combat.turn.player"] = "Your turn: {0}, {1} action points.",
            ["combat.round"] = "Round {0}.",
            // On-demand unit inspection for any unit on the field (the v key). Kind
            // header, then the tooltip's live combat stats, when it acts, and effects.
            ["combat.inspect.header.self"] = "{0}, your man, level {1}.",
            ["combat.inspect.header.ally"] = "Ally {0}, level {1}.",
            ["combat.inspect.header.enemy"] = "Enemy {0}, level {1}.",
            ["combat.inspect.body"] = "Health {0} of {1}. Morale: {6}. Head armor {2} of {3}. Body armor {4} of {5}.",
            ["combat.inspect.morale"] = "Morale: {0}.",
            ["combat.inspect.timing.now"] = "Acting now.",
            ["combat.inspect.timing.done"] = "Turn done.",
            ["combat.inspect.timing.turns"] = "Acts in {0} turns.",
            ["combat.inspect.timing.turns.one"] = "Acts next.",
            ["combat.inspect.timing.unavailable"] = "Turn timing unavailable.",
            ["combat.inspect.turn"] = "{0}. {1} {2}",
            ["combat.inspect.turn.fatigue"] = "Fatigue {0} of {1}.",
            ["combat.inspect.effects"] = "Effects: {0}.",
            ["combat.inspect.effects.none"] = "No effects.",
            ["combat.inspect.bag"] = "Bag {0}: {1}.",
            ["combat.inspect.bags.none"] = "No unlocked bag slots.",
            ["combat.inspect.armor.body"] = "Body: {0}, {1} of {2}.",
            ["combat.inspect.armor.head"] = "Head: {0}, {1} of {2}.",
            ["combat.inspect.armor.natural"] = "natural armor",
            ["combat.inspect.armor.none"] = "no armor",
            ["combat.inspect.sight"] = "{0}. Not currently in sight.",
            ["combat.inspect.empty"] = "Nothing there.",
            ["combat.inspect.hidden"] = "Hidden opponent.",
            ["combat.inspect.object"] = "{0}.",
            ["combat.inspect.object_corpse"] = "{0}. Corpse: {1}.",
            ["combat.inspect.corpse"] = "Corpse: {0}.",
            // Shift+V presents the same unit readout as a navigable list. Effect
            // names remain game-owned text and V resolves their native tooltips.
            ["combat.inspect.menu.screen"] = "Combatant details for {0}. Use Up and Down to review; Home and End jump to the beginning and end; V reads the focused effect tooltip. Press Shift plus V or Escape to close.",
            ["combat.inspect.menu.health"] = "Health {1} of {2}.",
            ["combat.inspect.menu.armor.head"] = "Head armor {1} of {2}.",
            ["combat.inspect.menu.armor.body"] = "Body armor {1} of {2}.",
            ["combat.inspect.menu.fatigue"] = "Fatigue {1} of {2}.",
            ["combat.inspect.menu.morale"] = "Morale: {0}.",
            ["combat.inspect.menu.effect"] = "Effect: {0}.",
            ["combat.inspect.menu.effects.none"] = "No effects.",
            ["combat.inspect.menu.closed"] = "Combatant details closed.",
            // Character sheet as a navigable list for the C/I screen. Up/Down walk
            // these entries one at a time for the shown brother.
            ["combat.sheet.brother"] = "{0}. {1}",
            ["combat.sheet.identity"] = "{0}, level {1}.",
            ["combat.sheet.background"] = "{0}.",
            ["combat.sheet.xp"] = "{1} experience, {2} needed for next level.",
            ["combat.sheet.mood"] = "Mood: {0}.",
            ["combat.sheet.hp"] = "Health {1} of {2}.",
            ["combat.sheet.fatigue"] = "Fatigue {1} of {2}.",
            ["combat.sheet.resolve"] = "Resolve {1}.",
            ["combat.sheet.initiative"] = "Initiative {1}.",
            ["combat.sheet.mskill"] = "Melee skill {1}.",
            ["combat.sheet.rskill"] = "Ranged skill {1}.",
            ["combat.sheet.mdef"] = "Melee defense {1}.",
            ["combat.sheet.rdef"] = "Ranged defense {1}.",
            // The four weapon-dependent rows vanilla shows under ranged defense. Kept
            // terse on purpose: they are read on every pass through the sheet.
            ["combat.sheet.damage"] = "Damage {1} to {2}.",
            ["combat.sheet.damage.none"] = "Unarmed.",
            ["combat.sheet.armordamage"] = "Armor damage {1} percent.",
            ["combat.sheet.headhit"] = "Head hit {1} percent.",
            ["combat.sheet.vision"] = "Vision {1}.",
            // Talent stars, appended to the eight attributes that grow on level up.
            // Zero is silent: a brother always has exactly three talents, so the three
            // rows that speak tell you the other five are empty, and saying "no stars"
            // on five of eight rows every pass would be pure noise.
            ["combat.sheet.talent.0"] = "",
            ["combat.sheet.talent.1"] = "One star.",
            ["combat.sheet.talent.2"] = "Two stars.",
            ["combat.sheet.talent.3"] = "Three stars.",
            ["combat.sheet.armor.head"] = "Head armor {1} of {2}.",
            ["combat.sheet.armor.body"] = "Body armor {1} of {2}.",
            ["combat.sheet.skills"] = "Skills: {0}.",
            ["combat.sheet.skills.details"] = "Skill details",
            ["combat.sheet.skills.entry"] = "{0}, {1} action points, {2} fatigue",
            ["combat.sheet.skills.none"] = "No skills.",
            ["combat.sheet.injuries"] = "Injuries: {0}.",
            ["combat.sheet.injuries.details"] = "Injury details",
            ["combat.sheet.injuries.none"] = "No injuries.",
            ["combat.sheet.traits"] = "Traits: {0}.",
            ["combat.sheet.traits.details"] = "Trait details",
            ["combat.sheet.traits.none"] = "No traits.",
            ["combat.sheet.perks"] = "Perks: {0}.",
            ["combat.sheet.perks.details"] = "Perk details",
            ["combat.sheet.perks.none"] = "No perks.",
            ["combat.sheet.equipment"] = "Equipment: {0}.",
            ["combat.sheet.equipment.details"] = "Equipment details",
            ["combat.sheet.equipment.none"] = "No equipment.",
            // Full world CharacterScreen navigation (phase 2.4). Page Up/Down
            // changes section; Up/Down walks the current section's linear list.
            ["world.character.position"] = "Entry {0} of {1}.",
            ["world.character.section.changed"] = "{0}. {1}",
            ["world.character.section.sheet"] = "Character sheet",
            ["world.character.section.equipment"] = "Equipped items",
            ["world.character.section.bag"] = "Backpack",
            ["world.character.section.stash"] = "Stash",
            ["world.character.section.perks"] = "Perks",
            ["world.character.section.formation"] = "Formation",
            ["world.character.empty"] = "Empty.",
            ["world.character.rename.opened"] = "Change name for {0}. The current name is selected. Type the replacement and press Enter to save; Escape cancels. The title will remain unchanged.",
            ["world.character.rename.saved"] = "{0} renamed to {1}.",
            ["world.character.rename.cancelled"] = "Name change cancelled.",
            ["world.character.rename.unavailable"] = "The name editor is unavailable.",
            ["world.character.item.empty"] = "empty",
            ["world.character.item.amount"] = "{0}, {1}",
            ["inventory.ammo"] = "{0}, {1} of {2} remaining",
            ["inventory.condition"] = "Condition {0} of {1}",
            ["inventory.spoils.one"] = "Spoils in 1 day",
            ["inventory.spoils"] = "Spoils in {0} days",
            ["inventory.repair"] = "Marked for repair",
            ["inventory.unsellable"] = "Cannot be sold",
            ["inventory.paid"] = "Bought for {0} crowns",
            ["inventory.profit"] = "Profit if sold here: {0} crowns",
            ["inventory.loss"] = "Loss if sold here: {0} crowns",
            ["inventory.even"] = "Break even if sold here",
            ["world.character.equipment.slot"] = "{0}: {1}.",
            ["world.character.equipment.slot.mainhand"] = "Main hand",
            ["world.character.equipment.slot.offhand"] = "Off hand",
            ["world.character.equipment.slot.head"] = "Head",
            ["world.character.equipment.slot.body"] = "Body",
            ["world.character.equipment.slot.accessory"] = "Accessory",
            ["world.character.equipment.slot.ammo"] = "Ammunition",
            ["world.character.equipment.details"] = "Equipment details",
            ["world.character.bag.slot"] = "Bag slot {0}: {1}.",
            ["world.character.bag.details"] = "Backpack details",
            ["world.character.stash.item"] = "{0}.",
            ["world.character.stash.commands"] = "Inventory commands. Filter: {0}.",
            ["world.character.stash.details"] = "Stash item details",
            // Phase 2.3 inventory actions. Enter opens this explicit sub-list and V
            // returns to the focused inventory row without changing game state.
            ["world.inventory.filter.all"] = "all items",
            ["world.inventory.filter.weapons"] = "weapons",
            ["world.inventory.filter.armor"] = "armor",
            ["world.inventory.filter.misc"] = "miscellaneous",
            ["world.inventory.filter.usable"] = "usable items",
            ["world.inventory.action.equip"] = "Equip",
            ["world.inventory.action.unlock_perk"] = "Take this perk",
            ["world.inventory.action.use"] = "Use",
            ["world.inventory.action.move_bag"] = "Move to backpack",
            ["world.inventory.action.move_stash"] = "Move to stash",
            ["world.inventory.action.repair_mark"] = "Mark for repair",
            ["world.inventory.action.repair_unmark"] = "Stop repairing",
            ["world.inventory.action.sort"] = "Sort stash",
            ["world.inventory.action.filter_all"] = "Show all items",
            ["world.inventory.action.filter_weapons"] = "Show weapons",
            ["world.inventory.action.filter_armor"] = "Show armor",
            ["world.inventory.action.filter_misc"] = "Show miscellaneous items",
            ["world.inventory.action.filter_usable"] = "Show usable items",
            ["world.inventory.action.for_item"] = "{0}: {1}.",
            ["world.inventory.action.standalone"] = "{0}.",
            ["world.inventory.action.position"] = "Action {0} of {1}.",
            ["world.inventory.action.opened"] = "Actions. {0} Press Enter to perform; V to go back.",
            ["combat.inventory.action.cost"] = "{0} Cost: {1} Action Points.",
            ["world.inventory.actions.one"] = "Press Enter for one action.",
            ["world.inventory.actions.many"] = "Press Enter for {0} actions.",
            ["world.inventory.actions.none"] = "No inventory actions are available for {0}.",
            ["world.inventory.actions.none_empty"] = "No inventory actions are available for this empty slot.",
            ["world.inventory.result.equip"] = "{0} equipped.",
            ["world.inventory.result.use"] = "{0} used.",
            ["world.inventory.result.move_bag"] = "{0} moved to backpack.",
            ["world.inventory.result.move_stash"] = "{0} moved to stash.",
            ["world.inventory.result.repair_mark"] = "{0} marked for repair.",
            ["world.inventory.result.repair_unmark"] = "{0} is no longer marked for repair.",
            ["world.inventory.result.sort"] = "Stash sorted.",
            ["world.inventory.result.filter_all"] = "Showing all stash items.",
            ["world.inventory.result.filter_weapons"] = "Showing weapons.",
            ["world.inventory.result.filter_armor"] = "Showing armor.",
            ["world.inventory.result.filter_misc"] = "Showing miscellaneous items.",
            ["world.inventory.result.filter_usable"] = "Showing usable items.",
            ["combat.inventory.result.equip"] = "{0} equipped. {1} action points remaining.",
            ["world.inventory.error.0"] = "Inventory action failed.",
            ["world.inventory.error.1"] = "The selected brother is no longer available.",
            ["world.inventory.error.2"] = "The selected inventory is unavailable.",
            ["world.inventory.error.3"] = "The stash is unavailable.",
            ["world.inventory.error.4"] = "The ground inventory is unavailable.",
            ["world.inventory.error.5"] = "The ground item is no longer available.",
            ["world.inventory.error.6"] = "The stash item is no longer available.",
            ["world.inventory.error.7"] = "The backpack item is no longer available.",
            ["world.inventory.error.8"] = "The item could not be removed from the backpack.",
            ["world.inventory.error.9"] = "The target equipment slot could not be cleared.",
            ["world.inventory.error.10"] = "The selected item could not be removed.",
            ["world.inventory.error.11"] = "The backpack item could not be equipped.",
            ["world.inventory.error.12"] = "The ground item could not be equipped.",
            ["world.inventory.error.13"] = "The stash item could not be equipped or used.",
            ["world.inventory.error.14"] = "The displaced item could not be placed in the backpack.",
            ["world.inventory.error.15"] = "The ground item could not be placed in the backpack.",
            ["world.inventory.error.17"] = "The stash item could not be placed in the backpack.",
            ["world.inventory.error.20"] = "The item is already in the backpack.",
            ["world.inventory.error.21"] = "This item cannot be changed during battle.",
            ["world.inventory.error.22"] = "This item has no compatible equipment slot.",
            ["world.inventory.error.30"] = "Not enough Action Points.",
            ["world.inventory.error.31"] = "The backpack has no room for this change.",
            ["world.inventory.error.32"] = "The stash has no room for this change.",
            ["world.inventory.error.40"] = "Only the active brother can change items.",
            // Phase 2.3b market navigation. Prices come from each live item; V
            // reads the native rendered tooltip for the item and equipped comparison.
            ["world.market.screen"] = "{0}. {1} {2} crowns available. Use Page Down and Page Up to change section; Up and Down to review items; A and D to change the comparison brother; Escape to return to town.",
            ["world.market.section.buy"] = "Shop stock",
            ["world.market.section.sell"] = "Company stash",
            ["world.market.buy.item"] = "{0}. Buy price {1} crowns.",
            ["world.market.sell.item"] = "{0}. Sell price {1} crowns.",
            // The two numbers that decide a deal, spoken with the row instead of waiting
            // behind V: what the item is worth anywhere — the same figure the tooltip words
            // as "Worth" — and, for provisions and trading goods, what this company paid
            // for it. No other item records a purchase price, so none claims one.
            ["world.market.value"] = "Worth {0}.",
            ["world.market.bought"] = "Bought for {0}.",
            ["world.market.comparison.equipped"] = "Comparing for {0}: equipped {1}.",
            ["world.market.comparison.empty"] = "Comparing for {0}: nothing equipped in this slot.",
            // Switching the comparison brother with Left/Right: the answer to "and what
            // does HE have?", so the name leads and the equipped item follows. The
            // focused row is deliberately not repeated — the player just heard it, and
            // waiting through it again to reach one name made the roster unusable.
            ["world.market.comparison.switch"] = "Comparing with {0}: equipped {1}.",
            ["world.market.comparison.switch.empty"] = "Comparing with {0}: nothing equipped in this slot.",
            ["world.market.comparison.switch.none"] = "Comparing with {0}.",
            ["world.market.position"] = "Item {0} of {1}.",
            ["world.market.commands"] = "Market inventory commands. Filter: {0}.",
            ["world.market.empty"] = "{0} is empty.",
            ["world.market.actions.none"] = "No market actions are available for {0}.",
            ["world.market.actions.none_empty"] = "No market actions are available here.",
            ["world.market.action.buy"] = "Buy for {0} crowns",
            ["world.market.action.sell"] = "Sell for {0} crowns",
            ["world.market.action.repair"] = "Repair for {0} crowns",
            ["world.market.action.sort"] = "Sort company stash",
            ["world.market.action.filter_all"] = "Show all company items",
            ["world.market.action.filter_weapons"] = "Show company weapons",
            ["world.market.action.filter_armor"] = "Show company armor",
            ["world.market.action.filter_misc"] = "Show miscellaneous company items",
            ["world.market.action.filter_usable"] = "Show usable company items",
            ["world.market.action.for_item"] = "{0}: {1}.",
            ["world.market.action.standalone"] = "{0}.",
            ["world.market.action.position"] = "Action {0} of {1}.",
            ["world.market.action.opened"] = "Actions. {0} Press Enter to perform; V or Escape to go back.",
            ["world.market.confirm.unique"] = "{0} is unique. Sell it for {1} crowns?",
            ["world.market.confirm.precious"] = "{0} is valuable. Sell it for {1} crowns?",
            ["world.market.confirm.choice.cancel"] = "Cancel",
            ["world.market.confirm.choice.sell"] = "Confirm sale",
            ["world.market.confirm.choice.position"] = "Choice {0} of {1}.",
            ["world.market.confirm.opened"] = "{0} Use Up and Down to choose; Enter confirms; V or Escape cancels.",
            ["world.market.confirm.cancelled"] = "Sale of {0} cancelled.",
            ["stash.space"] = "Stash: {0} of {1} slots free.",
            ["stash.full"] = "Stash full. All {1} slots occupied.",
            ["world.market.result.buy"] = "{0} bought for {1} crowns. {2} crowns remaining.",
            ["world.market.result.sell"] = "{0} sold for {1} crowns. {2} crowns remaining.",
            ["world.market.result.repair"] = "{0} repaired for {1} crowns. {2} crowns remaining.",
            ["world.market.result.sort"] = "Company stash sorted.",
            ["world.market.result.filter_all"] = "Showing all company items.",
            ["world.market.result.filter_weapons"] = "Showing company weapons.",
            ["world.market.result.filter_armor"] = "Showing company armor.",
            ["world.market.result.filter_misc"] = "Showing miscellaneous company items.",
            ["world.market.result.filter_usable"] = "Showing usable company items.",
            ["world.market.error.money"] = "Not enough crowns.",
            ["world.market.error.space"] = "The company stash is full.",
            ["world.market.error.cannot_sell"] = "This item cannot be sold.",
            ["world.market.error.repair"] = "The item could not be repaired. Check the available crowns and try again.",
            ["world.market.error.unavailable"] = "The market action could not be completed.",
            // Phase 4.5 recruitment. Candidate facts come from the live native
            // roster; V renders the game's own background/item/trait tooltips.
            ["world.recruit.screen"] = "Recruitment. {0} crowns available. {1} Use Up and Down to review candidates; Enter opens actions; V reads background, equipment and trait details; Escape returns to town.",
            ["world.recruit.candidate"] = "{0}, {1}, level {2}. Hiring fee {3} crowns. Daily wage {4} crowns.",
            ["world.recruit.equipment"] = "Equipment: {0}.",
            ["world.recruit.equipment.none"] = "No equipment.",
            ["world.recruit.tryout.unknown"] = "Traits unknown. Tryout price {0} crowns.",
            ["world.recruit.tryout.none"] = "Tryout complete; no traits revealed.",
            ["world.recruit.tryout.one"] = "Tryout complete; 1 trait revealed.",
            ["world.recruit.tryout.count"] = "Tryout complete; {0} traits revealed.",
            ["world.recruit.position"] = "Candidate {0} of {1}.",
            ["world.recruit.empty"] = "No recruits are available here. {0} crowns available.",
            ["world.recruit.empty.opened"] = "Recruitment. {0} Use Escape to return to town.",
            ["world.recruit.action.hire"] = "Hire for {0} crowns",
            ["world.recruit.action.tryout"] = "Try out for {0} crowns",
            ["world.recruit.action.for_candidate"] = "{0}: {1}.",
            ["world.recruit.action.position"] = "Action {0} of {1}.",
            ["world.recruit.action.opened"] = "Actions. {0} Press Enter to perform; V or Escape to go back.",
            ["world.recruit.actions.none"] = "No recruitment actions are available for {0}.",
            ["world.recruit.result.hire"] = "{0} hired for {1} crowns. {2} crowns remaining.",
            ["world.recruit.result.tryout"] = "{0}'s tryout completed for {1} crowns. {2} crowns remaining.",
            ["world.recruit.error.money"] = "Not enough crowns.",
            ["world.recruit.error.roster"] = "The company roster is full.",
            ["world.recruit.error.missing"] = "That recruit is no longer available.",
            ["world.recruit.error.unavailable"] = "The recruitment action could not be completed.",
            ["world.character.perk"] = "{0}, tier {1}, {2}.",
            ["world.character.perk.state.acquired"] = "acquired",
            ["world.character.perk.state.available"] = "available",
            ["world.character.perk.state.no_points"] = "unlocked tier, no perk points available",
            ["world.character.perk.state.locked"] = "locked",
            ["world.character.perks.details"] = "Perk details",
            ["world.character.perks.summary"] = "{0} perk points available, {1} spent. Use Up and Down to review the perks. On an available one, press Enter to take it.",
            ["world.character.perks.summary.no_action"] = "This line only reports perk points. Move down to a perk to take it.",
            ["world.character.perk.actions.none"] = "{0} cannot be taken: {1}.",
            ["world.character.perk.result.unlock_perk"] = "{0} taken. {1} perk points left.",
            // Level up: the attribute increases a level grants. Vanilla puts them in a
            // mouse-only popup behind the portrait's level label, so this list, opened
            // with Enter on the identity row, is their only keyboard route. Nothing is
            // spent until the last entry is confirmed — and then nothing can undo it.
            ["world.character.levelup.hint"] = "A level up is waiting: press Enter to spend it.",
            ["world.character.levelup.unavailable"] = "This brother has no level up to spend.",
            ["world.character.levelup.opened"] = "Attribute increases for {0}. {1} Choose three of the eight; each can be raised only once, and only by the amount it offers. Use Up and Down to review them and the entry that applies them. Enter chooses an attribute or unchooses it, V reads what it does, Escape cancels without spending anything.",
            ["world.character.levelup.position"] = "Entry {0} of {1}.",
            ["world.character.levelup.cancelled"] = "Level up for {0} cancelled. Nothing was spent.",
            ["world.character.levelup.attribute"] = "{0} {1} of {2}, offers plus {3}.",
            ["world.character.levelup.attribute.chosen"] = "Chosen.",
            ["world.character.levelup.attribute.free"] = "Not chosen.",
            ["world.character.levelup.attribute.hitpoints"] = "Health",
            ["world.character.levelup.attribute.bravery"] = "Resolve",
            ["world.character.levelup.attribute.fatigue"] = "Fatigue",
            ["world.character.levelup.attribute.initiative"] = "Initiative",
            ["world.character.levelup.attribute.mskill"] = "Melee skill",
            ["world.character.levelup.attribute.rskill"] = "Ranged skill",
            ["world.character.levelup.attribute.mdef"] = "Melee defense",
            ["world.character.levelup.attribute.rdef"] = "Ranged defense",
            // The stars the dialog only draws as an icon: how talented this brother is
            // with the attribute, and the reason to prefer one increase over another.
            ["world.character.levelup.talent.0"] = "",
            ["world.character.levelup.talent.1"] = "One star.",
            ["world.character.levelup.talent.2"] = "Two stars.",
            ["world.character.levelup.talent.3"] = "Three stars.",
            ["world.character.levelup.result.pick"] = "{0} chosen. {1} of {2}.",
            ["world.character.levelup.result.undo"] = "{0} unchosen. {1} of {2}.",
            ["world.character.levelup.result.ready"] = "Go to the last entry to apply them.",
            ["world.character.levelup.full"] = "{1} attributes are already chosen, and {0} is not one of them. Press Enter on a chosen one to undo it first.",
            // Read on focus, before Enter: the game has no way back from this, and the
            // player must hear so while it still costs nothing to walk away.
            ["world.character.levelup.confirm"] = "Apply the level up: {0} This cannot be undone. Press Enter to apply it, Escape to cancel.",
            ["world.character.levelup.confirm.pending"] = "Apply the level up. Not yet: {0} of {1} attributes chosen.",
            ["world.character.levelup.confirm.blocked"] = "Choose {2} attributes first. {1} chosen so far.",
            ["world.character.levelup.confirmed"] = "Level up applied. {0}",
            ["world.character.levelup.raised"] = "{0} plus {1}.",
            ["world.character.levelup.remaining"] = "{0} more level ups to spend for this brother.",
            ["world.character.levelup.remaining.one"] = "1 more level up to spend for this brother.",
            ["world.character.levelup.remaining.none"] = "No level ups left for this brother.",
            ["world.inventory.action.rename"] = "Change name and title",
            ["world.inventory.action.levelup_open"] = "Spend the level up on attributes",
            ["world.character.formation.summary"] = "Deployed: {0} of {1}. Reserves: {2}. The field stands as it does in battle: the front line on the right, the back line and the reserve to its left, nine positions running north to south in each. The keys are the battlefield's own six. W and S walk one line, north and south. E and D cross toward the front line, Q and A toward the back; E and A keep the position, D and Q slide one along, the way the hexes do. Up and Down still walk all 27 slots in order. On an occupied slot, press Enter to move that brother.",
            // A slot says who stands in it and what he carries before it says where
            // that is: the man is what the field is walked for, and the position only
            // confirms a move the player just made. The line is named just when the
            // cursor crosses into another one, and the four pieces are named without
            // their slot labels — they always arrive in the same order.
            ["world.character.formation.occupant"] = "{0}, level {1}.",
            ["world.character.formation.gear"] = "{0}.",
            ["world.character.formation.place"] = "Position {0}.",
            ["world.character.formation.place.line"] = "{0}, position {1}.",
            ["world.character.formation.slot.empty"] = "Empty.",
            ["world.character.formation.line.front"] = "Front line",
            ["world.character.formation.line.back"] = "Back line",
            ["world.character.formation.line.reserve"] = "Reserve",
            ["world.character.formation.selected"] = "Selected brother.",
            ["world.character.formation.move.hint"] = "Press Enter to move this brother.",
            ["world.character.formation.move.started"] = "Moving {0} from {1}, position {2}. Choose a destination with Q, W, E, A, S and D, or with Up and Down, then press Enter. Press V or Escape to cancel.",
            ["world.character.formation.target"] = "{0} Destination for {1}.",
            ["world.character.formation.target.source"] = "{0} This is {1}'s current slot.",
            ["world.character.formation.move.cancelled"] = "Move of {0} cancelled.",
            ["world.character.formation.result.move"] = "{0} moved to {1}, position {2}.",
            ["world.character.formation.result.swap"] = "{0} swapped with {1}. {0} is now at {2}, position {3}.",
            ["world.character.formation.error.empty_source"] = "That formation slot is empty. Choose an occupied slot before pressing Enter.",
            ["world.character.formation.error.invalid_target"] = "Choose one of the 27 formation slots as the destination.",
            ["world.character.formation.error.same"] = "{0} is already in that slot. Choose a different destination or cancel.",
            ["world.character.formation.error.maximum"] = "At most {0} brothers can be deployed. Swap with a deployed brother or choose a reserve slot.",
            ["world.character.formation.error.minimum"] = "At least one brother must remain deployed.",
            ["world.character.formation.error.stale"] = "The formation changed. The pending move was cancelled; review the updated slots.",
            ["world.character.formation.error.unavailable"] = "The formation move could not be completed. Review the updated slots and try again.",
            ["world.character.formation.details"] = "Brother details",
            // Dismissing a brother (Delete on the identity row). Vanilla speaks of
            // dismissing a man and paying him compensation, and of freeing a man and
            // paying reparations when he draws no wage; both wordings are kept.
            ["world.character.dismiss.hint"] = "Press Delete to dismiss from the company.",
            ["world.character.dismiss.opened"] = "Really dismiss {0}? {0} leaves permanently and their equipment goes to the stash. {1}",
            ["world.character.dismiss.opened.free"] = "Really free {0}? {0} leaves permanently and their equipment goes to the stash. {1}",
            ["world.character.dismiss.option.cancel"] = "Cancel, keep {0}.",
            ["world.character.dismiss.option.plain"] = "Dismiss {0} without paying anything.",
            ["world.character.dismiss.option.plain.free"] = "Free {0} without paying anything.",
            ["world.character.dismiss.option.paid"] = "Dismiss {0} and pay {1} crowns in compensation, sparing the company the loss of mood. You have {2} crowns.",
            ["world.character.dismiss.option.paid.free"] = "Free {0} and pay {1} crowns in reparations. You have {2} crowns.",
            ["world.character.dismiss.position"] = "Choice {0} of {1}.",
            ["world.character.dismiss.cancelled"] = "{0} stays in the company.",
            ["world.character.dismiss.done"] = "{0} has been dismissed. {1} brothers left in the company.",
            ["world.character.dismiss.done.paid"] = "{0} has been dismissed and paid {1} crowns. {2} brothers left in the company, {3} crowns.",
            ["world.character.dismiss.failed"] = "{0} could not be dismissed. Nothing changed.",
            ["world.character.dismiss.blocked.last"] = "{0} is your last brother; the company cannot be left without anyone.",
            ["world.character.dismiss.blocked.player"] = "{0} is you, and cannot be dismissed.",
            ["world.character.dismiss.blocked.tactical"] = "Nobody can be dismissed during a battle.",
            ["world.character.dismiss.blocked.none"] = "There is no brother to dismiss here.",
            // Mood states (config/character.nut Const.MoodStateName).
            ["combat.mood.0"] = "Angry",
            ["combat.mood.1"] = "Disgruntled",
            ["combat.mood.2"] = "Dissatisfied",
            ["combat.mood.3"] = "Content",
            ["combat.mood.4"] = "In good spirit",
            ["combat.mood.5"] = "Eager",
            ["combat.mood.6"] = "Euphoric",
            // Post-combat result screen (phase 3.6).
            ["combat.result.screen"] = "{0}. Up and Down review rows. Page Up and Page Down change sections.",
            ["combat.result.stash"] = "Company stash. {1} items. {2} free slots.",
            ["combat.result.stash.return"] = "Press Enter to move this to the loot pile.",
            ["combat.result.returned"] = "{0} moved to loot. {1} free stash slots.",
            ["combat.result.confirm.cancel"] = "Items moved from your stash still in the pile: {1}. Cancel selected. Down to leave them behind.",
            ["combat.result.confirm.leave"] = "Leave {1} items behind. Enter to confirm, Escape to cancel.",
            ["combat.result.casualty"] = "Fallen: {0}. {1} kills, {2} XP, {3} damage dealt, {4} damage received.",
            ["combat.result.casualties.none"] = "No fallen brothers.",
            ["combat.result.stats.heading"] = "Statistics.",
            ["combat.result.stats.none"] = "No survivor statistics.",
            ["combat.result.stats.entry"] = "{0}: {1} kills, {2} XP, {3} damage dealt, {4} damage received",
            ["combat.result.stats.leveled"] = "leveled up",
            ["combat.result.stats.wounded"] = "wounded",
            ["combat.result.stats.injuries"] = "injured: {0}",
            ["combat.result.loot.heading"] = "Loot: {1} items. {2} free stash slots.",
            ["combat.result.loot.heading.one"] = "Loot: 1 item. {2} free stash slots.",
            // Loot rows: name, the game's own category line, condition and value, so
            // the player can judge an item without opening its tooltip.
            ["combat.result.loot.item"] = "{0}. {1}",
            ["combat.result.loot.item.condition"] = "Condition {0} of {1}.",
            ["combat.result.loot.item.value"] = "Worth {0} crowns.",
            ["combat.result.loot.item.position"] = "Item {0} of {1}.",
            ["combat.result.loot.item.take"] = "Press Enter to take it.",
            ["combat.result.loot.none"] = "No loot.",
            ["combat.result.loot.taken"] = "All loot taken.",
            ["combat.result.loot.taken.one"] = "{0} taken. {1} free stash slots left.",
            ["combat.result.loot.stash_full"] = "The stash is full. Nothing more fits.",
            ["combat.result.loot.locked"] = "This battle yields no loot for the company.",
            ["combat.result.loot.partial"] = "Stash full. Some loot was left behind.",
            ["combat.result.button.lootall"] = "Loot all items, button.",
            ["combat.result.button.lootall.disabled"] = "Loot all items, button, unavailable.",
            ["combat.result.button.leave"] = "Leave, button.",
            // World encounter dialog. Enemy labels and retreat wording are the
            // game's live values; framing, controls and the formation action live here.
            ["world.combat.dialog.title.prepare"] = "Prepare for combat.",
            ["world.combat.dialog.title.attacked"] = "You are being attacked.",
            ["world.combat.dialog.report.unknown"] = "Enemy composition is unknown.",
            ["world.combat.dialog.report.one"] = "The scout reports 1 enemy entry.",
            ["world.combat.dialog.report.many"] = "The scout reports {0} enemy entries.",
            ["world.combat.dialog.formation.available"] = "Formation review is available.",
            ["world.combat.dialog.controls.retreat"] = "Use Up and Down to review; Home and End jump to the beginning and end; Enter chooses; Escape retreats.",
            ["world.combat.dialog.controls.forced"] = "Use Up and Down to review; Home and End jump to the beginning and end; Enter chooses. Retreat is not available.",
            ["world.combat.dialog.enemy"] = "Enemy entry {0} of {1}: {2}.",
            ["world.combat.dialog.unknown"] = "Scout report: {0}",
            ["world.combat.dialog.action.formation"] = "Review formation and equipment, button. Press Enter to open.",
            ["world.combat.dialog.action.engage"] = "Engage, button. Press Enter to begin combat.",
            ["world.combat.dialog.action.defend"] = "To arms, button. Press Enter to defend.",
            ["world.combat.dialog.action.disengage"] = "{0} Button. Press Enter to retreat.",
            ["world.combat.dialog.formation.returned"] = "Returned to combat preparation. Formation changes saved.",
            ["world.combat.dialog.error.cannot_disengage"] = "Retreat is not available in this encounter.",
            // Battle confirmation dialog (the End Round popup and quit-battle prompts)
            // as a navigable list. The message row carries the game's own title (valor)
            // and body (texto); the button labels mirror the visible Yes/No/Ok.
            ["combat.dialog.screen"] = "{1}. {0}. Use Up and Down to review, Enter to choose, Escape to cancel.",
            // The same modal with a single Ok and no cancel path — the game's info popups,
            // among them the "Old Campaign Loaded" one that arrives unasked after a load.
            // Escape confirms it here, so it is not offered as a way to back out.
            ["combat.dialog.screen.mono"] = "{1}. {0}. Press Enter or Escape to dismiss.",
            ["combat.dialog.button.confirm"] = "Yes, button.",
            ["combat.dialog.button.confirm.mono"] = "Ok, button.",
            ["combat.dialog.button.cancel"] = "No, button.",
            ["combat.tactical.dialog.button"] = "{0}, button.",
            // World-map company/campaign list (phase 4.4, F2). Page Up/Down moves
            // between general status and one row per wounded brother.
            ["world.status.screen"] = "Company status, category 1 of 2. Use Up and Down to review; Page Up and Page Down change categories. Press F2 to close.",
            ["world.status.closed"] = "Company status closed.",
            ["world.status.time.day"] = "Day {1}, {0}.",
            // Most buildings shut at night (building.nut defaults IsClosedAtNight to
            // true; only the port and the tavern stay open), so the hour is worth more
            // than a label here: it tells the player whether entering a town is useful.
            ["world.status.time.night"] = "Day {1}, {0}. Most buildings are closed at night.",
            // No game-speed row: pause and the 1/2/3 keys announce the speed as it
            // changes (world.speed.* below), so the list does not repeat it.
            ["world.status.brothers"] = "{1} of {2} brothers.",
            ["world.status.brothers.one"] = "1 of {2} brothers.",
            // Only present when somebody really is waiting; there is no "nobody is"
            // row, because an empty list says that by not being there.
            ["world.status.levelup"] = "{1} brothers are waiting to level up.",
            ["world.status.levelup.one"] = "1 brother is waiting to level up.",
            // A level grants attribute increases and a perk point separately, and
            // spending one leaves the other pending, so each man says what he owes.
            ["world.status.levelup.brother"] = "{0} has {1} to spend.",
            ["world.status.levelup.brother.both"] = "{0} has {1} and {2} to spend.",
            ["world.status.levelup.attributes"] = "{0} level ups of attributes",
            ["world.status.levelup.attributes.one"] = "1 level up of attributes",
            ["world.status.levelup.perks"] = "{0} perk points",
            ["world.status.levelup.perks.one"] = "1 perk point",
            ["world.status.money"] = "Crowns: {1}.",
            ["world.status.wages"] = "Daily wages: {1} crowns.",
            ["world.status.money.daily"] = "Daily wages: {0} crowns.",
            ["world.status.money.days"] = "Enough for {0} days.",
            ["world.status.money.day.one"] = "Enough for 1 day.",
            ["world.status.money.no_wages"] = "No wage expenses.",
            ["world.status.money.insufficient"] = "Not enough for 1 day of wages.",
            ["world.status.food"] = "Food: {1}. Daily use here: {2}.",
            ["world.status.food.days"] = "{1} days of food left on this terrain.",
            ["world.status.food.day"] = "1 day of food left on this terrain.",
            ["world.status.food.terrain.slight"] = "{0}: on this ground the company eats a tenth more.",
            ["world.status.food.terrain.quarter"] = "{0}: on this ground the company eats a quarter more.",
            ["world.status.food.terrain.half"] = "{0}: on this ground the company eats half as much again.",
            ["world.status.food.terrain.double"] = "{0}: on this ground the company eats twice its rations.",
            ["world.status.food.none"] = "No food upkeep.",
            ["world.status.supplies"] = "Supplies: {1}.",
            ["world.status.repair.hour.one"] = "1 hour",
            ["world.status.repair.hours"] = "{0} hours",
            ["world.status.repair"] = "Repairing all equipment will take {0} and require {1} supplies.",
            ["world.status.repair.insufficient"] = "Not enough supplies.",
            ["world.status.ammo"] = "Ammunition: {1}.",
            ["world.status.medicine"] = "Medicine: {1}.",
            ["world.status.healing.day.one"] = "1 day",
            ["world.status.healing.days"] = "{0} days",
            ["world.status.healing.days.range"] = "{0} to {1} days",
            ["world.status.healing.medicine.range"] = "{0} to {1}",
            ["world.status.healing"] = "Healing all severe injuries will take {0} and require {1} medicine.",
            ["world.status.healing.insufficient"] = "Not enough medicine.",
            ["world.status.healing.possibly_insufficient"] = "Medicine may be insufficient.",
            ["world.status.ambition"] = "Ambition: {0}.",
            ["world.status.ambition.cancelable"] = "Ambition: {0}. Press Enter to abandon it.",
            ["world.status.ambition.none"] = "No ambition chosen.",
            ["world.status.ambition.uncancelable"] = "This ambition cannot be abandoned.",
            // Passage of time, spoken on the queue as the clock moves. Terse on
            // purpose: these arrive unbidden, several times a day, and the player is
            // usually in the middle of something else.
            ["world.clock.time"] = "{0}.",
            ["world.clock.day"] = "Day {1}, {0}.",
            // Feedback for pressing 1, 2 or 3. Shorter than the readout row above: this
            // one repeats on every tap, so it states the result and nothing else.
            ["world.speed.normal"] = "Normal speed.",
            ["world.speed.fast"] = "Fast speed.",
            ["world.speed.veryfast"] = "Very fast speed.",
            ["world.speed.paused"] = "Paused.",
            ["world.speed.camp"] = "Speed is fixed while camping.",
            ["world.speed.locked"] = "Speed is fixed for now.",
            ["world.status.contract"] = "Contract: {0}.",
            ["world.status.contract.cancelable"] = "Contract: {0}. Press Enter to cancel it.",
            ["world.status.contract.none"] = "No active contract.",
            ["world.status.contract.cancelled"] = "Contract cancelled.",
            ["world.status.contract.cancelled.named"] = "Contract cancelled: {0}.",
            ["world.status.objective"] = "Objective: {0}.",
            ["world.status.objectives.none"] = "No current objectives.",
            ["world.status.objectives.current.one"] = "Current objective: {0}.",
            ["world.status.objectives.current"] = "Current objectives: {0}.",
            ["world.status.objectives.updated.one"] = "Objective updated: {0}.",
            ["world.status.objectives.updated"] = "Objectives updated: {0}.",
            ["world.status.wounded.screen"] = "Wounded brothers: {1}. Category 2 of 2. Use Up and Down to review; Page Up and Page Down change categories. Press F2 to close.",
            ["world.status.wounded.screen.one"] = "1 wounded brother. Category 2 of 2. Use Up and Down to review; Page Up and Page Down change categories. Press F2 to close.",
            ["world.status.wounded.none"] = "No wounded brothers.",
            ["world.status.wounded.health"] = "Health {0} of {1}.",
            ["world.status.wounded.light.tomorrow"] = "Light wounds heal by tomorrow.",
            ["world.status.wounded.light.days"] = "Light wounds heal in {0} days.",
            ["world.status.wounded.injury.tomorrow"] = "{0} will heal by tomorrow.",
            ["world.status.wounded.injury.days"] = "{0} will heal in {1} days.",
            ["world.status.wounded.injury.range"] = "{0} will heal in {1} to {2} days.",
            ["world.status.wounded.injury.no_medicine"] = "{0} will not heal without medical supplies.",
            ["world.status.wounded.injury.oath"] = "{0} will not heal because of the Oath of Sacrifice.",
            // World explorer (phase 4.3). B owns static places, split into settlements,
            // locations and landmarks with Page Up/Down. Shift+B owns currently visible
            // parties. Both lists retain the same item/detail/interaction controls.
            ["world.survey.places.screen"] = "{0}: {1}. Use Up and Down to review; Page Up and Page Down cycle between settlements, locations, landmarks and objectives; V reads details; Enter travels to the selected place, Shift plus Enter measures the trip without ordering it. Press B to close.",
            ["world.survey.parties.screen"] = "Parties in sight: {0}. Use Up and Down to review, V for details, and Enter to engage an enemy or go to where any other party is. Press Shift plus B to close.",
            ["world.survey.parties.empty"] = "No parties in sight.",
            ["world.survey.section.settlements"] = "Settlements",
            ["world.survey.section.locations"] = "Locations",
            ["world.survey.section.landmarks"] = "Landmarks",
            ["world.survey.section.objectives"] = "Objectives",
            // Appended to the landmark category header only: the whole list is scenery,
            // but each entry is now a valid travel destination even though it cannot be
            // entered or attacked on arrival.
            ["world.survey.section.landmarks.note"] = "These are the farms, mines and workshops around a settlement. They cannot be entered or attacked, but Enter travels to the selected landmark.",
            // The objective category holds what the map itself is marking: the ring a
            // contract hangs on its destination, plus the party being escorted.
            ["world.survey.section.objectives.note"] = "These are the places and parties your contracts are pointing you at.",
            ["world.survey.closed"] = "Survey closed.",
            ["world.survey.item.enemy"] = "Enemy party, {0}",
            ["world.survey.item.ally"] = "Allied party, {0}",
            ["world.survey.item.neutral"] = "Party, {0}",
            ["world.survey.item.settlement"] = "Settlement, {0}",
            // The owning faction is the banner the map draws beside the settlement.
            ["world.survey.item.settlement.owned"] = "Settlement, {0}, {1}",
            // The B list header already names the category, so its settlement rows
            // start directly with the useful identity. The longer templates above
            // remain in use when the map cursor describes a place outside that list.
            ["world.survey.item.settlement.owned.in_category"] = "{0}, {1}",
            // How the place stands with the company, in vanilla's own vocabulary:
            // Hostile, Threatening, Unfriendly, Cold, Neutral, Open, Friendly, Very
            // Friendly, Allied. The word alone, because the row is walked rather than
            // studied; V on it names the faction it belongs to and the 0 to 100 figure.
            ["world.survey.item.settlement.relation"] = "{0}, {1}",
            ["world.survey.item.location"] = "Location, {0}",
            ["world.survey.item.landmark"] = "Landmark, {0}",

            // The radar rows name their kind on every row, unlike the B survey, whose
            // screen announces one category at a time: this list deliberately mixes all
            // of them in one sweep ordered by distance, so the kind is half the answer.
            ["world.radar.item.settlement"] = "Settlement, {0}",
            // {1} is vanilla's standing word, Hostile through Allied, beside the name.
            ["world.radar.item.settlement.relation"] = "Settlement, {0} ({1})",
            ["world.radar.item.location"] = "Location, {0}",
            ["world.radar.item.allied"] = "Allied party, {0}",
            ["world.radar.item.hostile"] = "Enemy party, {0}",
            // A battle row names the party nearest the listener; its name carries who it
            // is fighting ([[ub-fighting:...]]), so the row says both sides.
            ["world.radar.item.battle"] = "Battle, {0}",
            ["world.radar.item.company"] = "Your own company",
            ["world.radar.ordinal"] = "{0} of {1}.",
            ["world.radar.empty"] = "The sonar has nothing on screen.",
            ["world.radar.company"] = "That is your own company. Press X to bring the cursor back to it.",
            ["world.survey.here"] = "At your position",
            ["world.survey.action.enemy"] = "Press Enter to engage or pursue.",
            ["world.survey.action.ally"] = "Press Enter to go to where it is, or Control plus Enter to attack it.",
            ["world.survey.action.neutral"] = "Press Enter to go to where it is.",
            ["world.survey.action.place"] = "Press Enter to approach or enter.",
            ["world.survey.action.landmark"] = "Press Enter to approach.",
            // The nearby list (N): the settlements around a place, worded from THAT place
            // and not from the company. The header carries the controls for the whole
            // list, which is why the rows below carry none: each one already ends with a
            // measured journey, and an action hint after that would double its length.
            ["world.near.screen"] = "Around {0}. {1} settlements nearby. Up and Down to review, N to move on to one of them, V for details, Escape to go back.",
            ["world.near.screen.one"] = "Around {0}. One settlement nearby. Up and Down to review, N to move on to it, V for details, Escape to go back.",
            ["world.near.screen.empty"] = "Around {0}. No other settlement known nearby. V or Escape goes back.",
            ["world.near.closed"] = "Neighbours closed.",
            // The bearing between two places on a map, said with the compass rather than
            // with the clock face the mod uses for everything measured from the company:
            // a clock hour needs somebody standing somewhere to face, and between two
            // towns there is nobody.
            ["world.near.bearing"] = "To the {0} of {1}.",
            ["world.near.none"] = "Nothing here to look around from.",
            ["world.near.gone"] = "No longer there.",
            // Ambient discovery pings: a settlement, location, landmark or enemy party
            // newly entering the player's sight while travelling. Only enemy parties are
            // announced (user decision); a single sighting is read in full, several at
            // once collapse into the summary below.
            //
            // The name comes first and the kind after it (user decision, jul 2026): the
            // name is what the player is waiting to hear, and leading with the category
            // buries it behind a word he already expects. "In sight" replaces
            // "discovered" for accuracy — nothing is being discovered here, it has come
            // into view, and an enemy party says it again every time it reappears.
            ["world.discovery.enemy"] = "{0}, enemy party, in sight",
            ["world.discovery.settlement"] = "{0}, settlement, in sight",
            ["world.discovery.location"] = "{0}, location, in sight",
            ["world.discovery.landmark"] = "{0}, landmark, in sight",
            ["world.discovery.summary"] = "{0}.",
            ["world.discovery.summary.places.one"] = "1 place now in sight",
            ["world.discovery.summary.places"] = "{0} places now in sight",
            ["world.discovery.summary.enemies.one"] = "1 enemy party now in sight",
            ["world.discovery.summary.enemies"] = "{0} enemy parties now in sight",
            // Threat proximity (phase 4.7). A sighting happens once; being run down happens
            // over the twenty scans after it, and that stretch used to be silent however
            // directly the party came on. Each proximity band crossed inwards says so, with
            // the distance and bearing the survey would have given. The wording says the gap
            // is closing rather than that the party is charging, because the band is measured
            // and not the intent: marching at a camped party crosses the same bands.
            ["world.threat.closing"] = "{0}, closing in.",
            ["world.threat.contact"] = "{0}, nearly on you.",
            // The other end of a sighting: a hostile the company could see and now cannot.
            // Short on purpose (user decision, dic 2026), and only after it has stayed
            // hidden for a moment, so a party pacing the edge of sight is not read out
            // every time it flickers. Several in one scan become a count, as sightings do.
            // The chase line is for the party being pursued: vanilla stops steering after
            // a hidden target, and the company walks on to where it last stood.
            ["world.threat.lost"] = "{0}, out of sight.",
            ["world.threat.lost.chase"] = "{0}, out of sight. Heading to where it was last seen.",
            ["world.threat.lost.summary"] = "{1} enemy parties out of sight.",
            // Appended to a party's name wherever its map label shows the troop count,
            // "Brigand Raiders (8)" on screen. The mod sends it as a marker that the
            // central text cleanup turns into this phrase; {0} is the number.
            ["world.party.troops"] = ", {0} strong",
            // Appended to a party's name in every listing while it is fighting another
            // party on the map ([[ub-fighting:...]] marker). The separator and the last
            // joiner build "A, B and C" out of several opponents.
            ["world.party.fighting"] = ", fighting {0}",
            ["world.party.fighting.unknown"] = ", in battle",
            ["world.party.fighting.separator"] = ", ",
            ["world.party.fighting.last"] = "{0} and {1}",
            // Two AI parties fighting each other out on the map (user request, ago 2026).
            // Vanilla's only cue is the clashing-swords animation over the spot, so this is
            // the whole of it for a blind player: who fell upon whom, and where. The first
            // name is always the aggressor — the Squirrel side keeps the order the engine's
            // own callers use. An ally in the fight gets its own wording rather than a flat
            // list of two names: an escorted caravan or a friendly patrol being cut down is
            // the one case the player may have to ride into.
            ["world.battle.started"] = "Combat, {0} attacking {1}",
            ["world.battle.ally.attacking"] = "Combat, your ally {0} attacking {1}",
            ["world.battle.ally.attacked"] = "Combat, {0} attacking your ally {1}",
            // Daily upkeep (phase 4.9), spoken once a day when the game settles wages and
            // rations. Two halves: what the settlement just cost the company in mood — the
            // real damage, and invisible until now — and what the next day will cost if
            // nothing changes. The food estimate is the same division F2 speaks, so the two
            // never contradict each other.
            ["world.upkeep.hungry.one"] = "One man went hungry.",
            ["world.upkeep.hungry"] = "{0} men went hungry.",
            ["world.upkeep.unpaid.one"] = "One man went unpaid.",
            ["world.upkeep.unpaid"] = "{0} men went unpaid.",
            ["world.upkeep.food.none"] = "No food left.",
            ["world.upkeep.food.one"] = "One day of food left.",
            ["world.upkeep.food"] = "{0} days of food left.",
            ["world.upkeep.wages"] = "Tomorrow's wages are not covered: {0} crowns needed, {1} in the purse.",
            // Contextual Enter on the focused B-survey entity. The actual order uses
            // world_state's AutoAttack/AutoEnterLocation funnels; these are only the
            // immediate confirmations and failure cues for a screen-reader user.
            ["world.interact.engaging"] = "Engaging {0}.",
            ["world.interact.pursuing"] = "Pursuing {0}.",
            ["world.interact.entering"] = "Entering {0}.",
            ["world.interact.approaching"] = "Approaching {0}.",
            ["world.interact.already_there"] = "Your company is already at {0}.",
            // Enter on a party the company will not fight: a march to the spot where it
            // stands now, as a plain click does. Worded as a spot on purpose, since the
            // party walks on and the company does not follow it.
            ["world.interact.approaching.party"] = "Heading to where {0} is now.",
            ["world.interact.alongside"] = "Your company is already beside {0}.",
            ["world.interact.none"] = "Select a party, settlement, location, or landmark first.",
            ["world.interact.gone"] = "That target is no longer available.",
            ["world.interact.unavailable"] = "That target cannot be interacted with.",
            // Ctrl plus Enter on an allied party: vanilla Ctrl-click, which is the only
            // way to rob a caravan of a faction you are on good terms with. The relation
            // is wiped on arrival and retreating from the encounter does not undo it, so
            // the order names whose goodwill it spends.
            ["world.interact.forcing"] = "Attacking {0}. This will turn {1} against you.",
            // Ctrl plus Enter on a party that is not hostile while a contract runs: the
            // click refuses the forced attack in that case, and so does the mod.
            ["world.interact.forcing.contract"] = "You cannot attack {0} while a contract is active.",
            ["world.interact.escorting"] = "You cannot do that while escorting another party.",
            ["world.interact.no_route"] = "No route to {0}.",
            // Arriving somewhere that opens no screen at all. Anywhere that does opens
            // the town screen, an event or the encounter dialog, each of which announces
            // itself; this covers the case vanilla leaves completely silent.
            ["world.interact.arrived.empty"] = "Arrived at {0}. That target cannot be interacted with.",
            // Detail inspection of the focused survey entity (V), a navigable sub-list of
            // the entity's tooltip lines. The lines are already-localized game text, spoken
            // as-is (cleaned centrally); only the header, the relations and the empty cases
            // live here. The header names what is being inspected and counts the rows before
            // it says what the keys do.
            ["world.inspect.screen"] = "{0}. {1} details. Use Up and Down to review, V or Escape to go back.",
            ["world.inspect.screen.one"] = "{0}. One detail. Use Up and Down to review, V or Escape to go back.",
            ["world.inspect.screen.empty"] = "{0}. Nothing else known about it. Press V or Escape to go back.",
            ["world.inspect.item"] = "{0}",
            // First detail of a party locked in a battle on the map: who it is fighting,
            // which vanilla shows only as crossed swords over the two of them.
            ["world.inspect.fighting"] = "Fighting {0}.",
            ["world.inspect.fighting.unknown"] = "In battle.",
            // A settlement's faction relations. Vanilla prints the standing alone and
            // leaves whose standing it is to the banner drawn beside it, so a town read out
            // two unlabelled lines: these name the faction, say what it is to the town, and
            // carry the same 0 to 100 figure the Factions and Relations screen shows.
            ["world.inspect.relation.locals"] = "Relations with the people of {0}: {1}, {2} out of 100.",
            ["world.inspect.relation.ruler"] = "Relations with {0}, who rules here: {1}, {2} out of 100.",
            ["world.inspect.relation"] = "Relations with {0}: {1}, {2} out of 100.",
            ["world.inspect.none"] = "Nothing to inspect here.",
            ["world.inspect.gone"] = "No longer there.",
            // World-map directional movement (phase 4.0, Q/W/E/A/S/D). Terrain of a
            // tile is spoken when it changes as the party walks; "Stopped" is the
            // distinct cue that the movement order finished.
            ["world.move.edge"] = "Edge of the map.",
            ["world.move.blocked"] = "Blocked that way.",
            ["world.move.step"] = "{0}.",
            ["world.move.stopped"] = "Stopped. {0}.",
            // Stepping onto the tile of a settlement, camp or ruin: the running
            // commentary a sighted player gets from watching the map. Appended to the
            // step and stopped cues above rather than spoken on its own, so a tile that
            // changes terrain AND holds a place is one utterance. Landmarks say so,
            // because standing on one is not an opportunity to do anything.
            ["world.move.passing"] = "{0}.",
            ["world.move.passing.landmark"] = "Landmark, {0}.",
            // Map explorer (phase 4.6, M). A keyboard cursor over the map: the letter
            // cluster walks it, V opens its tile as a list, X anchors it back on the
            // company and Shift+X gives its bearing, G travels there. The mode cue carries
            // the controls, so the per-hex readout can stay as short as the tile allows.
            ["world.cursor.on"] = "Map explorer on. Cursor following your company. Q, W, E, A, S and D move it over the map and stop the following; V reads the tile under it; X brings it back to your company and follows it again, and Shift plus X gives its bearing; G travels there. Press M to give the letter keys back to your company.",
            ["world.cursor.off"] = "Map explorer off. Q, W, E, A, S and D move your company again.",
            ["world.cursor.unavailable"] = "The map explorer is not available right now.",
            ["world.cursor.edge"] = "Edge of the map.",
            ["world.cursor.recentered"] = "Cursor following your company.",
            ["world.cursor.bearing"] = "Cursor {0} from your company.",
            ["world.cursor.bearing.here"] = "The cursor is on your company's own tile.",
            // The journey (roadmap 3.1/3.2). Every travel order carries its measured
            // route, G answers what is left of the one under way, and Shift+G inside the
            // map explorer measures a trip without ordering it. The wording is the same in
            // all three because the measurement is: a sighted player reads it off the path
            // line the game draws and off the sprite creeping along it.
            ["world.route.summary"] = "{0}.",
            // "to walk", because this figure is the marched path and every list row
            // beside it counts tiles as the crow flies (tile.position). The two answer
            // different questions and a road that bends around a lake makes them differ
            // by a third, so the unit alone read as a contradiction.
            ["world.route.tiles.one"] = "1 tile to walk",
            ["world.route.tiles"] = "{0} tiles to walk",
            ["world.route.road.one"] = "1 of them by road",
            ["world.route.road"] = "{0} of them by road",
            ["world.route.river.one"] = "1 of them through a river",
            ["world.route.river"] = "{0} of them through rivers",
            // Spoken as estimates on purpose: the night multiplier is read as the sky is
            // now, and following the clock through a two-day march would mean simulating
            // it.
            ["world.route.time.under_hour"] = "under an hour away",
            ["world.route.time.hour"] = "about an hour away",
            ["world.route.time.hours"] = "about {0} hours away",
            ["world.route.time.day"] = "about a day away",
            ["world.route.time.day_hours"] = "about a day and {0} hours away",
            ["world.route.time.days"] = "about {0} days away",
            ["world.route.time.days_hours"] = "about {0} days and {1} hours away",
            // Unexplored ground has no route: the engine marches straight at it instead of
            // routing through, so the straight line is the only honest measure.
            ["world.route.direct.one"] = "1 tile in a straight line over unexplored ground.",
            ["world.route.direct"] = "{0} tiles in a straight line over unexplored ground.",
            ["world.route.none"] = "No route over explored ground.",
            // What the line of march runs past. Only the nearest known hostile is named:
            // this rides on the back of an order, and a list would bury the order itself.
            ["world.route.danger.through"] = "The route runs right past {0}.",
            ["world.route.danger.one"] = "The route passes 1 tile from {0}.",
            ["world.route.danger"] = "The route passes {0} tiles from {1}.",
            // Only the nearest hostile is named; the rest are counted, because
            // walking past three warbands is not the news that walking past one is.
            // "it" is the route the sentence before this one just described.
            ["world.route.danger.more.one"] = "One more is close to it.",
            ["world.route.danger.more"] = "{0} more are close to it.",
            // The named areas the march crosses, in the order it enters them, and
            // only when it crosses more than one: a route that stays inside the area
            // the company already stands in says nothing plain Z does not. Names
            // alone — the sector inside an area turns over every few tiles of a
            // march, so carrying it would name the same area three times over.
            ["world.route.regions"] = "Through {0}.",
            // The known settlements the road goes by, in the order the company would
            // meet them, ends excluded. Spoken from the first one, unlike the areas
            // above: one town on the way is already news, and it is the answer to
            // where the company could resupply before the food warning below lands.
            ["world.route.towns"] = "Passing {0} on the way.",
            // Silent unless the larder gives out first. Same division F2 and the
            // daily upkeep warning speak, so no two of them can disagree.
            ["world.route.food"] = "Your food runs out before you arrive.",
            ["world.route.status"] = "Travelling to {0}.",
            ["world.route.status.unnamed"] = "The company is on the move.",
            ["world.route.status.none"] = "The company is not going anywhere.",
            ["world.route.status.pursuing.one"] = "Pursuing {0}, 1 tile away.",
            ["world.route.status.pursuing"] = "Pursuing {0}, {1} tiles away.",
            ["world.route.status.lost"] = "{0} is out of sight. Heading to where it was last seen.",
            ["world.route.preview"] = "Route to {0}.",
            ["world.route.preview.here"] = "The cursor is on the company.",
            // A party walks out from under any route measured to it, so it gets the one
            // figure that stays true for a moment.
            ["world.route.preview.party.one"] = "{0} is on the move, 1 tile away. Press Enter to give chase.",
            ["world.route.preview.party"] = "{0} is on the move, {1} tiles away. Press Enter to give chase.",
            ["world.cursor.travel"] = "Travelling to {0}.",
            ["world.cursor.travel.here"] = "Your company is already on the cursor tile.",
            ["world.cursor.travel.no_route"] = "No route to the cursor tile.",
            ["world.cursor.parties.more.one"] = "And one more party.",
            ["world.cursor.parties.more"] = "And {0} more parties.",
            ["world.cursor.list.screen"] = "{0}: {1} entries. Use Up and Down to review; Enter acts on a settlement, location or party; V closes.",
            ["world.cursor.list.where"] = "This tile, {0}",
            ["world.cursor.list.where.here"] = "Your company's own tile",
            ["world.cursor.list.closed"] = "Tile details closed.",
            ["world.cursor.list.terrain"] = "Terrain: {0}.",
            ["world.cursor.list.self"] = "Your company is here.",
            // Footprints. Vanilla draws them for everyone but only turns them into words
            // for a player who has hired the Lookout, and only then names the exact party
            // type; the family words below are what the four sprite sets tell a sighted
            // player without him. The trail's heading is reconstructed from the
            // neighbouring tiles, since the engine reports presence only.
            ["world.cursor.tracks"] = "Trails of {0}.",
            ["world.cursor.tracks.at"] = "Trails of {0} at {1} o'clock.",
            ["world.cursor.tracks.none"] = "Trails of {0}, here only.",
            ["world.cursor.trail.hour"] = "{0} o'clock",
            // Shift+F: the trails in sight and on screen, grouped around the company or
            // the explorer's cursor. Squirrel sends party types and directions; every
            // spoken word stays here so a translation can change the compass vocabulary.
            // The ".cursor" forms name the middle hex when it is the cursor's.
            ["world.tracks.summary"] = "Tracks: {0}.",
            ["world.tracks.none"] = "No tracks are visible.",
            ["world.tracks.unavailable"] = "Tracks cannot be checked right now.",
            ["world.tracks.type"] = "{0} to the {1}",
            ["world.tracks.type.here"] = "{0} at your position",
            ["world.tracks.type.here_and"] = "{0} at your position and to the {1}",
            ["world.tracks.type.here.cursor"] = "{0} on the cursor tile",
            ["world.tracks.type.here_and.cursor"] = "{0} on the cursor tile and to the {1}",
            ["world.tracks.direction.0"] = "north",
            ["world.tracks.direction.1"] = "northeast",
            ["world.tracks.direction.2"] = "southeast",
            ["world.tracks.direction.3"] = "south",
            ["world.tracks.direction.4"] = "southwest",
            ["world.tracks.direction.5"] = "northwest",
            // Shift+R: explored road hexes on screen, around the company or the explorer's
            // cursor, as Ctrl+G sweeps them. Counts say "segments" rather than "roads",
            // because connected road tiles are parts of one network, not separate roads.
            ["world.roads.summary"] = "{0}.",
            ["world.roads.none"] = "No roads are visible.",
            ["world.roads.unavailable"] = "Roads cannot be checked right now.",
            ["world.roads.one"] = "1 road segment to the {0}",
            ["world.roads.many"] = "{0} road segments to the {1}",
            ["world.roads.here"] = "a road at your position",
            ["world.roads.here.cursor"] = "a road on the cursor tile",
            // Z: position of the company, or of the active map cursor, relative to
            // the centre tile where the game anchors the region's printed name.
            ["world.region.unavailable"] = "No named region here.",
            // The map explorer's cursor sitting on ground the company has never
            // approached: the area has a name, but the fog is why it is not read out.
            ["world.region.unexplored"] = "Unexplored ground, no region known.",
            ["world.region.center"] = "In the center of {0}.",
            ["world.region.north"] = "North of {0}.",
            ["world.region.northeast"] = "Northeast of {0}.",
            ["world.region.east"] = "East of {0}.",
            ["world.region.southeast"] = "Southeast of {0}.",
            ["world.region.south"] = "South of {0}.",
            ["world.region.southwest"] = "Southwest of {0}.",
            ["world.region.west"] = "West of {0}.",
            ["world.region.northwest"] = "Northwest of {0}.",
            // Region list (Shift+Z). Z answers where the company stands inside one named
            // area; this list answers which areas it knows at all, how much of each it has
            // walked, and what it found there. The percentage is the only fog-of-war signal
            // the mod has: a sighted player reads it off the map at a glance and a blind one
            // had no equivalent at all. The counts are of places already known — the same
            // set B would list — so the percentage is also what says how much those counts
            // still leave unseen.
            // Header in three pieces, spoken in that order: what the list holds, where
            // the company is in the world, and only then the keys. The controls are the
            // part the player stops needing after the first time.
            ["world.regions.screen"] = "{0}: {1}.",
            ["world.regions.controls"] = "Use Up and Down to review; Page Up and Page Down switch between land and sea; V lists the places known in the focused region, and Enter opens the same list. Press Shift plus Z to close.",
            ["world.regions.controls.empty"] = "Page Up and Page Down switch between land and sea. Press Shift plus Z to close.",
            ["world.regions.section.land"] = "Regions explored",
            ["world.regions.section.sea"] = "Seas explored",
            ["world.regions.none"] = "{0}: none.",
            ["world.regions.closed"] = "Region list closed.",
            ["world.regions.unavailable"] = "Regions cannot be listed right now.",
            // Where the company stands inside the region it is in, so the row it is
            // standing on says everything plain Z would have said.
            ["world.regions.here"] = "You are here.",
            ["world.regions.here.sector"] = "You are here, {0}.",
            ["world.regions.sector.center"] = "at its centre",
            ["world.regions.sector.north"] = "in its north",
            ["world.regions.sector.northeast"] = "in its northeast",
            ["world.regions.sector.east"] = "in its east",
            ["world.regions.sector.southeast"] = "in its southeast",
            ["world.regions.sector.south"] = "in its south",
            ["world.regions.sector.southwest"] = "in its southwest",
            ["world.regions.sector.west"] = "in its west",
            ["world.regions.sector.northwest"] = "in its northwest",
            // The eight-way bearing to the centre of mass of what is still dark. Bare
            // direction words, because the templates around them supply the preposition.
            ["world.regions.compass.north"] = "north",
            ["world.regions.compass.northeast"] = "northeast",
            ["world.regions.compass.east"] = "east",
            ["world.regions.compass.southeast"] = "southeast",
            ["world.regions.compass.south"] = "south",
            ["world.regions.compass.southwest"] = "southwest",
            ["world.regions.compass.west"] = "west",
            ["world.regions.compass.northwest"] = "northwest",
            ["world.regions.compass.center"] = "middle",
            ["world.regions.world"] = "The company is in the {0} of the known world.",
            ["world.regions.world.center"] = "The company is in the middle of the known world.",
            ["world.regions.settlements.one"] = "1 settlement",
            ["world.regions.settlements"] = "{0} settlements",
            ["world.regions.locations.one"] = "1 location",
            ["world.regions.locations"] = "{0} locations",
            ["world.regions.places"] = "{0} known.",
            ["world.regions.places.none"] = "Nothing known there yet.",
            ["world.regions.explored"] = "{0} percent explored.",
            ["world.regions.explored.frontier"] = "{0} percent explored, unexplored ground to the {1}.",
            ["world.regions.explored.all"] = "Fully explored.",
            // The places of one region as their own sub-list. Unlike a B category this
            // mixes settlements and locations, so each row names its kind again.
            ["world.regions.detail.screen"] = "{0}. {1} region, {2}. Use Up and Down to review; Enter travels to the selected place; V returns to the region list.",
            ["world.regions.detail.places.one"] = "1 place known",
            ["world.regions.detail.places"] = "{0} places known",
            ["world.regions.detail.empty"] = "Nothing known in {0} yet.",
            // Roads and rivers (phase 4.8). The map's two travel-speed modifiers — a road
            // moves the company at 1.5x and a river at 0.75x, both applied to its speed by
            // the game itself — and neither of them changes the tile's terrain type, so no
            // other readout could give them away. Worded like a footprint trail, with the
            // directions the feature runs, because a road is only worth knowing about once
            // you know which way it goes; the reading of the hex directions as clock hours
            // is shared with the trails above. The speed effect is spelled out only in the
            // V list, which takes one fact at a time; the one-breath readouts stay short.
            // The cursor's own road, in one short breath: "6 to 12 o'clock road", and a
            // junction "6 to 12 and 4 o'clock road". {0} is the hour span built by
            // ComposeHourSpan, without the "o'clock", which is said once at the end.
            ["world.path.road.on"] = "{0} o'clock road.",
            ["world.path.road.on.end"] = "Road ends here.",
            ["world.path.span"] = "{0} to {1}",
            ["world.path.road.near"] = "A road one tile away, {0}.",
            ["world.path.road.entered"] = "Onto a road, running {0}.",
            ["world.path.road.entered.end"] = "Onto a road that ends here.",
            ["world.path.road.left"] = "Off the road.",
            ["world.path.road.effect"] = "A road moves the company half as fast again.",
            ["world.path.river.on"] = "{0} o'clock river.",
            ["world.path.river.on.end"] = "River ends here.",
            ["world.path.river.near"] = "A river one tile away, {0}.",
            ["world.path.river.entered"] = "Into a river, running {0}.",
            ["world.path.river.entered.end"] = "Into a river that ends here.",
            ["world.path.river.left"] = "Out of the river.",
            ["world.path.river.effect"] = "A river slows the company by a quarter.",
            // Exact party types, keyed by Const.World.FootprintsType (config/world.nut) and
            // worded after the game's own Const.Strings.FootprintsType. Spoken only with a
            // Lookout in the retinue.
            ["world.footprints.exact.1"] = "northern soldiers",
            ["world.footprints.exact.2"] = "gilded soldiers",
            ["world.footprints.exact.3"] = "a caravan",
            ["world.footprints.exact.4"] = "peasants",
            ["world.footprints.exact.5"] = "militia",
            ["world.footprints.exact.6"] = "refugees",
            ["world.footprints.exact.7"] = "brigands",
            ["world.footprints.exact.8"] = "the undead",
            ["world.footprints.exact.9"] = "orcs",
            ["world.footprints.exact.10"] = "goblins",
            ["world.footprints.exact.11"] = "barbarians",
            ["world.footprints.exact.12"] = "nomads",
            ["world.footprints.exact.13"] = "direwolves",
            ["world.footprints.exact.14"] = "nachzehrers",
            ["world.footprints.exact.15"] = "hyenas",
            ["world.footprints.exact.16"] = "serpents",
            ["world.footprints.exact.17"] = "webknechts",
            ["world.footprints.exact.18"] = "unholds",
            ["world.footprints.exact.19"] = "alps",
            ["world.footprints.exact.20"] = "hexen",
            ["world.footprints.exact.21"] = "schrats",
            ["world.footprints.exact.22"] = "a kraken",
            ["world.footprints.exact.23"] = "ifrits",
            ["world.footprints.exact.24"] = "lindwurms",
            ["world.footprints.exact.25"] = "mercenaries",
            // The same types collapsed onto the four footprint sprite sets the game
            // actually draws (Const.GenericFootprints / Orc / Beast / Undead in
            // config/factions.nut — goblins deliberately share the orc prints). Spoken
            // without a Lookout, which is why several types map to one word.
            ["world.footprints.family.1"] = "men",
            ["world.footprints.family.2"] = "men",
            ["world.footprints.family.3"] = "men",
            ["world.footprints.family.4"] = "men",
            ["world.footprints.family.5"] = "men",
            ["world.footprints.family.6"] = "men",
            ["world.footprints.family.7"] = "men",
            ["world.footprints.family.8"] = "the undead",
            ["world.footprints.family.9"] = "greenskins",
            ["world.footprints.family.10"] = "greenskins",
            ["world.footprints.family.11"] = "men",
            ["world.footprints.family.12"] = "men",
            ["world.footprints.family.13"] = "beasts",
            ["world.footprints.family.14"] = "beasts",
            ["world.footprints.family.15"] = "beasts",
            ["world.footprints.family.16"] = "beasts",
            ["world.footprints.family.17"] = "beasts",
            ["world.footprints.family.18"] = "beasts",
            ["world.footprints.family.19"] = "beasts",
            ["world.footprints.family.20"] = "beasts",
            ["world.footprints.family.21"] = "beasts",
            ["world.footprints.family.22"] = "beasts",
            ["world.footprints.family.23"] = "beasts",
            ["world.footprints.family.24"] = "beasts",
            ["world.footprints.family.25"] = "men",
            // Generic enumeration joiner, used wherever a spoken list ends in a conjunction.
            ["list.and"] = "{0} and {1}",
            // Pause state, announced from the setPause funnel (Space, pause button...).
            ["world.pause.on"] = "Paused.",
            ["world.sonar.on"] = "Map sonar on.",
            ["world.sonar.off"] = "Map sonar off.",
            ["world.pause.off"] = "Unpaused.",
            // Camping state. T changes it; Shift+T reports the state and explains
            // the trade-offs without changing anything.
            ["world.camp.on"] = "Encamped.",
            ["world.camp.off"] = "Camp broken.",
            ["world.camp.unavailable"] = "Camping is unavailable while travelling with another party.",
            ["world.camp.info.on"] = "Camping is active. Time passes at triple speed, and brothers heal and repair equipment fifty percent faster. The company has reduced vision, is easier to spot, and may be caught without a chance to rearrange its formation. Press T to break camp.",
            ["world.camp.info.off"] = "Camping is inactive. While encamped, time passes at triple speed, and brothers heal and repair equipment fifty percent faster. The company has reduced vision, is easier to spot, and may be caught without a chance to rearrange its formation. Press T to make camp.",
            ["world.camp.info.unavailable"] = "Camping is inactive and unavailable while travelling with another party.",
            // Obituary (phase 5.2, O). The visual table becomes a navigable list:
            // one header plus one complete spoken row per fallen brother.
            ["world.obituary.screen.empty"] = "Obituary. No one has fallen since you took command. Press O or Escape to close.",
            ["world.obituary.screen.one"] = "Obituary. One man has fallen since you took command. Use Up and Down to review; Home and End jump to the beginning and end. Press O or Escape to close.",
            ["world.obituary.screen"] = "Obituary. {1} men have fallen since you took command. Use Up and Down to review; Home and End jump to the beginning and end. Press O or Escape to close.",
            ["world.obituary.entry"] = "{0}. {1}. {2}. {3}. {4}.",
            ["world.obituary.days.one"] = "1 day with the company",
            ["world.obituary.days"] = "{0} days with the company",
            ["world.obituary.battles.one"] = "1 battle",
            ["world.obituary.battles"] = "{0} battles",
            ["world.obituary.kills.one"] = "1 kill",
            ["world.obituary.kills"] = "{0} kills",
            ["world.obituary.demise"] = "Demise: {0}",
            // End of campaign. The verdict and the score come first; the ending
            // itself runs to several paragraphs and waits as the first list entry,
            // so the player is not held through it before hearing the outcome.
            ["world.finish.defeat"] = "Defeat. The company is no more, and the campaign is over. {0}. Use Up and Down to review the ending and the score, and Enter on Quit to return to the main menu.",
            ["world.finish.victory"] = "The campaign is over. {0}. Use Up and Down to review the ending and the score, and Enter on Quit to return to the main menu.",
            ["world.finish.body"] = "{0}",
            ["world.finish.score"] = "Final score: {0}.",
            ["world.finish.button"] = "{0}, button {1} of {2}.",
            // Factions & Relations (phase 5.2, R). One section per kind of faction
            // (Page Up/Down), one row per faction, and what vanilla keeps in its
            // side panel or behind a hover waits behind V.
            ["world.relations.screen.empty"] = "Factions and relations. No known factions. Use Up and Down to review renown and reputation. Press R or Escape to close.",
            // The first section's header opens the screen, so it carries the
            // controls; {0} is the section's count, {1} its position.
            ["world.relations.screen"] = "Factions and relations. {0}. {1} Use Up and Down to review; Page Up and Page Down change section; V reads the details of a faction and V again goes back. Press R or Escape to close.",
            ["world.relations.section"] = "{0}. {1}",
            ["world.relations.section.position"] = "Section {0} of {1}.",
            ["world.relations.section.houses"] = "{0} noble houses",
            ["world.relations.section.houses.one"] = "1 noble house",
            ["world.relations.section.settlements"] = "{0} settlements",
            ["world.relations.section.settlements.one"] = "1 settlement",
            ["world.relations.section.citystates"] = "{0} city states",
            ["world.relations.section.citystates.one"] = "1 city state",
            ["world.relations.section.others"] = "{0} other factions",
            ["world.relations.section.others.one"] = "1 other faction",
            // The figure is the one vanilla shows on hover of the renown icon. Moral
            // reputation has only its word in the game, so it has only its word here.
            ["world.relations.renown"] = "Renown: {0}, {1}.",
            ["world.relations.reputation"] = "Reputation: {0}.",
            // A noble house: relation, then what it rules. {3} is the holding.
            ["world.relations.house"] = "{0}. {1}, {2} out of 100. Rules {3}.",
            ["world.relations.house.none"] = "{0}. {1}, {2} out of 100.",
            ["world.relations.holding.strongholds"] = "{0} strongholds",
            ["world.relations.holding.strongholds.one"] = "1 stronghold",
            ["world.relations.holding.towns"] = "{0} settlements",
            ["world.relations.holding.towns.one"] = "1 settlement",
            ["world.relations.holding.both"] = "{0} and {1}",
            // A village or town: whose it is comes right after its name, because
            // that is what vanilla only paints as a banner on the map. The relation
            // is its people's, the one that opens its gate.
            ["world.relations.settlement"] = "{0}, {3}. {1}, {2} out of 100.",
            ["world.relations.settlement.unruled"] = "{0}. {1}, {2} out of 100.",
            ["world.relations.faction"] = "{0}. {1}, {2} out of 100.",
            // The V details of one faction.
            ["world.relations.detail.screen"] = "{0}, {1} details. Use Up and Down to review; V goes back.",
            ["world.relations.detail.none"] = "No details on this row.",
            ["world.relations.detail.motto"] = "Motto: {0}",
            ["world.relations.detail.description"] = "{0}",
            ["world.relations.detail.member"] = "Member: {0}.",
            ["world.relations.detail.member.more"] = "Member: {0}, {1}.",
            // Vanilla's portrait tooltip names each place a lord holds this way.
            ["world.relations.detail.lord_of"] = "Lord of {0}",
            ["world.relations.detail.stronghold"] = "Stronghold: {0}. Its gate answers to the house.",
            ["world.relations.detail.town"] = "Settlement: {0}.",
            ["world.relations.detail.town.people"] = "Settlement: {0}. Its people: {1}, {2} out of 100.",
            ["world.relations.detail.ruler"] = "Ruled by {0}: {1}, {2} out of 100.",
            // Vanilla's relation-bar tooltip, newest first, each marked as a gain or
            // a loss by an icon.
            ["world.relations.detail.change.positive"] = "Relations rose: {0}.",
            ["world.relations.detail.change.negative"] = "Relations fell: {0}.",
            ["world.relations.detail.changes.none"] = "No recent changes in relations.",
            // Retinue (phase 5.2, P). The scenic camp, its follower seats and the
            // two-pane hire view become synchronized semantic keyboard lists.
            ["world.retinue.screen"] = "Retinue. Use Up and Down to review; Home and End jump to the beginning and end; Enter chooses. Press P or Escape to go back.",
            ["world.retinue.seats"] = "{0} followers hired. {1} of {2} seats unlocked.",
            ["world.retinue.money"] = "{0} crowns.",
            ["world.retinue.renown"] = "Renown: {0}, {1}.",
            ["world.retinue.cart.upgrade"] = "{0}. {1} for {2} crowns. Press Enter to upgrade.",
            ["world.retinue.cart.max"] = "{0}. Maximum inventory upgrade reached.",
            ["world.retinue.slot.free"] = "Seat {0}, free. Press Enter to hire a follower.",
            ["world.retinue.slot.locked"] = "Seat {0}, locked. Requires {1}, {2} renown.",
            ["world.retinue.slot.follower.base"] = "Seat {1}, {0}. Press Enter to replace this follower.",
            ["world.retinue.slot.description"] = "{0}",
            ["world.retinue.slot.effects"] = "Effects: {0}.",
            ["world.retinue.hire.screen.free"] = "Hire a follower for free seat {0}. {1} candidates. Use Up and Down to review; Home and End jump to the beginning and end; Enter hires. Press P or Escape to go back.",
            ["world.retinue.hire.screen.replace"] = "Replace {2} in seat {0}. {1} candidates. Use Up and Down to review; Home and End jump to the beginning and end; Enter hires. Press P or Escape to go back.",
            ["world.retinue.hire.none"] = "No followers are available to hire.",
            ["world.retinue.hire.follower.available"] = "{0}. Cost: {1} crowns. Available. Press Enter to hire.",
            ["world.retinue.hire.follower.unaffordable"] = "{0}. Cost: {1} crowns. Not enough crowns.",
            ["world.retinue.hire.follower.locked"] = "{0}. Cost: {1} crowns. Locked.",
            ["world.retinue.hire.description"] = "{0}",
            ["world.retinue.hire.effects"] = "Effects: {0}.",
            ["world.retinue.hire.requirement.met"] = "met, {0}",
            ["world.retinue.hire.requirement.unmet"] = "not met, {0}",
            ["world.retinue.hire.requirements"] = "Requirements: {0}.",
            ["world.retinue.hire.confirm.free"] = "Hire {0} for {1} crowns in seat {2}? Use Up and Down, Home or End to choose; Enter confirms; P or Escape cancels.",
            ["world.retinue.hire.confirm.replace"] = "Replace {2} with {0} for {1} crowns? Use Up and Down, Home or End to choose; Enter confirms; P or Escape cancels.",
            ["world.retinue.hire.done"] = "Hired {0}. {1} crowns remaining. Focus returned to seat {2}.",
            ["world.retinue.hire.failed"] = "Could not hire {0}. No crowns were spent.",
            ["world.retinue.cart.done"] = "Inventory upgraded to {0}. {1} crowns remaining. Focus returned to the cart.",
            // Town screen (phase 4.5), a navigable list of buildings and contracts.
            ["world.town.screen"] = "{0}. Use Up and Down to review, Enter to choose, Escape to leave.",
            ["world.town.building"] = "{0}, building.",
            // Situations: the icons vanilla draws in this screen's corner. Named on the
            // header so the player knows whether to bother walking to them.
            ["world.town.situations.one"] = "{0}, 1 situation",
            ["world.town.situations.many"] = "{0}, {1} situations",
            ["world.town.situation"] = "Situation, {0}. Press V.",
            ["world.town.situation.details"] = "{1}. {0}",
            ["world.town.building.locked"] = "{0}. Not accessible yet.",
            ["world.town.building.closed"] = "{0} is closed.",
            // The barber only swaps sprites: no cost, no effect on play, and nothing
            // behind it to describe. Say so, rather than promise it for later.
            ["world.town.building.cosmetic"] = "{0}. Appearance only, with no effect in play, so this mod does not describe it.",
            // The harbour refuses silently while a caravan is being escorted overland.
            ["world.town.port.caravan"] = "{0} will not book passage while you are escorting a caravan.",
            // The arena refuses to open for four distinct reasons; vanilla shows a
            // closed sign for all of them, so each one is named here instead.
            ["world.town.arena.night"] = "{0} is closed for the night.",
            ["world.town.arena.cooldown"] = "{0} holds no more bouts today. Come back tomorrow.",
            ["world.town.arena.contract"] = "{0} will not take you while another contract is active.",
            ["world.town.arena.stash"] = "{0} needs at least three free stash slots before a bout.",
            ["world.town.contract"] = "Contract: {0}.",
            ["world.town.contract.active"] = "Active contract: {0}.",
            ["world.town.contract.locked"] = "Contract: {0}, locked while another contract is under way.",
            ["world.town.contract.locked.enter"] = "{0} cannot be taken: finish the contract under way first.",
            ["world.town.contract.active.idle"] = "{0} is under way. There is nothing to settle here yet.",
            ["world.town.contract.skulls"] = "Contract: {0}, {1}.",
            ["world.town.contract.employer"] = "Contract: {0}, from {1}.",
            ["world.town.contract.employer.skulls"] = "Contract: {0}, from {1}, {2}.",
            ["contract.skulls.1"] = "one skull",
            ["contract.skulls.2"] = "two skulls",
            ["contract.skulls.3"] = "three skulls",
            ["world.town.leave"] = "Leave town, button.",
            // Tavern. The rumor and the drinking report are the game's own prose and
            // arrive verbatim; everything here is the mod's connective speech.
            ["world.tavern.screen"] = "Tavern. {0} Use Up and Down to review, Enter to pay, V to hear the last answer again, Escape to return to town.",
            ["world.tavern.action.rumor"] = "Buy the patrons a round for news and rumors, {0} crowns.",
            ["world.tavern.action.drink"] = "Buy your own men a round to lift their spirits, {0} crowns.",
            ["world.tavern.position"] = "Entry {0} of {1}.",
            ["world.tavern.purse"] = "{0} crowns available.",
            ["world.tavern.unheard"] = "Nothing heard yet.",
            ["world.tavern.unread"] = "Press V to hear it again.",
            ["world.tavern.result.rumor"] = "{0} Paid {1} crowns. {2} crowns remaining.",
            ["world.tavern.result.drink"] = "{0} Paid {1} crowns. {2} crowns remaining.",
            ["world.tavern.reread"] = "{0}",
            ["world.tavern.nothing.rumor"] = "The patrons have told you nothing yet. Press Enter to buy them a round.",
            ["world.tavern.nothing.drink"] = "Your men have not been bought a round yet. Press Enter to buy one.",
            ["world.tavern.error.money"] = "Not enough crowns.",
            // Temple. Wounded brothers with treatable injuries, and a price per injury.
            ["world.temple.screen"] = "Temple. {0} Use Up and Down to review the wounded, Enter to open a man's injuries, Escape to return to town.",
            ["world.temple.patient"] = "{0}, {1}. Treating all of them costs {2} crowns.",
            ["world.temple.injuries.one"] = "1 untreated injury",
            ["world.temple.injuries.many"] = "{0} untreated injuries",
            ["world.temple.position"] = "Patient {0} of {1}.",
            ["world.temple.empty"] = "No one needs treatment. {0} crowns available.",
            ["world.temple.empty.opened"] = "Temple. {0} Press Escape to return to town.",
            ["world.temple.injury"] = "{0}, {1} crowns, on {2}.",
            ["world.temple.injury.unaffordable"] = "Not enough crowns.",
            ["world.temple.injury.position"] = "Injury {0} of {1}.",
            ["world.temple.injury.opened"] = "Injuries. {0} Press Enter to pay for treatment; V or Escape to go back.",
            ["world.temple.result"] = "{0} treated on {1} for {2} crowns. {3} crowns remaining.",
            ["world.temple.error.money"] = "Not enough crowns to treat {0}.",
            // Taxidermist (crafting). The blueprint list is read-only until Enter
            // opens the craft action, because crafting both spends crowns and
            // consumes the trophies.
            ["world.craft.screen"] = "Taxidermist. {0} Use Up and Down to review the recipes, V for the details of one, Enter to craft it, Escape to return to town.",
            ["world.craft.blueprint"] = "{0}, {1} crowns.",
            ["world.craft.blocked.ingredients"] = "Missing ingredients.",
            ["world.craft.blocked.money"] = "Not enough crowns.",
            ["world.craft.details"] = "{0} ingredients, press V.",
            ["world.craft.position"] = "Recipe {0} of {1}.",
            ["world.craft.empty"] = "Nothing can be crafted yet. {0} crowns available.",
            ["world.craft.empty.opened"] = "Taxidermist. {0} Press Escape to return to town.",
            ["world.craft.details.none"] = "No details for {0}.",
            ["world.craft.detail.description"] = "{0}",
            ["world.craft.detail.ingredient"] = "{0} times {1}.",
            ["world.craft.detail.missing"] = "{0} still missing.",
            ["world.craft.detail.position"] = "Detail {0} of {1}.",
            ["world.craft.detail.opened"] = "Details. {0} V or Escape to go back.",
            ["world.craft.action"] = "Craft {0} for {1} crowns. {2} crowns available.",
            ["world.craft.action.blocked"] = "{0} cannot be crafted. {1}",
            ["world.craft.action.opened"] = "{0} Press Enter to confirm; V or Escape to go back.",
            ["world.craft.result"] = "{0} crafted for {1} crowns. {2} crowns remaining.",
            ["world.craft.error.money"] = "Not enough crowns to craft {0}.",
            ["world.craft.error.ingredients"] = "Missing ingredients for {0}.",
            // Harbour. Booking passage is the map's only fast travel, so Enter asks
            // once before it spends the crowns and moves the company.
            ["world.travel.screen"] = "Harbor. {0} Use Up and Down to review the destinations, V for the details of one, Enter to book passage, Escape to return to town.",
            // Name, owning faction (the banner a sighted player reads), fare. The
            // bearing follows, or "not yet seen" for a harbour still under fog.
            ["world.travel.destination"] = "{0}, {1}, {2} crowns.",
            ["world.travel.unknown"] = "Not yet seen.",
            ["world.travel.unaffordable"] = "Not enough crowns.",
            ["world.travel.position"] = "Destination {0} of {1}.",
            ["world.travel.empty"] = "No harbor can be reached from here. {0} crowns available.",
            ["world.travel.empty.opened"] = "Harbor. {0} Press Escape to return to town.",
            ["world.travel.detail"] = "{0}",
            ["world.travel.detail.position"] = "Detail {0} of {1}.",
            ["world.travel.detail.opened"] = "Details. {0} V or Escape to go back.",
            ["world.travel.details.none"] = "No details for {0}.",
            ["world.travel.confirm"] = "Sail to {0} for {1} crowns. {2} crowns available.",
            ["world.travel.confirm.blocked"] = "Not enough crowns.",
            ["world.travel.confirm.opened"] = "{0} Press Enter to confirm; V or Escape to go back.",
            ["world.travel.error.money"] = "Not enough crowns to sail to {0}: {1} needed, {2} available.",
            ["world.travel.error.gone"] = "{0} can no longer be reached from here.",
            ["world.travel.arrived"] = "Sailed to {0} for {1} crowns. {2} crowns remaining.",
            // Training hall. Three paid lessons per man, and a spoken reason for every
            // man vanilla silently leaves out of its list.
            ["world.training.screen"] = "Training Hall. {0} Use Up and Down to review your men, Enter to open a man's lessons, Escape to return to town.",
            ["world.training.man"] = "{0}, level {1}.",
            ["world.training.lessons"] = "{0} lessons.",
            ["world.training.position"] = "Man {0} of {1}.",
            ["world.training.reason.maxlevel"] = "Too experienced to learn here.",
            ["world.training.reason.trained"] = "Already training.",
            ["world.training.reason.slave"] = "A slave, and taught no further.",
            ["world.training.reason.none"] = "Cannot train here.",
            ["world.training.empty"] = "No one can train here. {0} crowns available.",
            ["world.training.empty.opened"] = "Training Hall. {0} Press Escape to return to town.",
            ["world.training.option"] = "{0}, {1} crowns, for {2}.",
            ["world.training.option.unaffordable"] = "Not enough crowns.",
            ["world.training.option.position"] = "Lesson {0} of {1}.",
            ["world.training.option.opened"] = "Lessons. {0} Press Enter to pay, V for what it teaches, Escape to go back.",
            ["world.training.blocked.maxlevel"] = "{0} is too experienced to learn anything here.",
            ["world.training.blocked.trained"] = "{0} is already training.",
            ["world.training.blocked.slave"] = "{0} is a slave, and will be taught no further.",
            ["world.training.blocked.none"] = "{0} cannot train here.",
            ["world.training.error.money"] = "Not enough crowns for {0}: {1} needed, {2} available.",
            ["world.training.result"] = "{0} paid for {1}: {2} crowns. {3} crowns remaining.",
            // World-map terrain names, keyed by Const.World.TerrainType (config/world.nut).
            ["world.terrain.0"] = "Impassable",
            ["world.terrain.1"] = "Ocean",
            ["world.terrain.2"] = "Plains",
            ["world.terrain.3"] = "Swamp",
            ["world.terrain.4"] = "Hills",
            ["world.terrain.5"] = "Forest",
            ["world.terrain.6"] = "Snowy forest",
            ["world.terrain.7"] = "Forest",
            ["world.terrain.8"] = "Autumn forest",
            ["world.terrain.9"] = "Mountains",
            ["world.terrain.10"] = "Urban",
            ["world.terrain.11"] = "Farmland",
            ["world.terrain.12"] = "Snow",
            ["world.terrain.13"] = "Badlands",
            ["world.terrain.14"] = "Tundra",
            ["world.terrain.15"] = "Steppe",
            ["world.terrain.16"] = "Shore",
            ["world.terrain.17"] = "Desert",
            ["world.terrain.18"] = "Oasis",
            // Said by the map explorer in place of the terrain of a hex under the drawn fog,
            // whose ground a sighted player cannot see either.
            ["world.terrain.unexplored"] = "Unexplored",
            ["world.terrain.unexplored.target"] = "unexplored ground",
            // Ctrl+G: the terrain around the company (or the explorer's cursor) in the six hex
            // directions, over the hexes on screen. Squirrel sends one label per sector; neighbouring
            // sectors with the same label are merged here. Kept as short as it can be (user
            // decision, dic 2026): a direction and a word or two, nothing else.
            ["world.terrain.unavailable"] = "Terrain cannot be read right now.",
            ["world.terrain.offscreen"] = "The company is not on screen. X brings the view back.",
            ["world.terrain.all"] = "All around: {0}.",
            ["world.terrain.part"] = "{0}: {1}.",
            ["world.terrain.dirs.two"] = "{0} and {1}",
            ["world.terrain.dirs.range"] = "{0} to {1}",
            ["world.terrain.pair"] = "{0} and {1}",
            ["world.terrain.class.sea"] = "sea",
            ["world.terrain.class.coast"] = "coast",
            ["world.terrain.class.mountains"] = "mountains",
            ["world.terrain.class.hills"] = "hills",
            ["world.terrain.class.forest"] = "forest",
            ["world.terrain.class.swamp"] = "swamp",
            ["world.terrain.class.snow"] = "snow",
            ["world.terrain.class.desert"] = "desert",
            ["world.terrain.class.plains"] = "plains",
            ["world.terrain.class.mixed"] = "mixed ground",
            ["world.terrain.class.unexplored"] = "unexplored",
            ["world.terrain.class.edge"] = "edge of the map",
            ["world.terrain.class.offscreen"] = "edge of the screen",
            // Page Up / Page Down: the camera's own zoom parameter, 1 being the normal view
            // Shift and X return to and larger farther out. At either end the end is named.
            ["world.zoom"] = "Zoom {0}.",
            ["world.zoom.near"] = "Zoom {0}, closest.",
            ["world.zoom.far"] = "Zoom {0}, farthest.",
            // F1 key help. One key per row, navigated like every other list; Squirrel
            // owns which rows a surface has, this owns what each of them says. Keep a
            // row to one sentence: it is read while the player is looking for one key,
            // not studying the manual.
            ["help.screen"] = "{0} key help, {1} keys. {2} Use Up and Down to review, Escape or F1 to close.",
            ["help.position"] = "Key {0} of {1}.",
            ["help.closed"] = "Key help closed.",
            // Appended to every in-game key list by the mod, so it lives under
            // "help.shared." and is written once. See ComposeHelpRow.
            ["help.shared.options"] = "Ctrl plus F1 opens the mod options, including the sound tutorial.",

            // Mod options (Ctrl plus F1), and the sound tutorial inside it. The
            // mode wording names what it silences rather than what it enables: a
            // player opens this window because something is saying too much, and
            // "spoken only" answers that question where "mode 2" would not.
            ["options.screen"] = "Mod options, {0} settings. {1} Up and Down to review, Left and Right to change, Enter to activate, Escape to close.",
            ["options.position"] = "Setting {0} of {1}.",
            ["options.closed"] = "Options closed.",
            ["options.row.mode"] = "Battlefield feedback: {0}.",
            ["options.row.rolls"] = "Hit chance and roll in the combat log: {0}.",
            ["options.row.worldsonar"] = "Map sonar: {0}. Press Enter to open its settings.",
            ["options.row.tutorial"] = "Sound tutorial. Press Enter to open.",
            ["options.row.order"] = "Map tile readout order: {0}.",
            ["options.order.terrain"] = "terrain, road, trails",
            ["options.order.road"] = "road, terrain, trails",
            ["options.order.tracks"] = "trails, road, terrain",
            ["options.mode.both"] = "sounds and speech",
            ["options.mode.sonar"] = "sounds only",
            ["options.mode.speech"] = "speech only",

            ["options.map.screen"] = "Map sonar, {0} settings. {1} Up and Down to review, Left and Right to change, Escape to go back.",
            ["options.map.row.sonar.master"] = "Map sonar: {0}. Also Ctrl plus S on the map.",
            ["options.map.row.sonar.settlement"] = "Settlements: {0}.",
            ["options.map.row.sonar.settlement.rate"] = "Settlements, one ping {0}.",
            ["options.map.row.sonar.location"] = "Camps and ruins: {0}.",
            ["options.map.row.sonar.location.rate"] = "Camps and ruins, one ping {0}.",
            ["options.map.row.sonar.allied"] = "Allied parties: {0}.",
            ["options.map.row.sonar.allied.rate"] = "Allied parties, one ping {0}.",
            ["options.map.row.sonar.hostile"] = "Hostile parties: {0}.",
            ["options.map.row.sonar.hostile.rate"] = "Hostile parties, one ping {0}.",
            ["options.map.row.sonar.battle"] = "Battles between parties: {0}.",
            ["options.map.row.sonar.battle.rate"] = "Battles between parties, one ping {0}.",
            ["options.map.row.sonar.company"] = "Your own company, while the map explorer is away from it: {0}.",
            ["options.map.row.sonar.company.rate"] = "Your own company, one ping {0}.",
            ["options.map.state.on"] = "on",
            ["options.map.state.off"] = "off",
            ["options.map.every"] = "every {0} milliseconds",

            ["options.cue.screen"] = "Sound tutorial, {0} sounds. {1} Up and Down to review, Space to play, Escape to go back.",
            ["options.position.cue"] = "Sound {0} of {1}.",
            ["options.cue.ally.turn1"] = "Ally, acts in one turn",
            ["options.cue.ally.turn2"] = "Ally, acts in two turns",
            ["options.cue.ally.turn3"] = "Ally, acts in three turns",
            ["options.cue.ally.many"] = "Ally, acts in more than three turns",
            ["options.cue.ally.done"] = "Ally, has already acted",
            ["options.cue.enemy.turn1"] = "Enemy, acts in one turn",
            ["options.cue.enemy.turn2"] = "Enemy, acts in two turns",
            ["options.cue.enemy.turn3"] = "Enemy, acts in three turns",
            ["options.cue.enemy.many"] = "Enemy, acts in more than three turns",
            ["options.cue.enemy.done"] = "Enemy, has already acted",
            ["options.cue.ground.up"] = "Higher ground",
            ["options.cue.ground.down"] = "Lower ground",
            ["options.cue.ground.blocked"] = "Impassable ground",
            ["options.cue.ground.corpse"] = "A body on the ground",
            ["options.cue.morale.confident"] = "Confident morale",
            ["options.cue.morale.steady"] = "Steady morale",
            ["options.cue.morale.wavering"] = "Wavering morale",
            ["options.cue.morale.breaking"] = "Breaking morale",
            ["options.cue.morale.fleeing"] = "Fleeing morale",
            ["options.cue.world.settlement"] = "Map, settlement",
            ["options.cue.world.location"] = "Map, camp or ruin",
            ["options.cue.world.allied"] = "Map, allied party",
            ["options.cue.world.hostile"] = "Map, hostile party",
            ["options.cue.world.battle"] = "Map, a battle between two parties",
            ["options.cue.world.company"] = "Map, your own company, while the map explorer is away from it",
            ["options.cue.world.selected"] = "Map, the row chosen in the L list",
            ["help.context.combat"] = "Battle",
            ["help.context.combat.sheet"] = "Character sheet",
            ["help.context.combat.inspect"] = "Unit inspection",
            ["help.context.combat.result"] = "Battle result",
            ["help.context.world"] = "World map",
            ["help.context.world.explorer"] = "Map explorer",
            ["help.context.world.survey"] = "Survey list",
            ["help.context.world.near"] = "Neighbours",
            ["help.context.world.regions"] = "Regions",
            ["help.context.world.status"] = "Company status",
            ["help.context.world.sheet"] = "Character screen",
            ["help.context.world.town"] = "Settlement",
            ["help.context.world.marketstatus"] = "Company status in the market",
            ["help.context.world.market"] = "Market",
            ["help.context.world.recruit"] = "Recruitment",
            ["help.context.world.tavern"] = "Tavern",
            ["help.context.world.temple"] = "Temple",
            ["help.context.world.craft"] = "Taxidermist",
            ["help.context.world.travel"] = "Harbor",
            ["help.context.world.training"] = "Training hall",
            ["help.context.world.retinue"] = "Retinue",
            ["help.context.world.list"] = "List",
            ["help.context.world.event"] = "Event",
            ["help.context.world.encounter"] = "Encounter",
            ["help.context.menu"] = "Menu",
            ["help.context.dialog"] = "Confirmation",
            // Tactical combat.
            ["help.combat.cursor"] = "Q, W, E, A, S and D move the tile cursor to the six neighbours; visible enemies include their equipped weapon.",
            ["help.combat.recenter"] = "X recentres the cursor on the active man.",
            ["help.combat.enemies"] = "Z cycles the visible enemies by distance, Shift plus Z the other way; armed enemies include their weapon.",
            ["help.combat.allies"] = "H cycles your other men by distance, Shift plus H the other way.",
            ["help.combat.inspect"] = "V inspects the unit under the cursor; an armed enemy's name includes its weapon.",
            ["help.combat.terrain"] = "Alt plus V describes the cursor tile, terrain effects, concealment, retreat and movement costs.",
            ["help.combat.inspectlist"] = "Shift plus V opens that inspection as a list, one fact per row.",
            ["help.combat.quickequipment"] = "Shift plus E reads the equipment of the unit under the cursor.",
            ["help.combat.quickeffects"] = "Shift plus F reads all effects on the unit under the cursor.",
            ["help.combat.quickstats"] = "Shift plus D reads damage, armor damage, head hit chance and vision for the unit under the cursor.",
            ["help.combat.quickbags"] = "Shift plus A reads every unlocked bag slot of the unit under the cursor, including empty slots.",
            ["help.combat.quickarmor"] = "Shift plus W reads the body and head armor of the unit under the cursor, with names and current durability.",
            ["help.combat.act"] = "G acts on the cursor tile: walk there, or use the armed skill.",
            ["help.combat.pickup"] = "P opens ground items under the active man. I opens his equipment.",
            ["help.combat.status"] = "T reads the active man's action points and fatigue.",
            ["help.combat.unitturn"] = "Shift plus T reads the turn timing and fatigue of the unit under the cursor.",
            ["help.combat.turnorder"] = "Tab reads the turn order for the round, naming each enemy's weapon.",
            ["help.combat.threats"] = "B lists the visible enemies by distance, including each equipped weapon.",
            ["help.combat.adjacent"] = "Shift plus B lists the enemies next to the cursor tile, with their weapons and clock directions.",
            ["help.combat.neighbours"] = "Control plus B lists the allies next to the cursor tile, with their weapons and clock directions.",
            ["help.combat.factors"] = "Control plus X, with a skill armed, reads the hit chance on the cursor tile and every factor for and against it.",
            ["help.combat.area"] ="Shift plus X, with a skill armed, names the allies the attack on the cursor tile could hit, with their health.",
            ["help.combat.skills"] = "Shift plus S reads the active man's skills, with costs and whether each can be used.",
            ["help.combat.hotkeys"] = "The number row and the numpad use skills 1 to 10, as in the unmodded game.",
            ["help.combat.sheet"] = "C opens the character sheet.",
            ["help.combat.endround"] = "R ends the round.",
            ["help.combat.wait"] = "Space waits this man's turn.",
            ["help.combat.sheet.move"] = "Up, Down, Home and End walk the sheet.",
            ["help.combat.sheet.details"] = "V opens the focused row's own details.",
            ["help.combat.sheet.equip"] = "Enter on a backpack slot opens its equip action; Enter again performs it.",
            ["help.combat.sheet.switch"] = "A and D, or Left and Right, or Tab, change brother without losing your place.",
            ["help.combat.sheet.close"] = "C, I or Escape closes the sheet.",
            ["help.combat.inspect.move"] = "Up, Down, Home and End walk the unit's facts.",
            ["help.combat.inspect.details"] = "V opens the focused row's own tooltip.",
            ["help.combat.inspect.close"] = "Shift plus V, or Escape, closes the list.",
            ["help.combat.ground.move"] = "Page Up and Page Down switch equipment, backpack and ground. Up, Down, Home and End choose a row.",
            ["help.combat.ground.take"] = "V reads the item. T reads action points and fatigue. Enter opens actions. Use arrows to hear costs and Enter to confirm.",
            ["help.combat.ground.close"] = "Escape backs out. I closes the inventory. P goes to the ground.",
            ["help.combat.result.move"] = "Page Up and Page Down jump between results, statistics, loot and stash. Up, Down, Home and End move through rows.",
            ["help.combat.result.activate"] = "Enter takes loot, returns a stash item or activates a button. Escape backs out or leaves.",
            ["help.combat.result.details"] = "V reads the focused loot item's tooltip.",
            ["help.combat.result.lootall"] = "L takes everything.",
            ["help.combat.result.repeat"] = "R repeats the current row.",
            // World map.
            ["help.world.move"] = "Q, W, E, A, S and D walk the company one hex; hold one to keep walking.",
            ["help.world.march"] = "Shift plus a direction marches that way until something stops you.",
            ["help.world.brake"] = "Space stops the company and pauses the game.",
            ["help.world.route"] = "G names where the company is going, how far is left and roughly how long, at any point of a march. Shift plus G measures the trip to whatever a list is focused on, without ordering it.",
            ["help.world.enter"] = "Enter enters the place you are standing on, or engages a party at contact range. Hold Ctrl to attack a party you are allied with, which breaks that alliance.",
            ["help.world.region"] = "Z reads your company's position within the current named region.",
            ["help.world.regions"] = "Shift plus Z lists the regions you have explored, what you know in each, and how much of each is still unmapped.",
            ["help.world.places"] = "B lists the settlements and locations you know of.",
            ["help.world.parties"] = "Shift plus B lists the parties in sight.",
            ["help.world.radar"] = "L names what the map sonar is hearing, nearest first; Shift plus L walks back towards you. V reads the details of the one you are on, and Enter travels to it.",
            ["help.world.sonar"] = "Ctrl plus S turns the map sonar on and off.",
            ["help.world.tracks"] = "Shift plus F names who has crossed the ground in sight on screen, and from which directions.",
            ["help.world.roads"] = "Shift plus R counts the road segments on screen in each direction.",
            ["help.world.terrain"] = "Ctrl plus G describes the terrain on screen around the company, in six directions.",
            ["help.world.zoom"] = "Page Up and Page Down zoom the map in and out and say the zoom level. 1 is the normal view. X centres the map on your company and keeps the current zoom.",
            ["help.world.status"] = "F2 opens company status and wounded brothers, including repair and healing times.",
            ["help.world.explorer"] = "M turns the map explorer on and off.",
            ["help.world.camp"] = "T makes or breaks camp.",
            ["help.world.campdetails"] = "Shift plus T explains the state of the camp.",
            ["help.world.sheet"] = "C or I opens the character screen.",
            ["help.world.obituary"] = "O opens the obituary.",
            ["help.world.relations"] = "R opens factions and relations.",
            ["help.world.retinue"] = "P opens the Retinue.",
            ["help.world.menu"] = "Escape opens the pause menu.",
            ["help.world.explorer.move"] = "Q, W, E, A, S and D move the cursor over the map, one hex at a time, and stop it following the company.",
            ["help.world.explorer.recenter"] = "X recentres the cursor on the company, reads its hex and keeps the cursor and the view on the company as it marches.",
            ["help.world.explorer.bearing"] = "Shift plus X reads the cursor's distance and direction from the company.",
            ["help.world.explorer.region"] = "Z reads the cursor's position within its named region.",
            ["help.world.explorer.terrain"] = "Ctrl plus G describes the terrain on screen around the cursor, in six directions.",
            ["help.world.explorer.tracks"] = "Shift plus F names who has crossed the ground in sight on screen, and from which directions of the cursor.",
            ["help.world.explorer.roads"] = "Shift plus R counts the road segments on screen in each direction from the cursor.",
            ["help.world.explorer.zoom"] = "Page Up and Page Down zoom the map in and out and say the zoom level. 1 is the normal view. X centres the map on your company and keeps the current zoom.",
            ["help.world.explorer.radar"] = "L names what the sonar is hearing from the cursor, nearest first; Shift plus L walks back. V reads the details of the one you are on, and Enter travels there.",
            ["help.world.explorer.sonar"] = "Ctrl plus S turns the map sonar on and off.",
            ["help.world.explorer.list"] = "V reads the cursor's hex as a list, one row at a time.",
            ["help.world.explorer.travel"] = "G sends the company to the cursor hex, and says what the trip will cost.",
            ["help.world.explorer.preview"] = "Shift plus G measures the trip to the cursor without ordering it: length, road, rivers, time, and any known hostile near the way.",
            ["help.world.explorer.leave"] = "M leaves the explorer.",
            ["help.world.survey.move"] = "Up, Down, Home and End walk the list.",
            ["help.world.survey.details"] = "V opens the focused entry's details as a sub-list; V or Escape closes it again.",
            ["help.world.survey.nearby"] = "N opens what lies around the focused place: the settlements nearest to it, with the bearing and the road measured from there instead of from the company.",
            ["help.world.survey.activate"] = "Enter travels to the focused place, chases the focused enemy party, or goes to where any other party stands now, without following it. Shift plus Enter, or Shift plus G, measures the trip instead of ordering it. Hold Ctrl to attack a party you are allied with, which breaks that alliance.",
            ["help.world.survey.pages"] = "Page Down and Page Up switch between settlements, locations, landmarks and the objectives your contracts point at.",
            ["help.world.survey.close"] = "B closes the list.",
            ["help.world.near.move"] = "Up, Down, Home and End walk the neighbours, nearest first.",
            ["help.world.near.deeper"] = "N moves the list onto the focused settlement and lists what lies around that one, so the map can be walked from town to town.",
            ["help.world.near.details"] = "V opens the focused settlement's details as a sub-list; V or Escape closes them again.",
            ["help.world.near.back"] = "Escape goes back to the place you came from, and out of the list once there is none left. On the header row V does the same.",
            ["help.world.near.activate"] = "Enter travels to the focused settlement. Shift plus Enter, or Shift plus G, measures that trip from the company instead of ordering it.",
            ["help.world.near.close"] = "B closes the list.",
            ["help.world.regions.move"] = "Up, Down, Home and End walk the regions, nearest first.",
            ["help.world.regions.sections"] = "Page Down and Page Up switch between land and sea.",
            ["help.world.regions.details"] = "V lists the settlements and locations you know in the focused region; V again goes back.",
            ["help.world.regions.activate"] = "Enter opens that same list, and Enter on one of its places travels there; Shift plus Enter measures the trip instead.",
            ["help.world.regions.close"] = "Shift plus Z closes the list.",
            ["help.world.status.move"] = "Up, Down, Home and End walk the facts.",
            ["help.world.status.sections"] = "Page Down and Page Up switch between company status and wounded brothers.",
            ["help.world.status.ambition"] = "Enter on the ambition row abandons it, when the game allows it.",
            ["help.world.status.contract"] = "Enter on the active contract row cancels it after confirmation.",
            ["help.world.status.close"] = "F2 closes the list.",
            ["help.world.sheet.sections"] = "Page Down and Page Up move between sheet, equipment, backpack, stash, perks and formation.",
            ["help.world.sheet.move"] = "Up, Down, Home and End walk the current section.",
            ["help.world.sheet.details"] = "V opens the focused row's own details.",
            ["help.world.sheet.actions"] = "Enter opens what can be done with the focused row.",
            ["help.world.sheet.switch"] = "A and D, or Left and Right, or Tab, change brother without losing your place. In the formation section A and D walk the field instead, and Left, Right and Tab change brother there.",
            ["help.world.sheet.formation"] = "In the formation section the field stands as it does in battle: the front line on the right, the back line and the reserve to its left, nine positions north to south. W and S walk one line, E and D cross toward the front line, Q and A toward the back; E and A keep the position, D and Q slide one along.",
            ["help.world.sheet.close"] = "C, I or Escape closes the screen.",
            ["help.world.town.move"] = "Up, Down, Home and End walk the buildings and the contracts.",
            ["help.world.town.activate"] = "Enter opens the focused building or contract.",
            ["help.world.town.situations"] = "V reads what a situation of the town means.",
            ["help.world.town.leave"] = "Escape leaves the settlement.",
            ["help.world.market.status"] = "F2 reviews company status and wounded brothers without leaving the market. Home in the stash repeats the free space.",
            ["help.world.marketstatus.move"] = "Up, Down, Home and End review the facts. Page Up and Page Down switch categories. Enter repeats the current row.",
            ["help.world.marketstatus.close"] = "F2 or Escape returns to the market.",
            ["help.world.market.pages"] = "Page Down and Page Up switch between overview, stock and company stash.",
            ["help.world.market.move"] = "Up, Down, Home and End walk the items.",
            ["help.world.market.actions"] = "Enter opens the actions for the focused item: buy, sell, repair, sort, filter.",
            ["help.world.market.details"] = "V reads the item's tooltip and compares it with what a brother wears.",
            ["help.world.market.compare"] = "A and D, or Left and Right, or Tab, change which brother that comparison uses, and name what he already wears in that slot.",
            ["help.world.market.back"] = "Escape returns to the settlement.",
            ["help.world.recruit.move"] = "Up, Down, Home and End walk the candidates.",
            ["help.world.recruit.details"] = "V opens the candidate's background, equipment and known traits.",
            ["help.world.recruit.actions"] = "Enter offers hiring the candidate or paying for a tryout.",
            ["help.world.recruit.back"] = "Escape returns to the settlement.",
            ["help.world.tavern.move"] = "Up and Down walk the two paid rounds.",
            ["help.world.tavern.buy"] = "Enter pays for the focused round.",
            ["help.world.tavern.reread"] = "V repeats the rumor or the report it produced.",
            ["help.world.tavern.back"] = "Escape returns to the settlement.",
            ["help.world.temple.move"] = "Up, Down, Home and End walk the wounded.",
            ["help.world.temple.injuries"] = "Enter opens that man's treatable injuries.",
            ["help.world.temple.pay"] = "Enter again pays for the focused treatment; V or Escape backs out.",
            ["help.world.temple.back"] = "Escape returns to the settlement.",
            ["help.world.craft.move"] = "Up, Down, Home and End walk the recipes.",
            ["help.world.craft.details"] = "V opens the recipe's description and ingredients.",
            ["help.world.craft.craft"] = "Enter opens the craft action; Enter again pays for it.",
            ["help.world.craft.back"] = "Escape returns to the settlement.",
            ["help.world.travel.move"] = "Up, Down, Home and End walk the destinations.",
            ["help.world.travel.details"] = "V opens the destination's description as a sub-list.",
            ["help.world.travel.sail"] = "Enter asks to confirm the passage; Enter again pays and sails.",
            ["help.world.travel.back"] = "Escape returns to the settlement.",
            ["help.world.training.move"] = "Up, Down, Home and End walk your men.",
            ["help.world.training.lessons"] = "Enter opens that man's three lessons, or says why he cannot train.",
            ["help.world.training.pay"] = "Enter again pays for the focused lesson.",
            ["help.world.training.details"] = "V reads what the focused lesson teaches.",
            ["help.world.training.back"] = "Escape leaves the lessons, then the building.",
            ["help.world.retinue.move"] = "Up, Down, Home and End walk the seats or the candidates.",
            ["help.world.retinue.activate"] = "Enter hires, replaces or buys the focused one.",
            ["help.world.retinue.back"] = "P or Escape goes back.",
            ["help.world.list.move"] = "Up, Down, Home and End walk the list.",
            ["help.world.list.close"] = "Escape closes the screen.",
            ["help.world.relations.move"] = "Up, Down, Home and End walk the factions, or the details of one.",
            ["help.world.relations.sections"] = "Page Down and Page Up switch between noble houses, settlements and, when there are any, city states.",
            ["help.world.relations.details"] = "V opens the focused faction's details: motto, description, members, what a house rules, who rules a settlement, and the recent reasons the relation changed. V again goes back.",
            ["help.world.relations.close"] = "R or Escape closes the screen.",
            ["help.world.event.move"] = "Up and Down walk the options.",
            ["help.world.event.activate"] = "Enter chooses the focused option.",
            ["help.world.event.hotkeys"] = "The number keys 1 to 6 choose an option directly, as in the unmodded game.",
            ["help.world.encounter.move"] = "Up, Down, Home and End walk the scout report.",
            ["help.world.encounter.activate"] = "Enter runs the focused action: engage, or review the formation.",
            ["help.world.encounter.retreat"] = "Escape retreats, when the encounter allows it.",
            ["help.menu.move"] = "Up, Down, Home and End walk the entries.",
            ["help.menu.activate"] = "Enter activates the focused entry.",
            ["help.menu.adjust"] = "Left and Right change the focused setting, in Options.",
            ["help.menu.details"] = "V explains the focused option, in New Campaign.",
            ["help.menu.back"] = "Escape goes back one step; in New Campaign, back one page.",
            ["help.dialog.move"] = "Up, Down, Home and End walk the choices.",
            ["help.dialog.activate"] = "Enter takes the focused choice.",
            ["help.dialog.cancel"] = "Escape takes the secondary choice.",
        };
    }
}
