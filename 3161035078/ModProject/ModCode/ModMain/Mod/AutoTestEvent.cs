using EGameTypeData;
using MOD_nE7UL2.Const;
using ModLib.Attributes;
using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// In-game test runner of Taoist: the runner of ModLib (ModLib.AutoTest.AutoTestRunner, driven by
    /// GuiGuBaHuang-ModLib/scripts/game/run-autotest.ps1) with what is specific to Taoist. Loaded only when
    /// &lt;mod cache&gt;\autotest\request.json exists (never for normal players). The scenarios: AutoTest/Scenarios
    /// (IScenarioDefinition classes of this assembly).
    /// </summary>
    [Cache(ModConst.AUTOTEST_EVENT, CacheType = CacheAttribute.CType.Global, WorkOn = CacheAttribute.WType.All)]
    public class AutoTestEvent : AutoTestRunner
    {
        /// <summary>Taoist version in results.json.</summary>
        protected override string ModVersion => ModConst.TAOIST_VERSION;

        /// <summary>The storylines do not open their dramas by themselves during a run (the scenarios open them).</summary>
        protected override void OnRequestLoaded(AutoTestRequest request)
        {
            _testRun = true;
            Story.StoryEvent.NoAutoOpen = true;
            // the tests of the other features read the NPC info: full view (TG-95 turns it off for its own steps)
            NpcConcealEvent.TestFullView = true;
            // the hidden NPC info is off by default: on for the run (SMLocalConfigsEvent, when the save loads)
            SMLocalConfigsEvent.TestNpcConcealOn = true;
            // no backfire in the autotests (a random one wounded the player, its NPC stalked him into the battles of the next
            // scenarios): TG-77 sets the rolls itself and puts these back
            NpcConcealEvent.TestBackfireRoll = NpcConcealEvent.NO_BACKFIRE_ROLL;
            NpcConcealEvent.TestReactionRoll = NpcConcealEvent.NO_BACKFIRE_ROLL;
        }

        private static bool _testRun;

        /// <summary>
        /// The Eye of Providence window (GodEye) the game opens by itself after the map drama of a sect war the run dismissed:
        /// closed at once (it covered the screenshots of the first scenario of every run until the leftover UI was closed).
        /// </summary>
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (!_testRun || e?.uiType?.uiName != "GodEye") return;
            try { g.ui.CloseUI(e.ui); DebugHelper.WriteLine("[AUTOTEST] GodEye opened by the game: closed"); } catch { }
        }

        /// <summary>A frame of a performance measure (PerfFrames, TP-04); the confirmation of the reload of TT-11.</summary>
        public override void OnMonoUpdate()
        {
            base.OnMonoUpdate();
            AutoTest.PerfFrames.Tick();
            AutoTest.Scenarios.Title.TT11_ReloadTexts.Tick();
        }

        /// <summary>The tests never fight a hired NPC (HirePeopleEvent).</summary>
        public override bool CanFightInTests(WorldUnitBase npc) => !HirePeopleEvent.IsHired(npc);

        /// <summary>A time skip still running (left by the scenario before): the next scenario waits for it.</summary>
        protected override string ModBusyReason() => (TimeSkipEvent.Instance?.IsProcessing ?? false) ? "a time skip running" : null;

        /// <summary>TP-01 creates the test character when the run asks for it.</summary>
        protected override void OnNewCharacterRequested(bool on) => AutoTest.Scenarios.Title.TP01_NewCharacter.Requested = on;

        /// <summary>
        /// The player's record of every cultivation path (a scenario's merit, karma, body levels... must not leak into the
        /// next one: a massacre's karma made the NPCs of the next battle test hostile) and the S&amp;M settings: read as
        /// JSON when the save is loaded, written back before every game scenario.
        /// </summary>
        private static readonly (string name, Func<string, string> get, Action<string, string> set)[] PATH_DATA =
        {
            ("merit", id => Json(MeritEvent.Instance?.Merits, id), (id, j) => Put(MeritEvent.Instance?.Merits, id, j)),
            ("body", id => Json(BodyCulEvent.Instance?.Bodies, id), (id, j) => Put(BodyCulEvent.Instance?.Bodies, id, j)),
            ("artisan", id => Json(ArtisanEvent.Instance?.Artisans, id), (id, j) => Put(ArtisanEvent.Instance?.Artisans, id, j)),
            ("Dao heart", id => Json(DaoHeartEvent.Instance?.Hearts, id), (id, j) => Put(DaoHeartEvent.Instance?.Hearts, id, j)),
            ("spirit sense", id => Json(SpiritSenseEvent.Instance?.Senses, id), (id, j) => Put(SpiritSenseEvent.Instance?.Senses, id, j)),
        };

        private const string SM_SETTINGS = "S&M settings";

        private static string Json<T>(Dictionary<string, T> d, string id) =>
            d != null && d.TryGetValue(id, out var v) && v != null ? JsonConvert.SerializeObject(v) : null;

        private static void Put<T>(Dictionary<string, T> d, string id, string json)
        {
            if (d == null) return;
            if (json == null) d.Remove(id);
            else d[id] = JsonConvert.DeserializeObject<T>(json);
        }

        private static string SMSettings() =>
            SMLocalConfigsEvent.Instance?.Configs == null ? null : JsonConvert.SerializeObject(SMLocalConfigsEvent.Instance.Configs);

        /// <summary>Slots added to the bag of the player for the run: a full bag of the test save lost the items given by the
        /// scenarios (TG-46 barter: "Sequence contains no elements") and sent the bought ones to the temporary storage. The
        /// run never saves the game (and run-autotest.ps1 puts the saves back).</summary>
        public const int BAG_EXTRA = 200;

        /// <summary>The bag of the player <see cref="BAG_EXTRA"/> slots bigger (checked again before every game scenario): an
        /// add handler on its DynInt (its baseValue comes from a handler of the game: setting it kept 52 slots).</summary>
        private static void WidenBag(WorldUnitBase player)
        {
            try
            {
                var grid = player.GetDynProperty(UnitDynPropertyEnum.PropGridNum);
                var before = grid.value;
                if (before >= grid.baseValue + BAG_EXTRA) return; // already added (the same DynInt)
                grid.AddValue((DynInt.DynObjectAddHandler)(() => BAG_EXTRA));
                DebugHelper.WriteLine($"[AUTOTEST] bag of the player: {before} -> {player.GetDynProperty(UnitDynPropertyEnum.PropGridNum).value} slots, used {player.data.unitData.propData.GetGridCurNum()}");
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        protected override Dictionary<string, string> CaptureModState(WorldUnitBase player)
        {
            WidenBag(player);
            var state = PATH_DATA.ToDictionary(x => x.name, x => x.get(player.GetUnitId()));
            state[SM_SETTINGS] = SMSettings();
            return state;
        }

        protected override List<string> RestoreModState(WorldUnitBase player, Dictionary<string, string> state)
        {
            WidenBag(player);
            var changed = new List<string>();
            foreach (var pd in PATH_DATA)
            {
                var was = state.TryGetValue(pd.name, out var j) ? j : null;
                if (pd.get(player.GetUnitId()) == was) continue;
                pd.set(player.GetUnitId(), was);
                changed.Add(pd.name);
            }
            if (changed.Contains("merit") && MeritEvent.Enabled) MeritEvent.Sync(player);
            if (changed.Contains("artisan") && ArtisanEvent.Enabled)
                foreach (ArtisanEvent.Craft cr in System.Enum.GetValues(typeof(ArtisanEvent.Craft))) ArtisanEvent.Sync(player, cr);
            var configs = state.TryGetValue(SM_SETTINGS, out var c) ? c : null;
            if (configs != null && SMLocalConfigsEvent.Instance?.Configs != null && SMSettings() != configs)
            {
                JsonConvert.PopulateObject(configs, SMLocalConfigsEvent.Instance.Configs);
                changed.Add(SM_SETTINGS);
            }
            return changed;
        }
    }
}
