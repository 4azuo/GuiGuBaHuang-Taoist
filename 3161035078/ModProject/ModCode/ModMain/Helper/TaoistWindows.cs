using ModLib.Object;
using System;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The windows of Taoist (ModLib ModWindows, 2.3.17): a window of Taoist open in UICustom1 / UICustom2 is replaced at
    /// once; the window of another mod or of the game is never written over (Taoist's waits until it is closed).
    /// </summary>
    public static class TaoistWindows
    {
        /// <summary>Taoist's windows (InfoDialog, InfoSheet, InfoPanel use it too).</summary>
        public static readonly ModWindows Mine = new ModWindows();

        public static bool Open1(Action open) => Mine.Open1(open);
        public static bool Open2(Action open) => Mine.Open2(open);
        public static bool MineOpen(bool big) => Mine.MineOpen(big);
        public static void CloseMine(bool big) => Mine.CloseMine(big);
    }
}
