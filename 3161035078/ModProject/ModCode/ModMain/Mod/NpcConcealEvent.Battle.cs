using EBattleTypeData;
using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Mod;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, step 2 (design sections 3 and 6) and the battle side of step 3 (6b): the skills and the
    /// constitutions the player saw in a battle, the Skills tab (only the skills seen), the worn items of the Items tab
    /// (kind by dR, grade by D, picture / name / tooltip by I3 or D >= +6).
    /// </summary>
    public partial class NpcConcealEvent
    {
        /// <summary>The skills (sole ids) the player saw a NPC cast, by NPC id.</summary>
        public Dictionary<string, HashSet<string>> Seen { get; set; } = new Dictionary<string, HashSet<string>>();
        /// <summary>The constitutions (ConstitutionEvent.Kind) a NPC showed in a battle with the player, by NPC id.</summary>
        public Dictionary<string, HashSet<int>> SeenBody { get; set; } = new Dictionary<string, HashSet<int>>();

        // ------------------------------------------------------------------ seen in battle

        /// <summary>A world NPC acting in a battle of the player, slow enough to be followed (at most 1 big realm above).</summary>
        private static WorldUnitBase Followed(UnitCtrlBase cunit) => Followed(cunit?.data?.TryCast<UnitDataHuman>()?.worldUnitData?.unit);

        private static WorldUnitBase Followed(WorldUnitBase w)
        {
            if (!Enabled || w == null || w.IsPlayer() || Player == null) return null;
            return NpcConceal.CanFollow(NpcConceal.Realm(w.GetGradeLvl(), w.GetPhaseLvl()), NpcConceal.Realm(Player.GetGradeLvl(), Player.GetPhaseLvl())) ? w : null;
        }

        public static void See(WorldUnitBase npc, string soleId)
        {
            if (Instance == null || npc == null || string.IsNullOrEmpty(soleId)) return;
            var id = npc.GetUnitId();
            if (!Instance.Seen.TryGetValue(id, out var s)) Instance.Seen[id] = s = new HashSet<string>();
            s.Add(soleId);
        }

        public static void SeeBody(WorldUnitBase npc, ConstitutionEvent.Kind k)
        {
            if (Instance == null || npc == null || ConstitutionEvent.Instance == null || !ConstitutionEvent.Instance.Has(npc, k)) return;
            var id = npc.GetUnitId();
            if (!Instance.SeenBody.TryGetValue(id, out var s)) Instance.SeenBody[id] = s = new HashSet<int>();
            s.Add((int)k);
        }

        public static bool IsSeen(WorldUnitBase npc, string soleId) =>
            Instance != null && npc != null && soleId != null && Instance.Seen.TryGetValue(npc.GetUnitId(), out var s) && s.Contains(soleId);

        public static bool IsBodySeen(WorldUnitBase npc, ConstitutionEvent.Kind k) =>
            Instance != null && npc != null && Instance.SeenBody.TryGetValue(npc.GetUnitId(), out var s) && s.Contains((int)k);

        /// <summary>The outward constitutions show on the body as soon as the NPC fights.</summary>
        public static readonly ConstitutionEvent.Kind[] OUTWARD = { ConstitutionEvent.Kind.Vajra, ConstitutionEvent.Kind.DragonBlood, ConstitutionEvent.Kind.Thunder };
        public static bool IsOutward(ConstitutionEvent.Kind k) => Array.IndexOf(OUTWARD, k) >= 0;

        public override void OnBattleUnitUseSkill(UnitUseSkill e)
        {
            base.OnBattleUnitUseSkill(e);
            var w = Followed(e?.unit);
            if (w == null) return;
            See(w, e.skill?.TryCast<SkillAttack>()?.skillData?.data?.soleID);
            foreach (var k in OUTWARD) SeeBody(w, k);
        }

        public override void OnBattleUnitUseStep(UnitUseStep e)
        {
            base.OnBattleUnitUseStep(e);
            var w = Followed(e?.unit);
            if (w == null) return;
            See(w, e.step?.data?.stepData?.data?.soleID);
        }

        /// <summary>A potion used in the battle shows the Pill Body.</summary>
        public override void OnBattleUnitUseProp(UnitUseProp e)
        {
            base.OnBattleUnitUseProp(e);
            var w = Followed(e?.unit);
            if (w != null && e.prop?.data?.propsItem?.IsPotion() != null) SeeBody(w, ConstitutionEvent.Kind.Pill);
        }

        /// <summary>Sword arts show the Sword Bone, wood (poison) arts the Venom Body.</summary>
        public override void OnBattleUnitHitDynIntHandler(UnitHitDynIntHandler e)
        {
            base.OnBattleUnitHitDynIntHandler(e);
            if (!Enabled || !ModBattleEvent.IsWorldUnitAttacking || e?.hitData == null) return;
            var attacker = Followed(ModBattleEvent.AttackingWorldUnit);
            if (attacker == null) return;
            var basis = ModBattleEvent.GetDmgBasisType(e.hitData).ToString();
            if (basis == "Sword") SeeBody(attacker, ConstitutionEvent.Kind.SwordBone);
            else if (basis == "Wood") SeeBody(attacker, ConstitutionEvent.Kind.Venom);
        }

        // ------------------------------------------------------------------ Skills tab

        private static readonly HashSet<IntPtr> _iconsOff = new HashSet<IntPtr>();

        /// <summary>The skills seen are shown, the others leave an empty slot; the heart methods / abilities (never cast) only
        /// in full view or at I5. No skill to show: the tab is off.</summary>
        private static void ApplySkills(UINPCInfo ui, View v, WorldUnitBase npc)
        {
            var s = ui.uiSkill;
            var all = v.Full || v.Tier(5);
            var shown = all ? 1 : 0;
            if (s?.goGroupRoot != null)
            {
                foreach (var it in s.goGroupRoot.GetComponentsInChildren<UIIconSkillItem>(true))
                    shown += Icon(it.gameObject, all || IsSeen(npc, it.data?.data?.soleID)) ? 1 : 0;
                foreach (var it in s.goGroupRoot.GetComponentsInChildren<UIIconStepItem>(true))
                    shown += Icon(it.gameObject, all || IsSeen(npc, it.data?.data?.soleID)) ? 1 : 0;
                foreach (var it in s.goGroupRoot.GetComponentsInChildren<UIIconAbilityItem>(true))
                    Icon(it.gameObject, all);
                if (!all && s.textPoint1 != null)
                {
                    SetText(s.textPoint1, NpcConceal.Mask(s.textPoint1.text, NpcConceal.Num.Hidden));
                    foreach (var t in s.textPoint1.GetComponentsInChildren<Text>(true))
                        if (t != s.textPoint1) SetText(t, NpcConceal.Mask(t.text, NpcConceal.Num.Hidden));
                }
            }
            else if (!all) shown = KnownSkills(npc);
            Tab(ui, ui.tglTitle2, all || shown > 0 || KnownSkills(npc) > 0);
        }

        /// <summary>The skills of the NPC the player saw (the martial arts it still has).</summary>
        public static int KnownSkills(WorldUnitBase npc)
        {
            if (Instance == null || npc == null || !Instance.Seen.TryGetValue(npc.GetUnitId(), out var s) || s.Count == 0) return 0;
            var n = 0;
            foreach (var t in new[] { MartialType.SkillLeft, MartialType.SkillRight, MartialType.Step, MartialType.Ultimate })
            {
                var list = npc.data.unitData.GetActionMartial(t);
                if (list == null) continue;
                foreach (var m in list.ToArray())
                    if (m?.data != null && s.Contains(m.data.soleID)) n++;
            }
            return n;
        }

        /// <summary>Shows / hides a skill icon (only the ones this event hid are shown again). True when shown.</summary>
        private static bool Icon(GameObject go, bool show)
        {
            if (go == null) return false;
            if (show)
            {
                if (!go.activeSelf && _iconsOff.Remove(go.Pointer)) go.SetActive(true);
                return go.activeSelf;
            }
            if (go.activeSelf)
            {
                go.SetActive(false);
                _iconsOff.Add(go.Pointer);
            }
            return false;
        }

        // ------------------------------------------------------------------ Items tab: worn items

        private static readonly Dictionary<IntPtr, Color> _colors = new Dictionary<IntPtr, Color>();
        private static readonly HashSet<IntPtr> _rayOff = new HashSet<IntPtr>();
        private static Color KIND_TINT => new Color(0.12f, 0.12f, 0.12f, 1f);

        /// <summary>The worn items (ring, mount, clothes, combat items): hidden (dR &lt;= -6), the kind only (a dark shape, no
        /// grade), the grade (the coloured frame, a dark picture), or as the game shows them; the tooltip only in full.</summary>
        private static void ApplyItems(UINPCInfo ui, View v)
        {
            var p = ui.uiProp;
            if (p == null) return;
            var worn = v.Full ? NpcConceal.Worn.Full : NpcConceal.WornOf(v.DR, v.D, v.Tier(3));
            foreach (var root in new[] { p.goRing, p.goMount, p.goCloth, p.goProp })
            {
                if (root == null) continue;
                foreach (var icon in root.GetComponentsInChildren<UIIconItemBase>(true))
                {
                    if (icon == null) continue;
                    Icon(icon.gameObject, worn != NpcConceal.Worn.Hidden);
                    if (worn == NpcConceal.Worn.Hidden) continue;
                    foreach (var img in icon.GetComponentsInChildren<Image>(true))
                    {
                        var isPicture = img.name.IndexOf("Icon", StringComparison.OrdinalIgnoreCase) >= 0;
                        var dark = worn == NpcConceal.Worn.Kind || worn == NpcConceal.Worn.Grade && isPicture;
                        Tint(img, dark ? KIND_TINT : (Color?)null);
                        // the tooltip (name, stats) opens on the item: only in full
                        if (worn != NpcConceal.Worn.Full)
                        {
                            if (img.raycastTarget) { img.raycastTarget = false; _rayOff.Add(img.Pointer); }
                        }
                        else if (!img.raycastTarget && _rayOff.Remove(img.Pointer)) img.raycastTarget = true;
                    }
                }
            }
        }

        /// <summary>Tints an image (null: its own colour back).</summary>
        private static void Tint(Graphic img, Color? c)
        {
            if (img == null) return;
            if (c == null)
            {
                if (_colors.TryGetValue(img.Pointer, out var o))
                {
                    if (img.color != o) img.color = o;
                    _colors.Remove(img.Pointer);
                }
                return;
            }
            if (!_colors.ContainsKey(img.Pointer)) _colors[img.Pointer] = img.color;
            if (img.color != c.Value) img.color = c.Value;
        }
    }
}
