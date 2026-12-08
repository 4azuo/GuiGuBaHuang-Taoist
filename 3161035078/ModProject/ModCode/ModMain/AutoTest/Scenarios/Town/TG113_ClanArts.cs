using ModLib.AutoTest;
using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Helper;
using MOD_nE7UL2.Mod;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;
using static MOD_nE7UL2.Helper.ClanArtsRules;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-113 (ClanArtsEvent, 6.6.0): an NPC clan of the world: its head sets its strongest techniques in the pyramid (the
    /// best first, one per technique); who may learn each row (the head, its elders, its members, an outsider); a year
    /// with a sure roll: NPCs of the clan learn arts of their rows stronger than their own and use them; a child of the
    /// clan grown up learns the arts of its row; a succession moves the arts; the window (6 places in rows 1 / 2 / 3) and
    /// a click of the player (an outsider: not allowed). The arts of the clan are put back.
    /// </summary>
    public class TG113_ClanArts : IScenarioDefinition
    {
        public string Id => "TG-113";

        public Scenario Create()
        {
            string head = null;
            ArtSlot[] saved = null;
            MapBuildTown town = null;
            WorldUnitBase settled = null;
            return new Scenario { Id = Id, Feature = "ClanArtsEvent", Title = "Clan arts: the pyramid, who learns, NPCs learning, grown children", Overlay = false }
                .Step("settle", c =>
                {
                    // a save without a clan of NPCs: an NPC with a family buys a house in a town (as TG-72), put back at the end
                    if (ClanArtsEvent.AllHeads().Any(x => !ClanEvent.IsPlayerClan(x))) return;
                    if (!TravelTo(c, FindTown(x => x.IsSmallTown()) ?? FindTown(x => true))) return;
                    town = BagTown(c);
                    c.Bag["estate"] = JsonConvert.SerializeObject(EstateEvent.Get(town));
                    c.Bag["budget"] = MapBuildPropertyEvent.GetBuildProperty(town);
                    settled = Npcs.Where(x => !HirePeopleEvent.IsHired(x) && !FamilyEvent.IsFamilyOfPlayer(x) && !EstateEvent.HousesOf(x).Any())
                        .Where(x => ClanEvent.Members(x).All(m => !m.IsPlayer())).OrderByDescending(x => ClanEvent.Members(x).Count).FirstOrDefault();
                    if (!c.Assert(settled != null && ClanEvent.Members(settled).Count >= ClanEvent.Conf.MinMembers, $"an NPC with a family ({settled?.GetName()})")) return;
                    c.Bag["pos"] = settled.GetUnitPos();
                    c.Bag["money"] = settled.GetUnitMoney();
                    settled.SetUnitPos(town.GetOrigiPoint());
                    settled.SetUnitMoney(int.MaxValue / 2);
                    c.AssertEqual("buy", EstateEvent.NpcHouse(settled, 1, () => 0, town), $"{settled.GetName()} settles in {town.name} ({ClanEvent.Members(settled).Count} members)");
                }, 1500)
                .Step("an NPC clan", c =>
                {
                    head = ClanArtsEvent.AllHeads().Where(x => !ClanEvent.IsPlayerClan(x))
                        .OrderByDescending(x => ClanEvent.Members(FamilyEvent.Unit(x)).Count).FirstOrDefault();
                    if (!c.Assert(head != null, "a clan of NPCs in the world")) return;
                    saved = ClanArtsEvent.Of(head).Select(x => x?.Copy()).ToArray();
                    var h = FamilyEvent.Unit(head);
                    c.Info($"{ClanEvent.ClanName(h)}: {ClanEvent.Members(h).Count} member(s), head grade {h.GetGradeLvl()}, {ClanArtsEvent.Known(h).Count} technique(s)");
                })
                .Step("the head sets its arts", c =>
                {
                    if (head == null) return;
                    var h = FamilyEvent.Unit(head);
                    for (var i = 0; i < SLOTS; i++) ClanArtsEvent.Of(head)[i] = null;
                    ClanArtsEvent.SetStrongest(h, GameHelper.GetGameTotalMonth());
                    var arts = ClanArtsEvent.Of(head);
                    var known = ClanArtsEvent.Known(h);
                    c.AssertEqual(System.Math.Min(SLOTS, known.Select(x => (x.Type, x.BaseId)).Distinct().Count()), arts.Count(x => x != null), "its techniques in the places (at most 6)");
                    c.Assert(arts.Where(x => x != null).Zip(arts.Where(x => x != null).Skip(1), (a, b) => a.Grade >= b.Grade).All(x => x), "the strongest first");
                    c.Info("arts: " + string.Join(" | ", arts.Select((a, i) => $"{i + 1}:{(a == null ? "-" : $"{a.Name} g{a.Grade}")}")));
                })
                .Step("who may learn", c =>
                {
                    if (head == null) return;
                    var h = FamilyEvent.Unit(head);
                    c.Assert(Enumerable.Range(0, SLOTS).All(i => ClanArtsEvent.MayLearn(h, head, i)), "the head: every row");
                    var member = ClanEvent.Members(h).FirstOrDefault(x => x.GetUnitId() != head && !ClanArtsEvent.IsElderOf(x, head));
                    if (member != null)
                        c.Assert(!ClanArtsEvent.MayLearn(member, head, 0) && !ClanArtsEvent.MayLearn(member, head, 1) && ClanArtsEvent.MayLearn(member, head, 3), $"a member ({member.GetName()}): the last row only");
                    var outsider = Npcs.FirstOrDefault(x => !x.isDie && ClanArtsEvent.ClanOf(x) == null);
                    if (outsider != null) c.Assert(!ClanArtsEvent.MayLearn(outsider, head, 3), $"an outsider ({outsider.GetName()}): nothing");
                })
                .Step("a year: NPCs learn", c =>
                {
                    if (head == null) return;
                    var h = FamilyEvent.Unit(head);
                    var arts = ClanArtsEvent.Of(head);
                    // the NPCs of the clan with an art of their rows stronger than their own (one art learnt a year)
                    bool Wants(WorldUnitBase u) => Enumerable.Range(0, SLOTS).Any(i => arts[i] != null && ClanArtsEvent.MayLearn(u, head, i)
                        && !ClanArtsEvent.Knows(u, arts[i]) && Stronger(arts[i], ClanArtsEvent.InUse(u, (MartialType)arts[i].Type)?.Grade ?? -1, ClanArtsEvent.InUse(u, (MartialType)arts[i].Type)?.Level ?? 0));
                    var wanting = ClanEvent.Members(h).Where(x => !x.IsPlayer() && Wants(x)).ToDictionary(x => x.GetUnitId(), x => ClanArtsEvent.Known(x).Count);
                    var n = ClanArtsEvent.Year(() => 0f);
                    c.Info($"a year at a sure roll: {n} art(s) learnt in every clan; {wanting.Count} member(s) of this clan had a stronger art to learn");
                    var learnt = wanting.Count(kv => ClanArtsEvent.Known(FamilyEvent.Unit(kv.Key)).Count > kv.Value);
                    c.AssertEqual(wanting.Count, learnt, "each of them learnt one art of its rows");
                })
                .Step("a child grown up", c =>
                {
                    if (head == null) return;
                    var h = FamilyEvent.Unit(head);
                    var child = ClanEvent.Members(h).FirstOrDefault(x => x.GetUnitId() != head && !x.IsPlayer());
                    if (child == null) { c.Skip("no member to stand for a grown child"); return; }
                    var n = ClanArtsEvent.OnGrown(child);
                    var arts = ClanArtsEvent.Of(head);
                    c.Assert(Enumerable.Range(3, 3).All(i => arts[i] == null || ClanArtsEvent.Knows(child, arts[i]) || !Stronger(arts[i], ClanArtsEvent.InUse(child, (MartialType)arts[i].Type)?.Grade ?? -1, ClanArtsEvent.InUse(child, (MartialType)arts[i].Type)?.Level ?? 0)),
                        $"{child.GetName()}: the arts of the last row known or weaker than its own ({n} learnt now)");
                })
                .Step("succession", c =>
                {
                    if (head == null) return;
                    var before = ClanArtsEvent.Of(head).Count(x => x != null);
                    ClanArtsEvent.Transfer(head, "tg113-heir");
                    c.AssertEqual(before, ClanArtsEvent.Of("tg113-heir").Count(x => x != null), "the arts go to the new head");
                    ClanArtsEvent.Transfer("tg113-heir", head);
                    ClanArtsEvent.Instance.Arts.Remove("tg113-heir");
                })
                .Step("window", c =>
                {
                    if (head == null) return;
                    ClanArtsEvent.Open(head);
                }, 1500)
                .Step("window shown", c =>
                {
                    if (head == null) return;
                    c.AssertEqual(SLOTS, ClanArtsEvent.SlotButtons.Count, "6 places in rows 1 / 2 / 3");
                    c.Snap("clan-arts");
                    // the player is not of this clan: a click on an art is refused
                    if (ClanArtsEvent.ClanOf(Player) != head && ClanArtsEvent.Of(head)[3] != null)
                    {
                        ClanArtsEvent.Click(head, 3);
                        c.Assert(ScreenTexts().Any(x => x.Contains(GameTool.LS("clanarts_not_allowed_3"))), "an outsider: a message, no art learnt");
                        c.Snap("not-allowed");
                    }
                    CloseAll();
                }, 800)
                .Step("restore", c =>
                {
                    if (head == null || saved == null) return;
                    var arts = ClanArtsEvent.Of(head);
                    for (var i = 0; i < SLOTS; i++) arts[i] = saved[i];
                    if (town == null) return;
                    EstateEvent.Instance.Towns[town.buildData.id] = JsonConvert.DeserializeObject<EstateEvent.TownEstate>((string)c.Bag["estate"]);
                    MapBuildPropertyEvent.AddBuildProperty(town, (long)c.Bag["budget"] - MapBuildPropertyEvent.GetBuildProperty(town));
                    if (settled != null && !settled.isDie)
                    {
                        settled.SetUnitPos((UnityEngine.Vector2Int)c.Bag["pos"]);
                        settled.SetUnitMoney((int)c.Bag["money"]);
                    }
                    if (!ClanArtsEvent.AllHeads().Contains(head)) ClanArtsEvent.Instance.Arts.Remove(head);
                });
        }
    }
}
