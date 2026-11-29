using MOD_nE7UL2.Helper;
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
