using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info (design docs/Taoist/09-NpcInfo-Concealment-Draft.md, step 1): the NPC info window shows a NPC by
    /// what the player can perceive of it (NpcConceal: realm gap dR, perception gap D) and by how close they are
    /// (intimacy tier I, greeted or not):
    /// - portrait: darkened / black silhouette when the NPC is 2 / 3 big realms above, for a stranger or an enemy only
///   (an acquaintance, I2, is always seen; the God Eye shows it);
    /// - name: only once greeted (a chat), else "Unknown cultivator"; the wanted list and the player's sect show it;
    /// - realm, numbers (exact / first digit / hidden), Taoist path levels (NpcInfoBar.Path) by D;
    /// - standing, traits, hobbies, destinies, log, family, relations, Taoist Mind tab by I.
    /// Full view: family, spouse, master / disciples, sworn siblings, the team, the guardians of the player's towns, dead
    /// units, S&amp;M "No hidden NPC info", the autotests (TestFullView). The hire / market lists are masked like the others.
/// Anonymous view (<see cref="View.Anonymous"/>): the anonymous part of the market (VIP market, offers on an anonymous
/// listing of the player): the merchant guild stands between them, nobody is seen.
    /// </summary>
    [Cache(ModConst.NPC_CONCEAL_EVENT)]
    public partial class NpcConcealEvent : ModEvent
    {
        public static NpcConcealEvent Instance { get; set; }

        /// <summary>The NPCs the player has greeted (their name is known).</summary>
        public HashSet<string> Known { get; set; } = new HashSet<string>();
        /// <summary>The NPCs the player knew before this feature (an intimacy with them) were added once.</summary>
        public bool KnownMigrated { get; set; }

        /// <summary>Autotests: every NPC in full view (the tests of the other features read the NPC info).</summary>
        public static bool TestFullView { get; set; }
        /// <summary>Autotests: the view of every NPC forced (TG-96 checks the window for each tier).</summary>
        public static View TestView { get; set; }

        public override bool OnCacheHandler() => !(SMLocalConfigsEvent.Instance?.Configs?.NoNpcConceal ?? false);
        public static bool Enabled => Instance != null && !(SMLocalConfigsEvent.Instance?.Configs?.NoNpcConceal ?? false);
        private static WorldUnitBase Player => g.world.playerUnit;

        // ------------------------------------------------------------------ the view of a NPC

        /// <summary>What the player sees of a NPC.</summary>
        public class View
        {
            public bool Full, GodEye, Close, Known, PublicName;
            public int DR, D, I;
            /// <summary>What the player bought of the NPC (the information commission of the bounty board: WantedEvent.IntelFlag).</summary>
            public int Intel;
            public bool Bought(WantedEvent.IntelFlag f) => (Intel & (int)f) != 0;
            public NpcConceal.Num Num => Full ? NpcConceal.Num.Exact : NpcConceal.NumOf(D);
            public NpcConceal.RealmShown Realm => Full || Bought(WantedEvent.IntelFlag.Realm) ? NpcConceal.RealmShown.Full : NpcConceal.RealmOf(D);
            /// <summary>Standing (Righteous / Demonic) and position: an acquaintance (I2) or bought.</summary>
            public bool Side => Tier(2) || Bought(WantedEvent.IntelFlag.Side);
            /// <summary>Interests: I3 or bought.</summary>
            public bool Hobbies => Tier(3) || Bought(WantedEvent.IntelFlag.Hobbies);
            /// <summary>Every trait (inner and outer): I5 for the inner one, or bought.</summary>
            public bool Traits => Bought(WantedEvent.IntelFlag.Traits);
            /// <summary>Every skill: I5 or bought.</summary>
            public bool Skills => Full || Tier(5) || Bought(WantedEvent.IntelFlag.Skills);
            /// <summary>The realm gap hides the face of a stranger or an enemy only (I &lt;= 1): an acquaintance is seen.</summary>
            public NpcConceal.Portrait Portrait => Full || I >= 2 ? NpcConceal.Portrait.Clear : NpcConceal.PortraitOf(DR, GodEye);
            public bool Name => Full || Known || PublicName;
            public bool Tier(int i) => Full || I >= i;
            public static View All => new View { Full = true, Known = true, I = 5, D = 99 };
            /// <summary>Nobody seen (the anonymous market): a silhouette, no name, nothing of the realm.</summary>
            public static View Anonymous => new View { DR = -99, D = -99, I = 1 };
        }

        /// <summary>Full view: the people close to the player, the dead, the lists that need the info, the feature off.</summary>
        public static bool IsFullView(WorldUnitBase npc)
        {
            if (!Enabled || TestFullView || npc == null || npc.isDie || npc.IsPlayer()) return true;
            var p = Player;
            var id = npc.GetUnitId();
            var rel = p.data.allUnitRelation;
            if (rel != null && rel.ContainsKey(id) && rel[id] != UnitRelationType.None) return true;
            if (FamilyEvent.IsFamilyOfPlayer(npc) || HirePeopleEvent.IsTeam(p, npc)) return true;
            if (MapBuildPropertyEvent.IsTownGuardian(npc))
            {
                var town = MapBuildPropertyEvent.GetGuardTown(npc);
                if (town != null && MapBuildPropertyEvent.IsTownMaster(town, p)) return true;
            }
            return false;
        }

        public static View ViewOf(WorldUnitBase npc)
        {
            if (TestView != null && npc != null && !npc.IsPlayer()) return TestView;
            if (!Enabled || TestFullView || npc == null || npc.IsPlayer()) return View.All;
            if (RealMarketEvent3.IsAnonymousView) return View.Anonymous;
            if (IsFullView(npc)) return View.All;
            var p = Player;
            var v = new View();
            v.DR = NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl()) - NpcConceal.Realm(npc.GetGradeLvl(), npc.GetPhaseLvl());
            var senseLvl = SpiritSenseEvent.Level(p);
            var pp = p.GetUnitPos();
            var np = npc.GetUnitPos();
            v.Close = Math.Max(Math.Abs(pp.x - np.x), Math.Abs(pp.y - np.y)) <= SpiritSenseEvent.ScanRange(senseLvl);
            var perception = NpcConceal.Perception(senseLvl,
                p.GetDynProperty(UnitDynPropertyEnum.Talent).value - npc.GetDynProperty(UnitDynPropertyEnum.Talent).value,
                p.GetDynProperty(UnitDynPropertyEnum.Luck).value - npc.GetDynProperty(UnitDynPropertyEnum.Luck).value,
                PlayerLowSp, PlayerLowMp)
                - (IsSenseWounded ? NpcConceal.WOUNDED_SENSE : 0);
            var concealment = NpcConceal.Concealment(SpiritSenseEvent.Level(npc), DaoHeartEvent.Level(npc), BattleEvent.enemyInTraits.Contains(npc.data.unitData.propertyData.inTrait),
                NpcConceal.NpcTalisman(ArtisanEvent.Rank(npc, ArtisanEvent.Craft.Talisman)));
            v.D = NpcConceal.D(v.DR, perception, concealment, v.Close);
            v.I = NpcConceal.IntimTier(npc.data.unitData.relationData.GetIntim(p));
            v.Known = Instance != null && Instance.Known.Contains(npc.GetUnitId());
            v.PublicName = WantedEvent.IsOpenWantedList || SameSect(p, npc);
            v.GodEye = GodArtifactHelper.IsEnabledGodEye() && !GodArtifactHelper.IsGodEyeDamaged();
            v.Intel = WantedEvent.IntelOf(npc);
            return v;
        }

        /// <summary>
        /// Low focus / energy of the player, read again after LOW_CACHE_SECONDS: the current Sp / Mp of the player are slow to
        /// read (DynInt.value runs the modifiers of SpMax / MpMax: 1-3 ms a read, measured by TI-18), and ViewOf runs for
        /// every masked text of the NPC info, every 100 ms while it is open (60 -> 20 fps in a report).
        /// </summary>
        private const float LOW_CACHE_SECONDS = 1f;
        private static float _lowAt = float.MinValue;
        private static bool _lowSp, _lowMp;

        private static bool PlayerLowSp { get { ReadPlayerLow(); return _lowSp; } }
        private static bool PlayerLowMp { get { ReadPlayerLow(); return _lowMp; } }

        private static void ReadPlayerLow()
        {
            var now = Time.realtimeSinceStartup;
            if (now - _lowAt >= 0f && now - _lowAt < LOW_CACHE_SECONDS) return;
            var p = Player;
            _lowSp = Low(p, UnitDynPropertyEnum.Sp, UnitDynPropertyEnum.SpMax);
            _lowMp = Low(p, UnitDynPropertyEnum.Mp, UnitDynPropertyEnum.MpMax);
            _lowAt = now;
        }

        /// <summary>The focus / energy of the player read again at the next ViewOf (a new NPC info window, tests that set them).</summary>
        public static void ForgetPlayerLow() => _lowAt = float.MinValue;

        private static bool Low(WorldUnitBase w, UnitDynPropertyEnum cur, UnitDynPropertyEnum max)
        {
            var m = w.GetDynProperty(max).value;
            return m > 0 && w.GetDynProperty(cur).value < m * NpcConceal.LOW_RATIO;
        }

        private static bool SameSect(WorldUnitBase a, WorldUnitBase b)
        {
            var sa = a.data.school?.schoolNameID;
            return !string.IsNullOrEmpty(sa) && sa == b.data.school?.schoolNameID;
        }

        /// <summary>A line of the Paths block (NpcInfoBar.Path) is shown at D >= minD.</summary>
        public static bool ShowPath(WorldUnitBase npc, int minD)
        {
            var v = ViewOf(npc);
            return v.Full || v.D >= minD;
        }

        /// <summary>A text of numbers of the NPC info, masked as the numbers of that NPC (UIEvent: the +Hp / +Mp texts).</summary>
        public static string Mask(WorldUnitBase npc, string text) => NpcConceal.Mask(text, ViewOf(npc).Num);

        /// <summary>The player greeted the NPC (a chat): its name is known from now on.</summary>
        public static void Greet(WorldUnitBase npc)
        {
            if (Instance == null || npc == null || npc.IsPlayer()) return;
            Instance.Known.Add(npc.GetUnitId());
        }

        // ------------------------------------------------------------------ events

        /// <summary>Old saves: the NPCs the player already has an intimacy with are known.</summary>
        public override void OnLoadGame()
        {
            base.OnLoadGame();
            MigrateKnown();
        }

        /// <summary>Once a save: the NPCs in the player's intimacy list are known. Returns the NPCs added.</summary>
        public int MigrateKnown()
        {
            if (KnownMigrated) return 0;
            var n = 0;
            var intims = Player?.data?.unitData?.relationData?.intimToUnit;
            if (intims != null)
                foreach (var kv in intims)
                    if (Known.Add(kv.Key)) n++;
            KnownMigrated = true;
            return n;
        }

        private static UIItemBase _bornHidden, _addHidden;

        /// <summary>NPC info: the masks (after the other events: order 6035), again every 100 ms and after the game's UpdateUI (NpcConcealPatches).</summary>
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.FateFeature.uiName)
            {
                AddFateButton(e);
                return;
            }
            if (e.uiType.uiName != UIType.NPCInfo.uiName) return;
            var ui = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
            if (ui?.unit == null || ui.unit.IsPlayer()) return;
            // a new window: the objects of the last one are gone (their pointers may be reused)
            _tabsOff.Clear(); _standOff.Clear(); _iconsOff.Clear(); _colors.Clear(); _rayOff.Clear(); _names.Clear(); _lastSig = null;
            ForgetPlayerLow();
            if (Backfire(ui)) return;
            var cover = new UICover<UINPCInfo>(ui);
            var p = ui.uiProperty;
            _bornHidden = cover.AddText(0, 0, GameTool.LS("conceal_hidden")).Align(TextAnchor.MiddleCenter).Format(Color.gray, 16)
                .SetParentTransform(p.textBornLuckTitle.transform.parent).Pos(p.textBornLuckTitle, 0, -44);
            _addHidden = cover.AddText(0, 0, GameTool.LS("conceal_hidden")).Align(TextAnchor.MiddleCenter).Format(Color.gray, 16)
                .SetParentTransform(p.textAddLuckTitle.transform.parent).Pos(p.textAddLuckTitle, 0, -44);
            cover.UIWork = new UICustomWork { UpdateAct = _ => Apply(ui) };
            cover.IsAutoUpdate = true;
            Apply(ui);
        }

        /// <summary>The market of a town closed: its talismans back into the stock of the month (TakeOutOfMarket).</summary>
        public override void OnCloseUIEnd(CloseUIEnd e)
        {
            base.OnCloseUIEnd(e);
            if (e.uiType.uiName == UIType.TownMarketBuy.uiName) TakeOutOfMarket();
            if (e.uiType.uiName == UIType.NPCInfoPreview.uiName) ClosePreview();
        }

        // ------------------------------------------------------------------ masks

        // properties, not static fields: a field of a Unity struct makes the class unloadable outside the game (unit tests)
        private static Color DARK => new Color(0.3f, 0.3f, 0.3f, 1f);
        private static Color SILHOUETTE => new Color(0f, 0f, 0f, 1f);

        /// <summary>Masks the NPC info window of a NPC (idempotent: called again and again).</summary>
        public static void Apply(UINPCInfo ui)
        {
            try
            {
                var npc = ui?.unit;
                if (npc == null || npc.IsPlayer()) return;
                var v = ViewOf(npc);
                // the view changed while the window is open (a greeting, the intimacy, a test): the game draws its texts
                // again (the masks are not undone one by one), its UpdateUI postfixes mask them by the new view
                var sig = Signature(ui, v);
                if (_lastSig != null && _lastSig != sig && !_redrawing)
                {
                    _lastSig = sig;
                    Redraw(ui);
                    return;
                }
                _lastSig = sig;
                ApplyLeft(ui, v);
                ApplyStats(ui, v, npc);
                ApplyTabs(ui, v);
                ApplySkills(ui, v, npc);
                ApplyItems(ui, v);
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine(ex);
            }
        }

        private static string _lastSig;
        private static bool _redrawing;

        /// <summary>What the masks of a window depend on (the window, its unit and the view).</summary>
        private static string Signature(UINPCInfo ui, View v) =>
            $"{ui.Pointer}|{ui.unit?.GetUnitId()}|{v.Full}|{v.GodEye}|{v.Known}|{v.PublicName}|{v.DR}|{v.D}|{v.I}|{v.Intel}";

        /// <summary>The game draws the panels of the window again (their postfixes apply the masks of the new view).</summary>
        private static void Redraw(UINPCInfo ui)
        {
            _redrawing = true;
            try
            {
                // (the objects this event hid stay tracked: Apply shows them again when the new view allows it)
                // the panel of a tab not shown stays hidden: UpdateUI of the game shows its root (the skills were drawn
                // over the Stats tab)
                Redraw(ui.uiUnitInfo?.goGroupRoot, () => ui.uiUnitInfo.UpdateUI());
                Redraw(ui.uiProperty?.goGroupRoot, () => ui.uiProperty.UpdateUI());
                Redraw(ui.uiSkill?.goGroupRoot, () => ui.uiSkill.UpdateUI());
                Redraw(ui.uiProp?.goGroupRoot, () => ui.uiProp.UpdateUI());
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
            finally { _redrawing = false; }
            Apply(ui);
        }

        /// <summary>A panel drawn again, shown or hidden as it was (null root: not built, nothing to draw).</summary>
        private static void Redraw(GameObject root, Action update)
        {
            if (root == null) return;
            var was = root.activeSelf;
            update();
            if (root.activeSelf != was) root.SetActive(was);
        }

        private static string Hidden => GameTool.LS("conceal_hidden");

        private static void ApplyLeft(UINPCInfo ui, View v)
        {
            var info = ui.uiUnitInfo;
            if (info.rimgUnit != null)
            {
                var c = v.Portrait == NpcConceal.Portrait.Clear ? PortraitTint(ui.unit, v) : v.Portrait == NpcConceal.Portrait.Dark ? DARK : SILHOUETTE;
                if (info.rimgUnit.color != c) info.rimgUnit.color = c;
            }
            // standing (Righteous / Demonic): told only to an acquaintance (I2), never to a stranger or an enemy
            if (!v.Side)
            {
                SetText(info.textStand1, NpcConceal.Mask(info.textStand1?.text, NpcConceal.Num.Hidden));
                SetText(info.textStand2, NpcConceal.Mask(info.textStand2?.text, NpcConceal.Num.Hidden));
            }
            // the bar tells the balance (its fill against its background): the whole bar hidden with the numbers
            SetActive(info.sliStand?.fillRect?.gameObject, v.Side);
            StandBar(info.sliStand, v.Side);
        }

        /// <summary>The images of the standing bar this event turned off (shown again only by it).</summary>
        private static readonly HashSet<IntPtr> _standOff = new HashSet<IntPtr>();

        /// <summary>Shows / hides the images of the standing bar (its texts stay: they show "???").</summary>
        private static void StandBar(Slider bar, bool show)
        {
            if (bar == null) return;
            foreach (var img in bar.GetComponentsInChildren<Image>(true))
            {
                if (show)
                {
                    if (_standOff.Remove(img.Pointer)) img.enabled = true;
                }
                else if (img.enabled)
                {
                    img.enabled = false;
                    _standOff.Add(img.Pointer);
                }
            }
        }

        /// <summary>Rows of the personal info (goInfoRoot): name, sect, race, position, sex, realm, charisma, reputation, interests.</summary>
        private const int ROW_NAME = 0, ROW_POSITION = 3, ROW_REALM = 5, ROW_INTERESTS = 8;

        private static void ApplyStats(UINPCInfo ui, View v, WorldUnitBase npc)
        {
            var p = ui.uiProperty;
            var rows = p.goInfoRoot?.transform;
            if (rows != null)
            {
                if (!v.Name) SetText(Row(rows, ROW_NAME), GameTool.LS("conceal_unknown"));
                if (!v.Side) SetText(Row(rows, ROW_POSITION), Hidden);
                if (v.Realm != NpcConceal.RealmShown.Full)
                    SetText(Row(rows, ROW_REALM), v.Realm == NpcConceal.RealmShown.BigRealm ? GameTool.LS(npc.GetGradeConf()?.gradeName ?? string.Empty) : GameTool.LS("conceal_unfathomable"));
                if (!v.Hobbies) SetText(Row(rows, ROW_INTERESTS), Hidden);
                SetActive(p.goHobbyRoot, v.Hobbies);
            }
            // traits: outer ones from I0 (an enemy shows them) / I2 (the first) / I3 (both); the inner one at I5 only
            if (!v.Tier(5) && !v.Traits) SetText(p.textInTrait2, Hidden);
            var outer = v.Full || v.Traits || v.I == 0 || v.I >= 3 ? 2 : v.I == 2 ? 1 : 0;
            if (outer == 0)
            {
                SetText(p.textOutTraitA2, Hidden);
                SetText(p.textOutTraitA2_En, Hidden);
            }
            if (outer < 2)
            {
                SetActive(p.btnOutTraitB?.gameObject, false);
                SetActive(p.btnOutTraitB_En?.gameObject, false);
            }
            // destinies: acquired from I3, born from I4; the constitutions by their own rule (NpcConcealEvent.Body.cs)
            // (the game may point both language fields at the same list: each list once, or the "special body" line is taken twice)
            var special = false;
            var born = ShowFates(p.goBornLuckRoot, v.Tier(4), v, npc, ref special)
                | (p.goBornLuckRoot_En != p.goBornLuckRoot && ShowFates(p.goBornLuckRoot_En, v.Tier(4), v, npc, ref special));
            var added = ShowFates(p.goAddLuckRoot, v.Tier(3), v, npc, ref special)
                | (p.goAddLuckRoot_En != p.goAddLuckRoot && ShowFates(p.goAddLuckRoot_En, v.Tier(3), v, npc, ref special));
            SetActive(_bornHidden, !v.Tier(4) && !born);
            SetActive(_addHidden, !v.Tier(3) && !added);
            // numbers of the stats tables (Text2: the value, Text3: its bonus)
            if (v.Num != NpcConceal.Num.Exact)
                foreach (var go in new[] { p.goItem1, p.goItem2, p.goItem4, p.goItem5, p.goItem6, p.goItem7, p.goItem7_En, p.goItem8, p.goItem8_En })
                {
                    if (go == null) continue;
                    foreach (var t in go.GetComponentsInChildren<Text>(true))
                        if (t.name == "Text2" || t.name == "Text3")
                            SetText(t, NpcConceal.Mask(t.text, v.Num));
                }
        }

        private static void ApplyTabs(UINPCInfo ui, View v)
        {
            // the life log: "with me" only below I3
            var log = ui.uiLog?.tglWithMe;
            if (log != null)
            {
                var forced = !v.Tier(3);
                if (forced && !log.isOn) log.isOn = true;
                if (log.interactable == forced) log.interactable = !forced;
            }
            // the period of the log: the last 5 years at I3, 20 at I4, all at I5 (the years of the game, the newest last:
            // the button to older years stops at the limit)
            var years = v.Tier(5) ? int.MaxValue : v.Tier(4) ? NpcConceal.LOG_YEARS_I4 : NpcConceal.LOG_YEARS_I3;
            var l = ui.uiLog;
            if (l?.btnTimeLeft1 != null && l.allTime != null)
            {
                var first = years == int.MaxValue ? 0 : Math.Max(0, l.allTime.Count - years);
                var older = l.curYearIndex > first;
                if (l.btnTimeLeft1.interactable != older) l.btnTimeLeft1.interactable = older;
            }
            Tab(ui, ui.tglTitle5, v.Tier(2));   // family tree: the spouse at I2, the whole tree from I3
            if (v.Tier(2)) FamilyItems(ui, !v.Tier(3));
            Tab(ui, ui.tglTitle6, v.Tier(4));   // friends / enemies
            Tab(ui, ui.tglTitle7, v.Tier(5));   // Taoist Mind: never by perception
        }

        /// <summary>The family tree: an acquaintance shows only its spouse (a marriage is known to all), from I3 everyone
        /// (the ones hidden before shown again).</summary>
        private static void FamilyItems(UINPCInfo ui, bool spouseOnly)
        {
            var root = ui.uiRelation1?.goView?.transform;
            if (root == null) return;
            var spouseId = FamilyEvent.Spouse(ui.unit);
            var spouse = string.IsNullOrEmpty(spouseId) ? null : FamilyEvent.Unit(spouseId)?.GetName();
            var self = ui.unit.GetName();
            // a relative: an item with its "Name" text (the templates of the game, off, are left alone)
            foreach (var text in root.GetComponentsInChildren<Text>(true))
            {
                if (text.name != "Name") continue;
                var item = text.transform.parent.gameObject;
                if (!item.activeSelf && !_iconsOff.Contains(item.Pointer)) continue;
                Icon(item, !spouseOnly || text.text == self || spouse != null && text.text == spouse);
            }
        }

        /// <summary>The tabs this event turned off (shown again only by it: other events turn tabs off too, e.g. the wanted list).</summary>
        private static readonly HashSet<IntPtr> _tabsOff = new HashSet<IntPtr>();

        private static void Tab(UINPCInfo ui, Toggle tgl, bool show)
        {
            if (tgl == null || tgl.gameObject.activeSelf == show) return;
            if (show)
            {
                if (_tabsOff.Remove(tgl.Pointer)) tgl.gameObject.SetActive(true);
                return;
            }
            if (tgl.isOn && ui.tglTitle1 != null)
            {
                tgl.isOn = false;
                ui.tglTitle1.isOn = true;
                // the panel of the tab hidden goes too (the game shows it from the toggle; Stats shown again)
                if (tgl == ui.tglTitle2 && ui.uiSkill?.goGroupRoot != null) ui.uiSkill.goGroupRoot.SetActive(false);
                if (ui.uiProperty?.goGroupRoot != null) ui.uiProperty.goGroupRoot.SetActive(true);
            }
            tgl.gameObject.SetActive(false);
            _tabsOff.Add(tgl.Pointer);
        }

        private static Text Row(Transform rows, int index) =>
            index < rows.childCount ? rows.GetChild(index).Find("Text2")?.GetComponent<Text>() : null;

        private static void SetText(Text t, string s)
        {
            if (t != null && s != null && t.text != s) t.text = s;
        }

        /// <summary>
        /// A text of ours: the game draws a window opened again before OnOpenUIEnd makes its texts, those of the last window
        /// are destroyed then ("?." does not see it: get_gameObject threw, crash reports 51 / 52).
        /// </summary>
        private static void SetActive(UIItemBase item, bool on)
        {
            var comp = item?.Component;
            if (comp != null) SetActive(comp.gameObject, on);
        }

        private static void SetActive(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

    }
}
