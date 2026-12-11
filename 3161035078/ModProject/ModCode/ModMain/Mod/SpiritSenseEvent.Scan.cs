using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The window of a scan of the spirit sense: a summary; the cultivators around with their portraits (hostile first, then
    /// the strongest; a click on the name opens the game's NPC info); the places in reach (mine veins, herb valleys, towns)
    /// with a picture, their distance and direction (the nearest mine vein / herb valley even out of reach).
    /// Pictures of the places: ModImg/scan_mine.png, scan_herb.png, scan_town.png.
    /// </summary>
    public partial class SpiritSenseEvent
    {
        public const int SCAN_MAX_UNITS = 10, SCAN_MAX_PLACES = 4;
        public const float CARD_W = 110f, CARD_H = 150f, PLACE_W = 220f, PLACE_H = 138f;

        public class ScanPlace
        {
            public string Name, Image;
            public int Distance, Direction, Area;
            public bool InReach;
        }

        /// <summary>The cultivators and places a scan lists (filled by Scan).</summary>
        public static List<WorldUnitBase> ScanUnits(WorldUnitBase p, int range) =>
            Around(p, range).Where(x => CanSense(p, x))
                .OrderByDescending(x => x.data.unitData.relationData.GetIntim(p) <= -100)
                .ThenByDescending(x => x.GetGradeLvl()).ToList();

        /// <summary>The living units around a unit, once each (the game's list can hold a unit twice).</summary>
        public static List<WorldUnitBase> Around(WorldUnitBase p, int range) =>
            p.GetUnitsAround(range, false, false).ToArray().Where(x => x != null && !x.isDie && !x.IsPlayer())
                .GroupBy(x => x.GetUnitId()).Select(x => x.First()).ToList();

        /// <summary>
        /// The spirit sense of the player reaches a cultivator below him, sense and realm (hidden NPC info on: NpcConcealEvent);
        /// every one when the feature is off.
        /// </summary>
        public static bool CanSense(WorldUnitBase p, WorldUnitBase x)
        {
            if (!NpcConcealEvent.Enabled || NpcConcealEvent.TestFullView || p == null || x == null) return true;
            return CanSenseOf(Level(p), NpcConceal.Realm(p.GetGradeLvl(), p.GetPhaseLvl()), Level(x), NpcConceal.Realm(x.GetGradeLvl(), x.GetPhaseLvl()));
        }

        /// <summary>The rule of <see cref="CanSense"/>: a spirit sense level and a realm (NpcConceal.Realm) both below the player's.</summary>
        public static bool CanSenseOf(int playerSense, int playerRealm, int sense, int realm) => sense < playerSense && realm < playerRealm;

        // ------------------------------------------------------------------ the suspicious ones (6.6.2, bounty hunters 2d)

        /// <summary>A unit the scan looked at for the player's safety: read and marked, or an unknown presence (a stronger one that did not hide).</summary>
        public class ScanMark
        {
            public WorldUnitBase Unit;
            /// <summary>A localText key of the reason (sense_mark_taker / _tail / _hate / _demonic).</summary>
            public string Reason;
            /// <summary>Not read (a sense or a realm not below the player's), not hidden: shown as an unknown presence.</summary>
            public bool Presence;
            public bool Marked;
            public int Distance, Direction;
        }

        /// <summary>The units marked suspicious by the last scan (unit id -> reason key); a marked hunter cannot surprise the player.</summary>
        public static Dictionary<string, string> Marked { get; } = new Dictionary<string, string>();

        public static bool IsMarked(WorldUnitBase u) => u != null && Marked.ContainsKey(u.GetUnitId());

        /// <summary>The "Suspicious" stamp: a small band slanted "/" across the top-left corner of a card (cx: the card's center, top: its top).</summary>
        public const float STAMP_W = 76f, STAMP_H = 16f, STAMP_IN = 28f, STAMP_ANGLE = 45f;
        private static void MarkStamp(UICustom1 ui, float cx, float top, string text)
        {
            var x = cx - CARD_W / 2f + STAMP_IN;
            var y = top - STAMP_IN;
            var band = ui.AddImage(x, y, null);
            band.Item.color = new Color(0.6f, 0.03f, 0.03f, 0.9f);
            band.Size(STAMP_W, STAMP_H);
            band.Item.transform.localEulerAngles = new Vector3(0f, 0f, STAMP_ANGLE);
            var t = ui.AddText(x, y, text).Format(Color.white, 10);
            t.Item.transform.localEulerAngles = new Vector3(0f, 0f, STAMP_ANGLE);
        }

        /// <summary>The stamp of a marked unit: "Suspicious", with the reason from spirit sense level 3.</summary>
        public static string MarkText(string reason) =>
            Level(Player) >= 3 && !string.IsNullOrEmpty(reason) ? string.Format(GameTool.LS("sense_mark_why"), GameTool.LS(reason)) : GameTool.LS("sense_mark");

        /// <summary>
        /// The suspicious ones around the player (HunterRules): a unit the sense reads (CanSense) is marked with MarkChance; a
        /// stronger one hides with HideChance, else it is an unknown presence, marked with half the chance. roll: 0..100
        /// (null: random; one roll a check).
        /// </summary>
        public static List<ScanMark> ScanMarks(WorldUnitBase p, int range, Func<float> roll = null)
        {
            roll = roll ?? (() => TestRoll ?? CommonTool.Random(0f, 100f));
            var rs = new List<ScanMark>();
            if (p == null || WantedEvent.Instance == null) return rs;
            var p0 = p.GetUnitPos();
            var sense = Level(p);
            foreach (var u in Around(p, range))
            {
                var (sus, reason) = WantedEvent.SuspicionOf(u);
                if (sus <= 0) continue;
                var above = Math.Max(0, u.GetGradeLvl() - p.GetGradeLvl());
                var chance = HunterRules.MarkChance(sense, above, sus);
                var m = new ScanMark { Unit = u, Reason = reason, Distance = Math.Max(Math.Abs(u.GetUnitPos().x - p0.x), Math.Abs(u.GetUnitPos().y - p0.y)),
                    Direction = ArtisanEvent.Direction(p0, u.GetUnitPos()) };
                if (!CanSense(p, u))
                {
                    if (roll() < HunterRules.HideChance(Level(u) - sense, above)) continue; // hidden: nothing at all
                    m.Presence = true;
                    chance /= 2;
                }
                m.Marked = roll() < chance;
                rs.Add(m);
            }
            return rs;
        }

        public static List<ScanPlace> ScanPlaces(WorldUnitBase p, int range)
        {
            var p0 = p.GetUnitPos();
            int Dist(Vector2Int q) => Math.Max(Math.Abs(q.x - p0.x), Math.Abs(q.y - p0.y));
            var list = new List<ScanPlace>();
            if (ArtisanEvent.Enabled)
            {
                foreach (var s in ArtisanEvent.Instance.Spots.Where(s => Dist(s.Point()) <= range))
                    list.Add(new ScanPlace { Name = ArtisanEvent.SpotName(s), Image = s.Kind == (int)ArtisanEvent.SpotKind.Mine ? "scan_mine.png" : "scan_herb.png",
                        Distance = Dist(s.Point()), Direction = ArtisanEvent.Direction(p0, s.Point()), Area = s.Area, InReach = true });
                if (list.Count == 0)
                {
                    var n = ArtisanEvent.NearestSpot(p0);
                    if (n != null)
                        list.Add(new ScanPlace { Name = ArtisanEvent.SpotName(n), Image = n.Kind == (int)ArtisanEvent.SpotKind.Mine ? "scan_mine.png" : "scan_herb.png",
                            Distance = Dist(n.Point()), Direction = ArtisanEvent.Direction(p0, n.Point()), Area = n.Area, InReach = false });
                }
            }
            foreach (var t in (ModMain.Store?.Towns ?? new MapBuildTown[0]).Where(t => t != null && Dist(t.GetOrigiPoint()) <= range))
                list.Add(new ScanPlace { Name = t.name, Image = "scan_town.png", Distance = Dist(t.GetOrigiPoint()), Direction = ArtisanEvent.Direction(p0, t.GetOrigiPoint()),
                    Area = t.gridData.areaBaseID, InReach = true });
            return list.OrderBy(x => !x.InReach).ThenBy(x => x.Distance).Take(SCAN_MAX_PLACES).ToList();
        }

        /// <summary>The window of a scan.</summary>
        public static void OpenScanWindow(ScanResult r)
        {
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("sense_scan_title"));
                var x0 = ui.Columns[ui.FirstCol];
                var width = ui.Columns[ui.LastCol] - x0;
                var dy = UIHelper.GetUIDeltaY();
                var top = ui.Rows[ui.FirstRow];
                ui.AddText(ui.Columns[ui.MidCol], top, string.Format(GameTool.LS("sense_scan_summary"), r.Units, r.Hostile, r.Herbs, r.Ores)).Format(null, 15);

                // the cultivators: a card each (portrait, name to click, grade and attitude)
                var y = top - dy * 1.6f;
                ui.AddText(x0 + 80f, y, GameTool.LS("sense_scan_people")).Format(new Color(0.1f, 0.35f, 0.3f), 16);
                // the marked first; room kept for the unknown presences (at most half of the cards)
                var units = (r.UnitList ?? new List<WorldUnitBase>()).OrderByDescending(IsMarked).ToList();
                var presences = (r.Marks ?? new List<ScanMark>()).Where(x => x.Presence).Take(SCAN_MAX_UNITS / 2).ToList();
                var shownUnits = Math.Min(units.Count, SCAN_MAX_UNITS - presences.Count);
                var cardW = width / SCAN_MAX_UNITS;
                var cardTop = y - dy * 0.8f;
                if (units.Count == 0 && presences.Count == 0)
                    ui.AddText(ui.Columns[ui.MidCol], cardTop - dy, GameTool.LS("sense_scan_nobody")).Format(Color.gray, 14);
                for (var i = 0; i < shownUnits; i++)
                {
                    var npc = units[i];
                    var cx = x0 + cardW * (i + 0.5f);
                    try
                    {
                        var holder = ui.AddImage(cx, cardTop - CARD_H / 2f, null);
                        holder.Item.color = new Color(0f, 0f, 0f, 0.06f);
                        holder.Size(CARD_W, CARD_H);
                        var img = PortraitHelper.Draw(holder.Item.transform, npc, new Vector2(CARD_W, CARD_H), Vector2.zero);
                        if (img != null) img.uvRect = DamageInfo.HUMAN_UV;
                    }
                    catch (Exception ex) { DebugHelper.WriteLine($"SpiritSense scan portrait: {ex.Message}"); }
                    var hostile = npc.data.unitData.relationData.GetIntim(Player) <= -100;
                    ui.AddButton(cx, cardTop - CARD_H - dy * 0.3f, () => g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false), NpcConcealEvent.NameOf(npc))
                        .Format(hostile ? new Color(0.7f, 0.1f, 0.1f) : Color.black, 13).Size(cardW - 8f, 28f);
                    ui.AddText(cx, cardTop - CARD_H - dy * 1.1f, string.Format(GameTool.LS("sense_scan_unit"), npc.GetGradeLvl(),
                        GameTool.LS(hostile ? "sense_scan_hostile" : "sense_scan_neutral"))).Format(hostile ? new Color(0.7f, 0.1f, 0.1f) : new Color(0.3f, 0.3f, 0.3f), 12);
                    if (IsMarked(npc))
                        MarkStamp(ui, cx, cardTop, GameTool.LS("sense_mark")); // the reason: NPC info
                }
                // the unknown presences (stronger ones that did not hide): a dark card, no name
                for (var k = 0; k < presences.Count; k++)
                {
                    var pm = presences[k];
                    var cx = x0 + cardW * (shownUnits + k + 0.5f);
                    var box = ui.AddImage(cx, cardTop - CARD_H / 2f, null);
                    box.Item.color = new Color(0f, 0f, 0f, 0.75f);
                    box.Size(CARD_W, CARD_H);
                    ui.AddText(cx, cardTop - CARD_H / 2f + 20f, "?").Format(Color.white, 40);
                    if (pm.Marked)
                        MarkStamp(ui, cx, cardTop, GameTool.LS("sense_mark"));
                    ui.AddText(cx, cardTop - CARD_H - dy * 0.3f, GameTool.LS("sense_presence")).Format(new Color(0.3f, 0.1f, 0.4f), 13);
                    ui.AddText(cx, cardTop - CARD_H - dy * 1.1f, string.Format(GameTool.LS("sense_presence_at"), pm.Distance, GameTool.LS($"sense_dir_{pm.Direction}")))
                        .Format(new Color(0.3f, 0.3f, 0.3f), 12);
                }
                if (units.Count > shownUnits)
                    ui.AddText(ui.Columns[ui.MidCol], cardTop - CARD_H - dy * 1.8f, string.Format(GameTool.LS("sense_scan_more"), units.Count - shownUnits)).Format(Color.gray, 12);

                // the places: a picture each, name, area, distance and direction
                y = cardTop - CARD_H - dy * 2.6f;
                ui.AddText(x0 + 80f, y, GameTool.LS("sense_scan_places")).Format(new Color(0.1f, 0.35f, 0.3f), 16);
                var places = r.Places ?? new List<ScanPlace>();
                var placeW = width / SCAN_MAX_PLACES;
                var placeTop = y - dy * 0.8f;
                if (places.Count == 0)
                    ui.AddText(ui.Columns[ui.MidCol], placeTop - dy, GameTool.LS("sense_scan_noplace")).Format(Color.gray, 14);
                for (var i = 0; i < places.Count; i++)
                {
                    var pl = places[i];
                    var cx = x0 + placeW * (i + 0.5f);
                    var sprite = SpriteHelper.GetImage(Instance.ModId, pl.Image);
                    var pic = ui.AddImage(cx, placeTop - PLACE_H / 2f, sprite);
                    pic.Size(PLACE_W, PLACE_H);
                    ui.AddText(cx, placeTop - PLACE_H - dy * 0.4f, pl.Name).Format(Color.black, 15);
                    ui.AddText(cx, placeTop - PLACE_H - dy * 1.1f, string.Format(GameTool.LS(pl.InReach ? "sense_scan_place" : "sense_scan_place_far"), pl.Area, pl.Distance,
                        GameTool.LS($"sense_dir_{pl.Direction}"))).Format(new Color(0.3f, 0.3f, 0.3f), 12);
                }
                ui.AddText(ui.Columns[ui.MidCol], ui.Rows[ui.LastRow - 1], GameTool.LS("sense_scan_hint")).Format(Color.gray, 12);
            });
        }
    }
}
