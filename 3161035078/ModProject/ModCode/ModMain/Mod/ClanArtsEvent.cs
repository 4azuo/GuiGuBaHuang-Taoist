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
using static MOD_nE7UL2.Helper.ClanArtsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The arts of a clan (6.6.0): six places in a pyramid 1 / 2 / 3 (ClanArtsRules) where the head sets techniques of
    /// its own: the first learnt by the head only, the next two by the elders (ClanElderEvent) and the head, the last
    /// three by every member (ClanEvent.Members) and the elders.
    /// - The player head sets them in the window (Clans window of the town: "Clan Arts"); an NPC head sets its strongest
    ///   techniques every year (Arrange).
    /// - Every year an NPC of the clan learns, at LEARN_CHANCE, an art of its rows stronger than the technique of that
    ///   type it uses (and uses it); a child of the clan grown up (16, FamilyEvent.GrowUp) learns the arts of the last
    ///   row stronger than its own and uses them as its default techniques.
    /// - The player learns an art of its rows in the window (a click on it).
    /// - A succession (ClanEvent.Transfer): the arts go to the new head.
    /// </summary>
    [Cache(ModConst.CLAN_ARTS_EVENT)]
    public class ClanArtsEvent : ModEvent
    {
        public static ClanArtsEvent Instance { get; set; }

        /// <summary>Chance (%) a year an NPC of a clan learns an art of its rows stronger than its own.</summary>
        public const float LEARN_CHANCE = 10f;

        /// <summary>The arts of the clans: head id -> SLOTS places (null: empty).</summary>
        public Dictionary<string, ArtSlot[]> Arts { get; set; } = new Dictionary<string, ArtSlot[]>();

        public static bool Enabled => Instance != null && ClanEvent.Conf.Enabled;

        private static WorldUnitBase Player => g.world.playerUnit;
        private static bool Alive(WorldUnitBase u) => u != null && !u.isDie;

        /// <summary>The places of a clan (created empty).</summary>
        public static ArtSlot[] Of(string head)
        {
            if (Instance == null || string.IsNullOrEmpty(head)) return new ArtSlot[SLOTS];
            if (!Instance.Arts.TryGetValue(head, out var a) || a == null || a.Length != SLOTS)
            {
                var b = new ArtSlot[SLOTS];
                if (a != null) for (var i = 0; i < Math.Min(SLOTS, a.Length); i++) b[i] = a[i];
                Instance.Arts[head] = a = b;
            }
            return a;
        }

        // ------------------------------------------------------------------ the clan of a unit

        /// <summary>The heads of every clan of the world.</summary>
        public static IEnumerable<string> AllHeads() => (ModMain.Store?.Towns ?? new MapBuildTown[0]).SelectMany(ClanEvent.Heads).Distinct();

        public static bool IsElderOf(WorldUnitBase u, string head) => u != null && ClanElderEvent.Instance != null && ClanElderEvent.PostOf(u.GetUnitId())?.Head == head;

        /// <summary>The clan of a unit (its head id; null: none): its own as head, else the one it guards as elder, else
        /// the one it is a member of.</summary>
        public static string ClanOf(WorldUnitBase u)
        {
            if (!Alive(u)) return null;
            var heads = AllHeads().ToList();
            var id = u.GetUnitId();
            if (heads.Contains(id)) return id;
            var post = ClanElderEvent.Instance == null ? null : ClanElderEvent.PostOf(id);
            if (post != null && heads.Contains(post.Head)) return post.Head;
            return heads.FirstOrDefault(h => ClanEvent.Members(FamilyEvent.Unit(h)).Any(m => m.GetUnitId() == id));
        }

        /// <summary>May the unit learn the art of this place of this clan?</summary>
        public static bool MayLearn(WorldUnitBase u, string head, int slot)
        {
            if (!Alive(u) || head == null) return false;
            var isHead = u.GetUnitId() == head;
            var elder = IsElderOf(u, head);
            var member = isHead || ClanEvent.Members(FamilyEvent.Unit(head)).Any(m => m.GetUnitId() == u.GetUnitId());
            return ClanArtsRules.MayLearn(TierOf(slot), isHead, elder, member);
        }

        // ------------------------------------------------------------------ techniques

        /// <summary>The techniques a unit knows, as arts (its own: the places of an NPC head).</summary>
        public static List<ArtSlot> Known(WorldUnitBase u)
        {
            var rs = new List<ArtSlot>();
            if (u == null) return rs;
            foreach (var m in u.GetActionMartials())
            {
                var md = m.Value?.data?.To<DataProps.MartialData>();
                if (md?.martialInfo == null) continue;
                rs.Add(new ArtSlot { Type = (int)md.martialType, BaseId = md.baseID, Grade = md.martialInfo.grade, Level = md.martialInfo.level, Name = NameOf(m.Value?.data, md) });
            }
            return rs;
        }

        /// <summary>The technique of a type the unit uses now (equipped), as an art (null: none).</summary>
        /// <summary>The name of a technique as the game shows it (the name of its item; the key of its martial info was empty
        /// for the techniques of the NPCs: TG-113 showed places with a grade and no name).</summary>
        public static string NameOf(DataProps.PropsData p, DataProps.MartialData md)
        {
            string n = null;
            try { n = p?.propsInfoBase?.name; } catch { }
            if (string.IsNullOrEmpty(n) && !string.IsNullOrEmpty(md?.martialInfo?.name)) n = GameTool.LS(md.martialInfo.name);
            return string.IsNullOrEmpty(n) ? "?" : n;
        }

        public static ArtSlot InUse(WorldUnitBase u, MartialType type)
        {
            var md = type == MartialType.SkillLeft ? u.GetMartialAttack() : type == MartialType.Step ? u.GetMartialStep()
                : type == MartialType.SkillRight ? u.GetMartialSpecial() : type == MartialType.Ultimate ? u.GetMartialUltimate() : null;
            if (md?.martialInfo == null) return null;
            return new ArtSlot { Type = (int)type, BaseId = md.baseID, Grade = md.martialInfo.grade, Level = md.martialInfo.level };
        }

        public static bool Knows(WorldUnitBase u, ArtSlot a) => a != null && Known(u).Any(x => x.Type == a.Type && x.BaseId == a.BaseId);

        /// <summary>The unit learns an art (a book of it made and studied; equip: it uses it). True when learnt.</summary>
        public static bool Learn(WorldUnitBase u, ArtSlot a, bool equip)
        {
            if (!Alive(u) || a == null || Knows(u, a)) return false;
            try
            {
                var made = u.AddUnitProp((MartialType)a.Type, a.BaseId, Math.Max(1, a.Grade));
                var learnt = made == null ? null : u.data.unitData.StudyActionMartialProp(made.data);
                if (learnt == null) return false;
                if (equip && (MartialType)a.Type != MartialType.Ability) u.CreateAction(new UnitActionMartialEquip(learnt, 0));
                return true;
            }
            catch (Exception ex) { DebugHelper.WriteLine($"ClanArtsEvent.Learn {a.Name} ({a.BaseId}) by {u.GetName()}: {ex.Message}"); return false; }
        }

        // ------------------------------------------------------------------ the year

        /// <summary>NPC heads set their strongest techniques; NPCs of the clans learn the arts of their rows (LEARN_CHANCE).</summary>
        public override void OnYearly()
        {
            base.OnYearly();
            if (!Enabled) return;
            try { Year(() => CommonTool.Random(0f, 100f)); }
            catch (Exception ex) { DebugHelper.WriteLine($"ClanArtsEvent.OnYearly: {ex}"); }
        }

        /// <summary>A year of the arts of every clan (roll: 0-100). Returns the arts learnt.</summary>
        public static int Year(Func<float> roll)
        {
            var learnt = 0;
            var month = GameHelper.GetGameTotalMonth();
            foreach (var head in AllHeads().ToList())
            {
                var h = FamilyEvent.Unit(head);
                if (!Alive(h)) continue;
                if (!h.IsPlayer()) SetStrongest(h, month);
                var arts = Of(head);
                var people = ClanEvent.Members(h).Concat(ClanElderEvent.Instance == null ? Enumerable.Empty<WorldUnitBase>()
                    : ClanElderEvent.Instance.Elders.Where(x => x.Head == head).Select(x => FamilyEvent.Unit(x.UnitId)).Where(Alive))
                    .GroupBy(x => x.GetUnitId()).Select(x => x.First()).Where(x => !x.IsPlayer()).ToList();
                foreach (var u in people)
                {
                    if (roll() >= LEARN_CHANCE) continue;
                    var art = Enumerable.Range(0, SLOTS).Where(i => arts[i] != null && MayLearn(u, head, i)).Select(i => arts[i])
                        .Where(a => !Knows(u, a) && Stronger(a, InUse(u, (MartialType)a.Type)?.Grade ?? -1, InUse(u, (MartialType)a.Type)?.Level ?? 0))
                        .OrderByDescending(a => a.Grade).FirstOrDefault();
                    if (art != null && Learn(u, art, true))
                    {
                        learnt++;
                        TaoistLogEvent.LogIf(ClanEvent.IsPlayerClan(head) || u.IsPlayer(), "log_clanarts_learnt", u.GetName(), art.Name, ClanEvent.ClanName(h));
                    }
                }
            }
            return learnt;
        }

        /// <summary>An NPC head puts its strongest techniques in the places (with the arts already there, the best first).</summary>
        public static void SetStrongest(WorldUnitBase head, int month)
        {
            var arts = Of(head.GetUnitId());
            var next = Arrange(Known(head).Concat(arts.Where(x => x != null)));  // its techniques first: their names fresh
            for (var i = 0; i < SLOTS; i++)
            {
                if (next[i] != null) next[i].Since = arts[i] == null || arts[i].BaseId != next[i].BaseId || arts[i].Type != next[i].Type ? month : arts[i].Since;
                arts[i] = next[i];
            }
        }

        /// <summary>A child of a clan grown up (FamilyEvent.GrowUp): the arts of the last row stronger than its own, used.</summary>
        public static int OnGrown(WorldUnitBase u)
        {
            if (!Enabled || !Alive(u)) return 0;
            var head = ClanOf(u);
            if (head == null) return 0;
            var arts = Of(head);
            var n = 0;
            for (var i = 0; i < SLOTS; i++)
            {
                var a = arts[i];
                if (a == null || !MayLearn(u, head, i)) continue;
                var cur = InUse(u, (MartialType)a.Type);
                if (Stronger(a, cur?.Grade ?? -1, cur?.Level ?? 0) && Learn(u, a, true)) n++;
            }
            if (n > 0) DebugHelper.WriteLine($"ClanArtsEvent: {u.GetName()} grown up in the clan of {FamilyEvent.Unit(head)?.GetName()}: {n} art(s) learnt");
            return n;
        }

        /// <summary>A succession (ClanEvent.Transfer): the arts go to the new head.</summary>
        public static void Transfer(string oldHead, string newHead)
        {
            if (Instance == null || oldHead == null || newHead == null || oldHead == newHead) return;
            if (!Instance.Arts.TryGetValue(oldHead, out var a)) return;
            Instance.Arts.Remove(oldHead);
            if (!Instance.Arts.ContainsKey(newHead)) Instance.Arts[newHead] = a;
        }

        // ------------------------------------------------------------------ the window

        /// <summary>The objects of the window (a nested class: their Unity / UI types load only when the window opens; the
        /// unit tests read the cache attribute of the event).</summary>
        private static class W
        {
            public static readonly Color GOLD = new Color(0.55f, 0.35f, 0f);
            public static readonly List<UIItemButton> SlotButtons = new List<UIItemButton>();
        }

        /// <summary>The ring of a place (game sprites of the martial slots): its grade's ring (Common juezhaokuang_1..6:
        /// grey, green, blue, purple, orange, red), the empty slot of the game (xinfakuang) for an empty place.</summary>
        public static Sprite Ring(ArtSlot a) => a == null ? SpriteHelper.GameSprite("Common", "xinfakuang")
            : SpriteHelper.GameSprite("Common", "juezhaokuang_" + Math.Max(1, Math.Min(6, a.Grade)));

        /// <summary>The icon of an art: the battle icon of its config (atlas CommonSkillIcon), else the icon of its book.</summary>
        public static Sprite Icon(ArtSlot a)
        {
            if (a == null) return null;
            try
            {
                var type = (MartialType)a.Type;
                string name = null;
                if (type == MartialType.Step) name = g.conf.battleStepBase.GetItem(a.BaseId)?.icon;
                else if (type != MartialType.Ability) name = g.conf.battleSkillAttack.GetItem(a.BaseId)?.icon;
                if (!string.IsNullOrEmpty(name) && name != "0")
                {
                    var sp = SpriteHelper.GameSprite("CommonSkillIcon", name);
                    if (sp != null) return sp;
                }
                return SpriteTool.GetMartialPropIcon(a.BaseId, type, Math.Max(1, a.Level));
            }
            catch (Exception ex) { DebugHelper.WriteLine($"ClanArtsEvent.Icon {a.Name} ({a.BaseId}): {ex.Message}"); return null; }
        }

        /// <summary>The name of the kind of an art (attack, step, spell, ultimate, heart art) as the game names it.</summary>
        public static string KindName(ArtSlot a)
        {
            try { return ((MartialType)a.Type).GetMartialTypeName(); } catch { return string.Empty; }
        }

        /// <summary>The people of a clan: its head, its members, its elders (alive, once each).</summary>
        public static List<WorldUnitBase> People(string head)
        {
            var h = FamilyEvent.Unit(head);
            var rs = new List<WorldUnitBase>();
            if (Alive(h)) rs.Add(h);
            if (h != null) rs.AddRange(ClanEvent.Members(h));
            rs.AddRange(Elders(head));
            return rs.Where(Alive).GroupBy(x => x.GetUnitId()).Select(x => x.First()).ToList();
        }

        /// <summary>The elders of a clan (alive).</summary>
        public static List<WorldUnitBase> Elders(string head) => ClanElderEvent.Instance == null ? new List<WorldUnitBase>()
            : ClanElderEvent.Instance.Elders.Where(x => x.Head == head).Select(x => FamilyEvent.Unit(x.UnitId)).Where(Alive).ToList();

        /// <summary>The window of the arts of a clan (head): the pyramid; the head sets a place (a click: its techniques),
        /// a member learns an art of its rows (a click).</summary>
        public static void Open(string head)
        {
            if (!Enabled || head == null) return;
            TaoistWindows.Open1(() => Build(head));
        }

        /// <summary>The places of the open window (tests): their buttons.</summary>
        public static List<UIItemButton> SlotButtons => W.SlotButtons;

        private static Color Dark(Color c, float t) => new Color(c.r * (1f - t), c.g * (1f - t), c.b * (1f - t), 1f);

        /// <summary>
        /// The window: on the left the clan (head, town, elders, members, the player's place, how the arts spread); on the
        /// right the three rows of the pyramid, a band each (who may learn it, how many), each place a ring of its grade
        /// with the icon of its art, its name, its kind and grade, who of the clan knows it and what the player may do.
        /// </summary>
        private static void Build(string head)
        {
            var h = FamilyEvent.Unit(head);
            var arts = Of(head);
            var ui = new UICustom1(string.Format(GameTool.LS("clanarts_title"), ClanEvent.ClanName(h)));
            SlotButtons.Clear();
            var me = Player;
            var isHead = me != null && me.GetUnitId() == head;
            var people = People(head);
            var elders = Elders(head);
            var members = people.Count(x => x.GetUnitId() != head && !elders.Any(e => e.GetUnitId() == x.GetUnitId()));
            var known = people.ToDictionary(x => x.GetUnitId(), x => Known(x));
            int KnownBy(ArtSlot a) => a == null ? 0 : known.Values.Count(k => k.Any(x => x.Type == a.Type && x.BaseId == a.BaseId));

            var dy = InfoPanel.Dy(ui);
            var left = InfoPanel.Left(ui) + 10f;
            var right = InfoPanel.Right(ui) - 10f;
            var top = InfoPanel.Top(ui);
            var bottom = InfoPanel.Bottom(ui) + dy * 0.9f;  // the hint under the rows
            var width = right - left;

            // ------------------------------------------------ the clan (left)
            var lw = width * 0.29f;
            var y = InfoPanel.Section(ui, left, top, lw, "zm_renshu", GameTool.LS("clanarts_ui_clan"));
            var step = dy * 0.82f;
            void Line(string label, string value, Color? color = null)
            {
                InfoPanel.Text(ui, left + 8f, y - step * 0.5f, label, InfoPanel.NOTE, 13);
                InfoPanel.RightText(ui, left + lw - 6f, y - step * 0.5f, value, color ?? InfoPanel.TEXT, 13, FontStyle.Bold);
                y -= step;
            }
            var town = (ModMain.Store?.Towns ?? new MapBuildTown[0]).FirstOrDefault(t => ClanEvent.Heads(t).Contains(head));
            Line(GameTool.LS("clanarts_ui_head"), h?.GetName() ?? "-", InfoPanel.TITLE);
            if (town != null) Line(GameTool.LS("clanarts_ui_town"), town.name);
            Line(GameTool.LS("clanarts_ui_elders"), elders.Count.ToString());
            foreach (var e in elders.Take(3))
            {
                InfoPanel.Text(ui, left + 22f, y - step * 0.45f, "· " + e.GetName(), InfoPanel.NOTE, 12);
                y -= step * 0.85f;
            }
            Line(GameTool.LS("clanarts_ui_members"), members.ToString());
            var place = me == null ? "clanarts_ui_outsider" : isHead ? "clanarts_ui_you_head" : IsElderOf(me, head) ? "clanarts_ui_you_elder"
                : MayLearn(me, head, SLOTS - 1) ? "clanarts_ui_you_member" : "clanarts_ui_outsider";
            Line(GameTool.LS("clanarts_ui_you"), GameTool.LS(place), place == "clanarts_ui_outsider" ? InfoPanel.GREY : InfoPanel.GOLD);
            y -= dy * 0.3f;
            y = InfoPanel.Section(ui, left, y, lw, "jineng", GameTool.LS("clanarts_ui_arts"));
            var set = arts.Where(x => x != null).ToList();
            Line(GameTool.LS("clanarts_ui_set"), $"{set.Count} / {SLOTS}");
            if (set.Count > 0) Line(GameTool.LS("clanarts_ui_best"), string.Format(GameTool.LS("clanarts_grade"), set.Max(x => x.Grade)), AchievementWindow.LevelColor(set.Max(x => x.Grade)));
            if (me != null && !isHead)
                Line(GameTool.LS("clanarts_ui_mine"), $"{set.Count(x => Knows(me, x))} / {set.Count}");
            y -= dy * 0.3f;
            y = InfoPanel.Section(ui, left, y, lw, "daoli", GameTool.LS("clanarts_ui_rules"));
            foreach (var line in TextWrapHelper.WrapPixels(string.Format(GameTool.LS("clanarts_ui_rules_text"), LEARN_CHANCE), lw - 16f, 12))
            {
                if (y - step < bottom) break;
                InfoPanel.Text(ui, left + 8f, y - step * 0.45f, line, InfoPanel.NOTE, 12);
                y -= step * 0.85f;
            }

            // ------------------------------------------------ the pyramid (right): a band a row
            var px = left + lw + 24f;
            var pw = right - px;
            const float gap = 10f;
            var bandH = (top - bottom - gap * 2f) / 3f;
            const float labelW = 150f;
            var sx = px + labelW;
            var sw = pw - labelW;
            var slotW = Math.Min(sw / 3f, 230f);
            var ring = Math.Min(bandH * 0.5f, 86f);
            var who = new[] { 1, 1 + elders.Count, people.Count };
            for (var t = 1; t <= 3; t++)
            {
                var bt = top - (t - 1) * (bandH + gap);
                var mine = me != null && Enumerable.Range(0, SLOTS).Any(i => TierOf(i) == t && MayLearn(me, head, i));
                InfoPanel.Box(ui, px, bt, pw, bandH, mine ? InfoPanel.CARD_ON : InfoPanel.CARD);
                InfoPanel.Box(ui, px, bt, 4f, bandH, mine ? InfoPanel.GOLD : InfoPanel.LINE);
                InfoPanel.Text(ui, px + 14f, bt - bandH * 0.38f, GameTool.LS("clanarts_tier" + t), InfoPanel.TITLE, 15, FontStyle.Bold);
                InfoPanel.Text(ui, px + 14f, bt - bandH * 0.38f - dy * 0.8f, string.Format(GameTool.LS("clanarts_ui_who"), who[t - 1]), InfoPanel.NOTE, 12);
                if (mine) InfoPanel.Text(ui, px + 14f, bt - bandH * 0.38f - dy * 1.5f, GameTool.LS("clanarts_ui_yours"), InfoPanel.GOLD, 12, FontStyle.Bold);
            }
            for (var i = 0; i < SLOTS; i++)
            {
                var k = i;
                var tier = TierOf(i);
                var inRow = tier == 1 ? 0 : tier == 2 ? i - 1 : i - 3;
                var x = sx + sw / 2f + (inRow - (tier - 1) / 2f) * slotW;
                var bt = top - (tier - 1) * (bandH + gap);
                var cy = bt - 8f - ring / 2f;
                var a = arts[i];
                var rs = Ring(a);
                if (rs != null) ui.AddImage(x, cy, rs).Size(ring, ring).Item.raycastTarget = false;
                var icon = Icon(a);
                if (icon != null) ui.AddImage(x, cy, icon).Size(ring * 0.72f, ring * 0.72f).Item.raycastTarget = false;
                var btn = ui.AddButton(x, cy, () => Click(head, k), string.Empty);
                btn.Size(ring, ring);
                foreach (var im in btn.Item.GetComponentsInChildren<UnityEngine.UI.Image>(true)) im.color = new Color(1f, 1f, 1f, 0f);
                SlotButtons.Add(btn);
                var ty = cy - ring / 2f - dy * 0.45f;
                if (a == null)
                {
                    InfoPanel.Center(ui, x, ty, GameTool.LS("clanarts_empty"), InfoPanel.GREY, 13, FontStyle.Italic);
                    if (isHead) InfoPanel.Center(ui, x, ty - dy * 0.75f, GameTool.LS("clanarts_ui_click_set"), InfoPanel.GOLD, 12);
                    continue;
                }
                var color = AchievementWindow.LevelColor(a.Grade);
                var name = a.Name ?? "?";
                var nameText = InfoPanel.Center(ui, x, ty, name, Dark(color, 0.3f), name.Length > 26 ? 11 : name.Length > 20 ? 12 : 14, FontStyle.Bold);
                nameText.Item.rectTransform.sizeDelta = new Vector2(slotW - 8f, dy);
                InfoPanel.Center(ui, x, ty - dy * 0.72f, $"{KindName(a)} · {string.Format(GameTool.LS("clanarts_grade"), a.Grade)}", InfoPanel.NOTE, 12);
                string state; Color sc;
                if (me != null && Knows(me, a)) { state = GameTool.LS("clanarts_ui_known"); sc = InfoPanel.GOOD; }
                else if (isHead) { state = GameTool.LS("clanarts_ui_click_change"); sc = InfoPanel.GOLD; }
                else if (me != null && MayLearn(me, head, i)) { state = GameTool.LS("clanarts_ui_can_learn"); sc = InfoPanel.GOLD; }
                else { state = GameTool.LS("clanarts_ui_locked"); sc = InfoPanel.GREY; }
                InfoPanel.Center(ui, x, ty - dy * 1.4f, $"{state}  ·  {string.Format(GameTool.LS("clanarts_ui_known_by"), KnownBy(a), people.Count)}", sc, 12, FontStyle.Bold);
            }
            InfoPanel.Center(ui, px + pw / 2f, bottom - dy * 0.45f, GameTool.LS(isHead ? "clanarts_hint_head" : "clanarts_hint_member"), InfoPanel.NOTE, 12, FontStyle.Italic);
        }

        /// <summary>A click on a place: the player head chooses an art (its techniques) or learns it; a member learns it.</summary>
        public static void Click(string head, int slot)
        {
            var me = Player;
            if (me == null) return;
            var a = Of(head)[slot];
            if (me.GetUnitId() == head)
            {
                Pick(head, slot);
                return;
            }
            if (a == null) return;
            if (!MayLearn(me, head, slot)) { InfoDialog.Msg(GameTool.LS("clanarts_button"), GameTool.LS("clanarts_not_allowed_" + TierOf(slot))); return; }
            if (Knows(me, a)) { InfoDialog.Msg(GameTool.LS("clanarts_button"), string.Format(GameTool.LS("clanarts_known"), a.Name)); return; }
            InfoDialog.Msg(GameTool.LS("clanarts_button"), string.Format(GameTool.LS("clanarts_learn_confirm"), a.Name), MsgBoxButtonEnum.YesNo, () =>
            {
                if (Learn(me, a, false)) TaoistLogEvent.Log("log_clanarts_learnt", me.GetName(), a.Name, ClanEvent.ClanName(FamilyEvent.Unit(head)));
                Open(head);
            });
        }

        /// <summary>The player head chooses the art of a place among its techniques (or clears it).</summary>
        public static void Pick(string head, int slot)
        {
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("clanarts_pick_title"), slot + 1, GameTool.LS("clanarts_tier" + TierOf(slot))));
                var known = Known(Player).OrderByDescending(x => x.Grade).ThenByDescending(x => x.Level).ToList();
                var cur = Of(head)[slot];
                var row = ui.FirstRow + 1;
                ui.AddButton(ui.MidCol, row++, () => { Of(head)[slot] = null; Open(head); }, GameTool.LS("clanarts_clear")).Size(200, 30);
                foreach (var a in known.Take(Math.Max(1, ui.LastRow - row - 1)))
                {
                    var pick = a;
                    var same = cur != null && cur.BaseId == a.BaseId && cur.Type == a.Type;
                    var b = ui.AddButton(ui.MidCol, row++, () =>
                    {
                        // the same art in two places: the other one emptied
                        var arts = Of(head);
                        for (var i = 0; i < SLOTS; i++) if (arts[i] != null && arts[i].BaseId == pick.BaseId && arts[i].Type == pick.Type) arts[i] = null;
                        var set = pick.Copy();
                        set.Since = GameHelper.GetGameTotalMonth();
                        arts[slot] = set;
                        TaoistLogEvent.Log("log_clanarts_set", set.Name, GameTool.LS("clanarts_tier" + TierOf(slot)));
                        Open(head);
                    }, $"{pick.Name}  ({string.Format(GameTool.LS("clanarts_grade"), pick.Grade)})");
                    b.Size(420, 30);
                    if (same) b.Format(W.GOLD, 15, FontStyle.Bold);
                }
            });
        }
    }
}
