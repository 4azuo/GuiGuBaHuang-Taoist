using EGameTypeData;
using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The information commission of the bounty board (6.5.3): the informants of the town look for a cultivator by what
    /// the player can tell of it - name, a keyword, interests, a trait, standing, realm, sex - and they only know what the
    /// player could see himself (the hidden NPC info of NpcConcealEvent: a name never heard, a realm unfathomable or
    /// interests never told do not match). The NPC info of a cultivator found sells more: its name, realm, standing,
    /// interests, traits, skills (kept: NpcConcealEvent shows them from then on) and where it was last seen (once). The
    /// price follows the importance of the information, the realm of the cultivator and how far above the player it is.
    /// </summary>
    public partial class WantedEvent
    {
        /// <summary>What can be bought about a cultivator (a flag each, saved in Intel).</summary>
        [Flags]
        public enum IntelFlag { None = 0, Name = 1, Realm = 2, Side = 4, Hobbies = 8, Traits = 16, Skills = 32 }

        /// <summary>The information bought (unit id -> IntelFlag).</summary>
        public Dictionary<string, int> Intel { get; set; } = new Dictionary<string, int>();

        /// <summary>Searches paid since the game started (tests).</summary>
        [JsonIgnore] public static int SearchCount { get; private set; }

        public static int IntelOf(WorldUnitBase npc)
        {
            if (Instance?.Intel == null || npc == null) return 0;
            return Instance.Intel.TryGetValue(npc.GetUnitId(), out var f) ? f : 0;
        }

        // ------------------------------------------------------------------ prices (pure, unit tests)

        /// <summary>Weight of a piece of information: how much it tells (the location is bought each time).</summary>
        public static int IntelWeight(IntelFlag f)
        {
            switch (f)
            {
                case IntelFlag.Name: return 1;
                case IntelFlag.Side: return 2;
                case IntelFlag.Hobbies: return 2;
                case IntelFlag.Realm: return 3;
                case IntelFlag.Traits: return 4;
                case IntelFlag.Skills: return 6;
                default: return 3;   // the location
            }
        }

        /// <summary>
        /// Price of a piece of information: unit (100 x grade², inflation applied by the caller) x its weight, x (1 + a
        /// third a realm step the cultivator stands above the player): the secrets of the strong cost more.
        /// </summary>
        public static long IntelPriceOf(long unit, int weight, int realmGapAbove) =>
            (long)Math.Ceiling(unit * (double)weight * (1 + Math.Max(0, realmGapAbove) / 3.0));

        /// <summary>The commission of a search (the informants of the town), by the player's grade.</summary>
        public static int SearchFee() => InflationaryEvent.CalculateInflationary(200 * Math.Max(1, Player.GetGradeLvl()) * Math.Max(1, Player.GetGradeLvl()));

        public static long IntelPrice(WorldUnitBase npc, IntelFlag f)
        {
            var grade = Math.Max(1, npc.GetGradeLvl());
            var unit = InflationaryEvent.CalculateInflationary(100 * grade * grade);
            var gap = NpcConceal.Realm(npc.GetGradeLvl(), npc.GetPhaseLvl()) - NpcConceal.Realm(Player.GetGradeLvl(), Player.GetPhaseLvl());
            return IntelPriceOf(unit, IntelWeight(f), gap);
        }

        // ------------------------------------------------------------------ search

        /// <summary>What the player tells the informants (empty / 0: any).</summary>
        public class IntelQuery
        {
            public string Name, Keyword, Hobby, Trait;
            /// <summary>The sect it belongs to (a part of its name): known only with its standing / position (I2 or bought).</summary>
            public string Sect;
            /// <summary>Where it stands now: a part of the name of a town or a sect (public: anybody there sees it).</summary>
            public string Place;
            /// <summary>0 any, 1 righteous, 2 none, 3 demonic.</summary>
            public int Side;
            /// <summary>0 any, else the grade (big realm).</summary>
            public int Grade;
            /// <summary>0 any, 1 male, 2 female.</summary>
            public int Sex;
            public bool IsEmpty => string.IsNullOrWhiteSpace(Name) && string.IsNullOrWhiteSpace(Keyword) && string.IsNullOrWhiteSpace(Hobby)
                && string.IsNullOrWhiteSpace(Sect) && string.IsNullOrWhiteSpace(Place)
                && string.IsNullOrWhiteSpace(Trait) && Side == 0 && Grade == 0 && Sex == 0;
        }

        /// <summary>A text of a query matches a text the player can see (case ignored); an empty query matches anything.</summary>
        public static bool TextMatches(string query, IEnumerable<string> seen)
        {
            if (string.IsNullOrWhiteSpace(query)) return true;
            var q = query.Trim();
            return seen.Any(x => !string.IsNullOrEmpty(x) && x.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>The name of a trait (the game's config; the enum name when the game has none).</summary>
        public static string TraitName(int id)
        {
            if (id <= 0) return null;
            try
            {
                var key = g.conf.roleCreateCharacter.GetItem(id)?.sc5asd_sd34;
                var s = string.IsNullOrEmpty(key) ? null : GameTool.LS(key);
                if (!string.IsNullOrEmpty(s) && s != key) return s;
            }
            catch { }
            return ((ModLib.Enum.UnitTraitEnum)id).ToString().Replace('_', ' ');
        }

        public static string HobbyName(int id)
        {
            try
            {
                var key = g.conf.roleCreateHobby.GetItem(id)?.name;
                return string.IsNullOrEmpty(key) ? null : GameTool.LS(key);
            }
            catch { return null; }
        }

        /// <summary>The texts of a cultivator the player can see (the name, its sect, interests and traits shown).</summary>
        private static List<string> SeenTexts(WorldUnitBase npc, NpcConcealEvent.View v)
        {
            var pd = npc.data.unitData.propertyData;
            var texts = new List<string>();
            if (v.Name) texts.Add(npc.GetName());
            // its sect is told by its position (hidden below I2 unless bought)
            if (v.Side) texts.Add(SectName(npc));
            if (v.Hobbies) texts.AddRange(Hobbies(npc));
            texts.AddRange(Traits(npc, v));
            return texts;
        }

        public static string SectName(WorldUnitBase npc)
        {
            try { return npc?.data?.school?.GetName(true); }
            catch { return null; }
        }

        /// <summary>The town or sect the unit stands in now (null outside).</summary>
        public static string PlaceName(WorldUnitBase npc)
        {
            try { return npc?.GetMapBuild<MapBuildBase>()?.name; }
            catch { return null; }
        }

        private static IEnumerable<string> Hobbies(WorldUnitBase npc)
        {
            var h = npc.data.unitData.propertyData.hobby;
            if (h == null) yield break;
            for (var i = 0; i < h.Length; i++) yield return HobbyName(h[i]);
        }

        /// <summary>The traits the player sees: outer ones as the NPC info shows them, the inner one at I5 or bought.</summary>
        private static IEnumerable<string> Traits(WorldUnitBase npc, NpcConcealEvent.View v)
        {
            var pd = npc.data.unitData.propertyData;
            var outer = v.Full || v.Traits || v.I == 0 || v.I >= 3 ? 2 : v.I == 2 ? 1 : 0;
            if (outer >= 1) yield return TraitName(pd.outTrait1);
            if (outer >= 2) yield return TraitName(pd.outTrait2);
            if (v.Full || v.Tier(5) || v.Traits) yield return TraitName(pd.inTrait);
        }

        /// <summary>A cultivator matches the query by what the player can see of it only (never by what is hidden).</summary>
        public static bool Matches(WorldUnitBase npc, IntelQuery q)
        {
            var v = NpcConcealEvent.ViewOf(npc);
            if (!string.IsNullOrWhiteSpace(q.Name) && !(v.Name && TextMatches(q.Name, new[] { npc.GetName() }))) return false;
            if (!string.IsNullOrWhiteSpace(q.Hobby) && !(v.Hobbies && TextMatches(q.Hobby, Hobbies(npc)))) return false;
            if (!string.IsNullOrWhiteSpace(q.Trait) && !TextMatches(q.Trait, Traits(npc, v))) return false;
            if (!string.IsNullOrWhiteSpace(q.Keyword) && !TextMatches(q.Keyword, SeenTexts(npc, v))) return false;
            if (!string.IsNullOrWhiteSpace(q.Sect) && !(v.Side && TextMatches(q.Sect, new[] { SectName(npc) }))) return false;
            if (!string.IsNullOrWhiteSpace(q.Place) && !TextMatches(q.Place, new[] { PlaceName(npc) })) return false;
            if (q.Side != 0)
            {
                if (!v.Side) return false;
                var side = MeritEvent.Side(npc);
                if ((q.Side == 1 && side <= 0) || (q.Side == 2 && side != 0) || (q.Side == 3 && side >= 0)) return false;
            }
            if (q.Grade != 0 && (v.Realm == NpcConceal.RealmShown.Unfathomable || npc.GetGradeLvl() != q.Grade)) return false;
            if (q.Sex != 0)
            {
                // the sex is seen on a face (a black silhouette shows none)
                if (v.Portrait == NpcConceal.Portrait.Silhouette) return false;
                if ((q.Sex == 1) != (npc.data.unitData.propertyData.sex == UnitSexType.Man)) return false;
            }
            return true;
        }

        public const int SEARCH_MAX = 100;

        /// <summary>A search of the informants of another place (Place: not the town the player stands in) costs this x.</summary>
        public const int REMOTE_FEE_FACTOR = 2;

        public static bool IsRemote(IntelQuery q)
        {
            if (string.IsNullOrWhiteSpace(q?.Place)) return false;
            var here = Player.GetMapBuild<MapBuildTown>()?.name;
            return string.IsNullOrEmpty(here) || here.IndexOf(q.Place.Trim(), StringComparison.OrdinalIgnoreCase) < 0;
        }

        public static int SearchFee(IntelQuery q) => SearchFee() * (IsRemote(q) ? REMOTE_FEE_FACTOR : 1);

        /// <summary>The living cultivators matching the query (the nearest first), SEARCH_MAX at most.</summary>
        public static List<WorldUnitBase> Search(IntelQuery q)
        {
            var pos = Player.GetUnitPos();
            return (ModMain.Store?.WUnits ?? new WorldUnitBase[0])
                .Where(x => x != null && !x.isDie && !x.IsPlayer())
                .Where(x => { try { return Matches(x, q); } catch { return false; } })
                .OrderBy(x => x.GetUnitPos().CalRange(pos))
                .Take(SEARCH_MAX).ToList();
        }

        // ------------------------------------------------------------------ UI

        /// <summary>The results of a search are open (NPC search window): the NPC info sells information.</summary>
        [JsonIgnore] public static bool IsOpenIntelList { get; private set; }

        private static IntelQuery _lastQuery = new IntelQuery();

        /// <summary>The commission window: the query, the fee, search.</summary>
        public void OpenIntel()
        {
            var town = Player.GetMapBuild<MapBuildTown>();
            if (town == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("wanted_intel_title"));
                var row = ui.FirstRow + 1;
                foreach (var line in TextWrapHelper.WrapChars(GameTool.LS("wanted_intel_desc"), InfoDialog.WRAP_CHARS_LONG))
                    ui.AddText(ui.MidCol, row++, line).Format(null, 14);
                row += 2;
                var q = _lastQuery;
                // two columns: who the cultivator is (left), where it is and its standing (right); a field every 2 rows
                var left = ui.MidCol - FORM_COL;
                var right = ui.MidCol + FORM_COL;
                // 6.6.6: each column of the form on a card (its title, its fields: 4 left, 5 right)
                var dy = MOD_nE7UL2.Helper.InfoPanel.Dy(ui);
                var colW = (ui.Columns[right] - ui.Columns[left]) - 30f;
                foreach (var (c, fields) in new[] { (left, 4), (right, 5) })
                    MOD_nE7UL2.Helper.InfoPanel.Box(ui, ui.Columns[c] - colW / 2f, ui.Rows[row] + dy * 0.8f, colW, ui.Rows[row] - ui.Rows[row + 2 + fields * 2 - 1] + dy * 1.6f, MOD_nE7UL2.Helper.InfoPanel.CARD);
                ui.AddText(left, row, GameTool.LS("wanted_intel_who")).Format(FormHead, 17, FontStyle.Bold);
                ui.AddText(right, row, GameTool.LS("wanted_intel_where")).Format(FormHead, 17, FontStyle.Bold);
                row += 2;
                var top = row;
                UIItemComposite Input(int col, string label, string value) => Field(ui.AddCompositeInput(col - FORM_LABEL, row, GameTool.LS(label), value ?? string.Empty));
                UIItemComposite Select(int col, string label, string[] items, int value) => Field(ui.AddCompositeSelect(col - FORM_LABEL, row, GameTool.LS(label), items, value));
                var name = Input(left, "wanted_intel_name", q.Name); row += 2;
                var keyword = Input(left, "wanted_intel_keyword", q.Keyword); row += 2;
                var hobby = Input(left, "wanted_intel_hobby", q.Hobby); row += 2;
                var trait = Input(left, "wanted_intel_trait", q.Trait); row += 2;
                var bottom = row;
                row = top;
                var sect = Input(right, "wanted_intel_sect", q.Sect); row += 2;
                var place = Input(right, "wanted_intel_place", q.Place); row += 2;
                var side = Select(right, "wanted_intel_side",
                    new[] { GameTool.LS("wanted_intel_any"), GameTool.LS("wanted_intel_righteous"), GameTool.LS("wanted_intel_neutral"), GameTool.LS("wanted_intel_demonic") }, q.Side); row += 2;
                var grades = new List<string> { GameTool.LS("wanted_intel_any") };
                for (var gr = 1; gr <= 10; gr++)
                {
                    string gn = null;
                    try { gn = GameTool.LS(g.conf.roleGrade.GetGradeItem(gr, 1)?.gradeName ?? string.Empty); } catch { }
                    grades.Add(string.IsNullOrEmpty(gn) ? gr.ToString() : gn);
                }
                var grade = Select(right, "wanted_intel_realm", grades.ToArray(), q.Grade); row += 2;
                var sex = Select(right, "wanted_intel_sex",
                    new[] { GameTool.LS("wanted_intel_any"), GameTool.LS("wanted_intel_male"), GameTool.LS("wanted_intel_female") }, q.Sex); row += 2;
                row = Math.Max(row, bottom) + 1;
                IntelQuery Read() => new IntelQuery
                {
                    Name = name.MainComponent.Get()?.ToString(), Keyword = keyword.MainComponent.Get()?.ToString(),
                    Hobby = hobby.MainComponent.Get()?.ToString(), Trait = trait.MainComponent.Get()?.ToString(),
                    Sect = sect.MainComponent.Get()?.ToString(), Place = place.MainComponent.Get()?.ToString(),
                    Side = side.MainComponent.Get().Parse<int>(), Grade = grade.MainComponent.Get().Parse<int>(), Sex = sex.MainComponent.Get().Parse<int>(),
                };
                var searchBtn = ui.AddButton(ui.MidCol, row++, () =>
                {
                    var query = Read();
                    var fee = SearchFee(query);
                    _lastQuery = query;
                    if (query.IsEmpty) { InfoDialog.Msg(GameTool.LS("wanted_intel_title"), GameTool.LS("wanted_intel_empty")); return; }
                    if (Player.GetUnitMoney() < fee) { InfoDialog.Msg(GameTool.LS("wanted_intel_title"), GameTool.LS("enc_nomoney")); return; }
                    Player.AddUnitMoney(-fee);
                    MapBuildPropertyEvent.AddBuildProperty(town, fee);
                    SearchCount++;
                    var found = Search(query);
                    TaoistWindows.CloseMine(true);
                    OpenIntelResults(found);
                }, "{0}").Size(360, 46);
                ui.AddText(ui.MidCol, row + 1, string.Format(GameTool.LS("wanted_intel_fee_rule"), REMOTE_FEE_FACTOR, SEARCH_MAX)).Format(Color.gray, 13);
                // who hunts me (6.6.2): the bounties on the player and their takers
                ui.AddButton(ui.MidCol, row + 3, () => BuyHuntersIntel(), string.Format(GameTool.LS("wanted_intel_hunters_btn"), HuntersIntelPrice())).Size(360, 40);
                // the fee follows the place asked (another town or sect: x REMOTE_FEE_FACTOR)
                searchBtn.SetWork(new UIItemWork
                {
                    Formatter = ActionHelper.WTracedFunc<UIItemBase, object[]>(x => new object[] { string.Format(GameTool.LS("wanted_intel_search"), SearchFee(Read())) }),
                });
                ui.IsAutoUpdate = true;
                ui.AddText(ui.MidCol, ui.LastRow, GameTool.LS("wanted_intel_rule")).Format(Color.gray, 13);
            });
        }

        /// <summary>The form of the commission window: its columns from the middle, a label left of its field; the headers.</summary>
        private const int FORM_COL = 6, FORM_LABEL = 2;
        private static Color FormHead => new Color(0.45f, 0.18f, 0.08f);

        /// <summary>A field of the form: its label bigger, an input wider.</summary>
        private static UIItemComposite Field(UIItemComposite c)
        {
            c.Prefix.Format(null, 15);
            if (c.MainComponent is UIItemInput input)
            {
                input.Size(210f, 30f).Format(Color.black, 14);
                input.Pos(input, 27f, 0f); // wider by 30 px: its left edge 12 px from the label
            }
            else c.MainComponent.Pos(c.MainComponent, 12f, 0f);
            return c;
        }

        /// <summary>The cultivators found (NPC search window); a click opens the NPC info with the information for sale.</summary>
        public void OpenIntelResults(List<WorldUnitBase> found)
        {
            var ui = g.ui.OpenUISafe<UINPCSearch>(UIType.NPCSearch);
            ui.InitData(new Vector2Int(0, 0));
            ui.units = found.ToIl2CppList();
            IsOpenIntelList = true;
            ui.UpdateUI();
            var cover = new UICover<UINPCSearch>(ui);
            cover.AddText(cover.MidCol, cover.FirstRow + 2, found.Count == 0 ? GameTool.LS("wanted_intel_none") : string.Format(GameTool.LS("wanted_intel_found"), found.Count)).Format(Color.white, 18);
        }

        /// <summary>NPC info opened from the results: a button a piece of information not known yet, and the location.</summary>
        private void ShowIntelShop(UIBase uiBase)
        {
            var cover = new UICover<UINPCInfo>(uiBase);
            var npc = cover.UI.unit;
            if (npc == null || npc.IsPlayer()) return;
            NpcInfoBar.Button(cover, () => OpenIntelShop(npc), GameTool.LS("wanted_intel_shop_btn"));
        }

        /// <summary>The pieces sold, in the order of the window.</summary>
        public static readonly IntelFlag[] SOLD = { IntelFlag.Name, IntelFlag.Realm, IntelFlag.Side, IntelFlag.Hobbies, IntelFlag.Traits, IntelFlag.Skills };

        /// <summary>The player knows that piece already (from its own view or bought).</summary>
        public static bool Knows(NpcConcealEvent.View v, IntelFlag f)
        {
            switch (f)
            {
                case IntelFlag.Name: return v.Name;
                case IntelFlag.Realm: return v.Realm == NpcConceal.RealmShown.Full;
                case IntelFlag.Side: return v.Side;
                case IntelFlag.Hobbies: return v.Hobbies;
                case IntelFlag.Traits: return v.Full || v.Traits || (v.Tier(5) && v.I >= 3);
                case IntelFlag.Skills: return v.Skills;
                default: return false;
            }
        }

        /// <summary>
        /// The informants' window of a cultivator: each piece of its NPC info, known (grey) or for sale (a button with its
        /// price), and where it was seen last. A purchase opens the NPC info again (its masks follow) and this window over it.
        /// </summary>
        public void OpenIntelShop(WorldUnitBase npc)
        {
            if (npc == null) return;
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("wanted_intel_shop"));
                var row = ui.FirstRow + 2;
                var v = NpcConcealEvent.ViewOf(npc);
                ui.AddText(ui.MidCol, row++, string.Format(GameTool.LS("wanted_intel_shop_desc"), NpcConcealEvent.NameOf(npc), Player.GetUnitMoney())).Format(null, 16);
                row++;
                foreach (var f in SOLD)
                {
                    var ff = f;
                    var kind = GameTool.LS("wanted_intel_kind_" + f.ToString().ToLowerInvariant());
                    if (Knows(v, f))
                    {
                        ui.AddText(ui.MidCol, row, string.Format(GameTool.LS("wanted_intel_known"), kind)).Format(Color.gray, 15);
                        row += 2;
                        continue;
                    }
                    var price = IntelPrice(npc, f);
                    var b = ui.AddButton(ui.MidCol, row, () => { if (Buy(npc, ff, price)) Reopen(npc); }, string.Format(GameTool.LS("wanted_intel_buy_" + f.ToString().ToLowerInvariant()), price)).Size(320, 36);
                    if (Player.GetUnitMoney() < price) b.SetEnable(false);
                    row += 2;
                }
                // where it was seen: only once its name is known (the informants must know whom to follow)
                if (!CanBuyLocation(npc))
                {
                    ui.AddText(ui.MidCol, row, GameTool.LS("wanted_intel_location_need_name")).Format(Color.gray, 15);
                    return;
                }
                // the last location bought: exact for 3 months, then stale (grey)
                var seen = SeenLine(npc);
                if (seen != null)
                {
                    ui.AddText(ui.MidCol, row, seen.Value.text).Format(seen.Value.fresh ? new Color(0.1f, 0.35f, 0.3f) : Color.gray, 14);
                    row += 2;
                }
                var where = IntelPrice(npc, IntelFlag.None);
                var lb = ui.AddButton(ui.MidCol, row, () => BuyLocation(npc, where), string.Format(GameTool.LS("wanted_intel_buy_location"), where)).Size(320, 36);
                if (Player.GetUnitMoney() < where) lb.SetEnable(false);
            });
        }

        /// <summary>After a purchase: the NPC info again (its masks follow the view), the informants' window over it.</summary>
        private void Reopen(WorldUnitBase npc)
        {
            TaoistWindows.CloseMine(true);
            var info = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
            if (info != null) g.ui.CloseUI(info);
            OpenNpcInfo(npc);
            OpenIntelShop(npc);
        }

        /// <summary>Buys a piece of information: kept (NpcConcealEvent shows it from now on); a name: the NPC is known.</summary>
        public bool Buy(WorldUnitBase npc, IntelFlag f, long price, UIBase window = null)
        {
            if (npc == null || Player.GetUnitMoney() < price) return false;
            Player.AddUnitMoney((int)-Math.Min(int.MaxValue, price));
            var town = Player.GetMapBuild<MapBuildTown>();
            if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, price);
            var id = npc.GetUnitId();
            Intel[id] = (Intel.TryGetValue(id, out var cur) ? cur : 0) | (int)f;
            if (f == IntelFlag.Name) NpcConcealEvent.Greet(npc);
            TaoistLogEvent.Log("log_wanted_intel", NpcConcealEvent.NameOf(npc), GameTool.LS("wanted_intel_kind_" + f.ToString().ToLowerInvariant()), price);
            // the window again: the masks follow the view (NpcConcealEvent), the shop loses the button bought
            if (window != null) { g.ui.CloseUI(window); OpenNpcInfo(npc); }
            return true;
        }

        /// <summary>Where the cultivator was seen last: the town or the place nearest, the distance and the direction.</summary>
        /// <summary>Where a cultivator was seen is sold only once its name is known.</summary>
        public static bool CanBuyLocation(WorldUnitBase npc) => npc != null && NpcConcealEvent.ViewOf(npc).Name;

        public bool BuyLocation(WorldUnitBase npc, long price)
        {
            if (!CanBuyLocation(npc) || Player.GetUnitMoney() < price) return false;
            Player.AddUnitMoney((int)-Math.Min(int.MaxValue, price));
            var town = Player.GetMapBuild<MapBuildTown>();
            if (town != null) MapBuildPropertyEvent.AddBuildProperty(town, price);
            var at = npc.GetUnitPos();
            var near = npc.GetMapBuild<MapBuildBase>()?.name ?? TownOf(npc)?.name ?? "?";
            var dist = at.CalRange(Player.GetUnitPos());
            NoteSeen(npc, near);
            InfoDialog.Msg(GameTool.LS("wanted_intel_title"), string.Format(GameTool.LS("wanted_intel_location"), NpcConcealEvent.NameOf(npc), near, at.x, at.y, dist));
            TaoistLogEvent.Log("log_wanted_intel", NpcConcealEvent.NameOf(npc), GameTool.LS("wanted_intel_kind_location"), price);
            return true;
        }

        private static void OpenNpcInfo(WorldUnitBase npc)
        {
            try
            {
                var info = g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo);
                info.InitData(npc, false);
            }
            catch (Exception ex) { DebugHelper.WriteIgnoredError("WantedEvent.OpenNpcInfo", ex); }
        }
    }
}
