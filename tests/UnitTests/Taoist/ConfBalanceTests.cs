using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Mod;
using System;
using System.Linq;

namespace UnitTests.Taoist
{
    /// <summary>
    /// ConfBalance.KeptRows: the values of the game of a config table, kept once per table object. Bug 6.3.3: back to the
    /// title screen the game loads new tables, the old rows were kept and the S&amp;M rates went into the old tables (the next
    /// new character had the level-up exp of the game: 3,000 instead of 6,000 with Levelup Exp +100 %).
    /// </summary>
    [TestClass]
    public class ConfBalanceTests
    {
        private class Row { public int Exp; }

        [TestMethod, Description("Same table again: the first values are kept (the rows are scaled since); a new table: its rows and values are taken")]
        public void KeptRows_NewTableAfterTitle()
        {
            var kept = new ConfBalance.KeptRows<Row, int>();
            var table1 = new[] { new Row { Exp = 3000 }, new Row { Exp = 5000 } };
            Check.True(kept.Keep(new IntPtr(1), table1, x => x.Exp), "first table taken");
            // the values are scaled (S&M Levelup Exp +100 %), ModMain.OnLoadClass runs again on the same table
            foreach (var r in kept.Rows) r.Item1.Exp = r.Item2 * 2;
            Check.True(!kept.Keep(new IntPtr(1), table1, x => x.Exp), "same table: not taken again");
            Check.Eq(3000, kept.Rows[0].Item2, "value of the game kept, not the scaled one");

            // back to the title screen: the game loads a new table (new rows, values of the game)
            var table2 = new[] { new Row { Exp = 3000 }, new Row { Exp = 5000 } };
            Check.True(kept.Keep(new IntPtr(2), table2, x => x.Exp), "new table taken");
            Check.True(kept.Rows.Select(x => x.Item1).SequenceEqual(table2), "the rows of the new table (Apply writes into the table of the game)");
            Check.Eq(2, kept.Rows.Count, "no row of the old table left");
            foreach (var r in kept.Rows) r.Item1.Exp = r.Item2 * 2;
            Check.Eq(6000, table2[0].Exp, "the new save gets +100 %: 6,000");
        }

        [TestMethod, Description("An empty table (key 0) is always taken again")]
        public void KeptRows_EmptyKey()
        {
            var kept = new ConfBalance.KeptRows<Row, int>();
            Check.True(kept.Keep(IntPtr.Zero, new Row[0], x => x.Exp), "taken");
            Check.True(kept.Keep(IntPtr.Zero, new[] { new Row { Exp = 1 } }, x => x.Exp), "taken again");
            Check.Eq(1, kept.Rows.Count, "rows");
        }
    }
}
