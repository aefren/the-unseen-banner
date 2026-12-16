using System.Text.Json;
using System.Text.RegularExpressions;

namespace TheUnseenBanner.Companion
{
    /// <summary>
    /// Bridge plan B (docs/arquitectura-propuesta-y-roadmap.md, tarea 0.4): the
    /// game's own log.html is a live-appended HTML debug log shared with the
    /// engine and every other mod. We tail it and pick out only the lines we
    /// ourselves wrote via ::logInfo, marked with <see cref="Marker"/>, then
    /// speak them. If tarea 0.4 settles on a live WebSocket/XHR bridge instead,
    /// this is the only file that changes — Speech and the message shape stay.
    /// </summary>
    internal static class LogBridge
    {
        private const string Marker = "UB_MSG:";
        private const string EntryEnd = "</div>";
        private static readonly Regex CombatRollSuffix = new(
            @" \(Chance:\s*(\d+),\s*Rolled:\s*(\d+)\)$",
            RegexOptions.CultureInvariant);

        // How often we re-check the file for growth. Not in a config file yet: the
        // companion's only one, sonar.json, holds audio settings.
        private const int PollMilliseconds = 100;
        /// <summary>Fields in a packed route: "kind|tiles|road|river|hours|
        /// dangerDist|dangerCount|foodShort|regions|towns|dangerName". Split with this
        /// cap so the three free-text fields at the end keep any separator of their
        /// own.</summary>
        private const int RouteFields = 11;

        /// <param name="fromStart">Read the file from its first byte instead of its
        /// end. Only safe when the log is known to hold this session alone, which is
        /// the case when the game itself started the companion.</param>
        internal static void Watch(string path, CancellationToken token, bool fromStart = false)
        {
            new Thread(() => Run(path, token, fromStart)) { IsBackground = true }.Start();
        }

        private static void Run(string path, CancellationToken token, bool fromStart)
        {
            long position = 0;
            try
            {
                if (!fromStart && File.Exists(path))
                {
                    using var initial = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    // Start at end-of-file: we only want events from now on, not
                    // the whole session's history replayed on companion startup.
                    // A companion started before the game reads the previous
                    // session's log here, and the truncation check below takes it
                    // back to the top once the game rewrites the file.
                    position = initial.Length;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine($"[LogBridge] Could not open {path}: {e.Message}");
                return;
            }

            while (!token.IsCancellationRequested)
            {
                try
                {
                    using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    if (fs.Length < position)
                    {
                        // The game truncates and rewrites log.html on every launch.
                        // Restart from the top of the new file — its early content is
                        // engine startup noise with no UB_MSG lines, so no replay risk.
                        position = 0;
                    }
                    if (fs.Length > position)
                    {
                        fs.Seek(position, SeekOrigin.Begin);
                        using var reader = new StreamReader(fs);
                        string chunk = reader.ReadToEnd();
                        position = fs.Length;
                        ProcessChunk(chunk);
                    }
                }
                catch (IOException)
                {
                    // The game holds this file open and writes to it continuously;
                    // an occasional lock conflict is expected. Retry next tick.
                }
                catch (Exception e)
                {
                    Console.WriteLine($"[LogBridge] Tail error: {e.Message}");
                }

                Thread.Sleep(PollMilliseconds);
            }
        }

        private static void ProcessChunk(string chunk)
        {
            int searchFrom = 0;
            while (true)
            {
                int markerIndex = chunk.IndexOf(Marker, searchFrom, StringComparison.Ordinal);
                if (markerIndex < 0) break;

                int jsonStart = markerIndex + Marker.Length;
                int jsonEnd = chunk.IndexOf(EntryEnd, jsonStart, StringComparison.Ordinal);
                if (jsonEnd < 0) break; // entry not fully written yet; pick it up next poll

                string json = chunk.Substring(jsonStart, jsonEnd - jsonStart);
                searchFrom = jsonEnd + EntryEnd.Length;

                HandleMessage(json);
            }
        }

        private static void HandleMessage(string json)
        {
            try
            {
                // The game writes log.html as HTML, so it may entity-escape the
                // quotes in our JSON payload; undo that before parsing.
                json = System.Net.WebUtility.HtmlDecode(json);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                string canal = root.GetProperty("canal").GetString() ?? "interrupt";
                string texto = root.GetProperty("texto").GetString() ?? "";
                string categoria = GetOptionalString(root, "categoria");
                string valor = GetOptionalString(root, "valor");
                string detalle = GetOptionalString(root, "detalle");
                string hermano = GetOptionalString(root, "hermano");
                string detalles = GetOptionalString(root, "detalles");
                string contexto = GetOptionalString(root, "contexto");
                string acciones = GetOptionalString(root, "acciones");
                string comparacion = GetOptionalString(root, "comparacion");
                string cadaver = GetOptionalString(root, "cadaver");
                string talento = GetOptionalString(root, "talento");
                string suelo = GetOptionalString(root, "suelo");
                string arma = GetOptionalString(root, "arma");
                string ruta = GetOptionalString(root, "ruta");

                // Pure positional sound has no spoken representation. Keeping it
                // on its own protocol channel means it bypasses localization,
                // TextCleaner, Tolk de-duplication and the FIFO/interrupt speech
                // semantics while retaining the already verified log-tail bridge.
                if (canal == "sonar")
                {
                    if (categoria == "combat.sonar")
                        CombatSonar.Play(texto, valor, detalle);
                    else if (categoria == "world.sonar")
                        WorldSonar.Apply(texto);
                    // One-shot placement of the radar row L has just focused. Same
                    // channel because it is pure sound with no spoken form, and a
                    // separate category because it carries a position and no scene.
                    else if (categoria == "world.cue")
                        WorldSonar.PlayCue(texto);
                    return;
                }

                string spoken = categoria switch
                {
                    "tile.readout" => ComposeTileReadout(
                        valor, texto, detalle, cadaver, comparacion, suelo, arma,
                        GetOptionalString(root, "efecto"), GetOptionalString(root, "terreno")),
                    "combat.log" => ComposeCombatLog(texto, valor),
                    "combat.move.unit" => ComposeUnitMove(texto, valor, detalle),
                    "combat.skill.selected" => ComposeSkillSelected(texto, valor, detalle),
                    "combat.move" => ComposeMove(valor),
                    "combat.ground.item" => ComposeGroundItem(texto, valor, detalle),
                    "combat.status" => ComposeStatus(detalle),
                    "combat.turnorder" => ComposeTurnOrder(texto),
                    "combat.enemies" => ComposeEnemies(texto, valor),
                    "combat.engaged" => ComposeEngaged(texto, valor),
                    "combat.neighbours" => ComposeNeighbours(texto, valor),
                    "combat.area" => ComposeArea(texto, valor, detalle),
                    "combat.factors" => ComposeFactors(texto, valor, detalle),
                    "combat.skills" => ComposeSkills(texto, valor),
                    "combat.inspect" => ComposeInspect(texto, valor, detalle, cadaver, arma),
                    "combat.inspect.menu.screen" => L10n.F(categoria,
                        EnemyWithWeapon(texto, valor)),
                    "combat.inspect.header.enemy" => L10n.F(categoria,
                        EnemyWithWeapon(texto, detalle), valor),
                    "combat.inspect.effects" => ComposeSheetList(
                        "combat.inspect.effects", texto, valor),
                    "combat.inspect.stats" => ComposeInspectStats(texto, valor, detalle),
                    "combat.inspect.bags" => ComposeInspectBags(texto, valor, detalle),
                    "combat.inspect.armor" => ComposeInspectArmor(texto, valor, detalle),
                    "combat.inspect.turn" => ComposeInspectTurn(
                        texto, valor, detalle, arma),
                    "combat.inspect.menu.morale"
                        => L10n.F(categoria, L10n.T("combat.morale." + valor)),
                    "combat.sheet.mood" => L10n.F("combat.sheet.mood", L10n.T("combat.mood." + valor)),
                    "combat.sheet.skills" => ComposeSheetSkills(texto, valor),
                    "combat.sheet.injuries" => ComposeSheetList("combat.sheet.injuries", texto, valor),
                    "combat.sheet.traits" => ComposeSheetList("combat.sheet.traits", texto, valor),
                    "combat.sheet.perks" => ComposeSheetList("combat.sheet.perks", texto, valor),
                    "combat.sheet.equipment" => ComposeSheetList("combat.sheet.equipment", texto, valor),
                    "world.character.equipment.slot" => ComposeEquipmentSlot(texto, valor, detalle),
                    "world.character.bag.slot" => ComposeBagSlot(texto, valor, detalle),
                    "world.character.stash.item" => ComposeStashItem(texto, valor),
                    "world.character.stash.commands" => ComposeStashCommands(valor),
                    "world.inventory.action" => ComposeInventoryAction(texto, valor, detalle),
                    "world.inventory.actions.none" => texto.Length > 0
                        ? L10n.F("world.inventory.actions.none", texto)
                        : L10n.T("world.inventory.actions.none_empty"),
                    "world.inventory.error" => L10n.T("world.inventory.error." + valor),
                    string key when key.StartsWith("world.inventory.result.", StringComparison.Ordinal)
                        => L10n.F(key, texto),
                    "world.market.screen" => ComposeMarketScreen(texto, valor, detalle),
                    "world.market.buy.item" => ComposeMarketItem(
                        texto, valor, detalle, hermano, comparacion, isBuying: true),
                    "world.market.sell.item" => ComposeMarketItem(
                        texto, valor, detalle, hermano, comparacion, isBuying: false),
                    "world.market.comparison.switch" => ComposeMarketComparisonSwitch(
                        hermano, comparacion, valor),
                    "world.market.commands" => ComposeMarketCommands(valor),
                    "world.market.empty" => ComposeMarketEmpty(texto, detalle),
                    "world.market.action" => ComposeMarketAction(texto, valor, detalle),
                    "world.market.actions.none" => texto.Length > 0
                        ? L10n.F("world.market.actions.none", texto)
                        : L10n.T("world.market.actions.none_empty"),
                    "world.market.confirm" => ComposeMarketConfirmation(texto, valor, detalle),
                    "world.market.confirm.cancelled" => L10n.F(categoria, texto),
                    "world.market.error" => L10n.T("world.market.error." + valor),
                    "world.market.result.buy" or "world.market.result.sell"
                        => ComposeTrade(categoria, texto, valor, detalle),
                    string key when key.StartsWith("world.market.result.", StringComparison.Ordinal)
                        => L10n.F(key, texto, valor, detalle),
                    "world.recruit.candidate" => ComposeRecruitCandidate(texto, valor, detalle),
                    "world.recruit.empty" => ComposeRecruitEmpty(valor, detalle),
                    "world.recruit.action" => ComposeRecruitAction(texto, valor, detalle),
                    "world.recruit.actions.none" => L10n.F(categoria, texto),
                    "world.recruit.error" => L10n.T("world.recruit.error." + valor),
                    "world.tavern.action" => ComposeTavernAction(texto, valor, detalle),
                    "world.tavern.error" => L10n.T("world.tavern.error." + valor),
                    "world.temple.patient" => ComposeTemplePatient(texto, detalle),
                    "world.temple.empty" => ComposeTempleEmpty(valor, detalle),
                    "world.temple.injury" => ComposeTempleInjury(texto, valor, detalle),
                    "world.temple.result" => ComposeTempleResult(texto, valor, detalle),
                    "world.temple.error" => L10n.F("world.temple.error." + valor, texto),
                    "world.craft.blueprint" => ComposeCraftBlueprint(texto, valor, detalle),
                    "world.craft.empty" => ComposeCraftEmpty(valor, detalle),
                    "world.craft.detail.description"
                        => ComposeCraftDetail(L10n.F("world.craft.detail.description", texto), detalle),
                    "world.craft.detail.ingredient"
                        => ComposeCraftDetail(ComposeCraftIngredient(texto, valor), detalle),
                    "world.craft.details.none" => L10n.F(categoria, texto),
                    "world.craft.action" => ComposeCraftAction(texto, valor, detalle),
                    "world.craft.result" => L10n.F(categoria, texto, valor, detalle),
                    "world.craft.error" => L10n.F("world.craft.error." + valor, texto),
                    "world.travel.destination" => ComposeTravelDestination(texto, valor, detalle),
                    "world.travel.empty" => ComposeTravelEmpty(valor, detalle),
                    "world.travel.detail" => ComposeTravelDetail(texto, valor, detalle),
                    "world.travel.confirm" => ComposeTravelConfirm(texto, valor, detalle),
                    "world.travel.error" => ComposeTravelError(texto, valor, detalle),
                    "world.training.man" => ComposeTrainingMan(texto, detalle),
                    "world.training.empty" => ComposeTrainingEmpty(valor, detalle),
                    "world.training.option" => ComposeTrainingOption(texto, valor, detalle),
                    "world.training.blocked" => L10n.F("world.training.blocked." + valor, texto),
                    "world.training.error" => ComposeTrainingError(texto, valor, detalle),
                    "world.training.result" => ComposeTrainingResult(texto, valor, detalle),
                    string key when key.StartsWith("world.recruit.result.", StringComparison.Ordinal)
                        => L10n.F(key, texto, valor, detalle),
                    "world.character.perk" => ComposeWorldPerk(texto, valor, detalle),
                    "world.character.perks.summary" => L10n.F(categoria, valor, detalle),
                    "world.character.perks.summary.no_action" => L10n.T(categoria),
                    "world.character.perk.actions.none" => L10n.F(categoria, texto,
                        L10n.T("world.character.perk.state." + valor)),
                    string key when key.StartsWith("world.character.perk.result.",
                        StringComparison.Ordinal) => L10n.F(key, texto, valor),
                    "world.character.levelup.attribute"
                        => ComposeLevelUpAttribute(texto, valor, detalle),
                    "world.character.levelup.confirm"
                        => ComposeLevelUpConfirm(texto, valor, detalle),
                    "world.character.levelup.full"
                        => L10n.F(categoria, LevelUpAttributeName(texto), valor),
                    "world.character.levelup.cancelled" => L10n.F(categoria, texto),
                    "world.character.levelup.confirmed"
                        => ComposeLevelUpConfirmed(texto, valor),
                    string key when key.StartsWith("world.character.levelup.result.",
                        StringComparison.Ordinal)
                        => ComposeLevelUpChoice(key, texto, valor, detalle),
                    "world.character.dismiss.blocked"
                        => L10n.F("world.character.dismiss.blocked." + valor, texto),
                    "world.character.dismiss.cancelled"
                        or "world.character.dismiss.failed" => L10n.F(categoria, texto),
                    "world.character.dismiss.done" => ComposeDismissResult(texto, "", detalle),
                    "world.character.dismiss.done.paid"
                        => ComposeDismissResult(texto, valor, detalle),
                    string key when key.StartsWith("world.character.dismiss.option.",
                        StringComparison.Ordinal) => ComposeDismissOption(key, texto, valor, detalle),
                    "world.status.levelup.brother" => ComposeStatusLevelUp(texto, valor, detalle),
                    "world.status.money" => ComposeWorldMoney(valor, detalle),
                    "world.status.supplies" => ComposeWorldSupplies(valor, detalle),
                    "world.status.medicine" => ComposeWorldMedicine(valor, detalle),
                    "world.status.wounded.brother" => ComposeWoundedBrother(texto, detalle),
                    "world.character.formation.summary" => ComposeFormationSummary(valor, detalle),
                    "world.character.formation.slot" => ComposeFormationSlot(texto, valor, detalle),
                    "world.character.formation.target" => ComposeFormationTarget(texto, valor, detalle),
                    "world.character.formation.move.started"
                        => ComposeFormationMoveStarted(texto, valor, detalle),
                    "world.character.formation.move.cancelled" => L10n.F(categoria, texto),
                    "world.character.formation.result.move"
                        => ComposeFormationMoveResult(texto, valor, detalle),
                    "world.character.formation.result.swap"
                        => ComposeFormationSwapResult(texto, valor, detalle),
                    "world.character.formation.error.same" => L10n.F(categoria, texto),
                    "world.character.formation.error.maximum" => L10n.F(categoria, valor),
                    "world.character.formation.error.empty_source"
                        or "world.character.formation.error.invalid_target"
                        or "world.character.formation.error.minimum"
                        or "world.character.formation.error.stale"
                        or "world.character.formation.error.unavailable" => L10n.T(categoria),
                    "world.combat.dialog.screen" => ComposeWorldCombatDialogScreen(valor, detalle),
                    "world.combat.dialog.enemy" => ComposeWorldCombatDialogEnemy(
                        texto, valor, detalle),
                    "tooltip.detail" => ComposeTooltipDetail(texto, valor, detalle),
                    "combat.result.stat" => ComposeResultStat(texto, valor, detalle),
                    "combat.result.casualty" => ComposeResultCasualty(texto, valor, detalle),
                    "combat.result.loot.item" => ComposeResultLootItem(texto, valor, detalle),
                    "combat.result.stash.item" => ComposeResultLootItem(texto, valor, detalle, true),
                    "world.town.screen" => ComposeTownScreen(texto, valor),
                    "world.town.arena.closed" => L10n.F("world.town.arena." + valor, texto),
                    "world.town.port.closed" => L10n.F("world.town.port." + valor, texto),
                    "menu.campaign" => ComposeCampaignEntry(texto, valor, detalle),
                    "menu.origin" => ComposeOrigin(texto, valor, detalle),
                    "menu.campaign.screen" => ComposeCampaignScreen(texto, valor),
                    "menu.map_seed.copy" => ClipboardService.TrySetText(texto)
                        ? L10n.F("menu.map_seed.copied", texto)
                        : L10n.T("menu.map_seed.copy_failed"),
                    "world.survey.places.screen" => ComposeSurveyPlacesScreen(valor, detalle),
                    "world.survey.parties.screen" => ComposeSurveyPartiesScreen(detalle),
                    "world.survey.item" => ComposeSurveyItem(texto, valor, detalle),
                    "world.radar.item" => ComposeRadarItem(texto, valor, detalle),
                    "world.inspect.fighting" => TextCleaner.JoinOpponents(texto) is { Length: > 0 } foes
                        ? L10n.F(categoria, foes)
                        : L10n.T("world.inspect.fighting.unknown"),
                    "world.near.screen" => ComposeNearScreen(texto, detalle),
                    "world.near.item" => ComposeNearItem(texto, valor, detalle),
                    "world.regions.screen" => ComposeRegionsScreen(valor, detalle),
                    "world.regions.item" => ComposeRegionsItem(texto, valor, detalle),
                    "world.regions.detail.screen"
                        => ComposeRegionsDetailScreen(texto, valor, detalle),
                    "world.regions.detail.item"
                        => ComposeRegionsDetailItem(texto, valor, detalle),
                    "world.discovery.single" => ComposeDiscoverySighting(texto, valor, detalle),
                    "world.threat.closing" => ComposeThreatClosing(texto, valor, detalle),
                    "world.battle.started" => ComposeBattleStarted(texto, valor, detalle),
                    "world.upkeep.result" => ComposeUpkeepResult(valor),
                    "world.upkeep.warning" => ComposeUpkeepWarning(valor, detalle),
                    "world.discovery.summary" => ComposeDiscoverySummary(valor),
                    "world.obituary.entry" => ComposeObituaryEntry(texto, detalle),
                    "world.relations.section" => ComposeRelationsSection(valor, detalle),
                    "world.relations.house" => ComposeRelationsHouse(texto, valor, detalle),
                    "world.relations.settlement" => ComposeRelationsSettlement(texto, valor, detalle),
                    "world.relations.detail.member" => ComposeRelationsMember(texto, valor, detalle),
                    "world.retinue.slot.follower" => ComposeRetinueSlot(texto, valor, detalle),
                    "world.retinue.hire.follower" => ComposeRetinueFollower(texto, valor, detalle),
                    "world.move.step" => ComposeMoveStep(texto, valor, detalle),
                    "world.move.stopped" => ComposeMoveStopped(texto, valor, detalle),
                    "world.cursor.tile" => ComposeCursorTile(texto, valor, detalle, recentered: false),
                    "world.cursor.recentered" => ComposeCursorTile(texto, valor, detalle, recentered: true),
                    "world.cursor.here" => ComposeCursorHere(valor, detalle),
                    "world.cursor.bearing" => L10n.F(categoria, PackedPosition(detalle)),
                    "world.cursor.travel" => ComposeCursorTravel(texto, valor, detalle),
                    "world.cursor.list.screen" => ComposeCursorListScreen(valor, detalle),
                    "world.cursor.list.terrain" => ComposeCursorTerrainRow(valor, detalle),
                    "world.cursor.list.path" => ComposePaths(valor, moving: false, withEffect: true),
                    "world.cursor.list.tracks" => ComposeCursorTracksRow(valor, detalle),
                    "world.route.preview" => ComposeRoutePreview(texto, valor),
                    "world.status.food.terrain" => ComposeStatusFoodTerrain(valor, detalle),
                    "world.tracks.summary" => ComposeTracksSummary(valor),
                    "world.roads.summary" => ComposeRoadsSummary(valor),
                    "world.terrain.summary" => ComposeTerrainSummary(valor),
                    "world.zoom" => ComposeZoom(valor, detalle),
                    "world.town.contract" => ComposeTownContract(texto, detalle),
                    // A contract's own screens (the offer, the negotiation) draw its
                    // skulls under the title; detalle carries the count, empty on
                    // every other event, which then reads exactly as before.
                    "event.screen" when detalle is "1" or "2" or "3" => L10n.F(
                        "event.screen.skulls", texto, valor,
                        L10n.T("contract.skulls." + detalle)),
                    "event.body" when detalle is "1" or "2" or "3" => L10n.F(
                        "event.body.skulls", texto,
                        L10n.T("contract.skulls." + detalle)),
                    "help.row" => ComposeHelpRow(valor, detalle),
                    "options.row" => ComposeOptionsRow(valor, detalle),
                    "options.cue" => ComposeOptionsCue(valor, detalle),
                    // Adjusting a setting speaks the value alone: the label was
                    // already said when the row took focus.
                    "options.value" => L10n.T("options.mode." + valor),
                    "options.switch.value" => L10n.T("options.map.state." + valor),
                    "options.order.value" => L10n.T("options.order." + valor),
                    "options.map" => ComposeOptionsMapRow(valor, detalle),
                    // Changing a map-sonar setting speaks the new value alone, for the
                    // same reason the battlefield row does: the label was said when the
                    // row took focus, and repeating it makes cycling slow to hear.
                    "options.map.value" => ComposeMapValue(valor, detalle),
                    _ => categoria.Length > 0
                        ? L10n.F(categoria, texto, valor, detalle)
                        : texto,
                };
                spoken = AppendRouteHint(spoken, ruta);
                spoken = AppendTalentStars(spoken, talento);
                spoken = AppendDetailsHint(spoken, detalles);
                spoken = AppendActionsHint(spoken, acciones);
                spoken = AppendIdentityHints(spoken, categoria, detalle);
                spoken = ComposeCharacterContext(spoken, contexto);
                // When changing the brother shown on the tactical character sheet,
                // keep his name and the retained attribute in one utterance. Two
                // consecutive interrupt messages would make the attribute cut off
                // the name before NVDA could finish it.
                if (hermano.Length > 0 &&
                    !categoria.StartsWith("world.market.", StringComparison.Ordinal))
                    spoken = L10n.F("combat.sheet.brother", hermano, spoken);
                // With the rolls cut off, two identical lines in a row are two real
                // events (the three strikes of a Hail that all miss): the numbers
                // were all that told them apart, so they must not be collapsed by
                // the speech layer's de-duplication.
                bool dedupe = !(categoria == "combat.log" && valor == "norolls");
                Speech.Speak(spoken, interrupt: canal == "interrupt", dedupe: dedupe);
            }
            catch (Exception e)
            {
                Console.WriteLine($"[LogBridge] Malformed message ignored: {json} ({e.Message})");
            }
        }

        private static string GetOptionalString(JsonElement root, string name)
        {
            return root.TryGetProperty(name, out JsonElement value)
                ? value.GetString() ?? ""
                : "";
        }

        /// <summary>Add the discoverable V-key hint only to semantic rows that
        /// explicitly report one or more native tooltips. Rows with no details stay
        /// concise; pressing V on one still produces an audible unavailable cue.</summary>
        /// <summary>The talent stars vanilla draws beside an attribute, spoken right
        /// after its value. Zero maps to an empty string and is therefore silent: a
        /// brother always carries exactly three talents, so the rows that do speak
        /// already say which the other five are. Runs before the details and actions
        /// hints, so the row reads value, stars, then what the keys do.</summary>
        private static string AppendTalentStars(string spoken, string talent)
        {
            if (talent.Length == 0) return spoken;
            string stars = L10n.T("combat.sheet.talent." + talent);
            if (stars.Length == 0) return spoken;
            return spoken.Length > 0 ? spoken + " " + stars : stars;
        }

        private static string AppendDetailsHint(string spoken, string countText)
        {
            if (!int.TryParse(countText, out int count) || count <= 0)
                return spoken;

            string hint = count == 1
                ? L10n.T("tooltip.details.one")
                : L10n.F("tooltip.details.many", count);
            return spoken.Length > 0 ? spoken + " " + hint : hint;
        }

        private static string AppendActionsHint(string spoken, string countText)
        {
            if (!int.TryParse(countText, out int count) || count <= 0)
                return spoken;

            string hint = count == 1
                ? L10n.T("world.inventory.actions.one")
                : L10n.F("world.inventory.actions.many", count);
            return spoken.Length > 0 ? spoken + " " + hint : hint;
        }

        /// <summary>Hints that ride on the identity row, in the order Squirrel packs
        /// them and only while they are true: a pending level up, which is where
        /// vanilla draws its star, and Delete, which it only offers when the man can
        /// really be dismissed. They land after the Enter hint and before the position,
        /// so the row reads: who he is, what Enter does, what is waiting for him, what
        /// Delete does, where you are in the list.</summary>
        private static string AppendIdentityHints(string spoken, string categoria, string detalle)
        {
            if (categoria != "combat.sheet.identity") return spoken;
            foreach (string flag in detalle.Split('|', StringSplitOptions.RemoveEmptyEntries))
            {
                string key = flag switch
                {
                    "levelup" => "world.character.levelup.hint",
                    "dismiss" => "world.character.dismiss.hint",
                    _ => "",
                };
                if (key.Length == 0) continue;
                string hint = L10n.T(key);
                spoken = spoken.Length > 0 ? spoken + " " + hint : hint;
            }
            return spoken;
        }

        /// <summary>One row of the dismissal confirmation. Squirrel packs
        /// "index|total|opened|free|crowns"; "free" is vanilla's own distinction
        /// between dismissing a man who draws a wage and freeing one who does not.
        /// On opening, the warning about what dismissal costs is spoken first, so a
        /// player who pressed Delete by mistake hears it before anything else.</summary>
        private static string ComposeDismissOption(string key, string name, string cost, string detail)
        {
            string[] parts = detail.Split('|');
            string index = parts.Length > 0 ? parts[0] : "1";
            string total = parts.Length > 1 ? parts[1] : "3";
            bool opened = parts.Length > 2 && parts[2] == "1";
            bool free = parts.Length > 3 && parts[3] == "1";
            string money = parts.Length > 4 ? parts[4] : "";

            string option = key.EndsWith(".cancel", StringComparison.Ordinal)
                ? L10n.F(key, name)
                : L10n.F(free ? key + ".free" : key, name, cost, money);
            string result = option + " " + L10n.F("world.character.dismiss.position", index, total);
            if (!opened) return result;

            return L10n.F(free ? "world.character.dismiss.opened.free"
                : "world.character.dismiss.opened", name, result);
        }

        /// <summary>The outcome, from live state after the roster shrank: Squirrel
        /// packs "brothers-left|crowns".</summary>
        private static string ComposeDismissResult(string name, string cost, string detail)
        {
            string[] parts = detail.Split('|');
            string left = parts.Length > 0 ? parts[0] : "";
            string money = parts.Length > 1 ? parts[1] : "";
            return cost.Length > 0
                ? L10n.F("world.character.dismiss.done.paid", name, cost, left, money)
                : L10n.F("world.character.dismiss.done", name, left);
        }

        /// <summary>Append a world CharacterScreen row's position after its detail
        /// hint. Squirrel packs "section|index|total|announce-section"; the section
        /// name is included only on opening the screen or changing it with Page
        /// Up/Down, never while walking the list with Up/Down.</summary>
        private static string ComposeCharacterContext(string spoken, string context)
        {
            if (context.Length == 0) return spoken;
            string[] parts = context.Split('|');
            if (parts.Length < 3) return spoken;

            // A section may send no counter at all — the formation is walked as a
            // field, where "entry 12 of 28" counts rows the cursor is not on and says
            // nothing the slot's own line and position have not already said.
            string result = spoken;
            if (parts[1].Length > 0 && parts[2].Length > 0)
            {
                string position = L10n.F(parts[0] == "stash" ? "world.market.position"
                    : "world.character.position", parts[1], parts[2]);
                result = spoken.Length > 0 ? spoken + " " + position : position;
            }
            if (parts[0] == "stash" && parts.Length >= 6)
                return StashSpace(parts[4], parts[5]) + " " + result;
            bool includeSection = parts.Length > 3 && parts[3] == "1";
            if (!includeSection) return result;

            string section = L10n.T("world.character.section." + parts[0]);
            return L10n.F("world.character.section.changed", section, result);
        }

        private static string WithItemAmount(string name, string amount)
        {
            string item = name.Length > 0 ? name : L10n.T("world.character.item.empty");
            return amount.Length > 0
                ? L10n.F("world.character.item.amount", item, amount)
                : item;
        }

        // itemSummary keeps the native quantity first, so older single-field
        // messages and inventory rows with no item still work.
        private static string InventoryItem(string name, string summary, string? offer = null)
        {
            string[] fields = summary.Split('\t');
            string[] ammo = fields[0].Split('/');
            string item = ammo.Length == 2
                ? L10n.F("inventory.ammo", name, ammo[0], ammo[1])
                : WithItemAmount(name, fields[0]);
            if (fields.Length < 7) return item;
            string[] condition = fields[1].Split('/');
            if (condition.Length == 2)
                item += ". " + L10n.F("inventory.condition", condition[0], condition[1]);
            if (fields[2].Length > 0)
                item += ". " + L10n.F(fields[2] == "1" ? "inventory.spoils.one" : "inventory.spoils", fields[2]);
            if (fields[3] == "1") item += ". " + L10n.T("inventory.repair");
            if (fields[4] == "1") item += ". " + L10n.T("inventory.unsellable");
            if (fields[5].Length > 0)
                item += ". " + L10n.F("inventory.paid", fields[5]);
            if (fields[6] == "1" && fields[4] != "1" && int.TryParse(offer, out int sale)
                && int.TryParse(fields[5], out int paid))
            {
                int difference = sale - paid;
                item += ". " + (difference == 0 ? L10n.T("inventory.even")
                    : L10n.F(difference > 0 ? "inventory.profit" : "inventory.loss", Math.Abs(difference)));
            }
            return item;
        }

        private static string ComposeEquipmentSlot(string name, string slot, string amount)
        {
            string slotName = L10n.T("world.character.equipment.slot." + slot);
            return L10n.F("world.character.equipment.slot", slotName,
                InventoryItem(name, amount));
        }

        private static string ComposeBagSlot(string name, string slot, string amount)
        {
            return L10n.F("world.character.bag.slot", slot,
                InventoryItem(name, amount));
        }

        private static string ComposeStashItem(string name, string amount)
        {
            return L10n.F("world.character.stash.item", InventoryItem(name, amount));
        }

        private static string ComposeStashCommands(string filter)
        {
            return L10n.F("world.character.stash.commands",
                L10n.T("world.inventory.filter." + filter));
        }

        /// <summary>Compose one row in the explicit inventory action sub-list.
        /// Squirrel sends detail as "index|total|opened|cost"; the longer keyboard
        /// hint is included only when Enter first opens the list. Cost is populated
        /// only for tactical equipment changes.</summary>
        private static string ComposeInventoryAction(string itemName, string action, string detail)
        {
            string label = L10n.T("world.inventory.action." + action);
            string result = itemName.Length > 0
                ? L10n.F("world.inventory.action.for_item", label, itemName)
                : L10n.F("world.inventory.action.standalone", label);

            string[] parts = detail.Split('|');
            string index = parts.Length > 0 ? parts[0] : "1";
            string total = parts.Length > 1 ? parts[1] : "1";
            result += " " + L10n.F("world.inventory.action.position", index, total);
            string cost = parts.Length > 3 ? parts[3] : "";
            if (cost.Length > 0)
                result = L10n.F("combat.inventory.action.cost", result, cost);

            bool opened = parts.Length > 2 && parts[2] == "1";
            return opened ? L10n.F("world.inventory.action.opened", result) : result;
        }

        private static string ComposeGroundItem(string name, string cost, string detail)
        {
            string[] parts = detail.Split('|');
            string index = parts.Length > 0 ? parts[0] : "1";
            string total = parts.Length > 1 ? parts[1] : "1";
            bool opened = parts.Length > 2 && parts[2] == "1";
            string result = L10n.F("combat.ground.item", name, cost)
                + " " + L10n.F("combat.ground.position", index, total);
            return opened ? L10n.F("combat.ground.opened", result) : result;
        }

        /// <summary>Attribute names live here, not in the game: the native level-up
        /// dialog draws icons only, so Squirrel sends the attribute id and nothing
        /// readable.</summary>
        private static string LevelUpAttributeName(string id)
        {
            return id.Length > 0 ? L10n.T("world.character.levelup.attribute." + id) : "";
        }

        /// <summary>Wrap the focused entry of the attribute list with its position,
        /// and — only the first time, when Enter opened it — with the header naming
        /// whose increases these are and which keys drive the list. Squirrel packs
        /// "index|total|opened" at the tail of every entry's detail.</summary>
        private static string FrameLevelUpEntry(string spoken, string name, string[] parts, int at)
        {
            string index = parts.Length > at ? parts[at] : "1";
            string total = parts.Length > at + 1 ? parts[at + 1] : "1";
            bool opened = parts.Length > at + 2 && parts[at + 2] == "1";

            string result = spoken + " " + L10n.F("world.character.levelup.position", index, total);
            return opened ? L10n.F("world.character.levelup.opened", name, result) : result;
        }

        /// <summary>One attribute offered by a pending level up. Squirrel packs
        /// "current|max|increase|talent|chosen|index|total|opened"; talent is the 0-3
        /// star rating the dialog only draws as an icon, and it is what makes one
        /// attribute worth raising over another.</summary>
        private static string ComposeLevelUpAttribute(string name, string id, string detail)
        {
            string[] parts = detail.Split('|');
            string current = parts.Length > 0 ? parts[0] : "";
            string max = parts.Length > 1 ? parts[1] : "";
            string increase = parts.Length > 2 ? parts[2] : "";
            string talent = parts.Length > 3 ? parts[3] : "0";
            bool chosen = parts.Length > 4 && parts[4] == "1";

            string result = L10n.F("world.character.levelup.attribute",
                LevelUpAttributeName(id), current, max, increase);
            string stars = L10n.T("world.character.levelup.talent." + talent);
            if (stars.Length > 0) result += " " + stars;
            result += " " + L10n.T(chosen
                ? "world.character.levelup.attribute.chosen"
                : "world.character.levelup.attribute.free");
            return FrameLevelUpEntry(result, name, parts, 5);
        }

        /// <summary>The last entry of the list, the one that applies the choices. It
        /// reads back the three attributes and warns that this is permanent — on
        /// focus, before Enter, because afterwards nothing can take it back. Squirrel
        /// packs "chosen|max|index|total|opened" and the picks as "id:increase" pairs.</summary>
        private static string ComposeLevelUpConfirm(string name, string picks, string detail)
        {
            string[] parts = detail.Split('|');
            string chosen = parts.Length > 0 ? parts[0] : "0";
            string max = parts.Length > 1 ? parts[1] : "3";

            string result = chosen == max
                ? L10n.F("world.character.levelup.confirm", ComposeLevelUpPicks(picks))
                : L10n.F("world.character.levelup.confirm.pending", chosen, max);
            return FrameLevelUpEntry(result, name, parts, 2);
        }

        /// <summary>"id:increase" pairs as a spoken list: "Melee skill plus 3."</summary>
        private static string ComposeLevelUpPicks(string picks)
        {
            string raised = "";
            foreach (string pick in picks.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = pick.Split(':');
                if (pair.Length != 2) continue;
                if (raised.Length > 0) raised += " ";
                raised += L10n.F("world.character.levelup.raised",
                    LevelUpAttributeName(pair[0]), pair[1]);
            }
            return raised;
        }

        /// <summary>Outcome of choosing or unchoosing. Nothing has been spent yet, so
        /// the reply is how many of the three are now taken — and, on the third, where
        /// to go to apply them.</summary>
        private static string ComposeLevelUpChoice(string key, string id, string chosen, string max)
        {
            string result = L10n.F(key, LevelUpAttributeName(id), chosen, max);
            if (chosen == max) result += " " + L10n.T("world.character.levelup.result.ready");
            return result;
        }

        /// <summary>Outcome of the commit, from the choices as they were sent:
        /// Squirrel packs "id:increase" pairs separated by commas. The entity has
        /// already changed by the time this is spoken, which is why the amounts
        /// travel rather than being read back.</summary>
        private static string ComposeLevelUpConfirmed(string picks, string left)
        {
            string raised = ComposeLevelUpPicks(picks);
            string remaining = left switch
            {
                "0" => L10n.T("world.character.levelup.remaining.none"),
                "1" => L10n.T("world.character.levelup.remaining.one"),
                _ => L10n.F("world.character.levelup.remaining", left),
            };
            return L10n.F("world.character.levelup.confirmed", raised) + " " + remaining;
        }

        /// <summary>One brother on the F2 status list who still owes something a level
        /// gave him. The two debts are independent — spending the perk point leaves the
        /// attribute increases pending, and vice versa — so the row names which.
        /// Squirrel packs "level-ups|perk-points".</summary>
        private static string ComposeStatusLevelUp(string name, string what, string detail)
        {
            string[] parts = detail.Split('|');
            string levelUps = parts.Length > 0 ? parts[0] : "0";
            string points = parts.Length > 1 ? parts[1] : "0";

            string attributes = L10n.F(levelUps == "1"
                ? "world.status.levelup.attributes.one"
                : "world.status.levelup.attributes", levelUps);
            string perks = L10n.F(points == "1"
                ? "world.status.levelup.perks.one"
                : "world.status.levelup.perks", points);

            return what switch
            {
                "both" => L10n.F("world.status.levelup.brother.both", name, attributes, perks),
                "attributes" => L10n.F("world.status.levelup.brother", name, attributes),
                _ => L10n.F("world.status.levelup.brother", name, perks),
            };
        }

        /// <summary>The supplies row includes vanilla's live estimate for every
        /// equipped damaged item and every stash item marked for repair. Squirrel packs
        /// "hours|required supplies" from AssetManager.getRepairRequired().</summary>
        private static string ComposeWorldSupplies(string availableText, string detail)
        {
            // Preserve the historic {1} slot of world.status.supplies so existing
            // language overrides keep working after the row gained repair details.
            string result = L10n.F("world.status.supplies", "", availableText);
            string[] parts = detail.Split('|');
            if (parts.Length < 2 || !int.TryParse(parts[0], out int hours) ||
                !int.TryParse(parts[1], out int required) || required <= 0)
                return result;

            string duration = hours == 1
                ? L10n.T("world.status.repair.hour.one")
                : L10n.F("world.status.repair.hours", hours);
            result += " " + L10n.F("world.status.repair", duration, required);

            if (int.TryParse(availableText, out int available) && available < required)
                result += " " + L10n.T("world.status.repair.insufficient");
            return result;
        }

        /// <summary>The crowns row mirrors vanilla's topbar tooltip: daily wages and
        /// the floored number of complete payroll days covered by the current purse.
        /// Squirrel packs "daily wages|days"; -1 days means there is no wage upkeep.</summary>
        private static string ComposeWorldMoney(string availableText, string detail)
        {
            // Keep the historic {1} slot for existing language overrides.
            string result = L10n.F("world.status.money", "", availableText);
            string[] parts = detail.Split('|');
            if (parts.Length < 2 || !int.TryParse(parts[0], out int dailyWages) ||
                !int.TryParse(parts[1], out int days))
                return result;

            if (dailyWages <= 0)
                return result + " " + L10n.T("world.status.money.no_wages");

            result += " " + L10n.F("world.status.money.daily", dailyWages);
            result += " " + (days switch
            {
                <= 0 => L10n.T("world.status.money.insufficient"),
                1 => L10n.T("world.status.money.day.one"),
                _ => L10n.F("world.status.money.days", days),
            });
            return result;
        }

        /// <summary>The medicine row mirrors AssetManager.getHealingRequired(), the
        /// source of vanilla's topbar tooltip. Its estimate covers temporary injuries
        /// and sickness, not ordinary lost hitpoints. Squirrel packs
        /// "minimum days|maximum days|minimum medicine|maximum medicine".</summary>
        private static string ComposeWorldMedicine(string availableText, string detail)
        {
            // Keep the historic {1} slot for existing language overrides.
            string result = L10n.F("world.status.medicine", "", availableText);
            string[] parts = detail.Split('|');
            if (parts.Length < 4 || !int.TryParse(parts[0], out int daysMin) ||
                !int.TryParse(parts[1], out int daysMax) ||
                !int.TryParse(parts[2], out int medicineMin) ||
                !int.TryParse(parts[3], out int medicineMax) || medicineMin <= 0)
                return result;

            string duration = FormatDayRange(daysMin, daysMax);
            string required = medicineMin == medicineMax
                ? medicineMin.ToString()
                : L10n.F("world.status.healing.medicine.range", medicineMin, medicineMax);
            result += " " + L10n.F("world.status.healing", duration, required);

            if (int.TryParse(availableText, out int available))
            {
                if (available < medicineMin)
                    result += " " + L10n.T("world.status.healing.insufficient");
                else if (available < medicineMax)
                    result += " " + L10n.T("world.status.healing.possibly_insufficient");
            }
            return result;
        }

        private static string FormatDayRange(int minimum, int maximum)
        {
            if (minimum == maximum)
                return minimum == 1
                    ? L10n.T("world.status.healing.day.one")
                    : L10n.F("world.status.healing.days", minimum);
            return L10n.F("world.status.healing.days.range", minimum, maximum);
        }

        /// <summary>One row in F2's wounded-brothers category. detail is
        /// "hp|hpMax|light-wound days|injury lines"; each line is name, minimum days
        /// maximum days and any healing blocker separated by tabs, all read from the
        /// same APIs and conditions as vanilla's character and status-effect tooltips.</summary>
        private static string ComposeWoundedBrother(string name, string detail)
        {
            string[] parts = detail.Split(new[] { '|' }, 4);
            string hp = parts.Length > 0 ? parts[0] : "0";
            string hpMax = parts.Length > 1 ? parts[1] : "0";
            string lightDays = parts.Length > 2 ? parts[2] : "0";
            var facts = new List<string> { name + "." };

            if (hp != hpMax)
            {
                facts.Add(L10n.F("world.status.wounded.health", hp, hpMax));
                facts.Add(lightDays == "1"
                    ? L10n.T("world.status.wounded.light.tomorrow")
                    : L10n.F("world.status.wounded.light.days", lightDays));
            }

            if (parts.Length > 3 && parts[3].Length > 0)
            {
                foreach (string line in parts[3].Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] injury = line.Split('\t');
                    if (injury.Length < 3) continue;
                    string blocker = injury.Length > 3 ? injury[3] : "ok";
                    string healing = blocker switch
                    {
                        "medicine" => L10n.F(
                            "world.status.wounded.injury.no_medicine", injury[0]),
                        "oath" => L10n.F(
                            "world.status.wounded.injury.oath", injury[0]),
                        _ when injury[1] == "1" && injury[2] == "1"
                            => L10n.F("world.status.wounded.injury.tomorrow", injury[0]),
                        _ when injury[1] == injury[2]
                            => L10n.F("world.status.wounded.injury.days", injury[0], injury[1]),
                        _ => L10n.F("world.status.wounded.injury.range",
                            injury[0], injury[1], injury[2]),
                    };
                    facts.Add(healing);
                }
            }

            return string.Join(" ", facts);
        }

        private static string StashSpace(string free, string capacity) =>
            L10n.F(free == "0" ? "stash.full" : "stash.space", free, capacity);

        private static string ComposeTrade(string category, string item, string price, string detail)
        {
            // Older mod zips only sent the balance. Keep the whole receipt in one interrupt.
            string[] fields = detail.Split('|');
            string result = L10n.F(category, item, price, fields[0]);
            return fields.Length < 3 ? result : result + " " + StashSpace(fields[1], fields[2]);
        }

        private static string ComposeMarketScreen(string name, string money, string description)
        {
            return L10n.F("world.market.screen", name, description, money);
        }

        private static string ComposeMarketItem(
            string name,
            string price,
            string detail,
            string brother,
            string comparison,
            bool isBuying)
        {
            string[] parts = detail.Split('|');
            string amount = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool announceSection = parts.Length > 3 && parts[3] == "1";
            bool comparisonApplies = parts.Length > 4 && parts[4] == "1";
            string section = isBuying ? "buy" : "sell";

            // Older zips packed the purchase price into the third price field.
            // New ones share it with the character sheet in the item summary.
            string[] money = price.Split('|');
            string asked = money.Length > 0 ? money[0] : price;
            string worth = money.Length > 1 ? money[1] : "";
            string paid = money.Length > 2 ? money[2] : "";

            string item = InventoryItem(name, amount, isBuying ? null : asked);
            string result = asked.Length == 0 ? L10n.F("world.character.stash.item", item)
                : L10n.F(isBuying ? "world.market.buy.item" : "world.market.sell.item", item, asked);

            // "Worth nothing" adds nothing the price did not already say.
            if (worth.Length > 0 && worth != "0")
                result += " " + L10n.F("world.market.value", worth);
            if (paid.Length > 0)
                result += " " + L10n.F("world.market.bought", paid);

            if (comparisonApplies && brother.Length > 0)
            {
                result += " " + (comparison.Length > 0
                    ? L10n.F("world.market.comparison.equipped", brother, comparison)
                    : L10n.F("world.market.comparison.empty", brother));
            }
            result += " " + L10n.F("world.market.position", index, total);
            return announceSection
                ? L10n.T("world.market.section." + section) + ". " + result
                : result;
        }

        /// <summary>Compose the comparison-brother switch (Left/Right, A/D, Tab in a
        /// shop). Only the brother changed, and the player already heard the focused
        /// row, so this says the new man first and then what he wears in that row's
        /// slot — nothing of the item, its price or its position is repeated.
        /// applies is "0" when the focused row has no slot to compare against.</summary>
        private static string ComposeMarketComparisonSwitch(
            string brother, string equipped, string applies)
        {
            if (applies != "1")
                return L10n.F("world.market.comparison.switch.none", brother);
            return equipped.Length > 0
                ? L10n.F("world.market.comparison.switch", brother, equipped)
                : L10n.F("world.market.comparison.switch.empty", brother);
        }

        private static string ComposeMarketCommands(string filter)
        {
            return L10n.F(
                "world.market.commands",
                L10n.T("world.inventory.filter." + filter));
        }

        private static string ComposeMarketEmpty(string section, string detail)
        {
            string label = L10n.T("world.market.section." + section);
            string result = L10n.F("world.market.empty", label);
            return AppendMarketPosition(result, section, detail);
        }

        /// <summary>Market command and empty rows use the same compact detail shape
        /// as item rows: amount|index|total|announce-section.</summary>
        private static string AppendMarketPosition(string spoken, string section, string detail)
        {
            string[] parts = detail.Split('|');
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool announceSection = parts.Length > 3 && parts[3] == "1";
            string result = spoken + " " + L10n.F("world.market.position", index, total);
            return announceSection
                ? L10n.T("world.market.section." + section) + ". " + result
                : result;
        }

        private static string ComposeMarketAction(string itemName, string action, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";
            bool priced = action is "buy" or "sell" or "repair";
            string label = priced
                ? L10n.F("world.market.action." + action, price)
                : L10n.T("world.market.action." + action);
            string result = itemName.Length > 0
                ? L10n.F("world.market.action.for_item", label, itemName)
                : L10n.F("world.market.action.standalone", label);
            result += " " + L10n.F("world.market.action.position", index, total);
            return opened ? L10n.F("world.market.action.opened", result) : result;
        }

        private static string ComposeMarketConfirmation(string itemName, string kind, string detail)
        {
            string[] parts = detail.Split('|');
            string choice = parts.Length > 0 ? parts[0] : "cancel";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "2";
            string price = parts.Length > 3 ? parts[3] : "";
            bool opened = parts.Length > 4 && parts[4] == "1";
            string result = L10n.F("world.market.confirm." + kind, itemName, price)
                + " " + L10n.T("world.market.confirm.choice." + choice) + ". "
                + L10n.F("world.market.confirm.choice.position", index, total);
            return opened ? L10n.F("world.market.confirm.opened", result) : result;
        }

        /// <summary>Compose a recruit row from live game facts. Squirrel packs
        /// "level|hire|daily|tryout|tried|trait-count|index|total|opened|money|equipment",
        /// the last field being the newline-separated names of the worn gear the
        /// portrait shows. Hidden traits are never transmitted: before a native
        /// tryout we announce only that they remain unknown, preserving vanilla
        /// information parity.</summary>
        private static string ComposeRecruitCandidate(string name, string background, string detail)
        {
            string[] parts = detail.Split('|');
            string level = parts.Length > 0 ? parts[0] : "";
            string hire = parts.Length > 1 ? parts[1] : "";
            string daily = parts.Length > 2 ? parts[2] : "";
            string tryout = parts.Length > 3 ? parts[3] : "";
            bool tried = parts.Length > 4 && parts[4] == "1";
            int traitCount = parts.Length > 5 &&
                int.TryParse(parts[5], out int parsedTraits) ? parsedTraits : 0;
            string index = parts.Length > 6 ? parts[6] : "1";
            string total = parts.Length > 7 ? parts[7] : "1";
            bool opened = parts.Length > 8 && parts[8] == "1";
            string money = parts.Length > 9 ? parts[9] : "";

            string result = L10n.F("world.recruit.candidate",
                name, background, level, hire, daily);
            // Absent (not empty) only from a mod older than this companion.
            if (parts.Length > 10)
            {
                result += " " + ComposeSheetList("world.recruit.equipment", parts[10], "");
            }
            if (!tried)
            {
                result += " " + L10n.F("world.recruit.tryout.unknown", tryout);
            }
            else if (traitCount == 0)
            {
                result += " " + L10n.T("world.recruit.tryout.none");
            }
            else if (traitCount == 1)
            {
                result += " " + L10n.T("world.recruit.tryout.one");
            }
            else
            {
                result += " " + L10n.F("world.recruit.tryout.count", traitCount);
            }

            result += " " + L10n.F("world.recruit.position", index, total);
            return opened ? L10n.F("world.recruit.screen", money, result) : result;
        }

        private static string ComposeRecruitEmpty(string money, string detail)
        {
            string result = L10n.F("world.recruit.empty", money);
            return detail == "1"
                ? L10n.F("world.recruit.empty.opened", result)
                : result;
        }

        private static string ComposeRecruitAction(string candidateName, string action, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";

            string label = L10n.F("world.recruit.action." + action, price);
            string result = L10n.F("world.recruit.action.for_candidate",
                label, candidateName);
            result += " " + L10n.F("world.recruit.action.position", index, total);
            return opened ? L10n.F("world.recruit.action.opened", result) : result;
        }

        private static string ComposeTavernAction(string money, string action, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";
            bool hasResult = parts.Length > 4 && parts[4] == "1";

            string result = L10n.F("world.tavern.action." + action, price);
            result += " " + L10n.F("world.tavern.position", index, total);
            // Whether there is anything to re-read decides which of the two hints
            // makes sense: offering V when nothing was ever said only wastes breath.
            result += " " + L10n.T(hasResult ? "world.tavern.unread" : "world.tavern.unheard");
            return opened
                ? L10n.F("world.tavern.screen",
                    L10n.F("world.tavern.purse", money) + " " + result)
                : result;
        }

        private static string ComposeTemplePatient(string name, string detail)
        {
            string[] parts = detail.Split('|');
            int injuries = parts.Length > 0 &&
                int.TryParse(parts[0], out int parsedInjuries) ? parsedInjuries : 0;
            string total = parts.Length > 1 ? parts[1] : "";
            string index = parts.Length > 2 ? parts[2] : "1";
            string patients = parts.Length > 3 ? parts[3] : "1";
            bool opened = parts.Length > 4 && parts[4] == "1";
            string money = parts.Length > 5 ? parts[5] : "";

            string count = injuries == 1
                ? L10n.T("world.temple.injuries.one")
                : L10n.F("world.temple.injuries.many", injuries);
            string result = L10n.F("world.temple.patient", name, count, total);
            result += " " + L10n.F("world.temple.position", index, patients);
            return opened
                ? L10n.F("world.temple.screen",
                    L10n.F("world.tavern.purse", money) + " " + result)
                : result;
        }

        private static string ComposeTempleEmpty(string money, string detail)
        {
            string result = L10n.F("world.temple.empty", money);
            return detail == "1" ? L10n.F("world.temple.empty.opened", result) : result;
        }

        private static string ComposeTempleInjury(string injury, string brother, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";
            bool unaffordable = parts.Length > 4 && parts[4] == "1";

            string result = L10n.F("world.temple.injury", injury, price, brother);
            if (unaffordable)
                result += " " + L10n.T("world.temple.injury.unaffordable");
            result += " " + L10n.F("world.temple.injury.position", index, total);
            return opened ? L10n.F("world.temple.injury.opened", result) : result;
        }

        private static string ComposeTempleResult(string injury, string brother, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string money = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.temple.result", injury, brother, price, money);
        }

        /// <summary>One harbour destination. Carries the two things the dialog does not
        /// print but a sighted player has anyway: the owning faction, which he reads off
        /// the banner, and where the place lies, which he reads off the map. A
        /// destination still under fog says so instead of giving a bearing — the roster
        /// is filtered by alliance, not by discovery, and the map would not show him an
        /// undiscovered harbour either.</summary>
        /// <summary>The settlement screen's opening line. The situation count rides on
        /// the name rather than after the navigation hints, so it is heard before the
        /// player decides whether to walk down to those rows at all.</summary>
        private static string ComposeTownScreen(string name, string situations)
        {
            string head = name;
            if (int.TryParse(situations, out int count) && count > 0)
            {
                head = count == 1
                    ? L10n.F("world.town.situations.one", name)
                    : L10n.F("world.town.situations.many", name, count);
            }
            return L10n.F("world.town.screen", head);
        }

        private static string ComposeTravelDestination(string name, string faction, string detail)
        {
            string[] parts = detail.Split('|');
            string cost = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";
            string money = parts.Length > 4 ? parts[4] : "";
            bool unaffordable = parts.Length > 5 && parts[5] == "1";
            bool seen = parts.Length > 6 && parts[6] == "1";
            string dist = parts.Length > 7 ? parts[7] : "0";
            string dir = parts.Length > 8 ? parts[8] : "-1";

            string result = L10n.F("world.travel.destination", name, faction, cost);
            if (!seen)
            {
                result += " " + L10n.T("world.travel.unknown");
            }
            else
            {
                string position = ComposePosition(dist, dir);
                if (position.Length > 0) result += " " + position + ".";
            }
            if (unaffordable) result += " " + L10n.T("world.travel.unaffordable");
            result += " " + L10n.F("world.travel.position", index, total);
            return opened
                ? L10n.F("world.travel.screen",
                    L10n.F("world.tavern.purse", money) + " " + result)
                : result;
        }

        private static string ComposeTravelEmpty(string money, string detail)
        {
            string result = L10n.F("world.travel.empty", money);
            return detail == "1" ? L10n.F("world.travel.empty.opened", result) : result;
        }

        private static string ComposeTravelDetail(string text, string destination, string detail)
        {
            string[] parts = detail.Split('|');
            string index = parts.Length > 0 ? parts[0] : "1";
            string total = parts.Length > 1 ? parts[1] : "1";
            bool opened = parts.Length > 2 && parts[2] == "1";

            string result = L10n.F("world.travel.detail", text);
            if (total != "1")
                result += " " + L10n.F("world.travel.detail.position", index, total);
            return opened ? L10n.F("world.travel.detail.opened", result) : result;
        }

        private static string ComposeTravelConfirm(string name, string cost, string detail)
        {
            string[] parts = detail.Split('|');
            string money = parts.Length > 0 ? parts[0] : "";
            bool opened = parts.Length > 1 && parts[1] == "1";
            bool unaffordable = parts.Length > 2 && parts[2] == "1";

            string result = L10n.F("world.travel.confirm", name, cost, money);
            if (unaffordable) result += " " + L10n.T("world.travel.confirm.blocked");
            return opened ? L10n.F("world.travel.confirm.opened", result) : result;
        }

        private static string ComposeTravelError(string name, string reason, string detail)
        {
            string[] parts = detail.Split('|');
            string cost = parts.Length > 0 ? parts[0] : "";
            string money = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.travel.error." + reason, name, cost, money);
        }

        /// <summary>One man in the training hall. A man who cannot train says why:
        /// vanilla simply leaves him out of its list, which reads as a man gone
        /// missing when the list is heard rather than seen.
        /// </summary>
        private static string ComposeTrainingMan(string name, string detail)
        {
            string[] parts = detail.Split('|');
            string level = parts.Length > 0 ? parts[0] : "";
            int lessons = parts.Length > 1 &&
                int.TryParse(parts[1], out int parsedLessons) ? parsedLessons : 0;
            string index = parts.Length > 2 ? parts[2] : "1";
            string total = parts.Length > 3 ? parts[3] : "1";
            bool opened = parts.Length > 4 && parts[4] == "1";
            string money = parts.Length > 5 ? parts[5] : "";
            string reason = parts.Length > 6 && parts[6].Length > 0 ? parts[6] : "none";

            string result = L10n.F("world.training.man", name, level);
            result += " " + (lessons > 0
                ? L10n.F("world.training.lessons", lessons)
                : L10n.T("world.training.reason." + reason));
            result += " " + L10n.F("world.training.position", index, total);
            return opened
                ? L10n.F("world.training.screen",
                    L10n.F("world.tavern.purse", money) + " " + result)
                : result;
        }

        private static string ComposeTrainingEmpty(string money, string detail)
        {
            string result = L10n.F("world.training.empty", money);
            return detail == "1" ? L10n.F("world.training.empty.opened", result) : result;
        }

        private static string ComposeTrainingOption(string lesson, string brother, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string index = parts.Length > 1 ? parts[1] : "1";
            string total = parts.Length > 2 ? parts[2] : "1";
            bool opened = parts.Length > 3 && parts[3] == "1";
            bool unaffordable = parts.Length > 4 && parts[4] == "1";

            string result = L10n.F("world.training.option", lesson, price, brother);
            if (unaffordable) result += " " + L10n.T("world.training.option.unaffordable");
            result += " " + L10n.F("world.training.option.position", index, total);
            return opened ? L10n.F("world.training.option.opened", result) : result;
        }

        private static string ComposeTrainingError(string lesson, string reason, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string money = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.training.error." + reason, lesson, price, money);
        }

        private static string ComposeTrainingResult(string lesson, string brother, string detail)
        {
            string[] parts = detail.Split('|');
            string price = parts.Length > 0 ? parts[0] : "";
            string money = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.training.result", brother, lesson, price, money);
        }

        /// <summary>One row of the F1 key help. Squirrel sends only the row key and
        /// "context|index|total|opened": the text of every key, and the name of the
        /// surface, live here, so a translation covers the help with no mod change.
        /// A row whose string is missing falls back to its own key rather than
        /// swallowing the row, which keeps a stale list audible instead of silent.
        /// </summary>
        /// <summary>An open contract on the town screen, with what the screen draws on
        /// its icon: the banner of who pays and the skulls beside it. detail is
        /// "skulls|employer"; skulls is 1 to 3 and employer a faction name, and either
        /// may be empty (an icon the mod could not read, a faction it could not
        /// resolve), which drops that half rather than inventing it. Who pays comes
        /// before the difficulty: it is what tells two "Escort Caravan" rows apart.</summary>
        private static string ComposeTownContract(string name, string detail)
        {
            string[] p = detail.Split('|', 2);
            string skulls = p[0] is "1" or "2" or "3"
                ? L10n.T("contract.skulls." + p[0])
                : "";
            string employer = p.Length > 1 ? p[1].Trim() : "";

            if (employer.Length > 0 && skulls.Length > 0)
                return L10n.F("world.town.contract.employer.skulls", name, employer, skulls);
            if (employer.Length > 0)
                return L10n.F("world.town.contract.employer", name, employer);
            if (skulls.Length > 0)
                return L10n.F("world.town.contract.skulls", name, skulls);
            return L10n.F("world.town.contract", name);
        }

        private static string ComposeHelpRow(string row, string detail)
        {
            string[] p = detail.Split('|');
            string context = p.Length > 0 ? p[0] : "";
            string index = p.Length > 1 ? p[1] : "1";
            string total = p.Length > 2 ? p[2] : "1";
            bool opened = p.Length > 3 && p[3] == "1";

            // A row the mod appends to every surface — the options key is the first —
            // says the same thing everywhere, so it is written once under
            // "help.shared." instead of two dozen times under each context. The
            // context-specific string still wins where one exists.
            string body = L10n.Find("help." + context + "." + row)
                ?? L10n.T("help.shared." + row);
            string result = body + " " + L10n.F("help.position", index, total);
            return opened
                ? L10n.F("help.screen", L10n.T("help.context." + context), total, result)
                : result;
        }

        /// <summary>One row of the mod options window. Squirrel sends the row key and
        /// "index|total|opened|mode"; the wording of every option, and of every value
        /// it can take, lives here. The mode row reads its current value as part of
        /// the row itself rather than after it: a blind player arriving on that row
        /// must hear what it is set to without having to press anything.</summary>
        private static string ComposeOptionsRow(string row, string detail)
        {
            string[] p = detail.Split('|');
            string index = p.Length > 0 ? p[0] : "1";
            string total = p.Length > 1 ? p[1] : "1";
            bool opened = p.Length > 2 && p[2] == "1";
            string mode = p.Length > 3 ? p[3] : "both";

            // p[3] is the row's current value: a mode id on the mode row, "on"/"off"
            // on a switch row and on the map-sonar entry, empty on the tutorial entry.
            string body = row switch
            {
                "mode" => L10n.F("options.row.mode", L10n.T("options.mode." + mode)),
                "rolls" => L10n.F("options.row.rolls", L10n.T("options.map.state." + mode)),
                // The entry to the map-sonar screen carries the master switch's state,
                // so whether the map is pinging at all is heard without opening it.
                "worldsonar" => L10n.F("options.row.worldsonar",
                    L10n.T("options.map.state." + mode)),
                "order" => L10n.F("options.row.order", L10n.T("options.order." + mode)),
                _ => L10n.T("options.row." + row)
            };
            string result = body + " " + L10n.F("options.position", index, total);
            return opened ? L10n.F("options.screen", total, result) : result;
        }

        /// <summary>One row of the map sonar's screen: a category's switch or its
        /// cadence. detail is "index|total|opened|value", where value is "on"/"off" for
        /// a switch and a plain millisecond count for a cadence — a number rather than
        /// a phrase, so the wording around it stays translatable here.</summary>
        private static string ComposeOptionsMapRow(string row, string detail)
        {
            string[] p = detail.Split('|');
            string index = p.Length > 0 ? p[0] : "1";
            string total = p.Length > 1 ? p[1] : "1";
            bool opened = p.Length > 2 && p[2] == "1";
            string value = p.Length > 3 ? p[3] : "";

            string body = L10n.F("options.map.row." + row, ComposeMapValue(row, value));
            string result = body + " " + L10n.F("options.position", index, total);
            return opened ? L10n.F("options.map.screen", total, result) : result;
        }

        private static string ComposeMapValue(string row, string value)
        {
            return row.EndsWith(".rate", StringComparison.Ordinal)
                ? L10n.F("options.map.every", value)
                : L10n.T("options.map.state." + value);
        }

        /// <summary>One row of the sound tutorial: the name of a cue the sonar can
        /// play. Only the cue's id crosses the bridge, so renaming a sound — or
        /// translating it — never touches the mod.</summary>
        private static string ComposeOptionsCue(string cue, string detail)
        {
            string[] p = detail.Split('|');
            string index = p.Length > 0 ? p[0] : "1";
            string total = p.Length > 1 ? p[1] : "1";
            bool opened = p.Length > 2 && p[2] == "1";

            string result = L10n.T("options.cue." + cue) + " "
                + L10n.F("options.position.cue", index, total);
            return opened ? L10n.F("options.cue.screen", total, result) : result;
        }

        /// <summary>One blueprint row of the taxidermist's crafting list. detail is
        /// "craftable|affordable|index|total|opened|money|ingredients": the two flags
        /// are kept apart so the reason a recipe cannot be made right now can be
        /// named — that greyed-out entry is exactly what a blind player cannot
        /// see. The position closes the row, as in every other navigable list.
        /// </summary>
        private static string ComposeCraftBlueprint(string name, string cost, string detail)
        {
            string[] p = detail.Split('|');
            bool craftable = p.Length > 0 && p[0] == "1";
            bool affordable = p.Length > 1 && p[1] == "1";
            string index = p.Length > 2 ? p[2] : "1";
            string total = p.Length > 3 ? p[3] : "1";
            bool opened = p.Length > 4 && p[4] == "1";
            string money = p.Length > 5 ? p[5] : "";
            int ingredients = p.Length > 6 && int.TryParse(p[6], out int parsed) ? parsed : 0;

            string result = L10n.F("world.craft.blueprint", name, cost);
            if (!craftable) result += " " + L10n.T("world.craft.blocked.ingredients");
            else if (!affordable) result += " " + L10n.T("world.craft.blocked.money");
            if (ingredients > 0) result += " " + L10n.F("world.craft.details", ingredients);
            result += " " + L10n.F("world.craft.position", index, total);
            return opened
                ? L10n.F("world.craft.screen",
                    L10n.F("world.tavern.purse", money) + " " + result)
                : result;
        }

        private static string ComposeCraftEmpty(string money, string detail)
        {
            string result = L10n.F("world.craft.empty", money);
            return detail == "1" ? L10n.F("world.craft.empty.opened", result) : result;
        }

        /// <summary>Close a V sub-list row with its position, and frame the first one
        /// with how to get back out. detail is "index|total|opened".</summary>
        private static string ComposeCraftDetail(string body, string detail)
        {
            string[] p = detail.Split('|');
            string index = p.Length > 0 ? p[0] : "1";
            string total = p.Length > 1 ? p[1] : "1";
            bool opened = p.Length > 2 && p[2] == "1";

            string result = body + " " + L10n.F("world.craft.detail.position", index, total);
            return opened ? L10n.F("world.craft.detail.opened", result) : result;
        }

        /// <summary>An ingredient row: the item's own name, how many the recipe wants
        /// and how many of those the stash is still short of. The missing count is
        /// the game's — counted off the very array whose icons it greys out.</summary>
        private static string ComposeCraftIngredient(string name, string counts)
        {
            string[] p = counts.Split('|');
            string num = p.Length > 0 ? p[0] : "1";
            int missing = p.Length > 1 && int.TryParse(p[1], out int parsed) ? parsed : 0;

            string result = L10n.F("world.craft.detail.ingredient", num, name);
            if (missing > 0) result += " " + L10n.F("world.craft.detail.missing", missing);
            return result;
        }

        /// <summary>The craft action opened with Enter. detail is
        /// "opened|blockReason|money"; an empty reason means it can be made.</summary>
        private static string ComposeCraftAction(string name, string cost, string detail)
        {
            string[] p = detail.Split('|');
            bool opened = p.Length > 0 && p[0] == "1";
            string reason = p.Length > 1 ? p[1] : "";
            string money = p.Length > 2 ? p[2] : "";

            string result = reason.Length > 0
                ? L10n.F("world.craft.action.blocked", name, L10n.T("world.craft.blocked." + reason))
                : L10n.F("world.craft.action", name, cost, money);
            return opened ? L10n.F("world.craft.action.opened", result) : result;
        }

        private static string ComposeWorldPerk(string name, string state, string tier)
        {
            return L10n.F("world.character.perk", name, tier,
                L10n.T("world.character.perk.state." + state));
        }

        /// <summary>A slot of the formation field. Squirrel packs
        /// "position|selected|level|mainhand|offhand|head|body|sayLine"; the target
        /// variant appends "|isSourceSlot|sourceName". Split with this cap so an item
        /// or brother name carrying a separator of its own survives.</summary>
        private const int FormationFields = 10;

        private static string ComposeFormationSlot(string name, string line, string detail)
        {
            string[] p = detail.Split('|', FormationFields);
            string result = ComposeFormationPresence(name, line, p);
            if (Field(p, 1) == "1")
            {
                result += " " + L10n.T("world.character.formation.selected");
            }
            return name.Length > 0
                ? result + " " + L10n.T("world.character.formation.move.hint")
                : result;
        }

        /// <summary>Who stands in a slot, then where that slot is, then what he is
        /// carrying. The line is named only when the cursor has just crossed into
        /// another one — walking along one line changes the position and nothing
        /// else, and naming the line on each of its nine slots is what made the old
        /// list tiring to walk.</summary>
        private static string ComposeFormationPresence(string name, string line, string[] p)
        {
            string place = Field(p, 7) == "1"
                ? L10n.F("world.character.formation.place.line",
                    L10n.T("world.character.formation.line." + line), Field(p, 0))
                : L10n.F("world.character.formation.place", Field(p, 0));
            if (name.Length == 0)
            {
                return L10n.T("world.character.formation.slot.empty") + " " + place;
            }
            string who = L10n.F("world.character.formation.occupant", name, Field(p, 2));
            string gear = ComposeFormationGear(p);
            return gear.Length > 0 ? who + " " + gear + " " + place : who + " " + place;
        }

        /// <summary>What the man is carrying: the two hands and the two pieces of
        /// armour, named and nothing else. No slot labels — the four always arrive in
        /// the same order, and "Main hand: … Off hand: …" on every one of 27 slots is
        /// four words of scaffolding per item for a player who knows his own kit.
        /// An empty slot is simply not named; a man carrying nothing at all adds no
        /// clause at all.</summary>
        private static string ComposeFormationGear(string[] p)
        {
            var worn = new List<string>(4);
            for (int i = 3; i <= 6; i++)
            {
                string item = Field(p, i);
                if (item.Length > 0) worn.Add(item);
            }
            return worn.Count == 0
                ? ""
                : L10n.F("world.character.formation.gear", string.Join(", ", worn));
        }

        private static string Field(string[] parts, int index)
        {
            return index < parts.Length ? parts[index] : "";
        }

        /// <summary>A unit the player does not command finished a walk. Squirrel
        /// packs "tiles|direction|reference": how far it actually went, whether it
        /// closed or opened the distance to the nearest unit on the other side, and
        /// who that unit is. The last two are empty when there was nobody to measure
        /// against — an enemy walking alone on an empty field still says how far.
        /// </summary>
        private static string ComposeUnitMove(string name, string weapon, string detail)
        {
            string[] p = detail.Split('|', 3);
            string tiles = Field(p, 0);
            string direction = Field(p, 1);
            string reference = Field(p, 2);

            string subject = weapon.Length > 0
                ? L10n.F("combat.move.unit.armed", name, weapon)
                : name;
            string distance = tiles == "1"
                ? L10n.T("combat.move.unit.tile")
                : L10n.F("combat.move.unit.tiles", tiles);

            return direction.Length == 0 || reference.Length == 0
                ? L10n.F("combat.move.unit", subject, distance)
                : L10n.F("combat.move.unit." + direction, subject, distance, reference);
        }

        private static string ComposeFormationSummary(string active, string detail)
        {
            string[] parts = detail.Split('|');
            string maximum = parts.Length > 0 ? parts[0] : "";
            string reserves = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.character.formation.summary", active, maximum, reserves);
        }

        private static string ComposeFormationMoveStarted(
            string name,
            string line,
            string position)
        {
            return L10n.F("world.character.formation.move.started",
                name, L10n.T("world.character.formation.line." + line), position);
        }

        private static string ComposeFormationTarget(string name, string line, string detail)
        {
            string[] p = detail.Split('|', FormationFields);
            string slot = ComposeFormationPresence(name, line, p);
            string source = Field(p, 9);
            return Field(p, 8) == "1"
                ? L10n.F("world.character.formation.target.source", slot, source)
                : L10n.F("world.character.formation.target", slot, source);
        }

        private static string ComposeFormationMoveResult(
            string name,
            string line,
            string position)
        {
            return L10n.F("world.character.formation.result.move",
                name, L10n.T("world.character.formation.line." + line), position);
        }

        private static string ComposeFormationSwapResult(
            string source,
            string target,
            string detail)
        {
            string[] parts = detail.Split('|');
            string line = parts.Length > 0 ? parts[0] : "";
            string position = parts.Length > 1 ? parts[1] : "";
            return L10n.F("world.character.formation.result.swap",
                source, target, L10n.T("world.character.formation.line." + line), position);
        }

        private static string ComposeWorldCombatDialogScreen(string kind, string detail)
        {
            string[] fields = detail.Split('|');
            int count = fields.Length > 0 &&
                int.TryParse(fields[0], out int parsedCount) ? parsedCount : 0;
            bool formation = fields.Length > 1 && fields[1] == "1";
            bool canDisengage = fields.Length > 2 && fields[2] == "1";
            var parts = new List<string>
            {
                L10n.T("world.combat.dialog.title." + kind),
                count == 0
                    ? L10n.T("world.combat.dialog.report.unknown")
                    : count == 1
                        ? L10n.T("world.combat.dialog.report.one")
                        : L10n.F("world.combat.dialog.report.many", count)
            };
            if (formation)
                parts.Add(L10n.T("world.combat.dialog.formation.available"));
            parts.Add(L10n.T(canDisengage
                ? "world.combat.dialog.controls.retreat"
                : "world.combat.dialog.controls.forced"));
            return string.Join(" ", parts);
        }

        private static string ComposeWorldCombatDialogEnemy(
            string name,
            string index,
            string total)
        {
            return L10n.F("world.combat.dialog.enemy", index, total, name);
        }

        /// <summary>Compose an entry in a multi-tooltip sub-list. Squirrel packs
        /// detail as "total|parent-category"; the category remains useful to the JS
        /// tooltip filter but is deliberately not spoken. Put the position after
        /// the native rendered body, matching all other navigable list positions.</summary>
        private static string ComposeTooltipDetail(string text, string index, string detail)
        {
            string[] parts = detail.Split(new[] { '|' }, 2);
            string total = parts.Length > 0 ? parts[0] : "1";
            return L10n.F("tooltip.detail", text, index, total);
        }

        // Hex direction (0-5, from config/global.nut Const.Direction: N, NE, SE,
        // S, SW, NW) as a clock face read from the active man: N is 12 o'clock.
        private static readonly int[] ClockHours = { 12, 2, 4, 6, 8, 10 };

        /// <summary>Compose a tactical tile readout (phase 3.2). The Squirrel side
        /// sends only semantics — terrain as an enum integer, the occupant's
        /// already-localized game name, a packed
        /// "kind|distance|direction|hp|hpMax|mMorale" detail, the corpse name as its
        /// own JSON field (names are player-editable and may contain delimiters),
        /// and newline-separated names of the live items in tile.Items —
        /// so every spoken word here (terrain names, "ally"/"enemy", the
        /// clock position) stays in <see cref="L10n"/>. Kinds: "self", "ally",
        /// "enemy", anything else is empty. direction is -1 on the active man's
        /// own tile.</summary>
        private static string ComposeTileReadout(
            string terrain,
            string name,
            string detail,
            string corpseName,
            string extras,
            string groundItems,
            string weapon,
            string effect,
            string terrainDetail)
        {
            string[] parts = detail.Split('|');
            string kind = parts.Length > 0 ? parts[0] : "";
            string distText = parts.Length > 1 ? parts[1] : "0";
            string dirText = parts.Length > 2 ? parts[2] : "-1";
            string hpText = parts.Length > 3 ? parts[3] : "";
            string hpMaxText = parts.Length > 4 ? parts[4] : "";
            string moraleText = parts.Length > 5
                && parts[5].StartsWith("m", StringComparison.Ordinal)
                    ? parts[5].Substring(1)
                    : "";
            string terrainText = L10n.T("tile.terrain." + terrain);
            string occupant = kind switch
            {
                "self" => L10n.F("tile.self", name),
                "ally" => L10n.F("tile.ally", name),
                "enemy" => L10n.F("tile.enemy", EnemyWithWeapon(name, weapon)),
                "object" => L10n.F("tile.object", name),
                _ => L10n.T("tile.empty"),
            };

            // Health clause, only for an actor (empty for scenery/empty tiles), spoken
            // right after the occupant name.
            if ((kind == "self" || kind == "ally" || kind == "enemy") && hpText.Length > 0)
                occupant += ", " + L10n.F("tile.health", hpText, hpMaxText);
            if ((kind == "self" || kind == "ally" || kind == "enemy")
                && moraleText.Length > 0)
                occupant += ", " + L10n.F("tile.morale",
                    L10n.T("combat.morale." + moraleText));

            string position = ComposePosition(distText, dirText);
            string readout = terrainText + ". " + occupant + ".";
            // Height leads the readout instead of trailing it: it is a property of the
            // ground, heard in the same breath as the terrain, and the answer to "is
            // this the hex I want" starts with it. The other two extras stay at the
            // end, where they do not delay the words the player navigates by.
            string elevation = ComposeTileElevation(extras);
            if (elevation.Length > 0) readout = elevation + " " + readout;
            if (corpseName.Length > 0)
                readout += " " + L10n.F("tile.corpse", corpseName) + ".";
            string ground = ComposeTileGroundItems(groundItems);
            if (ground.Length > 0) readout += " " + ground + ".";
            if (position.Length > 0)
                readout += " " + position + ".";

            // With a skill armed the Squirrel side packs two extra fields: whether
            // the tile is a legal target ("1"/"0") and, for an attackable actor on
            // it, the hit chance (an int, or "-" when it does not apply). It LEADS
            // the readout: with a skill armed the hit chance is the whole question,
            // and everything else on the hex is what the player interrupts through
            // once he has heard it.
            string target = ComposeTarget(parts);
            if (target.Length > 0) readout = target + " " + readout;

            // Zone of control and movement cost close the readout, after everything it
            // already said. They are additions to a sweep the player already knows by
            // ear, so they must never delay the words he is listening for — he
            // interrupts through them, he does not wait for them.
            string more = ComposeTileExtras(extras);
            if (more.Length > 0) readout += " " + more;
            if (effect.Length > 0) readout = effect.TrimEnd('.') + ". " + readout;
            if (terrainDetail.Length == 0) return readout;

            string[] facts = terrainDetail.Split('|', 6);
            if (facts.Length != 6) return readout;
            readout += " " + L10n.F("tile.level", facts[0]);
            if (facts[1] == "1") readout += " " + L10n.T("tile.concealment");
            if (facts[2] == "1") readout += " " + L10n.T("tile.retreat");
            if (facts[3].Length > 0) readout += " " + L10n.F("tile.crossing", facts[3], facts[4]);
            return facts[5].Length > 0 ? readout + " " + facts[5] : readout;
        }

        /// <summary>Add an enemy's main-hand weapon without changing the name of
        /// an unarmed enemy. Both values are game-owned localized strings; only the
        /// connector is ours and therefore lives in L10n.</summary>
        private static string EnemyWithWeapon(string name, string weapon)
        {
            return weapon.Length > 0
                ? L10n.F("combat.enemy.with_weapon", name, weapon)
                : name;
        }

        /// <summary>Name the objects the engine currently renders on this hex and
        /// exposes as its ground inventory. Unlike Corpse.Items, these can be picked
        /// up during battle by an actor standing on the tile.</summary>
        private static string ComposeTileGroundItems(string packed)
        {
            if (string.IsNullOrEmpty(packed)) return "";

            var names = new List<string>();
            foreach (string raw in packed.Split('\n'))
            {
                string name = raw.TrimEnd('\r');
                if (name.Length > 0) names.Add(name);
            }

            if (names.Count == 0) return "";
            return names.Count == 1
                ? L10n.F("tile.ground.one", names[0])
                : L10n.F("tile.ground.many", JoinWithAnd(names));
        }

        /// <summary>The height clause that opens a tile readout. Relative to the
        /// active man and silent when level with him, which is the common case.
        /// </summary>
        private static string ComposeTileElevation(string extras)
        {
            if (string.IsNullOrEmpty(extras)) return "";

            string[] p = extras.Split('|');
            if (p.Length == 0 || !int.TryParse(p[0], out int elevation) || elevation == 0)
                return "";

            int levels = Math.Abs(elevation);
            return levels == 1
                ? L10n.T(elevation > 0 ? "tile.elevation.higher.one" : "tile.elevation.lower.one")
                : L10n.F(elevation > 0 ? "tile.elevation.higher" : "tile.elevation.lower", levels);
        }

        /// <summary>The two tactical facts that close a tile readout, packed by
        /// Squirrel as "elevation|zoneOfControl|kind[|ap|fatigue|complete]" (the
        /// elevation slot is read by <see cref="ComposeTileElevation"/> instead). The
        /// zone of control is silent when no enemy holds the tile; the movement clause
        /// is absent ("" kind) on the man's own tile, on an occupied tile and while a
        /// skill is armed, where the target preview already answers the question.
        /// </summary>
        private static string ComposeTileExtras(string extras)
        {
            if (string.IsNullOrEmpty(extras)) return "";

            string[] p = extras.Split('|');
            var parts = new List<string>();

            if (p.Length > 1 && int.TryParse(p[1], out int zoc) && zoc > 0)
            {
                parts.Add(zoc == 1 ? L10n.T("tile.zoc.one") : L10n.F("tile.zoc", zoc));
            }

            string kind = p.Length > 2 ? p[2] : "";
            if (kind == "none") parts.Add(L10n.T("tile.move.none"));
            else if (kind == "far") parts.Add(L10n.T("tile.move.far"));
            else if (kind == "cost")
            {
                string ap = p.Length > 3 ? p[3] : "0";
                string fatigue = p.Length > 4 ? p[4] : "0";
                bool complete = p.Length <= 5 || p[5] == "1";
                parts.Add(complete
                    ? L10n.F("tile.move.cost", ap, fatigue)
                    : L10n.F("tile.move.partial", ap, fatigue));
            }

            return string.Join(" ", parts);
        }

        /// <summary>The target-preview clause of a tile readout while a skill is
        /// armed (phase 3.3): empty when no skill is armed, otherwise "valid" /
        /// "not a valid target" and the hit chance when there is an actor to hit.
        /// New messages put morale at index 5 (marked with an m), then the target
        /// fields at 6/7. The fallback index keeps an older mod readable while the
        /// companion is being restarted during development.</summary>
        private static string ComposeTarget(string[] parts)
        {
            int targetIndex = parts.Length > 5
                && parts[5].StartsWith("m", StringComparison.Ordinal) ? 6 : 5;
            if (parts.Length <= targetIndex) return "";

            string targetable = parts[targetIndex];
            if (targetable == "0") return L10n.T("tile.target.invalid");
            if (targetable != "1") return "";

            // A legal target the skill can report no chance for keeps quiet: the
            // player learns it is legal by hearing no refusal.
            string hitText = parts.Length > targetIndex + 1 ? parts[targetIndex + 1] : "-";
            string hitClause = int.TryParse(hitText, out int hit)
                ? L10n.F("tile.target.hit", hit) : "";

            // What else the attack reaches comes right after the hit chance: it is
            // the other half of the decision to strike here.
            string reach = ComposeReach(
                parts.Length > targetIndex + 2 ? parts[targetIndex + 2] : "-");
            if (reach.Length == 0) return hitClause;
            return hitClause.Length > 0 ? hitClause + " " + reach : reach;
        }

        /// <summary>The reach clause of the target preview, from the mod's
        /// "kind:enemies:allies". kind "aoe" is an area attack and counts what it
        /// strikes; "lof" is a ranged shot and counts the units it can go astray
        /// into. Allies are named first because they are the risk. A shot with
        /// nobody in the way says nothing; an area that strikes nobody says so,
        /// since that too changes whether the attack is worth its action points.
        /// </summary>
        private static string ComposeReach(string packed)
        {
            string[] f = packed.Split(':');
            if (f.Length < 3) return "";
            if (!int.TryParse(f[1], out int enemies) || !int.TryParse(f[2], out int allies))
                return "";

            var counts = new List<string>();
            if (allies > 0)
                counts.Add(allies == 1
                    ? L10n.T("tile.reach.allies.one")
                    : L10n.F("tile.reach.allies", allies));
            if (enemies > 0)
                counts.Add(enemies == 1
                    ? L10n.T("tile.reach.enemies.one")
                    : L10n.F("tile.reach.enemies", enemies));

            if (f[0] == "aoe")
                return counts.Count == 0
                    ? L10n.T("tile.reach.aoe.none")
                    : L10n.F("tile.reach.aoe", JoinWithAnd(counts));
            if (f[0] == "lof" && counts.Count > 0)
                return L10n.F("tile.reach.lof", JoinWithAnd(counts));
            return "";
        }

        /// <summary>Ctrl+X: the hit chance on the cursor tile and the factors behind
        /// it. text is newline-separated "mark\tfactor" lines, mark being "p" (for),
        /// "n" (against) or "o" (an icon the game does not use, passed on as is);
        /// the factor texts are the game's own. For first, then against, then the
        /// rest, so each group is said once.</summary>
        private static string ComposeFactors(string text, string hit, string skill)
        {
            var pro = new List<string>();
            var con = new List<string>();
            var other = new List<string>();
            foreach (string line in text.Split('\n'))
            {
                string[] f = line.TrimEnd('\r').Split('\t');
                if (f.Length < 2 || f[1].Length == 0) continue;
                // The game lists a skill with a built-in accuracy bonus under its
                // own name ("Slash", "Thrust"); heard on its own that names nothing,
                // so it is said as what it is.
                string factor = f[1] == skill
                    ? L10n.T("combat.factors.skillbonus") : f[1];
                (f[0] == "p" ? pro : f[0] == "n" ? con : other).Add(factor);
            }

            string spoken = L10n.F("combat.factors", skill, hit);
            if (pro.Count + con.Count + other.Count == 0)
                return spoken + " " + L10n.T("combat.factors.none");
            if (pro.Count > 0)
                spoken += " " + L10n.F("combat.factors.for", string.Join(", ", pro));
            if (con.Count > 0)
                spoken += " " + L10n.F("combat.factors.against", string.Join(", ", con));
            if (other.Count > 0)
                spoken += " " + L10n.F("combat.factors.other", string.Join(", ", other));
            return spoken;
        }

        /// <summary>Shift+X: the brothers the armed skill puts at risk on the
        /// cursor tile. text is newline-separated "name\thp\thpMax" lines, one per
        /// ally; kind is "aoe", "lof" or "none" (no footprint at all).</summary>
        private static string ComposeArea(string text, string kind, string skill)
        {
            var entries = new List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string[] f = line.Split('\t');
                entries.Add(f.Length >= 3
                    ? L10n.F("combat.area.entry", f[0], f[1], f[2])
                    : f[0]);
            }

            if (entries.Count == 0) return L10n.F("combat.area.safe", skill);
            string list = string.Join("; ", entries);
            string key = kind == "lof" ? "combat.area.lof" : "combat.area.aoe";
            return entries.Count == 1
                ? L10n.F(key + ".one", skill, list)
                : L10n.F(key, skill, entries.Count, list);
        }

        /// <summary>Compose a skill-armed announcement (phase 3.3). detail is
        /// "fatigue|targeted"; the "choose a target" cue is added only for a
        /// targeted skill, since a non-targeted one has already fired.</summary>
        private static string ComposeSkillSelected(string name, string ap, string detail)
        {
            string[] parts = detail.Split('|');
            string fatigue = parts.Length > 0 ? parts[0] : "0";
            bool targeted = parts.Length > 1 && parts[1] == "1";

            string basePart = L10n.F("combat.skill.selected", name, ap, fatigue);
            return targeted
                ? basePart + " " + L10n.T("combat.skill.choose_target")
                : basePart;
        }

        /// <summary>Shorten only the vanilla hit-roll suffix while preserving the
        /// already-rendered combat sentence. Unrecognized lines pass through unchanged.
        /// valor "norolls" (the player turned the rolls off in Ctrl+F1) drops the
        /// suffix altogether, leaving the hit-or-miss sentence on its own.</summary>
        private static string ComposeCombatLog(string text, string valor)
        {
            Match match = CombatRollSuffix.Match(text);
            if (!match.Success) return text;

            if (valor == "norolls") return text[..match.Index].TrimEnd();

            return text[..match.Index] + " " + L10n.F("combat.log.rolls",
                match.Groups[1].Value, match.Groups[2].Value);
        }

        /// <summary>Compose a movement announcement (phase 3.3): the tile count the
        /// active man will actually travel this turn, singular-aware.</summary>
        private static string ComposeMove(string tilesText)
        {
            return tilesText == "1"
                ? L10n.T("combat.move.one")
                : L10n.F("combat.move", tilesText);
        }

        /// <summary>Turn a hex distance and direction (0-5, or -1 for none) into a
        /// spoken "3 tiles, 4 o'clock". Returns empty on the active man's own tile
        /// or when the direction is out of range.</summary>
        private static string ComposePosition(string distText, string dirText)
        {
            if (!int.TryParse(distText, out int dist) || dist <= 0) return "";
            if (!int.TryParse(dirText, out int dir) || dir < 0 || dir >= ClockHours.Length) return "";

            string hour = ClockHours[dir].ToString();
            return dist == 1
                ? L10n.F("tile.position.one", hour)
                : L10n.F("tile.position", dist, hour);
        }

        /// <summary>Compose the active man's terse live-resource readout: the T key.
        /// detail is "ap/apmax|fat/fatmax". V owns identity and the slower-changing
        /// combat facts, so T answers only what is spent repeatedly during a turn.</summary>
        private static string ComposeStatus(string detail)
        {
            string[] parts = detail.Split('|');
            (string cur, string max) Pair(int i)
            {
                if (i >= parts.Length) return ("0", "0");
                string[] p = parts[i].Split('/');
                return (p.Length > 0 ? p[0] : "0", p.Length > 1 ? p[1] : "0");
            }

            var (ap, apMax) = Pair(0);
            var (fat, fatMax) = Pair(1);

            return L10n.F("combat.status", ap, apMax, fat, fatMax);
        }

        // A New Campaign origin: "Peasant Militia, not selected. Difficulty: easy." and
        // then the game's description. packed is "sel|level" (state, then easy/medium/
        // hard or nothing); Enter's confirmation sends no level and no description.
        private static string ComposeOrigin(string name, string packed, string description)
        {
            string[] p = packed.Split('|');
            bool selected = p.Length > 0 && p[0] == "sel";
            string level = p.Length > 1 ? p[1] : "";

            string spoken = L10n.F(selected ? "menu.origin.selected" : "menu.origin.not_selected", name);
            if (level is "easy" or "medium" or "hard")
                spoken += " " + L10n.T("menu.origin.difficulty." + level);
            if (description.Length > 0)
                spoken += " " + description;
            return spoken;
        }

        /// <summary>Compose one row of the Load/Save campaign list. The name is
        /// already-rendered game text (cleaned downstream); detalle packs the game's
        /// own "day" and "date" labels as "day|date"; valor is "sel" for the selected
        /// row, "dis" for an incompatible one, empty otherwise. The New Savegame row
        /// arrives here too, with empty day/date.</summary>
        private static string ComposeCampaignEntry(string name, string state, string detail)
        {
            string[] p = detail.Split('|');
            string day = p.Length > 0 ? p[0] : "";
            string date = p.Length > 1 ? p[1] : "";

            string info = name;
            if (day.Length > 0) info += ", " + day;
            if (date.Length > 0) info += ", " + date;

            string suffix = state switch
            {
                "sel" => L10n.T("menu.campaign.selected"),
                "dis" => L10n.T("menu.campaign.disabled"),
                _ => "",
            };
            return suffix.Length > 0 ? info + ". " + suffix : info + ".";
        }

        /// <summary>Compose the Load/Save screen announcement: the dialog title plus
        /// how many saves are listed, singular/empty aware. The count is the raw row
        /// count, so on the Save screen it includes the New Savegame slot.</summary>
        private static string ComposeCampaignScreen(string title, string countText)
        {
            int.TryParse(countText, out int n);
            string count = n <= 0
                ? L10n.T("menu.campaign.screen.empty")
                : (n == 1 ? L10n.T("menu.campaign.screen.one")
                          : L10n.F("menu.campaign.screen.count", n));
            return L10n.F("menu.campaign.screen", title, count);
        }

        /// <summary>Compose the world-map step cue. <paramref name="terrain"/> is the
        /// tile type, sent only when it actually changed, and <paramref name="place"/>
        /// the settlement, camp or ruin standing on the tile, sent whenever there is
        /// one. detail also carries paths and a region transition. They arrive together
        /// and are spoken as one utterance on purpose: separate interrupt messages would
        /// cut one another off.</summary>
        private static string ComposeMoveStep(string place, string terrain, string detail)
        {
            string[] p = detail.Split('|');
            string spoken = terrain.Length > 0
                ? L10n.F("world.move.step", L10n.T("world.terrain." + terrain))
                : string.Empty;

            // Crossing onto or off a road or a river. Neither changes the terrain type, so
            // this is the only thing that reports it while marching; it sits between the
            // terrain and the place for the same reason height opens a tactical tile — it
            // is a property of the ground underfoot.
            string paths = ComposePaths(p.Length > 1 ? p[1] : "", moving: true);
            if (paths.Length > 0)
                spoken = spoken.Length > 0 ? spoken + " " + paths : paths;

            string region = ComposeRegion(
                p.Length > 2 ? p[2] : "",
                p.Length > 3 ? p[3] : "");
            if (region.Length > 0)
                spoken = spoken.Length > 0 ? spoken + " " + region : region;

            return AppendPlace(spoken, place, p.Length > 0 ? p[0] : "");
        }

        /// <summary>As <see cref="ComposeMoveStep"/> for the cue that ends a movement
        /// order. The terrain is always present here; it deliberately repeats what the
        /// step cue just said, since this one interrupts it.</summary>
        private static string ComposeMoveStopped(string place, string terrain, string detail)
        {
            string[] p = detail.Split('|');
            string spoken = L10n.F("world.move.stopped", L10n.T("world.terrain." + terrain));
            string region = ComposeRegion(
                p.Length > 1 ? p[1] : "",
                p.Length > 2 ? p[2] : "");
            if (region.Length > 0) spoken += " " + region;
            return AppendPlace(spoken, place, p.Length > 0 ? p[0] : "");
        }

        /// <summary>Word a generated world region using the same localization keys as
        /// the direct Z readout. An unavailable transition carries only its sentinel;
        /// normal readings carry the already-localized game name and an eight-way sector.</summary>
        private static string ComposeRegion(string name, string direction)
        {
            if (direction == "unavailable") return L10n.T("world.region.unavailable");
            if (name.Length == 0 || direction.Length == 0) return string.Empty;
            return L10n.F("world.region." + direction, name);
        }

        /// <summary>Append the name of the place occupying the tile, if any. Landmarks
        /// say so, because standing on one is not an opportunity to do anything.</summary>
        private static string AppendPlace(string spoken, string place, string kind)
        {
            if (place.Length == 0) return spoken;
            string named = kind == "landmark"
                ? L10n.F("world.move.passing.landmark", place)
                : L10n.F("world.move.passing", place);
            return spoken.Length > 0 ? spoken + " " + named : named;
        }

        /// <summary>Split a packed "dist|dir" pair and word it as a position, so the
        /// clock vocabulary of the tactical readout serves the map cursor too.</summary>
        private static string PackedPosition(string detail)
        {
            string[] p = detail.Split('|');
            return ComposePosition(p.Length > 0 ? p[0] : "0", p.Length > 1 ? p[1] : "-1");
        }

        /// <summary>Name a world tile's terrain, or only say it is unexplored when the
        /// fog drawn on screen covers it: a sighted player cannot tell what lies under
        /// the cloud, so the terrain is not named (user request, dic 2026). Squirrel
        /// decides the fog flag from the drawn fog, not the engine's own flag.</summary>
        private static string TerrainWord(string terrain, bool fog) =>
            fog ? L10n.T("world.terrain.unexplored") : L10n.T("world.terrain." + terrain);

        /// <summary>Name a place the way the B survey names it, without the trailing
        /// stop, so the same wording can end a sentence or sit inside one.</summary>
        private static string ComposeCursorPlace(string name, string kind)
        {
            return kind switch
            {
                "settlement" => L10n.F("world.survey.item.settlement", name),
                "landmark" => L10n.F("world.survey.item.landmark", name),
                _ => L10n.F("world.survey.item.location", name),
            };
        }

        /// <summary>Name a kind of footprint. With a Lookout hired the game itself puts
        /// the exact party type in words, and only then; without him a sighted player
        /// still reads the sprite, of which there are only four — men, greenskins, beasts
        /// and undead — so that is exactly what the family table holds.</summary>
        private static string TrackName(string type, bool lookout)
        {
            return L10n.T((lookout ? "world.footprints.exact." : "world.footprints.family.")
                + type);
        }

        /// <summary>Join names as "a", "a and b", "a, b and c".</summary>
        private static string JoinWithAnd(List<string> names)
        {
            if (names.Count == 0) return "";
            if (names.Count == 1) return names[0];
            return L10n.F("list.and",
                string.Join(", ", names.GetRange(0, names.Count - 1)), names[^1]);
        }

        /// <summary>Word the footprints crossing a tile. packed holds ';'-separated
        /// "type:dirs" entries, dirs being the hex directions that trail runs. An empty
        /// list after the colon means the trail continues into no neighbouring tile,
        /// which is said out loud rather than left silent. A bare type with no colon is
        /// only produced by mod versions older than this companion; it degrades to the
        /// collapsed names alone instead of inventing headings.
        ///
        /// Several exact types share one family word (brigands and nomads are both
        /// simply men on the map), so entries are merged by the word they produce and
        /// their directions unioned; otherwise the same family would be announced twice.
        /// </summary>
        private static string ComposeCursorTracks(string packed, bool lookout)
        {
            if (packed.Length == 0) return "";

            bool detailed = packed.Contains(':');
            var names = new List<string>();
            var dirsByName = new Dictionary<string, List<int>>();

            foreach (string entry in packed.Split(';'))
            {
                if (entry.Length == 0) continue;
                string[] e = entry.Split(':', 2);
                string name = TrackName(e[0], lookout);
                if (!dirsByName.ContainsKey(name))
                {
                    names.Add(name);
                    dirsByName[name] = new List<int>();
                }
                if (e.Length < 2) continue;
                foreach (string d in e[1].Split(','))
                {
                    if (int.TryParse(d, out int dir) && dir >= 0 && dir < ClockHours.Length
                        && !dirsByName[name].Contains(dir))
                        dirsByName[name].Add(dir);
                }
            }

            if (names.Count == 0) return "";
            if (!detailed) return L10n.F("world.cursor.tracks", JoinWithAnd(names));

            var parts = new List<string>();
            foreach (string name in names)
                parts.Add(ComposeTrail(name, dirsByName[name]));
            return string.Join(" ", parts);
        }

        /// <summary>Word the roads and rivers of a tile. packed holds ';'-separated
        /// "kind:state:dirs" entries — kind road or river, state "on" for a feature the
        /// tile carries, "near" for one only a neighbour carries, "off" for one just left
        /// behind while marching — and dirs the hex directions it runs, read as clock
        /// hours the way a footprint trail is. An "on" entry with no directions is a road
        /// that ends on this tile, which is said rather than left silent: it is the
        /// difference between a junction and a dead end.
        ///
        /// <paramref name="moving"/> picks the wording for a company crossing onto one
        /// rather than a cursor describing one. <paramref name="withEffect"/> adds what
        /// the feature does to travel speed, and is used only by the V list, the one
        /// surface built to take a single fact at a time.</summary>
        private static string ComposePaths(string packed, bool moving, bool withEffect = false)
        {
            if (packed.Length == 0) return "";

            var parts = new List<string>();
            foreach (string entry in packed.Split(';'))
            {
                if (entry.Length == 0) continue;
                string[] e = entry.Split(':', 3);
                if (e.Length < 2) continue;

                string kind = e[0];
                if (kind != "road" && kind != "river") continue;
                string state = e[1];

                if (state == "off")
                {
                    parts.Add(L10n.T("world.path." + kind + ".left"));
                    continue;
                }

                List<int> dirs = ParseDirections(e.Length > 2 ? e[2] : "");
                var hours = dirs.ConvertAll(
                    d => L10n.F("world.cursor.trail.hour", ClockHours[d]));

                string spoken;
                if (state == "near")
                {
                    // A neighbouring road with no direction would be a claim with nothing
                    // behind it; the tile itself carries none, so there is nothing to say.
                    if (hours.Count == 0) continue;
                    spoken = L10n.F("world.path." + kind + ".near", JoinWithAnd(hours));
                }
                else if (moving)
                {
                    spoken = hours.Count == 0
                        ? L10n.T("world.path." + kind + ".entered.end")
                        : L10n.F("world.path." + kind + ".entered", JoinWithAnd(hours));
                }
                else
                {
                    // The cursor's own road: the short span form, said many times a sweep.
                    spoken = dirs.Count == 0
                        ? L10n.T("world.path." + kind + ".on.end")
                        : L10n.F("world.path." + kind + ".on", ComposeHourSpan(dirs));
                }

                if (withEffect) spoken += " " + L10n.T("world.path." + kind + ".effect");
                parts.Add(spoken);
            }

            return string.Join(" ", parts);
        }

        /// <summary>Word the parties standing on the cursor tile: the nearest one by
        /// name and kind, and a count for the rest. Squirrel packs "count,kind,name"
        /// with the name last, so a comma inside a party name is harmless.</summary>
        private static string ComposeCursorParties(string packed)
        {
            if (packed.Length == 0) return "";

            string[] p = packed.Split(',', 3);
            if (p.Length < 3 || !int.TryParse(p[0], out int count) || count <= 0) return "";

            string head = p[1] switch
            {
                "enemy" => L10n.F("world.survey.item.enemy", p[2]),
                "ally" => L10n.F("world.survey.item.ally", p[2]),
                _ => L10n.F("world.survey.item.neutral", p[2]),
            };
            if (count == 1) return head + ".";

            string more = count == 2
                ? L10n.T("world.cursor.parties.more.one")
                : L10n.F("world.cursor.parties.more", count - 1);
            return head + ". " + more;
        }

        /// <summary>Compose a map-explorer cursor readout (phase 4.6): everything the
        /// tile holds, as one utterance. Squirrel packs
        /// "fog|placeKind|self|parties|tracks|lookout" and sends the place name as its
        /// own field; only clauses with something to say are spoken, so an ordinary hex
        /// is just its terrain. The bearing is deliberately absent — Shift+X answers
        /// that on demand, and repeating it on every hex of a sweep is noise.</summary>
        private static string ComposeCursorTile(string place, string terrain, string detail,
            bool recentered)
        {
            string[] p = detail.Split('|');
            string At(int i) => i < p.Length ? p[i] : "";

            var parts = new List<string>();
            if (recentered) parts.Add(L10n.T("world.cursor.recentered"));
            AddGroundInOrder(parts, At(7),
                TerrainWord(terrain, At(0) == "1") + ".",
                ComposePaths(At(6), moving: false),
                ComposeCursorTracks(At(4), At(5) == "1"));

            if (At(2) == "1") parts.Add(L10n.T("world.cursor.list.self"));
            if (place.Length > 0) parts.Add(ComposeCursorPlace(place, At(1)) + ".");

            string parties = ComposeCursorParties(At(3));
            if (parties.Length > 0) parts.Add(parties);

            return string.Join(" ", parts);
        }

        /// <summary>Add the three facts about the ground itself — terrain, road or river,
        /// footprints — in the order the player chose in Ctrl+F1 ("terrain", "road" or
        /// "tracks" first; Options.Orders on the Squirrel side). An unknown or missing
        /// order, from an older mod, reads as the default: terrain first. Empty clauses
        /// are skipped, so an ordinary hex is still just its terrain.</summary>
        private static void AddGroundInOrder(List<string> parts, string order,
            string terrain, string paths, string tracks)
        {
            string[] sequence = order switch
            {
                "road" => new[] { paths, terrain, tracks },
                "tracks" => new[] { tracks, paths, terrain },
                _ => new[] { terrain, paths, tracks },
            };
            foreach (string clause in sequence)
                if (clause.Length > 0) parts.Add(clause);
        }

        /// <summary>Compose the X readout on the plain map: the terrain the company
        /// stands on and, only when there are any, the footprints crossing that hex
        /// with the direction each trail runs. detail packs "tracks|lookout|paths". No fog
        /// clause — the company cannot be standing on an unexplored tile.</summary>
        private static string ComposeCursorHere(string terrain, string detail)
        {
            string[] p = detail.Split('|');
            string At(int i) => i < p.Length ? p[i] : "";

            var parts = new List<string>();
            AddGroundInOrder(parts, At(3),
                TerrainWord(terrain, false) + ".",
                ComposePaths(At(2), moving: false),
                ComposeCursorTracks(At(0), At(1) == "1"));
            return string.Join(" ", parts);
        }

        /// <summary>Compose the confirmation for G, which sends the company to the
        /// cursor. detail packs "placeKind|dist|dir|fog"; the target is named by the
        /// place standing there when there is one, and by its terrain otherwise.
        /// </summary>
        private static string ComposeCursorTravel(string place, string terrain, string detail)
        {
            string[] p = detail.Split('|');
            string At(int i) => i < p.Length ? p[i] : "";

            string target = place.Length > 0
                ? ComposeCursorPlace(place, At(0))
                : At(3) == "1"
                    ? L10n.T("world.terrain.unexplored.target")
                    : TerrainWord(terrain, false);

            string spoken = L10n.F("world.cursor.travel", target);
            string position = ComposePosition(At(1), At(2));
            return position.Length > 0 ? spoken + " " + position + "." : spoken;
        }

        /// <summary>Compose the cursor tile list header: where the tile is relative to
        /// the company, how many rows it has, and the controls.</summary>
        private static string ComposeCursorListScreen(string countText, string detail)
        {
            string position = PackedPosition(detail);
            string where = position.Length > 0
                ? L10n.F("world.cursor.list.where", position)
                : L10n.T("world.cursor.list.where.here");
            return L10n.F("world.cursor.list.screen", where, countText);
        }

        private static string ComposeCursorTerrainRow(string terrain, string fog)
        {
            return L10n.F("world.cursor.list.terrain", TerrainWord(terrain, fog == "1"));
        }

        /// <summary>Compose one footprint row of the cursor tile list: the kind of
        /// prints and, reconstructed from the neighbouring tiles, where the trail runs.
        /// detail packs "dirs|lookout", dirs being hex directions read as clock hours.
        /// This is what makes a trail followable: two of them usually answer where it
        /// came from and where it went.</summary>
        private static string ComposeCursorTracksRow(string type, string detail)
        {
            string[] p = detail.Split('|');
            string dirs = p.Length > 0 ? p[0] : "";
            return ComposeTrail(TrackName(type, p.Length > 1 && p[1] == "1"),
                ParseDirections(dirs));
        }

        /// <summary>One kind of footprint and where its trail runs, in one short
        /// sentence: "Trails of men at 12, 6 and 4 o'clock." The hours keep the order
        /// the directions arrived in; "o'clock" is said once, at the end.</summary>
        private static string ComposeTrail(string name, List<int> dirs)
        {
            if (dirs.Count == 0) return L10n.F("world.cursor.tracks.none", name);
            return L10n.F("world.cursor.tracks.at", name,
                JoinWithAnd(dirs.ConvertAll(d => ClockHours[d].ToString())));
        }

        /// <summary>Parse a comma-separated list of hex directions, dropping anything out
        /// of range and any repeat.</summary>
        private static List<int> ParseDirections(string packed)
        {
            var dirs = new List<int>();
            foreach (string d in packed.Split(','))
            {
                if (int.TryParse(d, out int dir) && dir >= 0 && dir < ClockHours.Length
                    && !dirs.Contains(dir))
                    dirs.Add(dir);
            }
            return dirs;
        }

        /// <summary>The hours a road or river runs, as the span a listener pictures:
        /// "6 to 12" for a road that goes straight through, "6 to 12 and 4" for a
        /// junction. A straight pair (two opposite directions) is said first when there
        /// is one, lower hour first, because it is the road's main line and anything
        /// else is a branch off it; without one, the first two directions make the
        /// span. A single direction is just its hour.</summary>
        private static string ComposeHourSpan(List<int> dirs)
        {
            if (dirs.Count == 0) return "";
            var ordered = new List<int>(dirs);
            ordered.Sort();
            if (ordered.Count == 1) return ClockHours[ordered[0]].ToString();

            int a = ordered[0], b = ordered[1];
            foreach (int d in ordered)
            {
                int opposite = (d + 3) % ClockHours.Length;
                if (ordered.Contains(opposite))
                {
                    a = d;
                    b = opposite;
                    break;
                }
            }
            if (ClockHours[b] < ClockHours[a]) (a, b) = (b, a);

            var names = new List<string> { L10n.F("world.path.span",
                ClockHours[a], ClockHours[b]) };
            foreach (int d in ordered)
                if (d != a && d != b) names.Add(ClockHours[d].ToString());
            return JoinWithAnd(names);
        }

        /// <summary>Name the target of a route preview: the place standing on the cursor
        /// hex when there is one, and the ground itself when there is not — the same rule
        /// the travel cue follows, so asking about a hex and then sending the company to
        /// it name it the same way.</summary>
        private static string ComposeRoutePreview(string name, string kind)
        {
            return L10n.F("world.route.preview", name.Length > 0
                ? ComposeCursorPlace(name, kind)
                : TerrainWord(kind, false));
        }

        /// <summary>Append the measured journey to whatever cue carried it. Its own
        /// protocol field rather than a clause inside each cue, because an order, the G
        /// status readout and the explorer preview all want the same sentence and none of
        /// them can afford a second utterance: two interrupts in a frame cut each other
        /// off, and a queued second is dropped by the next interrupt.
        ///
        /// packed is "kind|tiles|road|river|hours|dangerDist|dangerCount|foodShort|
        /// regions|towns|dangerName": the three free-text fields sit last so a stray
        /// separator inside any of them can only truncate itself.</summary>
        private static string AppendRouteHint(string spoken, string packed)
        {
            if (packed.Length == 0) return spoken;
            string hint = ComposeRoute(packed);
            if (hint.Length == 0) return spoken;
            return spoken.Length > 0 ? spoken + " " + hint : hint;
        }

        private static string ComposeRoute(string packed)
        {
            string[] p = packed.Split('|', RouteFields);
            string Part(int i) => i < p.Length ? p[i] : "";
            string kind = Part(0);

            // A route to where the company already stands has nothing to add to the cue
            // that just said so.
            if (kind == "here") return "";

            int.TryParse(Part(1), out int tiles);

            if (kind == "none") return L10n.T("world.route.none");
            if (kind == "direct")
            {
                // Unexplored ground: the engine refuses to route through it and marches
                // straight at it instead, so the honest measure is the straight line.
                return AppendRouteDanger(tiles == 1
                    ? L10n.T("world.route.direct.one")
                    : L10n.F("world.route.direct", tiles), packed);
            }
            if (kind != "path") return "";

            int.TryParse(Part(2), out int road);
            int.TryParse(Part(3), out int river);
            if (!int.TryParse(Part(4), out int hours)) hours = -1;

            var parts = new List<string>
            {
                tiles == 1 ? L10n.T("world.route.tiles.one") : L10n.F("world.route.tiles", tiles),
            };
            if (road > 0)
                parts.Add(road == 1
                    ? L10n.T("world.route.road.one")
                    : L10n.F("world.route.road", road));
            if (river > 0)
                parts.Add(river == 1
                    ? L10n.T("world.route.river.one")
                    : L10n.F("world.route.river", river));
            string eta = ComposeRouteTime(hours);
            if (eta.Length > 0) parts.Add(eta);

            // Joined with commas rather than the usual "and": the time clause can itself
            // hold one ("a day and 6 hours"), and two in a row read as one clause too many.
            // Then the journey is described before it is warned about: where it runs, what
            // it runs past, and what the company would run out of on the way.
            string spoken = L10n.F("world.route.summary", string.Join(", ", parts));
            spoken = AppendRouteRegions(spoken, Part(8));
            spoken = AppendNameList(spoken, Part(9), "world.route.towns", 1);
            spoken = AppendRouteDanger(spoken, packed);
            return AppendRouteFood(spoken, Part(7));
        }

        /// <summary>One semicolon-joined name list from a packed route, spoken through
        /// <paramref name="key"/> once it holds at least <paramref name="least"/>
        /// entries. Squirrel packs both of these lists in the order the march meets
        /// them, so they are joined as they come and never re-sorted.</summary>
        private static string AppendNameList(string spoken, string packed, string key,
            int least)
        {
            var names = new List<string>(
                packed.Split(';', StringSplitOptions.RemoveEmptyEntries));
            if (names.Count < least) return spoken;
            return spoken + " " + L10n.F(key, JoinWithAnd(names));
        }

        /// <summary>The named areas the march crosses, in the order it enters them.
        /// Squirrel drops the sector inside each one: along a line of march that sector
        /// turns over every few tiles and would name the same area three times over.
        /// Silent below two names, which is most routes — one area there is the one
        /// the company already stands in, and says nothing plain Z does not.</summary>
        private static string AppendRouteRegions(string spoken, string packedRegions)
        {
            return AppendNameList(spoken, packedRegions, "world.route.regions", 2);
        }

        /// <summary>Whether the larder outlasts the march. Spoken only when it does not:
        /// this rides on the back of every order, and a supply report on each one would
        /// bury the order itself.</summary>
        private static string AppendRouteFood(string spoken, string shortFlag)
        {
            return shortFlag == "1" ? spoken + " " + L10n.T("world.route.food") : spoken;
        }

        /// <summary>Word the estimated travel time. Every figure here is approximate by
        /// construction: the night multiplier is read as the sky is right now, and
        /// following the clock through a two-day march would mean simulating it.</summary>
        private static string ComposeRouteTime(int hours)
        {
            if (hours < 0) return "";
            if (hours == 0) return L10n.T("world.route.time.under_hour");
            if (hours == 1) return L10n.T("world.route.time.hour");
            if (hours < 24) return L10n.F("world.route.time.hours", hours);

            int days = hours / 24;
            int rest = hours % 24;
            if (rest == 0)
                return days == 1
                    ? L10n.T("world.route.time.day")
                    : L10n.F("world.route.time.days", days);
            return days == 1
                ? L10n.F("world.route.time.day_hours", rest)
                : L10n.F("world.route.time.days_hours", days, rest);
        }

        /// <summary>Add what the line of march runs past, when a known hostile sits close
        /// enough to it. Only the nearest is named: this rides on the back of an order,
        /// and a list of everything near the road would bury the order itself.</summary>
        private static string AppendRouteDanger(string spoken, string packed)
        {
            string[] p = packed.Split('|', RouteFields);
            if (p.Length < RouteFields) return spoken;
            string name = p[RouteFields - 1];
            if (name.Length == 0) return spoken;
            if (!int.TryParse(p[5], out int dist) || dist < 0) return spoken;

            string warning = dist switch
            {
                0 => L10n.F("world.route.danger.through", name),
                1 => L10n.F("world.route.danger.one", name),
                _ => L10n.F("world.route.danger", dist, name),
            };

            // Only the nearest is named, but walking past three warbands is not the same
            // news as walking past one, so the rest are counted. "it" is the route the
            // sentence above just described.
            if (int.TryParse(p[6], out int count) && count > 1)
                warning += " " + (count == 2
                    ? L10n.T("world.route.danger.more.one")
                    : L10n.F("world.route.danger.more", count - 1));
            return spoken + " " + warning;
        }

        /// <summary>Explain the terrain surcharge already included in F2's daily rate.</summary>
        private static string ComposeStatusFoodTerrain(string terrain, string band)
        {
            return L10n.F("world.status.food.terrain." + band, TerrainWord(terrain, false));
        }

        /// <summary>Compose Shift+F's footprint overview: who crossed the ground in
        /// sight and on screen, and from where. packed is
        /// "lookout|here types|type:dirs;...|cursor", the directions being the same 0-5
        /// hex order as every other world readout, and cursor "1" when the middle hex is
        /// the explorer's cursor rather than the company.
        ///
        /// It reports parties rather than a count of prints on purpose. The old count
        /// was live footprint types summed over the visible tiles, so one party crossing
        /// three hexes and three parties crossing one both said "3 tracks to the
        /// northeast" — a number nothing could be decided on, while the identity decides
        /// everything.
        ///
        /// Entries are merged by the word they produce, exactly as the tile readout
        /// merges them: without a Lookout several exact party types collapse onto one
        /// sprite family, and the same family must not be announced twice.</summary>
        private static string ComposeTracksSummary(string packed)
        {
            string[] fields = packed.Split('|', 4);
            bool lookout = fields.Length > 0 && fields[0] == "1";
            string hereList = fields.Length > 1 ? fields[1] : "";
            string entries = fields.Length > 2 ? fields[2] : "";
            // The middle hex is the explorer's cursor rather than the company.
            string hereSuffix = fields.Length > 3 && fields[3] == "1" ? ".cursor" : "";

            var names = new List<string>();
            var dirsByName = new Dictionary<string, List<int>>();
            var hereNames = new HashSet<string>();

            string Register(string type)
            {
                string name = TrackName(type, lookout);
                if (!dirsByName.ContainsKey(name))
                {
                    names.Add(name);
                    dirsByName[name] = new List<int>();
                }
                return name;
            }

            // The company's own hex is registered first, so what it is standing in is
            // said before what lies around it.
            foreach (string type in hereList.Split(',', StringSplitOptions.RemoveEmptyEntries))
                hereNames.Add(Register(type));

            foreach (string entry in entries.Split(';', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] e = entry.Split(':', 2);
                string name = Register(e[0]);
                if (e.Length < 2) continue;
                foreach (string d in e[1].Split(',', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (int.TryParse(d, out int dir) && dir >= 0 && dir < ClockHours.Length
                        && !dirsByName[name].Contains(dir))
                        dirsByName[name].Add(dir);
                }
            }

            if (names.Count == 0) return L10n.T("world.tracks.none");

            var parts = new List<string>();
            foreach (string name in names)
            {
                var where = dirsByName[name].ConvertAll(
                    d => L10n.T("world.tracks.direction." + d));
                bool here = hereNames.Contains(name);
                if (where.Count == 0)
                    parts.Add(L10n.F("world.tracks.type.here" + hereSuffix, name));
                else if (here)
                    parts.Add(L10n.F("world.tracks.type.here_and" + hereSuffix, name,
                        JoinWithAnd(where)));
                else
                    parts.Add(L10n.F("world.tracks.type", name, JoinWithAnd(where)));
            }

            return L10n.F("world.tracks.summary", JoinWithAnd(parts));
        }

        /// <summary>Compose Shift+R's road overview. <paramref name="packed"/> is
        /// "here|six counts|cursor", in the same direction order as Shift+F; each
        /// directional count is one explored road hex on screen around the company or
        /// the explorer's cursor, and cursor is "1" when the middle hex is the cursor's.</summary>
        private static string ComposeRoadsSummary(string packed)
        {
            string[] fields = packed.Split('|', 3);
            int.TryParse(fields.Length > 0 ? fields[0] : "", out int here);
            string[] counts = fields.Length > 1 ? fields[1].Split(',') : Array.Empty<string>();
            bool cursor = fields.Length > 2 && fields[2] == "1";
            var parts = new List<string>();

            if (here > 0)
                parts.Add(L10n.T(cursor ? "world.roads.here.cursor" : "world.roads.here"));

            for (int dir = 0; dir < ClockHours.Length && dir < counts.Length; dir++)
            {
                if (!int.TryParse(counts[dir], out int count) || count <= 0) continue;
                string direction = L10n.T("world.tracks.direction." + dir);
                parts.Add(count == 1
                    ? L10n.F("world.roads.one", direction)
                    : L10n.F("world.roads.many", count, direction));
            }

            return parts.Count == 0
                ? L10n.T("world.roads.none")
                : L10n.F("world.roads.summary", JoinWithAnd(parts));
        }

        /// <summary>Compose Ctrl+G's terrain overview. <paramref name="packed"/> is six
        /// comma-separated sector labels in hex order (north, northeast, southeast, south,
        /// southwest, northwest), each a terrain class, two joined by '+', or "mixed",
        /// "unexplored", "edge" (of the map) or "offscreen" (the edge of the screen).
        /// Neighbouring sectors with the same label are said once, clockwise, starting
        /// from the run that holds north: verbosity is the point of this readout (user
        /// decision, dic 2026), so six sectors rarely cost six clauses.</summary>
        private static string ComposeTerrainSummary(string packed)
        {
            string[] labels = packed.Split(',');
            const int sectors = 6;
            if (labels.Length != sectors) return L10n.T("world.terrain.unavailable");

            bool allSame = true;
            for (int i = 1; i < sectors; i++)
                if (labels[i] != labels[0]) allSame = false;
            if (allSame) return L10n.F("world.terrain.all", TerrainWords(labels[0]));

            // Back up from north to the start of its run, so a run that wraps through
            // north (northwest to northeast) is read as one and read first.
            int start = 0;
            while (labels[(start + sectors - 1) % sectors] == labels[start])
                start = (start + sectors - 1) % sectors;

            var clauses = new List<string>();
            int covered = 0;
            while (covered < sectors)
            {
                int first = (start + covered) % sectors;
                int length = 1;
                while (covered + length < sectors
                    && labels[(first + length) % sectors] == labels[first])
                    length++;

                string from = L10n.T("world.tracks.direction." + first);
                string to = L10n.T("world.tracks.direction." + ((first + length - 1) % sectors));
                string where = length == 1 ? from
                    : length == 2 ? L10n.F("world.terrain.dirs.two", from, to)
                    : L10n.F("world.terrain.dirs.range", from, to);
                clauses.Add(Capitalize(L10n.F("world.terrain.part", where,
                    TerrainWords(labels[first]))));
                covered += length;
            }
            return string.Join(" ", clauses);
        }

        /// <summary>Page Up / Page Down on the map. <paramref name="valor"/> is the camera's
        /// zoom in tenths: 10 is the normal view, larger is farther out. Said with one
        /// decimal only when it has one ("Zoom 1", "Zoom 1.5"). <paramref name="detalle"/> is
        /// "near" or "far" when the key met that end of the range.</summary>
        private static string ComposeZoom(string valor, string detalle)
        {
            int tenths = int.TryParse(valor, out int t) ? t : 10;
            string level = (tenths / 10.0).ToString("0.#",
                System.Globalization.CultureInfo.InvariantCulture);
            return detalle is "near" or "far"
                ? L10n.F("world.zoom." + detalle, level)
                : L10n.F("world.zoom", level);
        }

        private static string TerrainWords(string label)
        {
            string[] pair = label.Split('+', 2);
            if (pair.Length == 2)
                return L10n.F("world.terrain.pair",
                    L10n.T("world.terrain.class." + pair[0]),
                    L10n.T("world.terrain.class." + pair[1]));
            return L10n.T("world.terrain.class." + label);
        }

        private static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];

        /// <summary>Compose the static-place explorer header. B starts on settlements;
        /// Page Up/Down cycle <paramref name="section"/> through locations and landmarks.
        /// The landmark category carries an extra note: its entries are travel targets,
        /// but unlike settlements and locations they cannot be entered.</summary>
        private static string ComposeSurveyPlacesScreen(string section, string countText)
        {
            string label = L10n.T("world.survey.section." + section);
            string spoken = L10n.F("world.survey.places.screen", label, countText);
            // Two categories say what they are for: the scenery one because its rows
            // cannot be entered, and the objective one because its rows are not a place
            // the player found but a place the map is pointing at.
            if (section == "landmarks")
                spoken += " " + L10n.T("world.survey.section.landmarks.note");
            else if (section == "objectives")
                spoken += " " + L10n.T("world.survey.section.objectives.note");
            return spoken;
        }

        /// <summary>Compose the visible-party explorer header opened with Shift+B.
        /// The empty case is announced directly by Squirrel and never opens a list.</summary>
        private static string ComposeSurveyPartiesScreen(string countText)
        {
            return L10n.F("world.survey.parties.screen", countText);
        }

        /// <summary>Compose one survey entry (phase 4.3). texto is the entity's already-
        /// localized game name; valor is the kind (ally/enemy/neutral party, settlement,
        /// location, landmark); detalle starts with the "dist|dir" pair shared with the
        /// tactical tile readout, then the region name and sector every place row carries.
        /// Only settlement rows fill the faction between them, and only they close the
        /// pack with how the place stands with the company. Landmarks get their own
        /// approach-only action hint because travelling to one does not attempt to enter
        /// it.</summary>
        /// <summary>One row of the radar sweep: what it is, where it lies measured from
        /// wherever the sonar is listening, and how far into the sweep it sits. The kind
        /// is spoken on every row because this list mixes all four categories in one
        /// pass, which is exactly what the B survey, split one category per screen,
        /// does not do. The ordinal goes last: it is orientation inside the list, and the
        /// player is reaching for the name and the bearing.</summary>
        private static string ComposeRadarItem(string name, string kind, string detail)
        {
            string[] p = detail.Split('|');
            string position = ComposePosition(
                p.Length > 0 ? p[0] : "0",
                p.Length > 1 ? p[1] : "-1");
            string ordinal = p.Length > 3
                ? L10n.F("world.radar.ordinal", p[2], p[3])
                : string.Empty;
            // Vanilla's word for how a settlement stands with the company, right after
            // its name: only settlement rows fill it.
            string relation = p.Length > 4 ? p[4] : "";

            string head = kind switch
            {
                "settlement" => relation.Length > 0
                    ? L10n.F("world.radar.item.settlement.relation", name, relation)
                    : L10n.F("world.radar.item.settlement", name),
                "location" => L10n.F("world.radar.item.location", name),
                "allied" => L10n.F("world.radar.item.allied", name),
                "hostile" => L10n.F("world.radar.item.hostile", name),
                "battle" => L10n.F("world.radar.item.battle", name),
                "company" => L10n.T("world.radar.item.company"),
                _ => name,
            };

            var parts = new List<string> { head + "." };
            if (position.Length > 0) parts.Add(position + ".");
            if (ordinal.Length > 0) parts.Add(ordinal);
            return string.Join(" ", parts);
        }

        private static string ComposeSurveyItem(string name, string kind, string detail)
        {
            string[] p = detail.Split('|');
            string dist = p.Length > 0 ? p[0] : "0";
            string dir = p.Length > 1 ? p[1] : "-1";
            // The owning faction drawn by its banner, which only settlements have, and
            // the position around the name of the generated region, which every place
            // reports unless its tile is still under fog.
            string faction = p.Length > 2 ? p[2] : "";
            string region = ComposeRegion(
                p.Length > 3 ? p[3] : "",
                p.Length > 4 ? p[4] : "");
            // Vanilla's own word for the standing, "Hostile" through "Allied". One word
            // and no figure: the row is walked, not studied, and V still has the faction
            // it belongs to and the number behind it.
            string relation = p.Length > 5 ? p[5] : "";

            // The places screen already announces its category, so repeating
            // "Settlement", "Location" or "Landmark" on every row only delays the
            // useful part: the name. Party rows still need their kind because Shift+B
            // mixes enemies, allies and neutral parties in a single list.
            string head = kind switch
            {
                "enemy" => L10n.F("world.survey.item.enemy", name),
                "ally" => L10n.F("world.survey.item.ally", name),
                "neutral" => L10n.F("world.survey.item.neutral", name),
                "settlement" => AppendRelation(faction.Length > 0
                    ? L10n.F("world.survey.item.settlement.owned.in_category", name, faction)
                    : name, relation),
                "landmark" => name,
                _ => name,
            };

            // A location on the player's own tile (a Battle Site where he stands, say)
            // has distance 0, for which ComposePosition is empty; call that out as
            // "at your position" instead of dropping the clause and reading no location.
            string position = ComposePosition(dist, dir);
            if (position.Length == 0 && dist == "0")
                position = L10n.T("world.survey.here");

            string action = kind switch
            {
                "enemy" => L10n.T("world.survey.action.enemy"),
                // A party the company will not fight: Enter walks to where it stands, and
                // Ctrl+Enter is vanilla's Ctrl-click attack. A neutral one cannot be
                // attacked at all (isAttackable is false), so it gets the walk alone.
                "ally" => L10n.T("world.survey.action.ally"),
                "neutral" => L10n.T("world.survey.action.neutral"),
                "settlement" or "location" => L10n.T("world.survey.action.place"),
                "landmark" => L10n.T("world.survey.action.landmark"),
                _ => string.Empty,
            };
            var parts = new List<string> { head + "." };
            if (region.Length > 0) parts.Add(region);
            if (position.Length > 0) parts.Add(position + ".");
            if (action.Length > 0) parts.Add(action);
            return string.Join(" ", parts);
        }

        /// <summary>The standing tacked onto a settlement row, after its name and the
        /// house whose banner flies over it. Its own helper so a translation can punctuate
        /// or reorder the pair instead of being handed a comma it cannot move.</summary>
        private static string AppendRelation(string head, string relation)
        {
            return relation.Length > 0
                ? L10n.F("world.survey.item.settlement.relation", head, relation)
                : head;
        }

        /// <summary>Compose the header of the nearby list: the place the whole list is
        /// measured from, how many settlements it found around it, and only then the keys.
        /// An anchor with no known neighbour still opens a list of one row, so the way out
        /// is the same key it always is.</summary>
        private static string ComposeNearScreen(string anchor, string countText)
        {
            if (!int.TryParse(countText, out int count)) count = 0;
            if (count == 0) return L10n.F("world.near.screen.empty", anchor);
            return count == 1
                ? L10n.F("world.near.screen.one", anchor)
                : L10n.F("world.near.screen", anchor, count);
        }

        /// <summary>Compose one neighbour. texto is the settlement's own name, valor the
        /// faction whose banner the map hangs on it, and detalle packs
        /// "compass|anchor|relation": the bearing measured FROM the anchor, which is the
        /// half of this window that stays true after the company marches somewhere else,
        /// and the same one-word standing the B rows carry.
        ///
        /// The row deliberately counts no distance of its own. The journey rides in the
        /// route field and is appended by AppendRouteHint like any other measured trip, so
        /// the figure the player hears is the length of the road actually walked — a
        /// straight-line count beside it would be a second, smaller number for the same
        /// pair of towns.</summary>
        private static string ComposeNearItem(string name, string faction, string detail)
        {
            string[] p = detail.Split('|');
            string dir = p.Length > 0 ? p[0] : "";
            string anchor = p.Length > 1 ? p[1] : "";
            string relation = p.Length > 2 ? p[2] : "";

            string head = AppendRelation(faction.Length > 0
                ? L10n.F("world.survey.item.settlement.owned.in_category", name, faction)
                : name, relation);

            var parts = new List<string> { head + "." };
            if (dir.Length > 0 && anchor.Length > 0)
                parts.Add(L10n.F("world.near.bearing",
                    L10n.T("world.regions.compass." + dir), anchor));
            return string.Join(" ", parts);
        }

        /// <summary>Compose the region list header. section is "land" or "sea", the two
        /// categories the page keys cycle. Ocean regions are named regions like any other
        /// but hold no settlement and no location, so they get a category of their own
        /// instead of padding the one the player is usually in.</summary>
        private static string ComposeRegionsScreen(string section, string detail)
        {
            string[] p = detail.Split('|');
            string countText = p.Length > 0 ? p[0] : "0";
            string quadrant = p.Length > 1 ? p[1] : "";
            bool empty = int.TryParse(countText, out int count) && count == 0;

            string label = L10n.T("world.regions.section." + section);
            var parts = new List<string>
            {
                empty
                    ? L10n.F("world.regions.none", label)
                    : L10n.F("world.regions.screen", label, countText),
            };

            // Which end of the map the company is on: the region names are local by nature
            // and never answer it, and it is the first thing a sighted player takes from a
            // camera sitting against an edge of the world. It goes BEFORE the controls,
            // where a fact belongs — a header that buries what the player opened the list
            // for behind a sentence of keystrokes makes him wait through the keystrokes
            // every single time.
            if (quadrant.Length > 0)
                parts.Add(quadrant == "center"
                    ? L10n.T("world.regions.world.center")
                    : L10n.F("world.regions.world",
                        L10n.T("world.regions.compass." + quadrant)));

            parts.Add(L10n.T(empty
                ? "world.regions.controls.empty" : "world.regions.controls"));
            return string.Join(" ", parts);
        }

        /// <summary>Compose one region row. name is the generated region name, terrain its
        /// type, and detail packs
        /// "here|dist|dir|sector|settlements|locations|percent|frontier".
        /// The clauses are read in the order the player needs them: which area, how far
        /// off it starts, what is known to be in it, and how much of it is still dark.
        /// Distance is measured to the nearest tile of the region the company has actually
        /// seen, not to the printed centre: the centre of a large area can be twenty tiles
        /// off while its edge is under the company's feet.</summary>
        private static string ComposeRegionsItem(string name, string terrain, string detail)
        {
            string[] p = detail.Split('|');
            string Part(int i) => i < p.Length ? p[i] : "";

            var parts = new List<string> { name + "." };

            if (Part(0) == "1")
            {
                // The region the company stands in says where inside it, so this row is
                // everything plain Z would have answered.
                string sector = Part(3);
                parts.Add(sector.Length > 0
                    ? L10n.F("world.regions.here.sector",
                        L10n.T("world.regions.sector." + sector))
                    : L10n.T("world.regions.here"));
            }
            else
            {
                string position = ComposePosition(Part(1), Part(2));
                if (position.Length > 0) parts.Add(position + ".");
            }

            parts.Add(ComposeRegionsPlaces(Part(4), Part(5)));
            string explored = ComposeRegionsExplored(Part(6), Part(7));
            if (explored.Length > 0) parts.Add(explored);
            return string.Join(" ", parts);
        }

        /// <summary>Word what a region is known to hold. Both counts are of places already
        /// discovered — the same set B would list — so ground crossed without finding
        /// anything says so rather than reporting two zeroes.</summary>
        private static string ComposeRegionsPlaces(string settlementsText, string locationsText)
        {
            int.TryParse(settlementsText, out int settlements);
            int.TryParse(locationsText, out int locations);

            var found = new List<string>();
            if (settlements > 0)
                found.Add(settlements == 1
                    ? L10n.T("world.regions.settlements.one")
                    : L10n.F("world.regions.settlements", settlements));
            if (locations > 0)
                found.Add(locations == 1
                    ? L10n.T("world.regions.locations.one")
                    : L10n.F("world.regions.locations", locations));

            return found.Count == 0
                ? L10n.T("world.regions.places.none")
                : L10n.F("world.regions.places", JoinWithAnd(found));
        }

        /// <summary>Word how much of a region has been walked and where the rest of it
        /// lies. The bearing points at the centre of mass of the tiles still under fog
        /// rather than at the nearest of them, so a single unlit hole inside explored
        /// ground cannot send the company back the way it came.</summary>
        private static string ComposeRegionsExplored(string percentText, string frontier)
        {
            if (!int.TryParse(percentText, out int percent)) return "";
            if (percent >= 100) return L10n.T("world.regions.explored.all");
            if (frontier.Length == 0) return L10n.F("world.regions.explored", percent);
            return L10n.F("world.regions.explored.frontier", percent,
                L10n.T("world.regions.compass." + frontier));
        }

        /// <summary>Compose the header of one region's places. The terrain type names the
        /// character of the ground the whole area is made of — what crossing it will cost
        /// — and is said here rather than on every row of the list above, where it would
        /// sit between the name and the facts the player is waiting for.</summary>
        private static string ComposeRegionsDetailScreen(string name, string terrain,
            string countText)
        {
            string places = int.TryParse(countText, out int count) && count == 1
                ? L10n.T("world.regions.detail.places.one")
                : L10n.F("world.regions.detail.places", countText);
            return L10n.F("world.regions.detail.screen", name,
                L10n.T("world.terrain." + terrain), places);
        }

        /// <summary>Compose one place inside a region. Unlike a B category this sub-list
        /// mixes settlements and locations, so every row names its kind again; the wording
        /// and the Enter hint are B's own, so the two windows speak the same language.
        /// detail packs "dist|dir|faction", the faction being the banner the map hangs
        /// beside a settlement and which only settlements carry.</summary>
        private static string ComposeRegionsDetailItem(string name, string kind, string detail)
        {
            string[] p = detail.Split('|');
            string dist = p.Length > 0 ? p[0] : "0";
            string faction = p.Length > 2 ? p[2] : "";

            string head = kind == "settlement" && faction.Length > 0
                ? L10n.F("world.survey.item.settlement.owned", name, faction)
                : ComposeCursorPlace(name, kind);

            string position = ComposePosition(dist, p.Length > 1 ? p[1] : "-1");
            if (position.Length == 0 && dist == "0")
                position = L10n.T("world.survey.here");

            var parts = new List<string> { head + "." };
            if (position.Length > 0) parts.Add(position + ".");
            parts.Add(L10n.T("world.survey.action.place"));
            return string.Join(" ", parts);
        }

        /// <summary>Compose what the day's settlement cost the company: how many men
        /// went hungry and how many went unpaid, packed as "hungry|unpaid". Only the
        /// non-zero halves are spoken; the message is not sent at all when both are.
        /// </summary>
        private static string ComposeUpkeepResult(string packed)
        {
            string[] p = packed.Split('|');
            var parts = new List<string>();

            if (p.Length > 0 && int.TryParse(p[0], out int hungry) && hungry > 0)
                parts.Add(hungry == 1
                    ? L10n.T("world.upkeep.hungry.one")
                    : L10n.F("world.upkeep.hungry", hungry));

            if (p.Length > 1 && int.TryParse(p[1], out int unpaid) && unpaid > 0)
                parts.Add(unpaid == 1
                    ? L10n.T("world.upkeep.unpaid.one")
                    : L10n.F("world.upkeep.unpaid", unpaid));

            return string.Join(" ", parts);
        }

        /// <summary>Compose the warning for the day ahead. food is the days of rations
        /// left, empty when there is nothing to warn about (or no upkeep at all); wages
        /// packs "needed|purse" and is empty when tomorrow's payroll is covered.</summary>
        private static string ComposeUpkeepWarning(string food, string wages)
        {
            var parts = new List<string>();

            if (food.Length > 0 && int.TryParse(food, out int days))
                parts.Add(days <= 0
                    ? L10n.T("world.upkeep.food.none")
                    : (days == 1 ? L10n.T("world.upkeep.food.one")
                                 : L10n.F("world.upkeep.food", days)));

            if (wages.Length > 0)
            {
                string[] w = wages.Split('|');
                parts.Add(L10n.F("world.upkeep.wages", w.Length > 0 ? w[0] : "0",
                    w.Length > 1 ? w[1] : "0"));
            }

            return string.Join(" ", parts);
        }

        /// <summary>Compose a threat proximity alert: a hostile party already in sight
        /// that has crossed a proximity band inwards. valor says which kind of crossing it
        /// was — "contact" for the innermost band, "closing" for the rest — rather than a
        /// band number, so moving the thresholds never reaches this side. Only the
        /// innermost changes the wording: the distance is spoken anyway, and the band's
        /// job is the tone, not a gradation the player could act on differently.</summary>
        private static string ComposeThreatClosing(string name, string band, string detail)
        {
            string[] p = detail.Split('|');
            string head = band == "contact"
                ? L10n.F("world.threat.contact", name)
                : L10n.F("world.threat.closing", name);

            string position = ComposePosition(p.Length > 0 ? p[0] : "0",
                p.Length > 1 ? p[1] : "-1");
            return position.Length > 0 ? head + " " + position + "." : head;
        }

        /// <summary>Compose a battle between two AI parties out on the map: two parties
        /// that met away from the company and are now fighting it out, which vanilla
        /// shows only as a clashing-swords animation over the spot. texto is the
        /// aggressor and valor the party it fell upon — the Squirrel side always passes
        /// them in that order. detalle packs "dist|dir|relation"; relation names which
        /// side, if either, is allied with the company, the case that can cost the player
        /// an escort or a contract, and is empty when the fight is none of his
        /// business.</summary>
        private static string ComposeBattleStarted(string attacker, string defender,
            string detail)
        {
            string[] p = detail.Split('|');
            string relation = p.Length > 2 ? p[2] : "";
            string head = relation switch
            {
                "attacker" => L10n.F("world.battle.ally.attacking", attacker, defender),
                "defender" => L10n.F("world.battle.ally.attacked", attacker, defender),
                _ => L10n.F("world.battle.started", attacker, defender),
            };

            // Full stop between the battle and where it is, as in the discovery ping: the
            // position is itself a comma phrase ("3 tiles, 10 o'clock") and running the
            // two together gives one long line a screen reader reads flat.
            string position = ComposePosition(p.Length > 0 ? p[0] : "0",
                p.Length > 1 ? p[1] : "-1");
            return position.Length > 0 ? head + ". " + position + "." : head + ".";
        }

        /// <summary>Compose an ambient discovery ping: a settlement, location, landmark
        /// or enemy party newly entering the player's sight while travelling, queued so
        /// it never cuts off another announcement. texto is the entity's already-
        /// localized name; valor is its kind; detalle is the shared "dist|dir" pair.
        /// Unlike <see cref="ComposeSurveyItem"/> this carries no action hint — it is a
        /// passing cue, not a row in an interactive list.</summary>
        private static string ComposeDiscoverySighting(string name, string kind, string detail)
        {
            string[] p = detail.Split('|');
            string dist = p.Length > 0 ? p[0] : "0";
            string dir = p.Length > 1 ? p[1] : "-1";

            string head = kind switch
            {
                "enemy" => L10n.F("world.discovery.enemy", name),
                "settlement" => L10n.F("world.discovery.settlement", name),
                "landmark" => L10n.F("world.discovery.landmark", name),
                _ => L10n.F("world.discovery.location", name),
            };

            string position = ComposePosition(dist, dir);
            if (position.Length == 0 && dist == "0")
                position = L10n.T("world.survey.here");

            // Full stop between the sighting and where it is, not a space: the position
            // is itself a comma phrase ("3 tiles, 10 o'clock"), so running the two
            // together gave one long unpunctuated line that a screen reader reads flat.
            return position.Length > 0 ? head + ". " + position + "." : head + ".";
        }

        /// <summary>Compose the short count used when several sightings land in the same
        /// scan (fast travel, arriving near a cluster) — read as one queued line instead
        /// of a full row per sighting; the detail is one B/Shift+B press away. detalle
        /// packs "places|enemies", places covering settlements, locations and
        /// landmarks together since none of them carries a hostility distinction.</summary>
        private static string ComposeDiscoverySummary(string detail)
        {
            string[] p = detail.Split('|');
            int.TryParse(p.Length > 0 ? p[0] : "0", out int places);
            int.TryParse(p.Length > 1 ? p[1] : "0", out int enemies);

            var parts = new List<string>();
            if (places > 0)
                parts.Add(places == 1
                    ? L10n.T("world.discovery.summary.places.one")
                    : L10n.F("world.discovery.summary.places", places));
            if (enemies > 0)
                parts.Add(enemies == 1
                    ? L10n.T("world.discovery.summary.enemies.one")
                    : L10n.F("world.discovery.summary.enemies", enemies));

            return L10n.F("world.discovery.summary", JoinWithAnd(parts));
        }

        /// <summary>Compose one row of the world-map obituary (phase 5.2).
        /// <paramref name="detail"/> packs "days|battles|kills|demise"; the name
        /// and demise are game-owned rendered text, while all labels and singular
        /// handling remain in <see cref="L10n"/>.</summary>
        private static string ComposeObituaryEntry(string name, string detail)
        {
            string[] p = detail.Split('|');
            int At(int i) => i < p.Length && int.TryParse(p[i], out int n) ? n : 0;
            int days = At(0), battles = At(1), kills = At(2);
            string demise = p.Length > 3
                ? string.Join("|", p, 3, p.Length - 3)
                : "";

            string daysText = days == 1
                ? L10n.T("world.obituary.days.one")
                : L10n.F("world.obituary.days", days);
            string battlesText = battles == 1
                ? L10n.T("world.obituary.battles.one")
                : L10n.F("world.obituary.battles", battles);
            string killsText = kills == 1
                ? L10n.T("world.obituary.kills.one")
                : L10n.F("world.obituary.kills", kills);
            string demiseText = L10n.F("world.obituary.demise", demise);

            return L10n.F("world.obituary.entry",
                name, daysText, battlesText, killsText, demiseText);
        }

        /// <summary>Header of one section of the Factions &amp; Relations screen.
        /// <paramref name="kind"/> is houses, settlements, citystates or others;
        /// <paramref name="detail"/> packs "count|position|sections". The first
        /// section opens the screen, so only its header names it and the keys.</summary>
        private static string ComposeRelationsSection(string kind, string detail)
        {
            string[] p = detail.Split('|');
            int At(int i) => i < p.Length && int.TryParse(p[i], out int n) ? n : 0;
            int count = At(0), position = At(1), total = At(2);

            string countText = count == 1
                ? L10n.T("world.relations.section." + kind + ".one")
                : L10n.F("world.relations.section." + kind, count);
            string positionText = L10n.F("world.relations.section.position", position, total);
            return position == 1
                ? L10n.F("world.relations.screen", countText, positionText)
                : L10n.F("world.relations.section", countText, positionText);
        }

        /// <summary>One noble house: relation word, its 0-100 figure, and what it
        /// rules. <paramref name="detail"/> packs "figure|strongholds|towns".</summary>
        private static string ComposeRelationsHouse(string name, string relation, string detail)
        {
            string[] p = detail.Split('|');
            string figure = p.Length > 0 ? p[0] : "";
            int At(int i) => i < p.Length && int.TryParse(p[i], out int n) ? n : 0;
            int strongholds = At(1), towns = At(2);

            string? strongholdText = strongholds == 0 ? null : strongholds == 1
                ? L10n.T("world.relations.holding.strongholds.one")
                : L10n.F("world.relations.holding.strongholds", strongholds);
            string? townText = towns == 0 ? null : towns == 1
                ? L10n.T("world.relations.holding.towns.one")
                : L10n.F("world.relations.holding.towns", towns);
            string? holding = strongholdText != null && townText != null
                ? L10n.F("world.relations.holding.both", strongholdText, townText)
                : strongholdText ?? townText;

            return holding == null
                ? L10n.F("world.relations.house.none", name, relation, figure)
                : L10n.F("world.relations.house", name, relation, figure, holding);
        }

        /// <summary>One village or town: its name, the house that rules it, and its
        /// people's relation. <paramref name="detail"/> packs "figure|house"; a town
        /// with no ruler leaves the house empty.</summary>
        private static string ComposeRelationsSettlement(string name, string relation, string detail)
        {
            int bar = detail.IndexOf('|');
            string figure = bar < 0 ? detail : detail.Substring(0, bar);
            string house = bar < 0 ? "" : detail.Substring(bar + 1);
            return house.Length > 0
                ? L10n.F("world.relations.settlement", name, relation, figure, house)
                : L10n.F("world.relations.settlement.unruled", name, relation, figure);
        }

        /// <summary>One portrait of a faction, as its hover tooltip reads: the name,
        /// each place the character is lord of, then any titles. Both lists arrive
        /// one entry per line.</summary>
        private static string ComposeRelationsMember(string name, string holds, string titles)
        {
            var extra = new List<string>();
            foreach (string place in holds.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                extra.Add(L10n.F("world.relations.detail.lord_of", place.Trim()));
            foreach (string title in titles.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                extra.Add(title.Trim());
            return extra.Count == 0
                ? L10n.F("world.relations.detail.member", name)
                : L10n.F("world.relations.detail.member.more", name, string.Join(", ", extra));
        }

        /// <summary>Compose one occupied seat on the P/Retinue main screen.
        /// <paramref name="detail"/> packs "description TAB newline-separated
        /// effects". Names and prose belong to the game; seat/action framing
        /// and labels remain localizable here.</summary>
        private static string ComposeRetinueSlot(string name, string seat, string detail)
        {
            string[] p = detail.Split('\t');
            string description = p.Length > 0 ? p[0] : "";
            string effects = p.Length > 1 ? JoinNames(p[1]) : "";

            var parts = new List<string>
            {
                L10n.F("world.retinue.slot.follower.base", name, seat)
            };
            if (description.Length > 0)
                parts.Add(L10n.F("world.retinue.slot.description", description));
            if (effects.Length > 0)
                parts.Add(L10n.F("world.retinue.slot.effects", effects));
            return string.Join(" ", parts);
        }

        /// <summary>Compose one candidate from the P/Retinue hire list. Detail
        /// packs "status TAB description TAB effects TAB requirements"; effects
        /// are newline-separated game strings and each requirement starts with
        /// 1 (met) or 0 (unmet). The compact wire format keeps every added label
        /// in <see cref="L10n"/>.</summary>
        private static string ComposeRetinueFollower(string name, string cost, string detail)
        {
            string[] p = detail.Split('\t');
            string status = p.Length > 0 ? p[0] : "locked";
            string description = p.Length > 1 ? p[1] : "";
            string effects = p.Length > 2 ? JoinNames(p[2]) : "";
            string requirements = p.Length > 3 ? p[3] : "";

            string statusKey = status switch
            {
                "available" => "world.retinue.hire.follower.available",
                "unaffordable" => "world.retinue.hire.follower.unaffordable",
                _ => "world.retinue.hire.follower.locked",
            };
            var parts = new List<string> { L10n.F(statusKey, name, cost) };
            if (description.Length > 0)
                parts.Add(L10n.F("world.retinue.hire.description", description));
            if (effects.Length > 0)
                parts.Add(L10n.F("world.retinue.hire.effects", effects));

            var requirementParts = new List<string>();
            foreach (string line in requirements.Split('\n'))
            {
                if (line.Length < 2) continue;
                string key = line[0] == '1'
                    ? "world.retinue.hire.requirement.met"
                    : "world.retinue.hire.requirement.unmet";
                requirementParts.Add(L10n.F(key, line.Substring(1)));
            }
            if (requirementParts.Count > 0)
                parts.Add(L10n.F("world.retinue.hire.requirements",
                    string.Join(", ", requirementParts)));

            return string.Join(" ", parts);
        }

        /// <summary>Compose the turn-order readout (phase 3.4): the Tab key. The
        /// text is newline-separated entries, each a one-char tag (s self, a ally,
        /// e enemy) followed by the already-localized name, and for an enemy a tab
        /// plus its main-hand weapon — the same "name with weapon" wording the tile
        /// cursor and the Z inspection use, so one enemy sounds the same whichever
        /// key found him. An unarmed enemy keeps his bare name, and a line without
        /// the weapon field stays readable while game and companion restart.</summary>
        private static string ComposeTurnOrder(string text)
        {
            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string tag = line.Substring(0, 1);
                string name = line.Substring(1);
                string weapon = "";
                int tab = name.IndexOf('\t');
                if (tab >= 0)
                {
                    weapon = name.Substring(tab + 1);
                    name = name.Substring(0, tab);
                }
                entries.Add(tag switch
                {
                    "s" => L10n.F("combat.turnorder.self", name),
                    "a" => L10n.F("combat.turnorder.ally", name),
                    _ => L10n.F("combat.turnorder.enemy", EnemyWithWeapon(name, weapon)),
                });
            }

            return L10n.F("combat.turnorder", string.Join(", ", entries));
        }

        /// <summary>Compose the visible-enemies readout (phase 3.4): the B key. The
        /// text is newline-separated "distance TAB name TAB weapon" entries,
        /// nearest first; valor is the count. The old space-separated shape remains
        /// readable during development while the game and companion restart.</summary>
        private static string ComposeEnemies(string text, string countText)
        {
            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string dist;
                string name;
                string weapon = "";
                string[] fields = line.Split('\t');
                if (fields.Length >= 2)
                {
                    dist = fields[0];
                    name = fields[1];
                    if (fields.Length > 2) weapon = fields[2];
                }
                else
                {
                    int sp = line.IndexOf(' ');
                    if (sp <= 0) continue;
                    dist = line.Substring(0, sp);
                    name = line.Substring(sp + 1);
                }
                name = EnemyWithWeapon(name, weapon);
                entries.Add(dist == "1"
                    ? L10n.F("combat.enemies.entry.one", name)
                    : L10n.F("combat.enemies.entry", name, dist));
            }

            string list = string.Join(", ", entries);
            return countText == "1"
                ? L10n.F("combat.enemies.one", list)
                : L10n.F("combat.enemies", countText, list);
        }

        /// <summary>Compose the "enemies around this tile" readout (Shift+B). The
        /// Squirrel side counts the hostiles hex-adjacent to the cursor tile, so the
        /// player can tell before moving there whether the tile is ringed by foes
        /// (adjacency means a free hit when he later steps off). text is newline-
        /// separated "name\tweapon\tdirection" rows, where direction is the same
        /// 0-5 hex bearing used by the tactical cursor; valor is the count.</summary>
        private static string ComposeEngaged(string text, string countText)
        {
            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string[] fields = line.Split('\t');
                string name = fields[0];
                string weapon = fields.Length > 2 ? fields[1] : "";
                int directionIndex = fields.Length > 2 ? 2 : 1;
                name = EnemyWithWeapon(name, weapon);
                if (fields.Length > directionIndex
                    && int.TryParse(fields[directionIndex], out int dir)
                    && dir >= 0
                    && dir < ClockHours.Length)
                {
                    entries.Add(L10n.F("combat.engaged.entry", name, ClockHours[dir]));
                }
                else
                {
                    // Keep old messages readable if the mod and companion are
                    // momentarily on different versions during development.
                    entries.Add(name);
                }
            }

            string list = string.Join(", ", entries);
            return countText == "1"
                ? L10n.F("combat.engaged.one", list)
                : L10n.F("combat.engaged", countText, list);
        }

        /// <summary>Compose the Ctrl+B readout: the brothers and allied troops
        /// hex-adjacent to the cursor tile, the counterpart of Shift+B. text is
        /// newline-separated "name\tweapon\tdirection" rows; valor is the count.</summary>
        private static string ComposeNeighbours(string text, string countText)
        {
            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string[] fields = line.Split('\t');
                string name = EnemyWithWeapon(fields[0], fields.Length > 1 ? fields[1] : "");

                if (fields.Length > 2
                    && int.TryParse(fields[2], out int dir)
                    && dir >= 0
                    && dir < ClockHours.Length)
                {
                    entries.Add(L10n.F("combat.engaged.entry", name, ClockHours[dir]));
                }
                else entries.Add(name);
            }

            if (entries.Count == 0) return L10n.T("combat.neighbours.none");

            string list = string.Join(", ", entries);
            return countText == "1"
                ? L10n.F("combat.neighbours.one", list)
                : L10n.F("combat.neighbours", countText, list);
        }

        /// <summary>Compose the active man's skills readout (Shift+S): the numbered
        /// action bar. text is newline-separated "slot\tname\tap\tfatigue\tusable"
        /// lines in hotkey order; valor is the count. A skill that cannot be used this
        /// instant (usable == "0") is flagged so the player knows what is greyed out.
        /// </summary>
        private static string ComposeSkills(string text, string countText)
        {
            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string[] f = line.Split('\t');
                if (f.Length < 4) continue;

                string entry = L10n.F("combat.skills.entry", f[0], f[1], f[2], f[3]);
                if (f.Length > 4 && f[4] == "0") entry += " " + L10n.T("combat.skills.unavailable");
                entries.Add(entry);
            }

            string list = string.Join(". ", entries);
            return countText == "1"
                ? L10n.F("combat.skills.one", list)
                : L10n.F("combat.skills", countText, list);
        }

        /// <summary>Compose the on-demand unit inspection (the v key): the same facts
        /// the mouse tooltip shows for any unit on the field, respecting fog of war.
        /// valor is "sight" (discovered but out of sight, name only) or "ok" (full).
        /// For the full case detail packs "kind|level|timing|hp|hpMax|armHead|
        /// armHeadMax|armBody|armBodyMax|equipment|morale|effects". Equipment and
        /// effects are newline-separated lists of game-owned names (possibly empty).
        /// The corpse name is a separate JSON field because character names are
        /// player-editable and may contain the packed detail delimiter.</summary>
        private static string ComposeInspect(
            string name, string valor, string detail, string corpseName, string weapon)
        {
            if (valor == "sight")
                return L10n.F("combat.inspect.sight", name);

            string[] p = detail.Split('|');
            string At(int i) => i < p.Length ? p[i] : "";

            string kind = At(0);
            string header = kind switch
            {
                "self" => L10n.F("combat.inspect.header.self", name, At(1)),
                "ally" => L10n.F("combat.inspect.header.ally", name, At(1)),
                _ => L10n.F("combat.inspect.header.enemy",
                    EnemyWithWeapon(name, weapon), At(1)),
            };

            string morale = L10n.T("combat.morale." + At(10));
            string body = L10n.F("combat.inspect.body",
                At(3), At(4), At(5), At(6), At(7), At(8), morale);
            string equipment = JoinNames(At(9));
            string equipmentText = equipment.Length > 0
                ? L10n.F("combat.sheet.equipment", equipment)
                : L10n.T("combat.sheet.equipment.none");

            string timing = At(2) switch
            {
                "now" => L10n.T("combat.inspect.timing.now"),
                "done" => L10n.T("combat.inspect.timing.done"),
                "1" => L10n.T("combat.inspect.timing.turns.one"),
                "none" => "",
                "" => "",
                string t => L10n.F("combat.inspect.timing.turns", t),
            };

            string result = header + " " + body + " " + equipmentText;
            if (timing.Length > 0) result += " " + timing;

            string effects = JoinNames(At(11));
            if (effects.Length > 0) result += " " + L10n.F("combat.inspect.effects", effects);
            if (corpseName.Length > 0)
                result += " " + L10n.F("combat.inspect.corpse", corpseName);

            return result;
        }

        /// <summary>Shift+D uses the same four values and arithmetic as the visible
        /// character sheet. The mod packs armor damage, head-hit chance and vision
        /// in detail; an empty damage minimum means the unit is unarmed.</summary>
        private static string ComposeInspectStats(string damageMin, string damageMax,
            string detail)
        {
            string[] p = detail.Split('|');
            string armorDamage = p.Length > 0 ? p[0] : "0";
            string headHit = p.Length > 1 ? p[1] : "0";
            string vision = p.Length > 2 ? p[2] : "0";

            string damage = damageMin.Length > 0 && damageMax.Length > 0
                ? L10n.F("combat.sheet.damage", "", damageMin, damageMax)
                : L10n.T("combat.sheet.damage.none");
            return damage + " "
                + L10n.F("combat.sheet.armordamage", "", armorDamage) + " "
                + L10n.F("combat.sheet.headhit", "", headHit) + " "
                + L10n.F("combat.sheet.vision", "", vision);
        }

        // Preserve empty slots, even when the first and last slots are empty.
        private static string ComposeInspectBags(string names, string second, string count)
        {
            if (count == "0") return L10n.T("combat.inspect.bags.none");
            string[] slots = count.Length == 0 ? new[] { names, second } : names.Split('\n');
            string empty = L10n.T("world.character.item.empty");
            for (int i = 0; i < slots.Length; i++)
                slots[i] = L10n.F("combat.inspect.bag", i + 1, slots[i].Length > 0 ? slots[i] : empty);
            return string.Join(" ", slots);
        }

        /// <summary>Shift+W reads body then head armor. Item names come from the
        /// worn slots, while current/max values come from the actor so damage and
        /// non-item natural armor remain accurate.</summary>
        private static string ComposeInspectArmor(string bodyName, string headName,
            string detail)
        {
            string[] p = detail.Split('|');
            string bodyCurrent = p.Length > 0 ? p[0] : "0";
            string bodyMax = p.Length > 1 ? p[1] : "0";
            string headCurrent = p.Length > 2 ? p[2] : "0";
            string headMax = p.Length > 3 ? p[3] : "0";

            string ArmorName(string name, string maximum)
            {
                if (name.Length > 0) return name;
                return maximum != "0"
                    ? L10n.T("combat.inspect.armor.natural")
                    : L10n.T("combat.inspect.armor.none");
            }

            return L10n.F("combat.inspect.armor.body",
                    ArmorName(bodyName, bodyMax), bodyCurrent, bodyMax)
                + " " + L10n.F("combat.inspect.armor.head",
                    ArmorName(headName, headMax), headCurrent, headMax);
        }

        /// <summary>Shift+T reads the native turn-timing state and current fatigue
        /// for the combatant under the cursor. Timing uses the same phrases as V.</summary>
        private static string ComposeInspectTurn(string name, string timing,
            string detail, string weapon)
        {
            string timingText = timing switch
            {
                "now" => L10n.T("combat.inspect.timing.now"),
                "done" => L10n.T("combat.inspect.timing.done"),
                "1" => L10n.T("combat.inspect.timing.turns.one"),
                "none" or "" => L10n.T("combat.inspect.timing.unavailable"),
                _ => L10n.F("combat.inspect.timing.turns", timing),
            };

            string[] p = detail.Split('|');
            string current = p.Length > 0 ? p[0] : "0";
            string maximum = p.Length > 1 ? p[1] : "0";
            string fatigue = L10n.F("combat.inspect.turn.fatigue", current, maximum);
            return L10n.F("combat.inspect.turn",
                EnemyWithWeapon(name, weapon), timingText, fatigue);
        }

        /// <summary>Compose the character sheet's active-skills entry. text is
        /// newline-separated "name\tap\tfatigue" lines; count is in valor. Unlike the
        /// Shift+S readout there is no slot number or usability flag — this is any
        /// brother's ability list, not the active man's live action bar.</summary>
        private static string ComposeSheetSkills(string text, string countText)
        {
            if (countText == "0" || text.Length == 0)
                return L10n.T("combat.sheet.skills.none");

            var entries = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length == 0) continue;
                string[] f = line.Split('\t');
                if (f.Length < 3) continue;
                entries.Add(L10n.F("combat.sheet.skills.entry", f[0], f[1], f[2]));
            }

            return L10n.F("combat.sheet.skills", string.Join(", ", entries));
        }

        /// <summary>Compose one list entry of the character sheet (injuries, traits,
        /// perks, equipment). text is a newline-separated list of already-localized
        /// names; count is in <paramref name="countText"/>. An empty list reads as
        /// the category's "none" phrase.</summary>
        private static string ComposeSheetList(string cat, string text, string countText)
        {
            if (countText == "0" || text.Length == 0)
                return L10n.T(cat + ".none");
            return L10n.F(cat, JoinNames(text));
        }

        /// <summary>Join a newline-separated list of already-localized game names
        /// into a comma-separated phrase, skipping blanks.</summary>
        private static string JoinNames(string text)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (string line in text.Split('\n'))
            {
                if (line.Length != 0) names.Add(line);
            }

            return string.Join(", ", names);
        }

        /// <summary>Compose one survivor row in the navigable post-combat result
        /// list. detail packs "xp|leveled|wounded|damageDealt|damageReceived|injuries",
        /// with the flags as 1 or 0 and the game's injury names separated by ';'.</summary>
        private static string ComposeResultStat(string name, string kills, string detail)
        {
            string[] p = detail.Split('|');
            string xp = p.Length > 0 ? p[0] : "0";
            string dealt = p.Length > 3 ? p[3] : "0";
            string received = p.Length > 4 ? p[4] : "0";
            string entry = L10n.F("combat.result.stats.entry", name, kills, xp, dealt, received);
            if (p.Length > 1 && p[1] == "1") entry += ", " + L10n.T("combat.result.stats.leveled");
            if (p.Length > 2 && p[2] == "1") entry += ", " + L10n.T("combat.result.stats.wounded");
            if (p.Length > 5 && p[5].Length > 0)
            {
                string injuries = string.Join(", ",
                    p[5].Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                if (injuries.Length > 0)
                    entry += ", " + L10n.F("combat.result.stats.injuries", injuries);
            }
            return entry + ".";
        }

        /// <summary>Compose one fallen brother's row with the statistics the panel
        /// still shows for him. detail packs "xp|damageDealt|damageReceived".</summary>
        private static string ComposeResultCasualty(string name, string kills, string detail)
        {
            string[] p = detail.Split('|');
            return L10n.F("combat.result.casualty", name,
                kills.Length > 0 ? kills : "0",
                p.Length > 0 && p[0].Length > 0 ? p[0] : "0",
                p.Length > 1 ? p[1] : "0",
                p.Length > 2 ? p[2] : "0");
        }

        /// <summary>Compose one loot row on the post-combat screen. detail packs
        /// "index|total|condition|conditionMax|value|amount"; condition is empty for
        /// items that do not degrade, so durability is only spoken when it exists.
        /// The category text comes from the game itself and is spoken verbatim.</summary>
        private static string ComposeResultLootItem(string name, string category, string detail, bool stash = false)
        {
            string[] p = detail.Split('|');
            string index = p.Length > 0 ? p[0] : "1";
            string total = p.Length > 1 ? p[1] : "1";
            string condition = p.Length > 2 ? p[2] : "";
            string conditionMax = p.Length > 3 ? p[3] : "";
            string value = p.Length > 4 ? p[4] : "";
            string amount = p.Length > 5 ? p[5] : "";

            string result = L10n.F("combat.result.loot.item",
                WithItemAmount(name, amount), category);
            if (condition.Length > 0 && conditionMax.Length > 0)
                result += " " + L10n.F("combat.result.loot.item.condition", condition, conditionMax);
            if (value.Length > 0 && value != "0")
                result += " " + L10n.F("combat.result.loot.item.value", value);
            result += " " + L10n.F("combat.result.loot.item.position", index, total);
            return result + " " + L10n.T(stash ? "combat.result.stash.return" : "combat.result.loot.item.take");
        }
    }
}
