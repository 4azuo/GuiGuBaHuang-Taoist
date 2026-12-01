using ModLib.AutoTest;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;
using static MOD_nE7UL2.AutoTest.TownTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.UI
{
    /// <summary>
    /// TG-100 (ModLib DramaHelper): the drama queue. A drama opened while another is open waits for it (and for the quiet
    /// period after it, the dramas of the options of a game's drama); a continuation (opened by an option callback,
    /// AsContinuation) goes to the front; a drama queued on the map waits while a screen opened after it is up (the NPC
    /// info), a screen already up when it was queued does not hold it.
    /// </summary>
    public class TG100_DramaQueue : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-100";

        private static readonly UIType.UITypeBase[] DRAMAS = { UIType.DramaDialogue, UIType.DramaFortuitous, UIType.DramaHerdNPC, UIType.DramaDialogueBigTexture, UIType.DramaBigTexture };

        /// <summary>Closes the open dramas only (not the NPC info).</summary>
        private static void CloseDramas()
        {
            foreach (var t in DRAMAS)
                if (g.ui.HasUI(t)) g.ui.CloseUI(t);
        }

        /// <summary>Opens a drama at once (as the game does: not queued).</summary>
        private static void OpenNow(string text)
        {
            DramaHelper.QueueDramas = false;
            try { DramaHelper.OpenDrama2(text, new List<string> { "OK" }, null, "xinjianhualuo1"); }
            finally { DramaHelper.QueueDramas = true; }
        }

        private static void Open(string text) => DramaHelper.OpenDrama2(text, new List<string> { "OK" }, null, "xinjianhualuo1");

        private static bool Shows(string text) => DramaHelper.GetOpenDrama() != null && DramaText().Contains(text);

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            var closedAt = DateTime.MinValue;
            WorldUnitBase npc = null;
            return new Scenario { Id = "TG-100", Feature = "DramaHelper", Title = "Drama queue: one drama at a time, continuations first, held by a new screen", Overlay = false }
                .Step("a drama open, others queued", c =>
                {
                    // the runner closes a drama left open 5 s (stray dramas): this scenario keeps them open on purpose
                    c.Bag["timeout"] = AutoTestRunner.DramaTimeoutSec;
                    AutoTestRunner.DramaTimeoutSec = 600;
                    DismissDramas();
                    DramaHelper.ClearDramaQueue();
                    OpenNow("TG-100 A: the first drama");
                    c.AssertEqual(0, DramaHelper.QueuedDramas, "nothing queued yet");
                }, 800)
                .Step("queue", c =>
                {
                    c.Assert(Shows("TG-100 A"), "drama A open");
                    Open("TG-100 B: queued first");
                    Open("TG-100 C: queued second");
                    // the next line of a story, opened by an option of A: before B and C
                    DramaHelper.AsContinuation(() => Open("TG-100 A2: the continuation of A"));
                    c.AssertEqual(3, DramaHelper.QueuedDramas, "B, C and the continuation A2 queued (A still open)");
                    c.Assert(Shows("TG-100 A"), "A still shown: nothing opened over it");
                    c.Snap("drama A, 3 queued");
                    CloseDramas();
                }, 300)
                .Wait("the continuation opens", c => Shows("TG-100 A2"), 5000, 100)
                .Step("continuation first", c =>
                {
                    c.AssertEqual(2, DramaHelper.QueuedDramas, "A2 first (a continuation goes to the front), B and C still queued");
                    c.Snap("continuation A2");
                    CloseDramas();
                    closedAt = DateTime.Now;
                }, 200)
                .Wait("B opens after the quiet period", c => Shows("TG-100 B"), 8000, 100)
                .Step("B after the quiet period", c =>
                {
                    var ms = (DateTime.Now - closedAt).TotalMilliseconds;
                    c.Assert(ms >= DramaHelper.QueueQuietMs - 100, $"B opened {ms:0} ms after A2 closed (quiet {DramaHelper.QueueQuietMs} ms: the dramas of a game's options come first)");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "C still queued (one at a time, in order)");
                    CloseDramas();
                }, 200)
                .Wait("C opens last", c => Shows("TG-100 C"), 8000, 100)
                .Step("a chain of the game's dramas", c =>
                {
                    CloseDramas();
                    OpenNow("TG-100 X1: the game's drama");
                }, 800)
                .Step("a mod drama queued behind the chain", c =>
                {
                    Open("TG-100 Y: queued behind the game's chain");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "Y queued");
                    // the player answers X1: the game closes it and opens the drama of the option a moment later (300 ms,
                    // with the timer of ModLib: the steps of the runner are too slow to make the gap)
                    CloseDramas();
                    ModLib.Mod.ModDelayEvent.Instance.DelayEvent(ModLib.Mod.ModDelayEvent.Instance, () => OpenNow("TG-100 X2: the drama of the option"), 300);
                }, 1500)
                .Step("Y waits for the end of the chain", c =>
                {
                    c.Assert(Shows("TG-100 X2"), "X2 shown, nothing opened over it");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "Y still queued");
                    CloseDramas();
                }, 200)
                .Wait("Y after the chain", c => Shows("TG-100 Y"), 8000, 100)
                .Step("a drama left open", c =>
                {
                    CloseDramas();
                    // the player is away: nothing closes the drama, nothing opens over it (no time limit)
                    OpenNow("TG-100 L: the player is away");
                    Open("TG-100 M: queued behind L");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "M queued");
                }, 12000)
                .Step("never opened over an open drama", c =>
                {
                    c.Assert(Shows("TG-100 L"), "L still shown after 12 s");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "M still queued");
                    c.Snap("L left open, M queued");
                    CloseDramas();
                }, 200)
                .Wait("M opens when L is answered", c => Shows("TG-100 M"), 8000, 100)
                .Step("held by a new screen", c =>
                {
                    c.AssertEqual(0, DramaHelper.QueuedDramas, "the queue is empty");
                    CloseDramas();
                    // a drama of the game, a mod drama queued behind it on the map; then an option of the game's drama
                    // opens the NPC info ("View")
                    OpenNow("TG-100 D: the game's drama");
                }, 800)
                .Step("queued on the map, the NPC info opens", c =>
                {
                    Open("TG-100 E: queued on the map");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "E queued");
                    npc = Npcs.FirstOrDefault(x => x != null && !x.isDie);
                    if (npc == null) { c.Skip("no NPC"); return; }
                    CloseDramas();
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                }, 3000)
                .Step("E held while the NPC info is up", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    c.Assert(g.ui.HasUI(UIType.NPCInfo), "the NPC info is up");
                    c.Assert(DramaHelper.GetOpenDrama() == null && DramaHelper.QueuedDramas == 1, "E still queued after 3 s: not opened over a screen that came after it");
                    c.Snap("NPC info, E held");
                    CloseAll(UIType.NPCInfo);
                }, 300)
                .Wait("E opens back on the map", c => npc == null || Shows("TG-100 E"), 8000, 100)
                .Step("a screen up when queued does not hold", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    CloseDramas();
                    g.ui.OpenUISafe<UINPCInfo>(UIType.NPCInfo).InitData(npc, false);
                }, 1500)
                .Step("over the NPC info", c =>
                {
                    if (npc == null) { c.Skip("no NPC"); return; }
                    OpenNow("TG-100 F: a drama over the NPC info");
                    Open("TG-100 G: queued over the NPC info");
                    c.AssertEqual(1, DramaHelper.QueuedDramas, "G queued behind F");
                    CloseDramas();
                }, 300)
                .Wait("G opens over the NPC info", c => npc == null || Shows("TG-100 G"), 8000, 100)
                .Step("done", c =>
                {
                    if (npc != null)
                    {
                        c.Assert(g.ui.HasUI(UIType.NPCInfo), "G opened with the NPC info still up (it was up when G was queued)");
                        c.Snap("G over the NPC info");
                    }
                    DramaHelper.ClearDramaQueue();
                    DramaHelper.QueueDramas = true;
                    DismissDramas();
                    if (c.Bag.ContainsKey("timeout")) AutoTestRunner.DramaTimeoutSec = (int)c.Bag["timeout"];
                }, 300);
        }
    }
}
