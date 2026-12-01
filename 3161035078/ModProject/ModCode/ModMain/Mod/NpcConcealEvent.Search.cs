using MOD_nE7UL2.Helper;
using ModLib.Helper;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, step 5 (design section 10): the items of the NPC search list (UINPCSearch: sect lists, search,
    /// the wanted list...): portrait by dR (darkened / silhouette, the God Eye shows it), name by greeting (public on the
    /// wanted list), grade icon hidden when the realm is "Unfathomable" (D &lt;= -6), fate icon from I3. The other lists
    /// with the same item (revive, seek items, Taoist heart) are left as they are. Applied after the game
    /// (NpcConcealPatches: UpdateUI / UpdateRimgUnit).
    /// </summary>
    public partial class NpcConcealEvent
    {
        public static void ApplySearchItem(UINPCUnitInfoItem item)
        {
            var npc = item?.unit;
            if (npc == null || npc.IsPlayer()) return;
            var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
            if (search == null || !item.transform.IsChildOf(search.transform)) return;
            var v = ViewOf(npc);
            if (item.rimgUnit != null)
            {
                var c = v.Portrait == NpcConceal.Portrait.Clear ? PortraitTint(npc, v) : v.Portrait == NpcConceal.Portrait.Dark ? DARK : SILHOUETTE;
                if (item.rimgUnit.color != c) item.rimgUnit.color = c;
            }
            if (!v.Name) SetText(item.textName, GameTool.LS("conceal_unknown"));
            Icon(item.imgGrade?.gameObject, v.Realm != NpcConceal.RealmShown.Unfathomable);
            Icon(item.imgFateIcon?.gameObject, v.Tier(3));
        }
    }
}
