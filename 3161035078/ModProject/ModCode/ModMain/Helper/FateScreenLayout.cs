using ModLib.Helper;
using ModLib.Object;
using UnityEngine;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The buttons of Taoist on the cultivation screen (UIFateFeature): one column between the grades and the figure.
    /// The grid of UICover follows the canvas (a step = 2.4 % of its width / height), the panel of the game keeps the
    /// 16:9 box of the canvas: on a window of another shape the rows spread out and the column ran over the box of the
    /// grade under the mouse. The places are computed in the 16:9 box, so they stay on the panel at any window size.
    /// </summary>
    public static class FateScreenLayout
    {
        public enum Slot { BodyRefining, Merit, Artisan, DaoHeart, SpiritSense, Concealment }

        private const float STEP_RATE = 0.024f;
        private const float COL = -8f;          // steps left of the middle
        private const float TOP = 14f;          // steps above the middle (the first button)
        private const float ROW_GAP = 2.75f;    // steps from a button to the next one

        public const float BUTTON_W = 160f;
        public const float BUTTON_H = 30f;

        /// <summary>The 16:9 box of the canvas (the panels of the game are laid out for it: place an item on one by a share
        /// of this box, not of the canvas, which is wider or higher on a window of another shape).</summary>
        public static Vector2 Box()
        {
            var w = UIHelper.GetUIScreenWidth();
            var h = UIHelper.GetUIScreenHeight();
            var bw = Mathf.Min(w, h * 16f / 9f);
            return new Vector2(bw, bw * 9f / 16f);
        }

        /// <summary>The place of the button of a slot (its text: 1 step under it).</summary>
        public static Vector2 At(Slot slot, bool text = false)
        {
            var b = Box();
            var sx = b.x * STEP_RATE;
            var sy = b.y * STEP_RATE;
            return new Vector2(COL * sx, (TOP - (int)slot * ROW_GAP - (text ? 1f : 0f)) * sy);
        }

        /// <summary>Moves a button / its text to the place of the slot.</summary>
        public static T Place<T>(T item, Slot slot, bool text = false) where T : UIItemBase
        {
            var p = At(slot, text);
            item.Pos(p.x, p.y);
            return item;
        }
    }
}
