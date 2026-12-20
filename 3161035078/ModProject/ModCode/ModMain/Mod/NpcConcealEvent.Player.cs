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

        /// <summary>The highest grade sold in the town of the player (0: not in a town).</summary>
        public static int ShopGrade()
        {
            var town = g.world.build.GetBuild<MapBuildTown>(Player.GetUnitPos());
            return town == null ? 0 : NpcConceal.ShopGrade(town.gridData.areaBaseID, town.IsCity());
        }

        // ------------------------------------------------------------------ the talisman shop of a town

        /// <summary>The talismans left this month by town (talisman id -> count), and the month of the stock.</summary>
        public Dictionary<string, Dictionary<int, int>> ShopStock { get; set; } = new Dictionary<string, Dictionary<int, int>>();
        public int ShopMonth { get; set; } = -1;

        private static readonly System.Random _shopRnd = new System.Random();

        /// <summary>The stock of a town this month (made again at a new month, a random count of each: NpcConceal.ShopStock):
        /// the talismans of the grades it sells.</summary>
        public static Dictionary<int, int> Stock(MapBuildTown town)
        {
            if (Instance == null || town == null) return new Dictionary<int, int>();
            var month = GameHelper.GetGameTotalMonth();
            if (Instance.ShopMonth != month) { Instance.ShopStock.Clear(); Instance.ShopMonth = month; }
            var id = town.buildData.id;
            if (!Instance.ShopStock.TryGetValue(id, out var st))
            {
                var max = NpcConceal.ShopGrade(town.gridData.areaBaseID, town.IsCity());
                st = TALISMANS.Where(x => x.Grade <= max).ToDictionary(x => x.Id, x => NpcConceal.ShopStock(x.Grade, _shopRnd));
                Instance.ShopStock[id] = st;
            }
            return st;
        }

        /// <summary>Buys a talisman in the shop of the town (its stock of the month).</summary>
        public static string Buy(MapBuildTown town, TalismanDef t)
        {
            if (town == null) return "conceal_err_town";
            var st = Stock(town);
            if (!st.TryGetValue(t.Id, out var left)) return "conceal_err_shop";
            if (left <= 0) return "conceal_err_stock";
            var price = Price(t);
            if (!SpiritNoteEvent.CanPay(Player, price)) return "conceal_err_money";
            var err = Give(t, price);
            if (err == null) st[t.Id] = left - 1;
            return err;
        }

        /// <summary>The shop of the town where the player stands (tests; null when not in a town).</summary>
        public static string Buy(TalismanDef t) => Buy(g.world.build.GetBuild<MapBuildTown>(Player.GetUnitPos()), t);

        /// <summary>Talismans drawn this month (a talisman artisan draws its rank a month).</summary>
        public int DrawnMonth { get; set; } = -1;
        public int Drawn { get; set; }

        /// <summary>The player stands in a town or a sect (the place to draw a talisman).</summary>
        public static bool AtDesk => g.world.build.GetBuild<MapBuildTown>(Player.GetUnitPos()) != null || g.world.build.GetBuild<MapBuildSchool>(Player.GetUnitPos()) != null;

        public static int DrawnThisMonth => Instance == null || Instance.DrawnMonth != GameHelper.GetGameTotalMonth() ? 0 : Instance.Drawn;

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
            var rank = ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Talisman);
            if (rank < DrawRank(t.Grade)) return "conceal_err_rank";
            if (!AtDesk) return "conceal_err_desk";
            if (DrawnThisMonth >= NpcConceal.DrawLimit(rank)) return "conceal_err_drawn";
            var cost = (long)Math.Ceiling(Price(t) * DRAW_COST);
            if (!SpiritNoteEvent.CanPay(Player, cost)) return "conceal_err_money";
            var err = Give(t, cost);
            if (err == null)
            {
                var m = GameHelper.GetGameTotalMonth();
                if (Instance.DrawnMonth != m) { Instance.DrawnMonth = m; Instance.Drawn = 0; }
                Instance.Drawn++;
            }
            return err;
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
            MOD_nE7UL2.Helper.FateScreenLayout.Place(ui.AddButton(ui.MidCol, ui.MidRow, OpenWindow, GameTool.LS("conceal_button")).Size(MOD_nE7UL2.Helper.FateScreenLayout.BUTTON_W, MOD_nE7UL2.Helper.FateScreenLayout.BUTTON_H), MOD_nE7UL2.Helper.FateScreenLayout.Slot.Concealment);
            ui.UpdateUI();
        }

        /// <summary>Width of the buttons of the Concealment window ("Draw (rank 5)" in every language).</summary>
        public const float BTN_W = 140f;

        /// <summary>Size of the talisman icons of the window.</summary>
        public const float ICON_PX = 34f;

        public static void OpenWindow()
        {
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("conceal_title"));
                var row = ui.FirstRow + 1;
                var p = Player;
                // 6.6.6: the state on a card, a band a talisman (striped)
                var dy = MOD_nE7UL2.Helper.InfoPanel.Dy(ui);
                var bx = ui.Columns[ui.FirstCol] + 20f;
                var bw = ui.Columns[ui.LastCol] - ui.Columns[ui.FirstCol] - 40f;
                MOD_nE7UL2.Helper.InfoPanel.Box(ui, bx, ui.Rows[row] + dy * 0.6f, bw, dy * (IsSenseWounded ? 2.2f : 1.2f) + (ArtisanEvent.Rank(p, ArtisanEvent.Craft.Talisman) > 0 ? dy : 0f), MOD_nE7UL2.Helper.InfoPanel.CARD_ON);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("conceal_state"), SpiritSenseEvent.LevelName(SpiritSenseEvent.Level(p)), DaoHeartEvent.Level(p),
                    ActiveTalisman == TalismanKind.None ? GameTool.LS("conceal_tal_none") : string.Format(GameTool.LS("conceal_tal_active"), GameTool.LS("conceal_tal_kind" + (int)ActiveTalisman), TalismanMonthsLeft)))
                    .Format(null, 15);
                if (IsSenseWounded)
                    ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("conceal_sense_wounded"), WoundedMonthsLeft)).Format(new Color(0.6f, 0.1f, 0.1f), 14);
                var rank = ArtisanEvent.Rank(p, ArtisanEvent.Craft.Talisman);
                if (rank > 0)
                    ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("conceal_draw_state"), DrawnThisMonth, NpcConceal.DrawLimit(rank))).Format(null, 13);
                row++;
                var band = 0;
                foreach (var t in TALISMANS)
                {
                    var tt = t;
                    MOD_nE7UL2.Helper.InfoPanel.Box(ui, bx, ui.Rows[row] + dy * 0.85f, bw, dy * 1.7f, band++ % 2 == 0 ? MOD_nE7UL2.Helper.InfoPanel.CARD : new Color(0f, 0f, 0f, 0f));
                    var have = p.GetUnitPropCount(t.Id);
                    // the item's icon of the game (frame of its grade; its info with the use of the talisman, as in the bag)
                    ui.AddPropIcon(ui.Columns[ui.FirstCol + 2] + 14f, ui.Rows[row], t.Id, ICON_PX);
                    ui.AddText(ui.FirstCol + 4, row, string.Format(GameTool.LS("conceal_tal_line"), TalismanName(t), have, Price(t).ToString(MOD_nE7UL2.Const.ModConst.FORMAT_NUMBER))).Align(TextAnchor.MiddleLeft).Format(null, 14);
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
                    // bought in the talisman shop of a town (OpenShop); drawn here by a talisman artisan of the rank
                    if (rank >= DrawRank(tt.Grade))
                        ui.AddButton(ui.LastCol - 2, row, () => Act(Draw(tt)), string.Format(GameTool.LS("conceal_tal_draw"), DrawRank(tt.Grade))).Format(Color.black, 13).Size(BTN_W, 28f);
                    row += 2; // room for the icons
                }
                // the help wrapped to the width of the window (one line ran out of it)
                var help = TextWrapHelper.WrapPixels(GameTool.LS("conceal_help"), (ui.Columns[ui.LastCol] - ui.Columns[ui.FirstCol]) * 0.9f, 13);
                for (var i = 0; i < help.Count; i++)
                    ui.AddText(ui.MidCol, ui.LastRow - 1 - help.Count + i, help[i]).Format(null, 13);
            });
        }

        private static void Act(string err)
        {
            if (err != null) InfoDialog.Msg(GameTool.LS("conceal_title"), string.Format(GameTool.LS(err), NpcConceal.DrawLimit(ArtisanEvent.Rank(Player, ArtisanEvent.Craft.Talisman))));
            else OpenWindow();
        }

        // ------------------------------------------------------------------ the talismans in the market of a town

        /// <summary>The town whose market shows the talismans now (put in by <see cref="PutInMarket"/>), with the count put in
        /// of each talisman; read back and taken out when the market closes (<see cref="TakeOutOfMarket"/>).</summary>
        private static MapBuildTown _marketTown;
        private static readonly Dictionary<int, int> _marketPut = new Dictionary<int, int>();

        public static bool IsTalisman(int propId) => propId > TALISMAN_BASE && propId < TALISMAN_BASE + 100;

        /// <summary>
        /// The market of a town (UITownMarketBuy, after its InitData: NpcConcealPatches) sells the talismans of the month
        /// (<see cref="Stock"/>) as its own items: they go into the market data of the game (props + playerPropsCount: the
        /// count left), the game shows them and sells them (price: worth of the item x world price, x the buy rate of the
        /// town: RealMarketEvent2). Their config conceal_townMarketItem.json (group 99, a group of no town) lets the game
        /// show them and never picks them in its own stock. Talismans left in the data (a closed game) are taken out first.
        /// </summary>
        public static void PutInMarket(UITownMarketBuy ui)
        {
            var data = ui?.data;
            if (data == null) return;
            TakeOutOfMarket(); // InitData again on an open market: what was bought counts
            RemoveTalismans(data);
            if (!Enabled || ui.town == null) return;
            foreach (var kv in Stock(ui.town).Where(kv => kv.Value > 0).OrderBy(kv => kv.Key))
            {
                data.props.Add(kv.Key);
                data.playerPropsCount[kv.Key] = kv.Value;
                _marketPut[kv.Key] = kv.Value;
            }
            _marketTown = ui.town;
            ui.UpdateUI(ui.curType);
        }

        /// <summary>The market closed: the talismans left (bought ones gone) back into the stock of the month, and taken out of
        /// the market data (the save of the game keeps no item of the mod in its market).</summary>
        public static void TakeOutOfMarket()
        {
            var town = _marketTown;
            _marketTown = null;
            if (town == null) return;
            var data = town.GetBuildSub<MapBuildTownMarket>()?.data;
            if (data != null && Instance != null && _marketPut.Count > 0)
            {
                var st = Stock(town);
                foreach (var id in _marketPut.Keys)
                    if (st.ContainsKey(id))
                        st[id] = Math.Max(0, Math.Min(st[id], data.playerPropsCount.ContainsKey(id) && data.props.Contains(id) ? data.playerPropsCount[id] : 0));
            }
            _marketPut.Clear();
            if (data != null) RemoveTalismans(data);
        }

        private static void RemoveTalismans(MapBuildTownMarket.Data data)
        {
            for (var i = data.props.Count - 1; i >= 0; i--)
                if (IsTalisman(data.props[i])) data.props.RemoveAt(i);
            foreach (var t in TALISMANS)
                if (data.playerPropsCount.ContainsKey(t.Id)) data.playerPropsCount.Remove(t.Id);
        }
    }
}
