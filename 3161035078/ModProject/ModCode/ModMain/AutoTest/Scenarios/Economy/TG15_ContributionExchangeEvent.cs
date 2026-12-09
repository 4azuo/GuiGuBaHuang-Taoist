using ModLib.AutoTest;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Enum;
using MOD_nE7UL2.Mod;
using ModLib.Enum;
using ModLib.Helper;
using ModLib.Mod;
using ModLib.Object;
using System;
using System.Linq;
using static MOD_nE7UL2.AutoTest.AutoTestHelper;

namespace MOD_nE7UL2.AutoTest.Scenarios.Economy
{
    /// <summary>
    /// TG-15 (ContributionExchangeEvent): Sect exchange ratio is positive.
    /// </summary>
    public class TG15_ContributionExchangeEvent : IScenarioDefinition
    {
        /// <summary>Scenario id (see 3161035078/tests/scenarios.json).</summary>
        public string Id => "TG-15";

        /// <summary>Builds the scenario and its steps.</summary>
        public Scenario Create()
        {
            return new Scenario { Id = "TG-15", Feature = "ContributionExchangeEvent", Title = "Sect exchange ratio is positive" }
                .Step("ratio", c =>
                {
                    var ratio = ContributionExchangeEvent.GetExchangeRatio();
                    c.Assert(ratio > 0, $"base ratio {ratio}");
                    // the ratio of the month is picked again on the base of now: the one of the last month was picked on
                    // the base of then (a scenario run before in the same game changed the S&M settings or the prices:
                    // 76 against 31..53 seen)
                    ContributionExchangeEvent.Instance.RandomRatio();
                    var cur = ContributionExchangeEvent.Instance.CurMonthRatio;
                    c.AssertBetween(cur, Math.Floor(ratio * 0.8) - 1, Math.Ceiling(ratio * 1.3) + 1, "monthly ratio in 80%..130% of base");
                });
        }
    }
}
