using System.Collections.Generic;
using ModLib.AutoTest;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System.Linq;
using static ModLib.AutoTest.AutoTestHelper;
using static ModLib.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Town
{
    /// <summary>
    /// TG-59 (WantedEvent): bounties paid from a town budget. Posting takes the reward from the budget (duplicates and
    /// rewards under the minimum are refused); a hunter who wins kills the target and gets the reward; a failed hunt keeps
    /// the bounty; an expired bounty is refunded; a bounty on the player brings an ambush drama where paying 1.5 x the
    /// reward clears the name; the bounty board shows the wanted list.
    /// </summary>
    public class TG59_Wanted : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-59";

        private static WantedEvent W => WantedEvent.Instance;

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            MapBuildTown town = null;
            WorldUnitBase master = null, target = null, target2 = null, hunter = null;
            List<WorldUnitBase> others = null;
            var publicRate = 15.0;
            return new Scenario { Id = "TG-59", Feature = "WantedEvent", Title = "Bounties: post, hunt, expire, wanted player, wanted list", Overlay = false }
                .Step("town", c =>
                {
                    if (!c.Assert(W != null, "WantedEvent loaded")) return;
                    // no public notice of a month run by the test (the budgets checked)
                    publicRate = PursuitConfig.Conf.Wanted.PublicPostRate;
                    PursuitConfig.Conf.Wanted.PublicPostRate = 0;
                    if (!TravelTo(c, FindTown(t => Has(t, MapBuildSubType.TownBounty) && TownPoliticsEvent.FeatureOpen(t, "wanted") && MapBuildPropertyEvent.GetTownMaster(t) != null && !MapBuildPropertyEvent.GetTownMaster(t).IsPlayer()))) return;
                    town = BagTown(c);
                    master = MapBuildPropertyEvent.GetTownMaster(town);
                    var npcs = Npcs.Where(x => x.GetUnitId() != master.GetUnitId() && !HirePeopleEvent.IsHired(x)).OrderBy(x => x.GetGradeLvl()).ToList();
                    target = npcs.FirstOrDefault(); target2 = npcs.Skip(1).FirstOrDefault();
                    hunter = npcs.LastOrDefault();
                    others = npcs.Skip(2).Where(x => x != hunter).Take(4).ToList();
                    MapBuildPropertyEvent.AddBuildProperty(town, WantedEvent.MinReward(Player) * 20);
                    c.Assert(target != null && target2 != null && hunter != null, $"master {master.GetName()}, targets {target?.GetName()}, {target2?.GetName()}, hunter {hunter?.GetName()}");
                })
                .Step("post", c =>
                {
                    if (target == null) return;
                    var min = WantedEvent.MinReward(target);
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.AssertEqual("wanted_err_min", W.Post(town, master, target, min - 1), "a reward under the minimum is refused");
                    c.AssertEqual(null, W.Post(town, master, target, min), $"bounty of {min:#,##0} on {target.GetName()}");
                    c.AssertEqual(budget - min, MapBuildPropertyEvent.GetBuildProperty(town), "the reward left the town budget");
                    c.AssertEqual("wanted_err_already", W.Post(town, master, target, min), "a second bounty of the same town is refused");
                })
                .Step("hunt won", c =>
                {
                    var b = target == null ? null : WantedEvent.On(target).FirstOrDefault();
                    if (!c.Assert(b != null, "bounty listed")) return;
                    var hm = hunter.GetUnitMoney();
                    W.Hunt(b, hunter, 0f, 0f);
                    c.Assert(target.isDie, "the hunter killed the target");
                    c.AssertEqual(hm + b.Reward, hunter.GetUnitMoney(), "the hunter got the reward");
                    c.Assert(!W.Bounties.Contains(b), "bounty done");
                })
                .Step("hunt failed, expired", c =>
                {
                    if (target2 == null) return;
                    W.Post(town, master, target2, WantedEvent.MinReward(target2));
                    var b = WantedEvent.On(target2).First();
                    W.Hunt(b, hunter, 100f, 100f);
                    c.Assert(!target2.isDie && W.Bounties.Contains(b) && b.Attempts == 1, "a failed hunt keeps the bounty");
                    var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    b.PostedMonth = GameHelper.GetGameTotalMonth() - WantedEvent.EXPIRE_MONTHS;
                    W.OnMonthly();
                    c.Assert(!W.Bounties.Contains(b) && MapBuildPropertyEvent.GetBuildProperty(town) == budget + b.Reward, "expired: refunded to the town budget");
                })
                .Step("personal bounty", c =>
                {
                    // a poster of a good nature with the money: deposit + fee at once, the rest after the kill
                    var poster = others?.FirstOrDefault(x => !ClanElderEvent.BadNature(x));
                    var t3 = others?.FirstOrDefault(x => x != poster);
                    if (poster == null || t3 == null) { c.Skip("not enough cultivators"); return; }
                    var reward = WantedEvent.MinReward(t3) * 2;
                    poster.AddUnitMoney(reward * 2);
                    var pm = poster.GetUnitMoney(); var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.AssertEqual(null, W.Post(town, poster, t3, reward, true), $"{poster.GetName()} posts {reward:#,##0} on {t3.GetName()} from its purse");
                    c.AssertEqual(pm - WantedEvent.PersonalCost(reward), poster.GetUnitMoney(), "deposit and fee paid");
                    c.AssertEqual(budget + WantedEvent.Fee(reward), MapBuildPropertyEvent.GetBuildProperty(town), "the fee goes to the town");
                    var b = WantedEvent.On(t3).First();
                    c.Assert(b.Personal && b.Paid == WantedEvent.Deposit(reward) && b.Owed == reward - b.Paid, "deposit held, the rest owed");
                    var hm = hunter.GetUnitMoney();
                    W.Hunt(b, hunter, 0f, 0f);
                    c.Assert(t3.isDie, "the hunter killed the target");
                    c.AssertEqual(hm + reward, hunter.GetUnitMoney(), "the hunter got the deposit and the rest");
                })
                .Step("defaulter", c =>
                {
                    // a poster without the money for the rest: the town master posts a bounty on it
                    var poster = others?.Where(x => !x.isDie).Skip(1).FirstOrDefault();
                    var t4 = others?.Where(x => !x.isDie && x != poster).Skip(1).FirstOrDefault();
                    if (poster == null || t4 == null || poster.GetUnitId() == master.GetUnitId()) { c.Skip("not enough cultivators"); return; }
                    var reward = WantedEvent.MinReward(t4) * 2;
                    poster.AddUnitMoney(WantedEvent.PersonalCost(reward) - poster.GetUnitMoney());
                    c.AssertEqual(null, W.Post(town, poster, t4, reward, true), $"{poster.GetName()} posts on {t4.GetName()} with no money left");
                    var b = WantedEvent.On(t4).First();
                    W.Hunt(b, hunter, 0f, 0f);
                    c.Assert(t4.isDie, "the hunter killed the target");
                    c.Assert(WantedEvent.On(poster).Any(x => x.PosterId == master.GetUnitId()), $"{master.GetName()} posts a bounty on the defaulter {poster.GetName()}");
                    c.Assert(TaoistLogEvent.Instance.Entries.Any(x => x.Key == "log_wanted_defaulted"), "Taoist log");
                    foreach (var x in WantedEvent.On(poster)) W.Refund(x, "log_wanted_cancel");
                })
                .Step("unpaid: the story", c =>
                {
                    // the player killed the target of a personal bounty, the poster does not pay the rest
                    var poster = others?.FirstOrDefault(x => !x.isDie && x.GetUnitId() != master.GetUnitId());
                    if (poster == null) { c.Skip("no poster"); return; }
                    var b = new WantedEvent.Bounty { TownId = town.buildData.id, TargetId = hunter.GetUnitId(), PosterId = poster.GetUnitId(), Reward = 3000, Paid = 900, Personal = true };
                    c.Bag["unpaidIntim"] = (double)poster.data.unitData.relationData.GetIntim(Player.GetUnitId());
                    c.Bag["unpaidPoster"] = poster.GetUnitId();
                    W.AskDefaulted(b);
                }, 1500)
                .Step("unpaid: forgive", c =>
                {
                    if (!c.Bag.ContainsKey("unpaidPoster")) return;
                    var labels = DramaOptions().Select(x => x.Item2).ToList();
                    c.Assert(new[] { "wanted_unpaid_o1", "wanted_unpaid_o2", "wanted_unpaid_o3" }.All(k => labels.Contains(GameTool.LS(k))), $"report / collect / forgive: {string.Join(" | ", labels)}");
                    c.Assert(ChooseOption(GameTool.LS("wanted_unpaid_o3")), "forgive");
                    var poster = WantedEvent.Unit((string)c.Bag["unpaidPoster"]);
                    c.Assert(poster.data.unitData.relationData.GetIntim(Player.GetUnitId()) > System.Convert.ToDouble(c.Bag["unpaidIntim"]), "the poster is grateful");
                    DismissDramas();
                }, 1500)
                .Step("wanted player", c =>
                {
                    if (town == null) return;
                    c.AssertEqual(null, W.Post(town, master, Player, WantedEvent.MinReward(Player)), "bounty on the player");
                }, 1500)
                .Step("notice", c =>
                {
                    c.Assert(DramaText().Contains(town?.name ?? "?"), $"notice drama: {DramaText()}");
                    DismissDramas();
                }, 1500)
                .Step("hunter comes", c =>
                {
                    var b = WantedEvent.On(Player).FirstOrDefault();
                    if (b == null) return;
                    // the spirit sense of the player must not sense the ambush (random: the hunter would never come)
                    SpiritSenseEvent.TestRoll = 100f;
                    try { W.Hunt(b, hunter); }
                    finally { SpiritSenseEvent.TestRoll = null; }
                }, 1500)
                .Step("ambush", c =>
                {
                    var b = WantedEvent.On(Player).FirstOrDefault();
                    if (!c.Assert(b != null, "bounty on the player")) return;
                    var labels = DramaOptions().Select(x => x.Item2).ToList();
                    var clear = string.Format(GameTool.LS("wanted_ambush_o2"), WantedEvent.ClearNamePrice(b));
                    c.Assert(labels.Contains(GameTool.LS("wanted_ambush_o1")) && labels.Contains(clear), $"ambush options: {string.Join(" | ", labels)}");
                    var price = WantedEvent.ClearNamePrice(b);
                    if (Player.GetUnitMoney() < price) Player.AddUnitMoney(price);
                    var m = Player.GetUnitMoney(); var budget = MapBuildPropertyEvent.GetBuildProperty(town);
                    c.Assert(ChooseOption(clear), "clear the name");
                    c.AssertEqual(m - price, Player.GetUnitMoney(), $"paid {price:#,##0}");
                    c.AssertEqual(budget + price + b.Reward, MapBuildPropertyEvent.GetBuildProperty(town), "the town gets the payment and its reward back");
                    c.Assert(WantedEvent.On(Player).Count == 0, "the player is no longer wanted");
                }, 1500)
                .Step("bounty board", c =>
                {
                    DismissDramas();
                    if (target2 == null) return;
                    W.Post(town, master, target2, WantedEvent.MinReward(target2));
                    OpenTownUI<UITownBounty>(UIType.TownBounty, ui => ui.InitData(town));
                }, 1500)
                .Step("wanted list", c =>
                {
                    var btn = FindButtons(UIType.TownBounty, GameTool.LS("wanted_list")).LastOrDefault();
                    if (!c.Assert(btn != null, "'Wanted list' button on the bounty board")) return;
                    btn.Item.onClick.Invoke();
                }, 1500)
                .Step("list shown", c =>
                {
                    var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
                    c.Assert(search != null && WantedEvent.IsOpenWantedList, "wanted list opened (portraits)");
                    c.Assert(search != null && search.units.ToArray().Any(x => x.GetUnitId() == target2?.GetUnitId()), $"{target2?.GetName()} is in the wanted list");
                    // a click on a portrait opens its NPC info
                    if (target2 != null) g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(target2, false);
                }, 1500)
                .Step("details", c =>
                {
                    var info = g.ui.GetUI<UINPCInfo>(UIType.NPCInfo);
                    if (!c.Assert(info != null, "NPC info opened")) return;
                    c.Assert(info.tglTitle1.gameObject.activeSelf && !info.tglTitle2.gameObject.activeSelf && !info.tglTitle7.gameObject.activeSelf, "first tab only");
                    var b = WantedEvent.On(target2).FirstOrDefault();
                    c.Assert(b != null && FindTexts(info, b.Reward.ToString("#,##0")).Any(), "bounty details shown");
                    CloseAll(UIType.NPCInfo, UIType.NPCSearch, UIType.TownBounty);
                    c.Assert(!WantedEvent.IsOpenWantedList, "closed");
                }, 1000)
                .Step("month log", c =>
                {
                    var keys = TaoistLogEvent.Instance.Entries.Select(x => x.Key).ToList();
                    c.Assert(new[] { "log_wanted_post", "log_wanted_claimed", "log_wanted_failed", "log_wanted_expired", "log_wanted_ambush", "log_wanted_cleared" }.All(keys.Contains), "bounty events in the Taoist log");
                    PursuitConfig.Conf.Wanted.PublicPostRate = publicRate;
                })
                // 6.6.4: the public notices (no hatred needed: an evil cultivator around the town)
                .Step("public notice", c =>
                {
                    if (town == null) return;
                    var outlaw = W.OutlawNear(town);
                    if (outlaw == null) { c.Skip($"no evil cultivator within {PursuitConfig.Conf.Wanted.PublicRange} cells of {town.name}"); return; }
                    c.Assert(MeritEvent.Side(outlaw) < 0, $"{outlaw.GetName()}: evil");
                    MapBuildPropertyEvent.AddBuildProperty(town, WantedEvent.MinReward(outlaw) * 4);
                    var count = W.BoardCount(town);
                    c.Assert(W.PostPublic(town), $"the town posts on {outlaw.GetName()}");
                    var b = W.Bounties.FirstOrDefault(x => x.TownId == town.buildData.id && x.TargetId == outlaw.GetUnitId());
                    c.Assert(b != null && !b.Personal && b.PosterId == master.GetUnitId(), "a notice of the town, its master the poster");
                    c.AssertEqual(count + 1, W.BoardCount(town), "on the board");
                    c.Assert(W.OutlawNear(town)?.GetUnitId() != outlaw.GetUnitId(), "not posted twice");
                    if (b != null) W.Refund(b, "log_wanted_expired");
                });
        }
    }
}
