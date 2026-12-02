using MOD_nE7UL2.Helper;
using ModLib.Helper;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Hidden NPC info, step 5 (design section 10): the items of the NPC lists (UINPCSearch: sect lists, search, the
    /// wanted list...; the list of the NPCs on a tile of the map, UIMapMain): portrait by dR (darkened / silhouette, the
    /// God Eye shows it), name by greeting (public on the wanted list), grade icon only for a NPC whose name is known
    /// (greeted / public) and whose realm is not "Unfathomable" (D &gt; -6), fate icon from I3. The other lists with the
    /// same item (revive, seek items, Taoist heart) are left as they are. Applied after the game (NpcConcealPatches:
    /// UpdateUI / UpdateRimgUnit / ShowGrade).
    /// The preview of a NPC shown when the mouse is over its portrait (UINPCInfoPreview: realm, reputation, sect...) is
    /// hidden for a NPC not in full view (ApplyPreview).
    /// </summary>
    public partial class NpcConcealEvent
    {
        public static void ApplySearchItem(UINPCUnitInfoItem item)
        {
            var npc = item?.unit;
            if (npc == null || npc.IsPlayer()) return;
            if (!InConcealedList(item.transform)) return;
            var v = ViewOf(npc);
            if (item.rimgUnit != null)
            {
                var c = v.Portrait == NpcConceal.Portrait.Clear ? PortraitTint(npc, v) : v.Portrait == NpcConceal.Portrait.Dark ? DARK : SILHOUETTE;
                if (item.rimgUnit.color != c) item.rimgUnit.color = c;
            }
            if (!v.Name) SetText(item.textName, GameTool.LS("conceal_unknown"));
            Icon(item.imgGrade?.gameObject, ShowGradeIcon(v));
            Icon(item.imgFateIcon?.gameObject, v.Tier(3));
        }

        /// <summary>The colour of the portrait of a NPC by a view (darkened / silhouette, or the tint of its aura).</summary>
        public static Color PortraitColor(WorldUnitBase npc, View v) =>
            v.Portrait == NpcConceal.Portrait.Clear ? PortraitTint(npc, v) : v.Portrait == NpcConceal.Portrait.Dark ? DARK : SILHOUETTE;

        /// <summary>The name of a NPC as the player knows it ("Unknown cultivator" when not).</summary>
        public static string NameOf(WorldUnitBase npc) => npc == null ? string.Empty : ViewOf(npc).Name ? npc.GetName() : GameTool.LS("conceal_unknown");

        /// <summary>The player knows the face and the name of a NPC (the bounty board lists only those).</summary>
        public static bool KnowsFaceAndName(WorldUnitBase npc)
        {
            var v = ViewOf(npc);
            return v.Name && v.Portrait == NpcConceal.Portrait.Clear;
        }

        /// <summary>The grade icon of a list item: a stranger not greeted gives nothing of its realm away.</summary>
        public static bool ShowGradeIcon(View v) => v.Full || v.Name && v.Realm != NpcConceal.RealmShown.Unfathomable;

        /// <summary>An item of the NPC search list or of the list of the NPCs on a tile of the map.</summary>
        private static bool InConcealedList(Transform t)
        {
            var search = g.ui.GetUI<UINPCSearch>(UIType.NPCSearch);
            if (search != null && t.IsChildOf(search.transform)) return true;
            var map = g.ui.GetUI<UIMapMain>(UIType.MapMain);
            return map != null && t.IsChildOf(map.transform);
        }

        /// <summary>The preview of a NPC (mouse over its portrait): hidden for a NPC not in full view, shown again otherwise
        /// (the same window may serve another NPC).</summary>
        public static void ApplyPreview(UINPCInfoPreview ui, string unitId)
        {
            if (ui == null) return;
            if (unitId != null)
            {
                _previewUnit = unitId;
                _previewUI = ui.Pointer;
            }
            // UpdateUI of a preview this event did not init (the expertise panel of UIEvent): left alone
            else if (ui.Pointer != _previewUI) return;
            var npc = string.IsNullOrEmpty(_previewUnit) ? null : g.world.unit.GetUnit(_previewUnit);
            var show = npc == null || IsFullView(npc);
            SetActive(ui.goRootPosi != null ? ui.goRootPosi : ui.goRoot, show);
        }

        /// <summary>The NPC of the last preview (its UpdateUI has no unit: masked again by this one).</summary>
        private static string _previewUnit;
        private static System.IntPtr _previewUI;

        /// <summary>The preview closed: its pointer may be reused by the next window.</summary>
        private static void ClosePreview()
        {
            _previewUnit = null;
            _previewUI = System.IntPtr.Zero;
        }
    }
}
