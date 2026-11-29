using EGameTypeData;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, the player's side (design sections 8 and 9): the concealment of the player against the hostile
    /// NPCs (H = perception gap of a NPC on the player, NpcConceal.FindFactor: stalkers, bounty hunters, deserter hunts,
    /// enemies joining a battle, market traces), the concealment talismans (Taoist items: bought in a town or drawn by a
    /// talisman artisan, used from the Concealment window of the fate window) and the greedy eyes on a high constitution.
    /// </summary>
    public partial class NpcConcealEvent
    {
        // ------------------------------------------------------------------ talismans

        public enum TalismanKind { None = 0, BreathHiding = 1, TrackErasing = 2, HeavenVeiling = 3, RealmMasking = 4 }

        /// <summary>A talisman item: kind, months, grade (price, artisan rank to draw it).</summary>
        public class TalismanDef
        {
            public int Id;
            public TalismanKind Kind;
            public int Months, Grade;
        }

        public const int TALISMAN_BASE = 484410300;
        public static readonly TalismanDef[] TALISMANS =
        {
            new TalismanDef { Id = TALISMAN_BASE + 11, Kind = TalismanKind.BreathHiding, Months = 1, Grade = 2 },
            new TalismanDef { Id = TALISMAN_BASE + 12, Kind = TalismanKind.BreathHiding, Months = 3, Grade = 3 },
            new TalismanDef { Id = TALISMAN_BASE + 13, Kind = TalismanKind.BreathHiding, Months = 6, Grade = 4 },
            new TalismanDef { Id = TALISMAN_BASE + 21, Kind = TalismanKind.TrackErasing, Months = 3, Grade = 4 },
            new TalismanDef { Id = TALISMAN_BASE + 22, Kind = TalismanKind.TrackErasing, Months = 6, Grade = 5 },
            new TalismanDef { Id = TALISMAN_BASE + 23, Kind = TalismanKind.TrackErasing, Months = 12, Grade = 6 },
            new TalismanDef { Id = TALISMAN_BASE + 31, Kind = TalismanKind.HeavenVeiling, Months = 6, Grade = 7 },
            new TalismanDef { Id = TALISMAN_BASE + 32, Kind = TalismanKind.HeavenVeiling, Months = 12, Grade = 9 },
            new TalismanDef { Id = TALISMAN_BASE + 41, Kind = TalismanKind.RealmMasking, Months = 6, Grade = 3 },
        };

        /// <summary>Concealment of a talisman (added to the player's, after the cap of the bonuses), the share (%) a stalker
        /// loses track a month, the factor of the bounty hunters.</summary>
        public static int TalismanConceal(TalismanKind k) => k == TalismanKind.BreathHiding ? 3 : k == TalismanKind.TrackErasing ? 6 : k == TalismanKind.HeavenVeiling ? 9 : 0;
        public static double TalismanLoseTrack(TalismanKind k) => k == TalismanKind.BreathHiding ? 30 : k == TalismanKind.TrackErasing ? 70 : k == TalismanKind.HeavenVeiling ? 100 : 0;
        public static double TalismanHunters(TalismanKind k) => k == TalismanKind.BreathHiding ? 0.5 : k == TalismanKind.TrackErasing ? 0.2 : k == TalismanKind.HeavenVeiling ? 0 : 1;

        /// <summary>The game's "Hidden" feature (no NPC interaction with the unit), given by the Heaven-Veiling Talisman.</summary>
        public const int HIDDEN_FEATURE = 8805552;
        /// <summary>Price: 500 x grade² x months (inflation); drawing it costs 30 % (the materials) and needs the talisman
        /// artisan rank (grade + 1) / 2.</summary>
        public const int TALISMAN_PRICE = 500;
        public const double DRAW_COST = 0.3;
        public static int DrawRank(int grade) => Math.Max(1, Math.Min(ArtisanEvent.MAX_RANK, (grade + 1) / 2));
        public static long Price(TalismanDef t) => InflationaryEvent.CalculateInflationary(TALISMAN_PRICE * t.Grade * t.Grade * t.Months);

        public TalismanKind Talisman { get; set; }
        public int TalismanUntil { get; set; } = -1;
        /// <summary>Realm-Masking Talisman: the player looks 1 big realm lower (-3 phases, a bait) or higher (+3, a deterrent).</summary>
        public int RealmMask { get; set; }

        public static TalismanKind ActiveTalisman =>
            Enabled && Instance != null && Instance.Talisman != TalismanKind.None && Instance.TalismanUntil > GameHelper.GetGameTotalMonth() ? Instance.Talisman : TalismanKind.None;
        public static int TalismanMonthsLeft => ActiveTalisman == TalismanKind.None ? 0 : Instance.TalismanUntil - GameHelper.GetGameTotalMonth();

        /// <summary>Uses a talisman of the bag (the active one is replaced). realmMask: -1 / +1 for the Realm-Masking one.</summary>
        public static bool UseTalisman(TalismanDef t, int realmMask = -1)
        {
            if (Instance == null || t == null || Player.GetUnitPropCount(t.Id) <= 0) return false;
            Player.RemoveUnitProp(t.Id, 1);
            Activate(t, realmMask);
            return true;
        }

        /// <summary>The talisman takes effect (the active one is replaced); tests call it without the item.</summary>
        public static void Activate(TalismanDef t, int realmMask = -1)
        {
            if (Instance == null || t == null) return;
            EndTalisman(false);
            Instance.Talisman = t.Kind;
            Instance.TalismanUntil = GameHelper.GetGameTotalMonth() + t.Months;
            Instance.RealmMask = t.Kind == TalismanKind.RealmMasking ? Math.Sign(realmMask == 0 ? -1 : realmMask) : 0;
            if (t.Kind == TalismanKind.HeavenVeiling && Player.GetLuck(HIDDEN_FEATURE) == null) Player.AddLuck(HIDDEN_FEATURE);
            TaoistLogEvent.Log("log_conceal_talisman", TalismanName(t), t.Months);
        }

        /// <summary>The talisman ends (time out, broken by a battle).</summary>
        public static void EndTalisman(bool broken)
        {
            if (Instance == null || Instance.Talisman == TalismanKind.None) return;
            var k = Instance.Talisman;
            Instance.Talisman = TalismanKind.None;
            Instance.TalismanUntil = -1;
            Instance.RealmMask = 0;
            if (Player != null && Player.GetLuck(HIDDEN_FEATURE) != null && !GameHelper.IsInBattlle()) Player.DelLuck(HIDDEN_FEATURE);
            TaoistLogEvent.Log(broken ? "log_conceal_talisman_broken" : "log_conceal_talisman_end", GameTool.LS("conceal_tal_kind" + (int)k));
        }

        public static string TalismanName(TalismanDef t) => string.Format(GameTool.LS("conceal_tal_item"), GameTool.LS("conceal_tal_kind" + (int)t.Kind), t.Months);

        public static bool InTown => g.world.build.GetBuild<MapBuildTown>(Player.GetUnitPos()) != null;

        public static string Buy(TalismanDef t)
        {
            if (!InTown) return "conceal_err_town";
            var price = Price(t);
            if (!SpiritNoteEvent.CanPay(Player, price)) return "conceal_err_money";
            return Give(t, price);
        }

        /// <summary>The talisman into the bag, then the payment (a full bag takes nothing: nothing paid).</summary>
        private static string Give(TalismanDef t, long cost)
        {
            var before = Player.GetUnitPropCount(t.Id);
            Player.AddUnitProp(t.Id, 1);
            if (Player.GetUnitPropCount(t.Id) <= before) return "conceal_err_bag";
            SpiritNoteEvent.Pay(Player, cost);
            return null;
        }

        public static string Draw(TalismanDef t)
        {
            if (ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Talisman) < DrawRank(t.Grade)) return "conceal_err_rank";
            var cost = (long)Math.Ceiling(Price(t) * DRAW_COST);
            if (!SpiritNoteEvent.CanPay(Player, cost)) return "conceal_err_money";
            return Give(t, cost);
        }

        /// <summary>A battle breaks the talismans: the Breath-Hiding one only when the player starts it (not an ambush, not a
        /// stalker / hunter joining), the others in any real battle; the Heaven-Veiling one also by a backfire (ApplyBackfire).</summary>
        public override void OnBattleStart(ETypeData e)
        {
            base.OnBattleStart(e);
            var k = ActiveTalisman;
            if (k == TalismanKind.None || !DungeonHelper.IsRealBattle()) return;
            var ambush = !string.IsNullOrEmpty(WantedEvent.HuntBattleBountyId) || ClanElderEvent.Instance?.PendingHunt != null;
            if (k == TalismanKind.BreathHiding && ambush) return;
            EndTalisman(true);
        }

        [EventCondition(IsInGame = HandleEnum.True)]
        public override void OnMonthly()
        {
            base.OnMonthly();
            if (Instance.Talisman != TalismanKind.None && Instance.TalismanUntil <= GameHelper.GetGameTotalMonth()) EndTalisman(false);
            // the Hidden feature stays only with an active Heaven-Veiling Talisman (a luck cannot be removed in a battle)
            if (ActiveTalisman != TalismanKind.HeavenVeiling && Player.GetLuck(HIDDEN_FEATURE) != null) Player.DelLuck(HIDDEN_FEATURE);
        }

        // ------------------------------------------------------------------ section 9: find factor

        /// <summary>H: the perception gap of a hostile NPC on the player (the realm the player shows, his spirit sense and Dao
        /// heart, then his talisman).</summary>
        public static int H(WorldUnitBase npc)
        {
            var p = Player;
            var rP = NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl()) + 3 * (ActiveTalisman == TalismanKind.RealmMasking ? Instance.RealmMask : 0);
            var dR = NpcConceal.Realm(npc.GetGradeLvl(), npc.GetPhaseLvl()) - rP;
            var perception = NpcConceal.Perception(SpiritSenseEvent.Level(npc),
                npc.GetDynProperty(UnitDynPropertyEnum.Talent).value - p.GetDynProperty(UnitDynPropertyEnum.Talent).value,
                npc.GetDynProperty(UnitDynPropertyEnum.Luck).value - p.GetDynProperty(UnitDynPropertyEnum.Luck).value,
                Low(npc, UnitDynPropertyEnum.Sp, UnitDynPropertyEnum.SpMax), Low(npc, UnitDynPropertyEnum.Mp, UnitDynPropertyEnum.MpMax));
            var concealment = NpcConceal.Concealment(SpiritSenseEvent.Level(p), DaoHeartEvent.Level(p), false);
            return NpcConceal.D(dR, perception, concealment) - TalismanConceal(ActiveTalisman);
        }

        /// <summary>Tests: the find factor of every NPC forced (null: computed).</summary>
        public static double? TestFindFactor { get; set; }

        /// <summary>How well a hostile NPC finds the player (x 0 .. 1.5); 1 when the feature is off.</summary>
        public static double FindFactor(WorldUnitBase npc)
        {
            if (TestFindFactor != null) return TestFindFactor.Value;
            if (!Enabled || TestFullView || npc == null || Player == null || npc.IsPlayer()) return 1;
            if (ActiveTalisman == TalismanKind.HeavenVeiling) return 0;
            return NpcConceal.FindFactor(H(npc));
        }

        /// <summary>A roll of the find factor (capped at 1): true when the NPC finds the player.</summary>
        public static bool Finds(WorldUnitBase npc) => CommonTool.Random(0f, 1f) < Math.Min(1, FindFactor(npc));

        /// <summary>The spirit sense warns of a hunter: +10 % a point of the player's perception gap on the hunter (at most +50).</summary>
        public static float AmbushBonus(WorldUnitBase hunter)
        {
            if (!Enabled || TestFullView || hunter == null || IsFullView(hunter)) return 0f;
            return Math.Min(50f, Math.Max(0, ViewOf(hunter).D) * 10f);
        }

        /// <summary>Stalkers: a "keep track" roll every month; lost ones leave the list (with their team).</summary>
        public static bool LosesTrack(WorldUnitBase stalker, float roll = -1f)
        {
            if (!Enabled || TestFullView || stalker == null) return false;
            var chance = NpcConceal.LoseTrackChance(FindFactor(stalker), TalismanLoseTrack(ActiveTalisman));
            return (roll < 0 ? CommonTool.Random(0f, 100f) : roll) < chance;
        }

        /// <summary>The Track-Erasing Talisman: stalkers cannot come near.</summary>
        public static bool StalkersKeptAway => ActiveTalisman == TalismanKind.TrackErasing || ActiveTalisman == TalismanKind.HeavenVeiling;

        // ------------------------------------------------------------------ greedy eyes

        public const int GREEDY_GAP = 6, GREEDY_TIER = 7;
        public const float GREEDY_RATE = 10f;
        public static readonly ConstitutionEvent.Kind[] GREEDY_BODIES = { ConstitutionEvent.Kind.DragonBlood, ConstitutionEvent.Kind.Pill, ConstitutionEvent.Kind.InnateSpirit, ConstitutionEvent.Kind.Vajra };

        /// <summary>Yearly: an Evil / Wicked NPC 2 big realms above, close, seeing through the player (H >= +6), may stalk him
        /// for a tier 7+ constitution (10 % a year a NPC).</summary>
        [EventCondition(IsInGame = HandleEnum.True)]
        public override void OnYearly()
        {
            base.OnYearly();
            if (!Enabled || TestFullView || (SMLocalConfigsEvent.Instance?.Configs?.NoStalker ?? false) || ConstitutionEvent.Instance == null || !ConstitutionEvent.Enabled) return;
            var body = GREEDY_BODIES.Where(k => ConstitutionEvent.Instance.Tier(Player, k) >= GREEDY_TIER).ToList();
            if (body.Count == 0) return;
            foreach (var npc in Greedy())
                if (CommonTool.Random(0f, 100f) < GREEDY_RATE)
                {
                    BattleAfterEvent.AddStalker(StalkReasonEnum.Constitution, npc);
                    TaoistLogEvent.Log("log_conceal_greedy", GameTool.LS(ConstitutionEvent.Of(body[0]).Key));
                }
        }

        /// <summary>The NPCs that could covet the player's constitution now.</summary>
        public static List<WorldUnitBase> Greedy()
        {
            var p = Player;
            var rP = NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl());
            var range = SpiritSenseEvent.ScanRange(SpiritSenseEvent.Level(p));
            return p.GetUnitsAround(range, false, false).ToArray()
                .Where(x => x != null && !x.isDie && !x.IsPlayer() && !IsFullView(x)
                    && (x.data.unitData.propertyData.inTrait == (int)UnitTraitEnum.Evil || x.data.unitData.propertyData.inTrait == (int)UnitTraitEnum.Wicked)
                    && NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()) - rP >= GREEDY_GAP && H(x) >= 6)
                .ToList();
        }

        // ------------------------------------------------------------------ the Concealment window

        /// <summary>Fate window: the Concealment button (state, talismans).</summary>
        private static void AddFateButton(OpenUIEnd e)
        {
            var ui = new UICover<UIFateFeature>(e.ui);
            ui.AddButton(ui.MidCol - 8, ui.MidRow + 2, OpenWindow, GameTool.LS("conceal_button")).Size(160f, 30f);
            ui.UpdateUI();
        }

        /// <summary>Width of the buttons of the Concealment window ("Draw (rank 5)" in every language).</summary>
        public const float BTN_W = 140f;

        public static void OpenWindow()
        {
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("conceal_title"));
                var row = ui.FirstRow + 1;
                var p = Player;
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("conceal_state"), SpiritSenseEvent.LevelName(SpiritSenseEvent.Level(p)), DaoHeartEvent.Level(p),
                    ActiveTalisman == TalismanKind.None ? GameTool.LS("conceal_tal_none") : string.Format(GameTool.LS("conceal_tal_active"), GameTool.LS("conceal_tal_kind" + (int)ActiveTalisman), TalismanMonthsLeft)))
                    .Format(null, 15);
                if (IsSenseWounded)
                    ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("conceal_sense_wounded"), WoundedMonthsLeft)).Format(new Color(0.6f, 0.1f, 0.1f), 14);
                row++;
                foreach (var t in TALISMANS)
                {
                    var tt = t;
                    var have = p.GetUnitPropCount(t.Id);
                    ui.AddText(ui.FirstCol + 2, row, string.Format(GameTool.LS("conceal_tal_line"), TalismanName(t), have, Price(t).ToString(MOD_nE7UL2.Const.ModConst.FORMAT_NUMBER))).Align(TextAnchor.MiddleLeft).Format(null, 14);
                    if (have > 0)
                    {
                        if (t.Kind == TalismanKind.RealmMasking)
                        {
                            ui.AddButton(ui.LastCol - 14, row, () => { UseTalisman(tt, -1); OpenWindow(); }, GameTool.LS("conceal_tal_use_low")).Format(Color.black, 13).Size(BTN_W, 28f);
                            ui.AddButton(ui.LastCol - 10, row, () => { UseTalisman(tt, 1); OpenWindow(); }, GameTool.LS("conceal_tal_use_high")).Format(Color.black, 13).Size(BTN_W, 28f);
                        }
                        else
                            ui.AddButton(ui.LastCol - 10, row, () => { UseTalisman(tt); OpenWindow(); }, GameTool.LS("conceal_tal_use")).Format(Color.black, 13).Size(BTN_W, 28f);
                    }
                    ui.AddButton(ui.LastCol - 6, row, () => Act(Buy(tt)), GameTool.LS("conceal_tal_buy")).Format(Color.black, 13).Size(BTN_W, 28f);
                    ui.AddButton(ui.LastCol - 2, row, () => Act(Draw(tt)), string.Format(GameTool.LS("conceal_tal_draw"), DrawRank(tt.Grade))).Format(Color.black, 13).Size(BTN_W, 28f);
                    row++;
                }
                // the help wrapped to the width of the window (one line ran out of it)
                var help = NpcInfoBar.Wrap(GameTool.LS("conceal_help"), (ui.Columns[ui.LastCol] - ui.Columns[ui.FirstCol]) * 0.9f, 13);
                for (var i = 0; i < help.Count; i++)
                    ui.AddText(ui.MidCol, ui.LastRow - 1 - help.Count + i, help[i]).Format(null, 13);
            });
        }

        private static void Act(string err)
        {
            if (err != null) InfoDialog.Msg(GameTool.LS("conceal_title"), GameTool.LS(err));
            else OpenWindow();
        }
    }
}
