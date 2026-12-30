using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The options of the S&amp;M configs as a list to show outside the game (TaoistApi 9: the part SM.Options of ProfileJson),
    /// in the sections and the order of the S&amp;M window. A new option of SMGlobalConfigsEvent is added here too (checked by
    /// the unit tests: every property is in SECTIONS or in HIDDEN).
    /// </summary>
    public static class SMOptions
    {
        /// <summary>How a value reads: Toggle (on / off), Percent (a rate added to x1: 0.5 = +50 %), Number, Choice (the text
        /// of the item chosen).</summary>
        public enum Kind { Toggle, Percent, Number, Choice }

        /// <summary>An option: its property, the localText key of its label, its kind, the keys of its items (Choice).</summary>
        public class Option
        {
            public string Property, Label;
            public Kind Kind;
            public string[] Items;
        }

        private static Option T(string property, string label) => new Option { Property = property, Label = label, Kind = Kind.Toggle };
        private static Option P(string property, string label) => new Option { Property = property, Label = label, Kind = Kind.Percent };
        private static Option N(string property, string label) => new Option { Property = property, Label = label, Kind = Kind.Number };
        private static Option C(string property, string label, params string[] items) => new Option { Property = property, Label = label, Kind = Kind.Choice, Items = items };

        /// <summary>The sections of the window: the localText key of the title, the options.</summary>
        public static readonly (string Title, Option[] Options)[] SECTIONS =
        {
            ("smcfgs000", new[]
            {
                P(nameof(SMGlobalConfigsEvent.AddAtkRate), "smcfgs001"),
                P(nameof(SMGlobalConfigsEvent.AddDefRate), "smcfgs002"),
                P(nameof(SMGlobalConfigsEvent.AddHpRate), "smcfgs003"),
                P(nameof(SMGlobalConfigsEvent.AddBasisRate), "smcfgs004"),
                P(nameof(SMGlobalConfigsEvent.AddMonstShieldRate), "smcfgs214"),
                P(nameof(SMGlobalConfigsEvent.AddMonstExplodeRate), "smcfgs215"),
                P(nameof(SMGlobalConfigsEvent.AddMonstMultiplyRate), "smcfgs216"),
                T(nameof(SMGlobalConfigsEvent.MonsterPropertiesDependOnPlayerProperties), "smcfgs058"),
                T(nameof(SMGlobalConfigsEvent.NoMonsterShield), "smcfgs217"),
                T(nameof(SMGlobalConfigsEvent.NoMonsterTraits), "smcfgs252"),
                T(nameof(SMGlobalConfigsEvent.BossHasShield), "smcfgs038"),
            }),
            ("smcfgs016", new[]
            {
                P(nameof(SMGlobalConfigsEvent.AddNpcGrowRate), "smcfgs017"),
                N(nameof(SMGlobalConfigsEvent.NPCAmount), "smcfgs047"),
            }),
            ("smcfgs018", new[]
            {
                P(nameof(SMGlobalConfigsEvent.AddLevelupExpRate), "smcfgs019"),
                N(nameof(SMGlobalConfigsEvent.GrowUpSpeed), "smcfgs051"),
            }),
            ("smcfgs104", new[]
            {
                C(nameof(SMGlobalConfigsEvent.StartupPlayerRole), "smcfgs106", "smcfgs107", "smcfgs108", "smcfgs109", "smcfgs110", "smcfgs111", "smcfgs112", "smcfgs113", "smcfgs114", "smcfgs115"),
                C(nameof(SMGlobalConfigsEvent.PriorityDestinyLevel), "smcfgs025", "smcfgs026", "smcfgs027", "smcfgs028", "smcfgs029", "smcfgs030", "smcfgs031", "smcfgs032"),
            }),
            ("smcfgs127", new[]
            {
                T(nameof(SMGlobalConfigsEvent.HideSaveButton), "smcfgs021"),
                T(nameof(SMGlobalConfigsEvent.HideReloadButton), "smcfgs022"),
                T(nameof(SMGlobalConfigsEvent.LostItemWhenDie), "smcfgs056"),
                T(nameof(SMGlobalConfigsEvent.LostMoneyWhenDie), "smcfgs139"),
                T(nameof(SMGlobalConfigsEvent.LostLifespanWhenDie), "smcfgs129"),
                T(nameof(SMGlobalConfigsEvent.ComaWhenDie), "smcfgs248"),
                T(nameof(SMGlobalConfigsEvent.LostExpWhenDie), "smcfgs249"),
                T(nameof(SMGlobalConfigsEvent.Onelife), "smcfgs023"),
                T(nameof(SMGlobalConfigsEvent.AutoSaveAfterLostInBattle), "smcfgs059"),
                T(nameof(SMGlobalConfigsEvent.EnableTrainer), "smcfgs041"),
                T(nameof(SMGlobalConfigsEvent.AllFunctionsApplyToNearestUnits), "smcfgs138"),
            }),
            ("smcfgs007", new[]
            {
                P(nameof(SMGlobalConfigsEvent.AddTaxRate), "smcfgs008"),
                P(nameof(SMGlobalConfigsEvent.AddInflationRate), "smcfgs009"),
                P(nameof(SMGlobalConfigsEvent.AddBuildingCostRate), "smcfgs010"),
                P(nameof(SMGlobalConfigsEvent.AddBankAccountCostRate), "smcfgs011"),
                P(nameof(SMGlobalConfigsEvent.AddBankFee), "smcfgs012"),
                P(nameof(SMGlobalConfigsEvent.AddRefineCost), "smcfgs013"),
                P(nameof(SMGlobalConfigsEvent.AddSectExchangeRate), "smcfgs014"),
                P(nameof(SMGlobalConfigsEvent.AddItemValueRate), "smcfgs015"),
            }),
            ("smcfgs116", new[]
            {
                P(nameof(SMGlobalConfigsEvent.MarketItemNpcJoinRate), "smcfgs117"),
                P(nameof(SMGlobalConfigsEvent.MarketItemGetAttackedRate), "smcfgs118"),
                N(nameof(SMGlobalConfigsEvent.MaxSellersEachTown), "smcfgs130"),
                N(nameof(SMGlobalConfigsEvent.MaxItemsOnSeller), "smcfgs133"),
                N(nameof(SMGlobalConfigsEvent.MaxBuyersOnSellingItem), "smcfgs131"),
                T(nameof(SMGlobalConfigsEvent.OnlyActiveOnCurOrNearArea), "smcfgs134"),
            }),
            ("smcfgs020", new[]
            {
                T(nameof(SMGlobalConfigsEvent.HideBattleMap), "smcfgs024"),
                T(nameof(SMGlobalConfigsEvent.DestroyBuildingAfterTownWar), "smcfgs136"),
                T(nameof(SMGlobalConfigsEvent.AllowTownBuildupOverTime), "smcfgs050"),
                T(nameof(SMGlobalConfigsEvent.AllowTownBuildupOverTime_IncludeFirstTown), "smcfgs057"),
                T(nameof(SMGlobalConfigsEvent.OnlyPortalAtCityAndSect), "smcfgs033"),
                T(nameof(SMGlobalConfigsEvent.SectNoExchange), "smcfgs034"),
                T(nameof(SMGlobalConfigsEvent.NoRebirth), "smcfgs035"),
                T(nameof(SMGlobalConfigsEvent.NoGrowupFromBattles), "smcfgs039"),
                T(nameof(SMGlobalConfigsEvent.NoExpFromBattles), "smcfgs040"),
                T(nameof(SMGlobalConfigsEvent.NoTaxing), "smcfgs122"),
                T(nameof(SMGlobalConfigsEvent.NoMarketItem), "smcfgs123"),
                T(nameof(SMGlobalConfigsEvent.NoStalker), "smcfgs124"),
                T(nameof(SMGlobalConfigsEvent.NoQiCultivation), "smcfgs125"),
                T(nameof(SMGlobalConfigsEvent.AllowRepairGodWeapon), "smcfgs137"),
                T(nameof(SMGlobalConfigsEvent.AllowUpgradeNaturally), "smcfgs036"),
            }),
            ("smcfgs150", new[]
            {
                T(nameof(SMGlobalConfigsEvent.NoEncounter), "smcfgs151"),
                T(nameof(SMGlobalConfigsEvent.NoBankLoan), "smcfgs152"),
                T(nameof(SMGlobalConfigsEvent.NoBuyOrder), "smcfgs153"),
                T(nameof(SMGlobalConfigsEvent.NoBounty), "smcfgs154"),
                T(nameof(SMGlobalConfigsEvent.NoSeclusion), "smcfgs156"),
                T(nameof(SMGlobalConfigsEvent.NoForcedSeclusion), "smcfgs157"),
                T(nameof(SMGlobalConfigsEvent.NoFamily), "smcfgs158"),
                C(nameof(SMGlobalConfigsEvent.ChildSurname), "smcfgs160", "smcfgs161", "smcfgs162", "smcfgs163"),
                T(nameof(SMGlobalConfigsEvent.ContinueAsDescendant), "smcfgs164"),
                T(nameof(SMGlobalConfigsEvent.NoDivorce), "smcfgs254"),
                N(nameof(SMGlobalConfigsEvent.EncounterRate), "smcfgs165"),
                N(nameof(SMGlobalConfigsEvent.SeclusionRate), "smcfgs166"),
            }),
            ("smcfgs197", new[]
            {
                T(nameof(SMGlobalConfigsEvent.NoBodyCultivation), "smcfgs192"),
                T(nameof(SMGlobalConfigsEvent.NoMerit), "smcfgs193"),
                T(nameof(SMGlobalConfigsEvent.NoArtisan), "smcfgs194"),
                T(nameof(SMGlobalConfigsEvent.NoDaoHeart), "smcfgs195"),
                T(nameof(SMGlobalConfigsEvent.NoSpiritSense), "smcfgs196"),
                P(nameof(SMGlobalConfigsEvent.BodyExpRate), "smcfgs199"),
                P(nameof(SMGlobalConfigsEvent.MeritRate), "smcfgs200"),
                P(nameof(SMGlobalConfigsEvent.ArtisanExpRate), "smcfgs201"),
                P(nameof(SMGlobalConfigsEvent.DaoHeartRate), "smcfgs202"),
                P(nameof(SMGlobalConfigsEvent.SpiritSenseRate), "smcfgs203"),
            }),
            ("smcfgs198", new[]
            {
                T(nameof(SMGlobalConfigsEvent.NoEstate), "smcfgs204"),
                T(nameof(SMGlobalConfigsEvent.NoNpcHouses), "smcfgs205"),
                P(nameof(SMGlobalConfigsEvent.EstatePriceRate), "smcfgs206"),
                P(nameof(SMGlobalConfigsEvent.EstateTaxRate), "smcfgs207"),
            }),
            ("smcfgs225", new[]
            {
                P(nameof(SMGlobalConfigsEvent.SkillMasteryExpRate), "smcfgs226"),
                P(nameof(SMGlobalConfigsEvent.SkillMpCostRate), "smcfgs227"),
                P(nameof(SMGlobalConfigsEvent.SkillCdRate), "smcfgs228"),
                P(nameof(SMGlobalConfigsEvent.SkillZizhiBaseRate), "smcfgs229"),
                P(nameof(SMGlobalConfigsEvent.SkillZizhiAddRate), "smcfgs230"),
                P(nameof(SMGlobalConfigsEvent.SkillDaodianBaseRate), "smcfgs231"),
                P(nameof(SMGlobalConfigsEvent.SkillDaodianAddRate), "smcfgs232"),
                P(nameof(SMGlobalConfigsEvent.PowerUpPillEfxRate), "smcfgs233"),
                T(nameof(SMGlobalConfigsEvent.NoConstitution), "smcfgs237"),
                T(nameof(SMGlobalConfigsEvent.NoNpcConceal), "smcfgs244"),
            }),
            ("smcfgs168", new[]
            {
                T(nameof(SMGlobalConfigsEvent.NoStory), "smcfgs167"),
            }),
        };

        /// <summary>The properties that are not options of the play: the score and the preset (told apart), the settings of the
        /// player's computer, the old single rate of the special monsters (never read).</summary>
        public static readonly string[] HIDDEN =
        {
            nameof(SMGlobalConfigsEvent.Score), nameof(SMGlobalConfigsEvent.PresetLevel), nameof(SMGlobalConfigsEvent.KeepBalanceStats),
            nameof(SMGlobalConfigsEvent.PerformanceMode), nameof(SMGlobalConfigsEvent.AddSpecialMonsterRate),
        };

        /// <summary>
        /// The options of <paramref name="configs"/>: { Key (the localText key of the label), Group, Name, Kind (toggle, percent,
        /// number, choice), Value (toggle 0 / 1; percent: points of %, 50 = +50 %; choice: the index), Text (choice: the item),
        /// Changed (true: not the value of <paramref name="defaults"/>, else left out) }.
        /// <paramref name="text"/>: a localText key -> its text without icons.
        /// </summary>
        public static List<object> Read(object configs, object defaults, Func<string, string> text) =>
            SECTIONS.SelectMany(s => s.Options.Select(o =>
            {
                var v = ValueOf(o, configs);
                return (object)new
                {
                    Key = o.Label,
                    Group = text(s.Title),
                    Name = text(o.Label),
                    Kind = o.Kind.ToString().ToLowerInvariant(),
                    Value = v,
                    Text = o.Kind == Kind.Choice && v >= 0 && v < o.Items.Length ? text(o.Items[(int)v]) : null,
                    Changed = v != ValueOf(o, defaults) ? true : (bool?)null,
                };
            })).ToList();

        /// <summary>The value of an option as a number (Read).</summary>
        public static double ValueOf(Option o, object configs)
        {
            var v = configs.GetType().GetProperty(o.Property, BindingFlags.Public | BindingFlags.Instance).GetValue(configs);
            if (v is bool b) return b ? 1 : 0;
            return Math.Round(Convert.ToDouble(v) * (o.Kind == Kind.Percent ? 100 : 1), 2);
        }
    }
}
