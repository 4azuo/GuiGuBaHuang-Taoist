using MOD_nE7UL2.Helper;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, step 3 (design section 6b): the constitutions in the destinies of the NPC info are bodies, not
    /// secrets told by intimacy: removed, one line "a special body (???)", the type, type + band (low / middle / high /
    /// peak) or the exact tier, by the realm gap, the perception gap, the battles seen and the intimacy (NpcConceal.BodyOf).
    /// The other destinies follow the intimacy (acquired I3, born I4).
    /// </summary>
    public partial class NpcConcealEvent
    {
        private static readonly Dictionary<IntPtr, string> _names = new Dictionary<IntPtr, string>();

        // ------------------------------------------------------------------ aura of the outward constitutions (6b)

        /// <summary>The aura of an outward constitution: its tint on the portrait, its looping effect in battle.</summary>
        public static Color AuraColor(ConstitutionEvent.Kind k) =>
            k == ConstitutionEvent.Kind.Vajra ? new Color(1f, 0.86f, 0.45f, 1f)
            : k == ConstitutionEvent.Kind.DragonBlood ? new Color(1f, 0.62f, 0.55f, 1f)
            : new Color(0.8f, 0.72f, 1f, 1f);

        public static string AuraEffect(ConstitutionEvent.Kind k) =>
            "Effect/Battle/Unit/" + (k == ConstitutionEvent.Kind.Vajra ? "jinwei_guang" : k == ConstitutionEvent.Kind.DragonBlood ? "longzong_longwei_buff" : "leiyong");

        /// <summary>Strength of the aura by what is shown of the tier (no tier: faint).</summary>
        public static float AuraStrength(NpcConceal.Body shown, int tier) =>
            shown == NpcConceal.Body.Band || shown == NpcConceal.Body.Exact ? 0.25f + 0.15f * (int)NpcConceal.BandOf(tier) : 0.25f;

        /// <summary>The strongest outward constitution the player sees on the unit (null: none, or the portrait not clear).</summary>
        public static (ConstitutionEvent.Kind kind, float strength)? Aura(WorldUnitBase w, View v)
        {
            if (w == null || ConstitutionEvent.Instance == null || !ConstitutionEvent.Enabled) return null;
            if (!w.IsPlayer() && v != null && v.Portrait != NpcConceal.Portrait.Clear) return null;
            (ConstitutionEvent.Kind, float)? best = null;
            foreach (var k in OUTWARD)
            {
                var tier = ConstitutionEvent.Instance.Tier(w, k);
                if (tier <= 0) continue;
                var shown = w.IsPlayer() || v == null ? NpcConceal.Body.Exact : BodyShown(v, w, k);
                if (shown < NpcConceal.Body.Type) continue;
                var s = AuraStrength(shown, tier);
                if (best == null || s > best.Value.Item2) best = (k, s);
            }
            return best;
        }

        /// <summary>The tint of a portrait: white, or the colour of the aura by its strength.</summary>
        public static Color PortraitTint(WorldUnitBase w, View v)
        {
            var a = Aura(w, v);
            return a == null ? Color.white : Color.Lerp(Color.white, AuraColor(a.Value.kind), a.Value.strength);
        }

        /// <summary>Tests: the aura effects started in battle (unit id, effect path).</summary>
        public static readonly List<(string unitId, string path)> AuraStarted = new List<(string, string)>();

        /// <summary>A cultivator enters a battle: the looping effect of its outward constitution when the player sees it (his own always).</summary>
        public override void OnBattleUnitInto(UnitCtrlBase e)
        {
            base.OnBattleUnitInto(e);
            try
            {
                var w = e?.data?.TryCast<UnitDataHuman>()?.worldUnitData?.unit;
                if (w == null || !Enabled && !w.IsPlayer()) return;
                var a = Aura(w, w.IsPlayer() ? null : ViewOf(w));
                if (a == null) return;
                var path = AuraEffect(a.Value.kind);
                var t = e.transform;
                BattleEffectHelper.CreateEffect(path, t.position, AURA_SECONDS, go =>
                {
                    if (go == null || t == null) return;
                    go.transform.SetParent(t, true);
                    go.transform.localPosition = Vector3.zero;
                }, true);
                AuraStarted.Add((w.GetUnitId(), path));
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        /// <summary>The aura lasts the battle (an hour at most).</summary>
        public const float AURA_SECONDS = 3600f;

        /// <summary>The constitution of a destiny id (ConstitutionEvent.LuckId), null for another destiny.</summary>
        public static (ConstitutionEvent.Kind kind, int tier)? BodyOfLuck(int luckId)
        {
            var rel = luckId - ConstitutionEvent.LUCK_BASE;
            if (rel < 1000 || rel >= 1000 * (ConstitutionEvent.DEFS.Length + 1)) return null;
            var tier = rel % 1000;
            if (tier < 1 || tier > PillBodyEvent.MAX_TIER) return null;
            return ((ConstitutionEvent.Kind)(rel / 1000 - 1), tier);
        }

        /// <summary>How the player sees a constitution of a NPC.</summary>
        public static NpcConceal.Body BodyShown(View v, WorldUnitBase npc, ConstitutionEvent.Kind k) =>
            NpcConceal.BodyOf(IsOutward(k), v.DR, v.D, IsBodySeen(npc, k), v.Full ? 5 : v.I, v.Full);

        /// <summary>The text of a constitution shown at a level (null: the game's text, the exact tier).</summary>
        public static string BodyText(NpcConceal.Body b, ConstitutionEvent.Kind k, int tier)
        {
            switch (b)
            {
                case NpcConceal.Body.Special: return GameTool.LS("conceal_body_special");
                case NpcConceal.Body.Type: return GameTool.LS(ConstitutionEvent.Of(k).Key);
                case NpcConceal.Body.Band: return string.Format(GameTool.LS("conceal_body_band"), GameTool.LS(ConstitutionEvent.Of(k).Key), GameTool.LS("conceal_band_" + (int)NpcConceal.BandOf(tier)));
                default: return null;
            }
        }

        /// <summary>The destinies of a list: the constitutions by their rule (one "special body" line at most), the others
        /// by the intimacy. True when something of the list is shown.</summary>
        private static bool ShowFates(GameObject root, bool tierOk, View v, WorldUnitBase npc, ref bool special)
        {
            // the list of the other language (its scroll view off) is skipped: it must not take the "special body" line
            if (root == null || root.transform.parent != null && !root.transform.parent.gameObject.activeSelf) return false;
            var any = false;
            var t = root.transform;
            for (var i = 0; i < t.childCount; i++)
            {
                var go = t.GetChild(i).gameObject;
                if (!go.name.EndsWith("Item") && !_iconsOff.Contains(go.Pointer)) continue;
                var luckId = go.GetComponent<UIAddLuckItem>()?.luckData?.id ?? go.GetComponent<UIBornLuckItem>()?.item?.id ?? 0;
                var body = BodyOfLuck(luckId);
                if (body == null)
                {
                    any |= Icon(go, tierOk);
                    continue;
                }
                var shown = BodyShown(v, npc, body.Value.kind);
                if (shown == NpcConceal.Body.Special)
                {
                    if (special) shown = NpcConceal.Body.Hidden;
                    special = true;
                }
                if (!Icon(go, shown != NpcConceal.Body.Hidden)) continue;
                any = true;
                var name = go.GetComponentsInChildren<Text>(true).FirstOrDefault(x => x.name.EndsWith("textName")); // the game names it "G:textName"
                if (name == null) continue;
                var text = BodyText(shown, body.Value.kind, body.Value.tier);
                if (text == null)
                {
                    if (_names.TryGetValue(name.Pointer, out var o)) { SetText(name, o); _names.Remove(name.Pointer); }
                }
                else
                {
                    if (!_names.ContainsKey(name.Pointer)) _names[name.Pointer] = name.text;
                    SetText(name, text);
                }
            }
            return any;
        }
    }
}
