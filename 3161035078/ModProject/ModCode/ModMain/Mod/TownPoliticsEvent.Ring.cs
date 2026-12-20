using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rules = MOD_nE7UL2.Helper.PoliticsRules;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// A council in session (6.6.6): its members seated in a ring around the matter (portrait - a click opens its
    /// information -, name, seat, its vote or its opinion); the matter and the result in the middle. Used by the ballots
    /// of every vote, the result of an assembly of an area and the opinions of a council or an assembly.
    /// </summary>
    public partial class TownPoliticsEvent
    {
        /// <summary>A member in the ring: its portrait and name (as the player perceives them), its seat, lines under it.</summary>
        public class RingSeat
        {
            public WorldUnitBase Unit { get; set; }
            public string Sub { get; set; }
            public List<(string text, Color color)> Lines { get; } = new List<(string, Color)>();
            public bool Highlight { get; set; }
            /// <summary>What it says (its chatter, asked each time it speaks: a bubble popping up over it), null: silent.</summary>
            public Func<string> Say { get; set; }
        }

        /// <summary>The middle of a ring: its center and the room inside the seats (canvas units).</summary>
        public class RingMiddle
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Width { get; set; }
            public float Height { get; set; }
            public float Dy { get; set; }
            public float Top => Y + Height / 2f;
        }

        // a property, not a static field: a Unity type in the static constructor breaks the unit tests (no Unity there)
        private static Color[] CANDIDATE_COLORS => new[]
        {
            new Color(0.55f, 0.35f, 0f), new Color(0.1f, 0.3f, 0.6f), new Color(0.45f, 0.1f, 0.5f), new Color(0.05f, 0.45f, 0.4f), new Color(0.6f, 0.1f, 0.1f),
        };

        /// <summary>The seats in a ring between top and bottom (the full width of the window); returns its middle.</summary>
        public static RingMiddle DrawRing(UICustom1 ui, IList<RingSeat> seats, float top, float bottom)
        {
            var dy = InfoSheet.RowHeight(ui);
            var left = ui.Columns[ui.FirstCol];
            var right = ui.Columns[ui.LastCol];
            var w = right - left;
            var h = top - bottom;
            var cx = (left + right) / 2f;
            var cy = (top + bottom) / 2f;
            var n = Math.Max(1, seats.Count);
            var lines = seats.Count == 0 ? 0 : seats.Max(s => s.Lines.Count + (string.IsNullOrEmpty(s.Sub) ? 0 : 1));
            var lineH = dy * 0.78f;
            var picH = Mathf.Clamp(h * (n <= 6 ? 0.22f : n <= 10 ? 0.18f : n <= 14 ? 0.15f : 0.12f), dy * 1.5f, dy * 3.6f);
            var picW = picH * 0.85f;
            var cardH = picH + (1 + lines) * lineH + dy * 0.2f;
            var cardW = 170f;
            // a small council sits closer (the middle keeps its room)
            var scale = Mathf.Clamp(n / 8f, 0.55f, 1f);
            float rx = 0f, ry = 0f;
            for (var i = 0; i < 3; i++)
            {
                rx = Math.Max(0f, w / 2f - cardW / 2f) * scale;
                ry = Math.Max(0f, h / 2f - cardH / 2f) * Math.Max(scale, 0.8f);
                var perimeter = 2f * (float)Math.PI * Mathf.Sqrt((rx * rx + ry * ry) / 2f);
                cardW = Mathf.Clamp(perimeter / n * 0.95f, picW + 10f, 190f);
            }
            var middle = new RingMiddle
            {
                X = cx,
                Y = cy,
                Width = Math.Max(cardW, (2f * rx - cardW) * 0.6f),
                Height = Math.Max(dy * 3f, (2f * ry - cardH) * 0.9f),
                Dy = dy,
            };
            // the table in the middle: a frame, the parchment, under the seats and the matter
            var tw = middle.Width + 40f;
            var th = middle.Height + dy * 0.6f;
            InfoPanel.Box(ui, cx - tw / 2f - 4f, cy + th / 2f + 4f, tw + 8f, th + 8f, new Color(0.25f, 0.18f, 0.10f, 0.55f));
            InfoPanel.Box(ui, cx - tw / 2f, cy + th / 2f, tw, th, new Color(0.90f, 0.86f, 0.76f, 0.95f));
            var speakers = new List<UIChatterHelper.Speaker>();
            for (var i = 0; i < seats.Count; i++)
            {
                // from the top, clockwise
                var a = (float)Math.PI / 2f - 2f * (float)Math.PI * i / n;
                var sx = cx + rx * Mathf.Cos(a);
                var sy = cy + ry * Mathf.Sin(a) + cardH / 2f;
                Seat(ui, seats[i], sx, sy, cardW, picW, picH, lineH);
                if (seats[i].Say != null) speakers.Add(new UIChatterHelper.Speaker(sx, sy, seats[i].Say));
            }
            // what they say: bubbles popping up over the seats, by turns
            Chatter(ui, speakers);
            return middle;
        }

        /// <summary>A seat under top: a frame when highlighted, the portrait, the name, the seat, its lines.</summary>
        private static void Seat(UICustom1 ui, RingSeat s, float x, float top, float cardW, float picW, float picH, float lineH)
        {
            var u = s.Unit;
            var v = u == null ? null : NpcConcealEvent.ViewOf(u);
            if (s.Highlight)
            {
                var frame = ui.AddImage(x, top - picH / 2f, null);
                frame.Item.color = new Color(0.85f, 0.6f, 0.1f, 0.35f);
                frame.Size(picW + 8f, picH + 8f);
            }
            if (u != null) InfoSheet.Portrait(ui, u, x, top - picH / 2f, picW, picH, true, NpcConcealEvent.PortraitColor(u, v));
            var y = top - picH - lineH * 0.6f;
            var name = u == null ? "-" : v.Name ? u.GetName() : GameTool.LS("conceal_unknown");
            FitText(ui.AddText(x, y, name).Format(Color.black, 13, FontStyle.Bold), cardW);
            if (!string.IsNullOrEmpty(s.Sub))
            {
                y -= lineH;
                FitText(ui.AddText(x, y, s.Sub).Format(GREY, 11), cardW);
            }
            foreach (var (text, color) in s.Lines)
            {
                y -= lineH;
                FitText(ui.AddText(x, y, text).Format(color, 12), cardW);
            }
        }

        /// <summary>A line in at most maxW: a smaller font (to 9), then cut with "…".</summary>
        internal static UIItemText FitText(UIItemText t, float maxW)
        {
            try
            {
                var txt = t.Item;
                while (txt.fontSize > 9 && txt.preferredWidth > maxW) txt.fontSize--;
                var s = txt.text ?? string.Empty;
                if (txt.preferredWidth > maxW && s.Length > 4)
                {
                    while (s.Length > 4 && txt.preferredWidth > maxW)
                    {
                        s = s.Substring(0, s.Length - 2);
                        txt.text = s + "…";
                    }
                    t.Set(txt.text);
                }
            }
            catch (Exception ex)
            {
                DebugHelper.WriteLine($"TownPoliticsEvent.FitText: {ex.Message}");
            }
            return t;
        }

        /// <summary>The content of the middle of a ring: its parts measured first, then drawn centered in the middle.</summary>
        private sealed class MiddleBlock
        {
            private readonly UICustom1 ui;
            private readonly RingMiddle m;
            private readonly List<(float h, Action<float> draw)> parts = new List<(float, Action<float>)>();

            public MiddleBlock(UICustom1 ui, RingMiddle m)
            {
                this.ui = ui;
                this.m = m;
            }

            /// <summary>Lines wrapped to the width of the middle.</summary>
            public MiddleBlock Text(string text, Color color, int size, FontStyle style = FontStyle.Normal)
            {
                var chars = Math.Max(16, (int)(m.Width / (size * 0.55f)));
                var h = m.Dy * (size >= 15 ? 1f : 0.85f);
                foreach (var line in TextWrapHelper.WrapChars(text, chars))
                {
                    var l = line;
                    parts.Add((h, y => ui.AddText(m.X, y - h / 2f, l).Format(color, size, style)));
                }
                return this;
            }

            public MiddleBlock Gap(float rows)
            {
                parts.Add((m.Dy * rows, y => { }));
                return this;
            }

            /// <summary>A part of height h drawn from its top y.</summary>
            public MiddleBlock Custom(float h, Action<float> draw)
            {
                parts.Add((h, draw));
                return this;
            }

            public void Draw()
            {
                var total = parts.Sum(x => x.h);
                var y = Math.Min(m.Top, m.Y + total / 2f);
                foreach (var (h, draw) in parts)
                {
                    draw(y);
                    y -= h;
                }
            }
        }

        /// <summary>The window of a ring: the title, the seats under the top row.</summary>
        private static RingMiddle OpenRing(UICustom1 ui, IList<RingSeat> seats) =>
            DrawRing(ui, seats, ui.Rows[ui.FirstRow] - InfoSheet.RowHeight(ui) * 0.6f, ui.Rows[ui.LastRow] - InfoSheet.RowHeight(ui) * 0.3f);

        private static string VotesText(int votes, string choice) => string.Format(GameTool.LS("politics_ring_vote"), votes, choice);

        // ------------------------------------------------------------------ the ballots of a vote

        /// <summary>The ballots of a vote: the voters in a ring (for green, against red), the matter and the result in the middle.</summary>
        public static UICustomBase ShowBallots(string title, string head, List<Ballot> ballots, bool passed, ChatKind chat = ChatKind.Vote, string okText = null, Action onOk = null)
        {
            var yes = ballots.Where(x => x.Yes).Sum(x => x.Votes);
            var all = ballots.Sum(x => x.Votes);
            var result = string.Format(GameTool.LS(passed ? "politics_ballot_passed" : "politics_ballot_failed"), yes, all);
            var lines = new List<string> { head };
            lines.AddRange(ballots.Select(b => string.Format(GameTool.LS(b.IsMaster ? "politics_ballot_master" : "politics_ballot_line"), b.Name, b.Votes,
                GameTool.LS(b.Yes ? "politics_ballot_for" : "politics_ballot_against"))));
            lines.Add(result);
            UICustom1 shown = null;
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(title);
                shown = ui;
                var seats = ballots.Select(b =>
                {
                    var s = new RingSeat
                    {
                        Unit = Unit(b.UnitId),
                        Sub = b.Seat ?? (b.IsMaster ? GameTool.LS("politics_ring_master") : null),
                        Highlight = b.IsMaster,
                    };
                    var ballot = b;
                    s.Say = () => VoteChatter(s.Unit, ballot.Note != null ? ChatKind.Elect : chat, ballot.Yes, ballot.IsMaster);
                    s.Lines.Add((b.Note != null ? VotesText(b.Votes, b.Note) : VotesText(b.Votes, GameTool.LS(b.Yes ? "politics_ballot_for" : "politics_ballot_against")),
                        b.Note != null ? GOLD : b.Yes ? GREEN : RED));
                    return s;
                }).ToList();
                var m = OpenRing(ui, seats);
                var mid = new MiddleBlock(ui, m).Text(head, Color.black, 14, FontStyle.Bold).Gap(0.4f);
                // the tally: a bar of the votes for (green) against the votes against
                if (ballots.All(x => x.Note == null))
                {
                    var bw = Math.Min(m.Width, 320f);
                    mid.Custom(m.Dy * 1.1f, y => UIPanelHelper.Bar(ui, m.X - bw / 2f, y - m.Dy * 0.15f, bw, m.Dy * 0.75f, all == 0 ? 0 : yes / (double)all,
                        string.Format(GameTool.LS("politics_ring_tally"), yes, all - yes), new Color(0.25f, 0.6f, 0.25f, 0.85f), 13)).Gap(0.2f);
                }
                mid.Text(result, passed ? GREEN : RED, 16, FontStyle.Bold);
                // what follows the vote (okText, e.g. "To war"): a button under the result
                if (onOk != null)
                    mid.Gap(0.3f).Custom(m.Dy * 1.5f, y => ui.AddButton(m.X, y - m.Dy * 0.7f, () => { TaoistWindows.CloseMine(true); onOk(); }, okText).Format(RED, 15).Size(220f, 34f));
                mid.Draw();
            });
            InfoDialog.Remember(string.Join("\n", lines), UIType.TextInfoLong);
            return shown;
        }

        // ------------------------------------------------------------------ the assembly of an area

        /// <summary>The result of an assembly (the player in it): the masters of the area in a ring with their votes (a colour a candidate), the new leader in the middle.</summary>
        public static UICustomBase ShowAssembly(int area, WorldUnitBase winner, List<AssemblyBallot> ballots)
        {
            var total = ballots.Sum(x => x.Weight);
            var won = ballots.Where(x => x.Choice == winner?.GetUnitId()).Sum(x => x.Weight);
            var head = string.Format(GameTool.LS("politics_assembly_head"), area);
            var result = string.Format(GameTool.LS("politics_assembly_result"), winner?.GetName() ?? "-", won, total);
            var lines = new List<string> { head };
            lines.AddRange(ballots.Select(x => string.Format(GameTool.LS("politics_assembly_line"), x.Member, x.Voter, x.Weight, Unit(x.Choice)?.GetName() ?? "-")));
            lines.Add(result);
            // the candidates by their votes: a colour each
            var tally = ballots.GroupBy(x => x.Choice).Select(gr => (id: gr.Key, w: gr.Sum(x => x.Weight))).OrderByDescending(x => x.w).ToList();
            var colors = new Dictionary<string, Color>();
            for (var i = 0; i < tally.Count; i++) colors[tally[i].id ?? string.Empty] = CANDIDATE_COLORS[i % CANDIDATE_COLORS.Length];
            UICustom1 shown = null;
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(GameTool.LS("politics_assembly_title"));
                shown = ui;
                var seats = ballots.Select(b =>
                {
                    var s = new RingSeat { Unit = Unit(b.VoterId), Sub = b.Member, Highlight = winner != null && b.VoterId == winner.GetUnitId() };
                    s.Lines.Add((VotesText(b.Weight, Unit(b.Choice)?.GetName() ?? "-"), colors.TryGetValue(b.Choice ?? string.Empty, out var c) ? c : Color.black));
                    return s;
                }).ToList();
                var m = OpenRing(ui, seats);
                var mid = new MiddleBlock(ui, m).Text(head.TrimEnd(':'), GOLD, 15, FontStyle.Bold);
                // the new leader
                var picH = Mathf.Clamp(m.Height * 0.4f, m.Dy * 2f, m.Dy * 4f);
                if (winner != null)
                    mid.Custom(picH + m.Dy * 0.6f, y =>
                    {
                        var cy = y - m.Dy * 0.2f - picH / 2f;
                        var v = NpcConcealEvent.ViewOf(winner);
                        var frame = ui.AddImage(m.X, cy, null);
                        frame.Item.color = new Color(0.85f, 0.6f, 0.1f, 0.45f);
                        frame.Size(picH * 0.85f + 10f, picH + 10f);
                        InfoSheet.Portrait(ui, winner, m.X, cy, picH * 0.85f, picH, true, NpcConcealEvent.PortraitColor(winner, v));
                    });
                mid.Text(result, GOLD, 16, FontStyle.Bold).Gap(0.2f);
                foreach (var t in tally)
                    mid.Text(VotesText(t.w, Unit(t.id)?.GetName() ?? "-"), colors[t.id ?? string.Empty], 13, FontStyle.Bold);
                mid.Draw();
            });
            InfoDialog.Remember(string.Join("\n", lines), UIType.TextInfoLong);
            return shown;
        }

        // ------------------------------------------------------------------ the opinions of a council / an assembly

        /// <summary>What a member would do: the policy it likes most and the active one it dislikes most (lines of its seat).</summary>
        private static void Opinion(RingSeat s, WorldUnitBase u, IEnumerable<string> others, IEnumerable<string> active, Func<WorldUnitBase, string, double> fit, Func<string, string> name)
        {
            if (u == null) return;
            if (u.IsPlayer())
            {
                s.Lines.Add((GameTool.LS("politics_ring_you"), GOLD));
                return;
            }
            var want = others.Select(k => (k, f: fit(u, k))).OrderByDescending(x => x.f).FirstOrDefault();
            var hate = active.Select(k => (k, f: fit(u, k))).OrderBy(x => x.f).FirstOrDefault();
            var wants = want.k != null && want.f > 0.1 ? name(want.k) : null;
            var hates = hate.k != null && hate.f < -0.1 ? name(hate.k) : null;
            if (wants != null) s.Lines.Add((string.Format(GameTool.LS("politics_ring_wants"), wants), GREEN));
            if (hates != null) s.Lines.Add((string.Format(GameTool.LS("politics_ring_repeal"), hates), RED));
            if (s.Lines.Count == 0) s.Lines.Add((GameTool.LS("politics_ring_content"), GREY));
            s.Say = () => IdleChatter(u, wants, hates);
        }

        /// <summary>A member of the council of a town / sect as a seat: its votes, the master, its opinion and its chatter.</summary>
        private static RingSeat CouncilSeat(MapBuildBase b, Member c, IEnumerable<string> others, IEnumerable<string> active)
        {
            var s = new RingSeat
            {
                Unit = c.Unit,
                Sub = c.IsMaster ? $"{GameTool.LS("politics_ring_master")} - {string.Format(GameTool.LS("politics_ring_votes"), c.Votes)}" : string.Format(GameTool.LS("politics_ring_votes"), c.Votes),
                Highlight = c.IsMaster,
            };
            Opinion(s, c.Unit, others, active, FitOf, PolicyName);
            return s;
        }

        /// <summary>The council of a town or a sect in a ring: each member's votes and opinion (the policy it wants, the one it would repeal).</summary>
        public static void OpenCouncilRing(MapBuildBase b)
        {
            if (!Enabled || b == null) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_ring_title"), b.name), GameTool.LS("politics_ring_back"), () => OpenPolicies(b));
                var active = PoliciesOf(b.buildData.id).ToList();
                var others = (IsSect(b) ? Rules.SECT_POLICIES : Rules.TOWN_POLICIES).Where(x => !active.Contains(x)).ToList();
                var council = CouncilOf(b);
                var seats = council.Select(c => CouncilSeat(b, c, others, active)).ToList();
                var mid = new MiddleBlock(ui, OpenRing(ui, seats)).Text(b.name, GOLD, 16, FontStyle.Bold)
                    .Text(string.Format(GameTool.LS("politics_policies_active"), active.Count, SlotsOf(b)), GOLD, 14, FontStyle.Bold);
                if (active.Count == 0) mid.Text(GameTool.LS("politics_none"), Color.gray, 13);
                foreach (var k in active) mid.Text(PolicyName(k), GREEN, 13);
                mid.Gap(0.3f).Text(string.Format(GameTool.LS("politics_ring_count"), council.Count, council.Sum(x => x.Votes)), Color.black, 13);
                if (!IsSect(b))
                {
                    var st = StabilityOf(b);
                    mid.Text(string.Format(GameTool.LS("politics_stability"), st, (int)Math.Round(Rules.StabilityTaxRate(st) * 100)), st < 25 ? RED : st >= 75 ? GREEN : GOLD, 12);
                }
                mid.Draw();
            });
        }

        /// <summary>The assembly of an area in a ring: each master's town or sect, its weight and opinion on the area policies.</summary>
        public static void OpenAssemblyRing(int area)
        {
            if (!Enabled || !Rules.IsLeaderArea(area)) return;
            TaoistWindows.CloseMine(true);
            TaoistWindows.Open1(() =>
            {
                var ui = new UICustom1(string.Format(GameTool.LS("politics_assembly_window"), area), GameTool.LS("politics_ring_back"), () => OpenAssembly(area));
                var l = LeaderOf(area);
                var leader = LeaderUnit(area);
                var active = l?.Policies.ToList() ?? new List<string>();
                var others = Rules.AREA_POLICIES.Where(x => !active.Contains(x)).ToList();
                var members = AreaMembers(area).Where(x => Alive(MasterOf(x))).ToList();
                var seats = members.Select(mb =>
                {
                    var u = MasterOf(mb);
                    var s = new RingSeat { Unit = u, Sub = $"{mb.name} - {string.Format(GameTool.LS("politics_ring_votes"), WeightOf(mb))}", Highlight = leader != null && u.GetUnitId() == leader.GetUnitId() };
                    Opinion(s, u, others, active, AreaFitOf, AreaPolicyName);
                    return s;
                }).ToList();
                var mid = new MiddleBlock(ui, OpenRing(ui, seats))
                    .Text(l == null ? GameTool.LS("politics_assembly_no_leader") : string.Format(GameTool.LS("politics_ring_leader"), leader?.GetName() ?? "-", LeaderBuild(area)?.name ?? "-"), GOLD, 15, FontStyle.Bold)
                    .Text(string.Format(GameTool.LS("politics_policies_active"), active.Count, AreaSlotsOf(area)), GOLD, 14, FontStyle.Bold);
                if (active.Count == 0) mid.Text(GameTool.LS("politics_none"), Color.gray, 13);
                foreach (var k in active) mid.Text(AreaPolicyName(k), GREEN, 13);
                mid.Gap(0.3f).Text(string.Format(GameTool.LS("politics_ring_count"), members.Count, members.Sum(WeightOf)), Color.black, 13).Draw();
            });
        }
    }
}
