using ModLib.Enum;
using ModLib.Helper;
using MOD_nE7UL2.Mod;
using System;
using System.Collections.Generic;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// What Taoist adds to each equipped item and each martial art learned of a unit (TaoistApi.GearJson): the refine level,
    /// the expertise level and the stats they give, the numbers of the info windows (UIEvent). Reads only: a refine slot not
    /// rolled yet stays so (GetCustomAdjTypes, not GetCustomAdjType).
    /// </summary>
    public static class GearProfile
    {
        /// <summary>An item or an art: soleID -> its levels and stats; one that fails is left out (logged), as one with nothing.</summary>
        public static Dictionary<string, Gear> Read(WorldUnitBase w)
        {
            var all = new Dictionary<string, Gear>();
            void One(string soleId, Action<Gear> read)
            {
                if (string.IsNullOrEmpty(soleId)) return;
                try
                {
                    var gear = new Gear();
                    read(gear);
                    if (gear.Refine != null || gear.Expert != null || gear.Adds.Count > 0) all[soleId] = gear;
                }
                catch (Exception ex) { DebugHelper.WriteLine($"TaoistApi.GearJson: {soleId}: {ex.Message}"); }
            }
            foreach (var props in CustomRefineEvent.GetEquippedRefinableItems(w))
                One(props.soleID, x => Item(x, w, props));
            foreach (var kv in w.GetActionMartials())
            {
                var martial = kv.Value?.data?.To<DataProps.MartialData>();
                if (martial?.martialInfo != null) One(martial.data.soleID, x => Art(x, w, martial));
            }
            return all;
        }

        private static void Item(Gear x, WorldUnitBase w, DataProps.PropsData props)
        {
            var hp = Base(w, UnitDynPropertyEnum.HpMax);
            var def = Base(w, UnitDynPropertyEnum.Defense);
            var refine = CustomRefineEvent.GetRefineLvl(props);
            var exp = CustomRefineEvent.GetRefineExp(props);
            if (exp > 0) x.Refine = new Level { Lvl = refine, Exp = exp, Next = CustomRefineEvent.ExpForLevel(props, refine + 1) };

            var conf = props.propsItem.IsArtifact();
            if (conf != null)
            {
                var artifact = props.To<DataProps.PropsArtifact>();
                var grade = props.propsInfoBase.grade;
                var level = props.propsInfoBase.level;
                var expert = Expert(x, props.soleID, grade, level);
                x.Add("basic", "ui_adj_atk", UnitModifyHelper.GetArtifactBasicAdjAtk(Base(w, UnitDynPropertyEnum.Attack), props, artifact));
                x.Add("basic", "ui_adj_def", UnitModifyHelper.GetArtifactBasicAdjDef(def, props, artifact));
                x.Add("basic", "ui_adj_hp", UnitModifyHelper.GetArtifactBasicAdjHp(hp, props, artifact));
                x.Add("expert", "ui_adj_atk", UnitModifyHelper.GetArtifactExpertAtk(conf.atk, expert, grade, level));
                x.Add("expert", "ui_adj_def", UnitModifyHelper.GetArtifactExpertDef(conf.def, expert, grade, level));
                x.Add("refine", "ui_adj_atk", UnitModifyHelper.GetRefineArtifactAdjAtk(props, refine));
                x.Add("refine", "ui_adj_def", UnitModifyHelper.GetRefineArtifactAdjDef(props, refine));
            }
            else if (props.propsItem.IsRing() != null)
                x.Add("refine", "ui_adj_hp", UnitModifyHelper.GetRefineRingAdjHp(hp, props, refine));
            else if (props.propsItem.IsOutfit() != null)
            {
                x.Add("refine", "ui_adj_hp", UnitModifyHelper.GetRefineOutfitAdjHp(hp, props, refine));
                x.Add("refine", "ui_adj_def", UnitModifyHelper.GetRefineOutfitAdjDef(def, props, refine));
            }
            else if (props.propsItem.IsMount() != null)
                x.Add("refine", "ui_adj_mp", UnitModifyHelper.GetRefineMountAdjMp(Base(w, UnitDynPropertyEnum.MpMax), props, refine));

            foreach (var slot in CustomRefineEvent.GetCustomAdjTypes(props))
            {
                if (slot.AdjType == null || slot.AdjLevel == null) continue;
                var on = slot.IsEnable(refine);
                x.Adds.Add(new Stat
                {
                    From = "slot",
                    Name = GameTool.LS(slot.AdjType.Label),
                    Value = on ? Math.Round(slot.GetRefineCustommAdjValue(w, props, refine), 3) : 0,
                    Tier = slot.AdjLevel.Level,
                    Need = on ? (int?)null : slot.Index * 100,
                });
            }
        }

        private static void Art(Gear x, WorldUnitBase w, DataProps.MartialData martial)
        {
            var grade = martial.martialInfo.grade;
            var level = martial.martialInfo.level;
            var type = martial.martialType;
            var expert = Expert(x, martial.data.soleID, grade, level);
            if (expert <= 0) return;
            if (type == MartialType.Ability)
            {
                x.Add("expert", "ui_adj_atk", UnitModifyHelper.GetAbilityExpertAtk(Base(w, UnitDynPropertyEnum.Attack), expert, grade, level));
                x.Add("expert", "ui_adj_def", UnitModifyHelper.GetAbilityExpertDef(Base(w, UnitDynPropertyEnum.Defense), expert, grade, level));
                x.Add("expert", "ui_adj_hp", UnitModifyHelper.GetAbilityExpertHp(Base(w, UnitDynPropertyEnum.HpMax), expert, grade, level));
                x.Add("expert", "ui_adj_mp", UnitModifyHelper.GetAbilityExpertMp(Base(w, UnitDynPropertyEnum.MpMax), expert, grade, level));
                x.Add("expert", "ui_adj_sp", UnitModifyHelper.GetAbilityExpertSp(Base(w, UnitDynPropertyEnum.SpMax), expert, grade, level));
            }
            else if (type == MartialType.Step)
            {
                x.Add("expert", "ui_adj_speed", UnitModifyHelper.GetStepExpertSpeed(expert, grade, level));
                x.Add("expert", "ui_adj_evade", UnitModifyHelper.GetStepExpertEvade(expert, grade, level));
                x.Add("expert", "ui_adj_mpcost", UnitModifyHelper.GetStepExpertMpCost(SkillHelper.GetStepMpCost(martial.data), expert, grade, level, w.GetGradeLvl() * expert / 5));
            }
            else
            {
                x.Add("expert", "ui_adj_dmg", UnitModifyHelper.GetSkillExpertAtk(Base(w, UnitDynPropertyEnum.Attack), expert, grade, level, type));
                x.Add("expert", "ui_adj_mpcost", UnitModifyHelper.GetSkillExpertMpCost(SkillHelper.GetSkillMpCost(martial.data), expert, grade, level, w.GetGradeLvl() * expert / 10));
            }
        }

        //the expertise level of an item or an art, put in its entry once it has some exp
        private static int Expert(Gear x, string soleId, int grade, int level)
        {
            var exp = ExpertEvent.GetExpertExp(soleId);
            var lvl = ExpertEvent.GetExpertLvl(soleId, grade, level);
            var next = ExpertEvent.GetExpertNeedExp(lvl + 1, grade, level);
            if (exp > 0) x.Expert = new Level { Lvl = lvl, Exp = exp, Next = next == int.MaxValue ? (long?)null : next };
            return lvl;
        }

        private static int Base(WorldUnitBase w, UnitDynPropertyEnum stat) => w.GetDynProperty(stat).baseValue;

        /// <summary>The name of a stat from its line in the info windows: "+Speed: {0} (In Battle)" -> "Speed".</summary>
        public static string NameOf(string line)
        {
            var at = (line ?? string.Empty).IndexOf("{0}", StringComparison.Ordinal);
            return (at < 0 ? line ?? string.Empty : line.Substring(0, at)).Trim().TrimStart('+').TrimEnd(':', '\uff1a', ' ').Trim();
        }

        /// <summary>The levels of an item or an art and the stats it gives.</summary>
        public class Gear
        {
            public Level Refine { get; set; }
            public Level Expert { get; set; }
            public List<Stat> Adds { get; set; } = new List<Stat>();

            /// <summary>Adds a stat (0: left out). <paramref name="key"/>: its line in the info windows.</summary>
            public void Add(string from, string key, double value)
            {
                if (value != 0) Adds.Add(new Stat { From = from, Name = NameOf(GameTool.LS(key)), Value = Math.Round(value, 3) });
            }
        }

        /// <summary>A level, its exp and the exp of the next one (null: the last).</summary>
        public class Level
        {
            [Newtonsoft.Json.JsonProperty("Level")]
            public int Lvl { get; set; }
            public long Exp { get; set; }
            public long? Next { get; set; }
        }

        /// <summary>A stat given. From: "basic" (the artifact itself), "expert", "refine", "slot" (a refine slot: Tier its
        /// quality 1..7, Need the refine level that unlocks it, null once unlocked).</summary>
        public class Stat
        {
            public string From { get; set; }
            public string Name { get; set; }
            public double Value { get; set; }
            public int? Tier { get; set; }
            public int? Need { get; set; }
        }
    }
}
