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
            public static Sprite Circle;
            public static readonly List<UIItemButton> SlotButtons = new List<UIItemButton>();
        }

        /// <summary>A ring (a hollow circle) drawn once (white: coloured by the image).</summary>
        public static Sprite Circle()
        {
            if (W.Circle != null) return W.Circle;
            const int S = 96;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var c = (S - 1) / 2f;
            for (var y = 0; y < S; y++)
                for (var x = 0; x < S; x++)
                {
                    var d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    var a = d > c ? 0f : d > c - 6f ? 1f : d > c - 8f ? 0.5f : 0.08f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return W.Circle = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f));
        }

        /// <summary>The window of the arts of a clan (head): the pyramid; the head sets a place (a click: its techniques),
        /// a member learns an art of its rows (a click).</summary>
        public static void Open(string head)
        {
            if (!Enabled || head == null) return;
            TaoistWindows.Open1(() => Build(head));
        }

        /// <summary>The places of the open window (tests): their buttons.</summary>
        public static List<UIItemButton> SlotButtons => W.SlotButtons;

        private static void Build(string head)
        {
            var h = FamilyEvent.Unit(head);
            var arts = Of(head);
            var ui = new UICustom1(string.Format(GameTool.LS("clanarts_title"), ClanEvent.ClanName(h)));
            SlotButtons.Clear();
            var mid = ui.Columns[ui.MidCol];
            var dy = UIHelper.GetUIDeltaY();
            const float R = 110f;
            var rows = new[] { ui.Rows[ui.FirstRow + 2], ui.Rows[ui.FirstRow + 2] - R * 1.25f, ui.Rows[ui.FirstRow + 2] - R * 2.5f };
            var me = Player;
            var isHead = me != null && me.GetUnitId() == head;
            for (var i = 0; i < SLOTS; i++)
            {
                var k = i;
                var tier = TierOf(i);
                var inRow = tier == 1 ? 0 : tier == 2 ? i - 1 : i - 3;
                var count = tier;
                var x = mid + (inRow - (count - 1) / 2f) * R * 1.35f;
                var y = rows[tier - 1];
                var a = arts[i];
                var color = a == null ? new Color(0.55f, 0.55f, 0.55f) : AchievementWindow.LevelColor(a.Grade);
                var img = ui.AddImage(x, y, Circle());
                img.Item.rectTransform.sizeDelta = new Vector2(R, R);
                img.Item.color = color;
                var label = a == null ? GameTool.LS("clanarts_empty") : $"{a.Name}\n{string.Format(GameTool.LS("clanarts_grade"), a.Grade)}";
                ui.AddText(x, y, label).Format(a == null ? Color.gray : color, a == null ? 13 : 12, a == null ? FontStyle.Italic : FontStyle.Bold).Item.rectTransform.sizeDelta = new Vector2(R - 16f, R - 20f);
                var btn = ui.AddButton(x, y, () => Click(head, k), string.Empty);
                btn.Size(R, R);
                foreach (var im in btn.Item.GetComponentsInChildren<UnityEngine.UI.Image>(true)) im.color = new Color(1f, 1f, 1f, 0f);
                SlotButtons.Add(btn);
            }
            // the rows: who may learn them
            for (var t = 1; t <= 3; t++)
                ui.AddText(mid - R * 2.6f, rows[t - 1], GameTool.LS("clanarts_tier" + t)).Format(W.GOLD, 14, FontStyle.Bold).Align(TextAnchor.MiddleRight);
            ui.AddText(ui.MidCol, ui.LastRow - 1, GameTool.LS(isHead ? "clanarts_hint_head" : "clanarts_hint_member")).Format(Color.gray, 13);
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
