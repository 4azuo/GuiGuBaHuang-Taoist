using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Helper;
using System.Linq;
using A = MOD_nE7UL2.Helper.ClanArtsRules.ArtSlot;

namespace UnitTests.Taoist
{
    /// <summary>
    /// The arts of a clan (6.6.0, ClanArtsRules): the rows of the pyramid 1 / 2 / 3, who may learn them, what is stronger,
    /// how an NPC head arranges its techniques. In the game: TG-113.
    /// </summary>
    [TestClass]
    public class ClanArtsTests
    {
        [TestMethod, Description("Rows: place 0 the head, 1-2 the elders, 3-5 every member")]
        public void Rows()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 2, 3, 3, 3 }, Enumerable.Range(0, ClanArtsRules.SLOTS).Select(ClanArtsRules.TierOf).ToArray());
        }

        [TestMethod, Description("Who may learn: row 1 the head; row 2 the elders and the head; row 3 every member and the elders; an outsider nothing")]
        public void Who_May_Learn()
        {
            Assert.IsTrue(ClanArtsRules.MayLearn(1, true, false, true));
            Assert.IsFalse(ClanArtsRules.MayLearn(1, false, true, true), "an elder: not the head's art");
            Assert.IsTrue(ClanArtsRules.MayLearn(2, false, true, false));
            Assert.IsFalse(ClanArtsRules.MayLearn(2, false, false, true), "a member: not the elders' arts");
            Assert.IsTrue(ClanArtsRules.MayLearn(3, false, false, true));
            Assert.IsTrue(ClanArtsRules.MayLearn(3, false, true, false), "an elder: the members' arts too");
            Assert.IsFalse(ClanArtsRules.MayLearn(3, false, false, false), "an outsider: nothing");
        }

        [TestMethod, Description("Stronger: a higher grade, or the same grade and a higher level; anything when none of that type is known")]
        public void Stronger()
        {
            var a = new A { Grade = 3, Level = 2 };
            Assert.IsTrue(ClanArtsRules.Stronger(a, -1, 0));
            Assert.IsTrue(ClanArtsRules.Stronger(a, 2, 9));
            Assert.IsTrue(ClanArtsRules.Stronger(a, 3, 1));
            Assert.IsFalse(ClanArtsRules.Stronger(a, 3, 2));
            Assert.IsFalse(ClanArtsRules.Stronger(a, 4, 0));
            Assert.IsFalse(ClanArtsRules.Stronger(null, -1, 0));
        }

        [TestMethod, Description("Arrange: the strongest first (grade, level), one per technique, at most 6, empty places null")]
        public void Arrange()
        {
            var r = ClanArtsRules.Arrange(new[]
            {
                new A { Type = 1, BaseId = 10, Grade = 2 }, new A { Type = 1, BaseId = 10, Grade = 4 }, new A { Type = 3, BaseId = 20, Grade = 5 },
                new A { Type = 2, BaseId = 30, Grade = 4, Level = 3 }, null, new A { Type = 1, BaseId = 0, Grade = 6 },
            });
            Assert.AreEqual(ClanArtsRules.SLOTS, r.Length);
            Assert.AreEqual(20, r[0].BaseId, "grade 5 in the head's place");
            Assert.AreEqual(30, r[1].BaseId, "grade 4, level 3 before grade 4, level 0");
            Assert.AreEqual(10, r[2].BaseId);
            Assert.AreEqual(4, r[2].Grade, "the best copy of a technique kept");
            Assert.IsNull(r[3], "no base id: left out; the rest empty");
            var many = ClanArtsRules.Arrange(Enumerable.Range(1, 10).Select(i => new A { Type = 1, BaseId = i, Grade = i % 6 + 1 }));
            Assert.IsTrue(many.All(x => x != null), "6 places filled from 10");
            Assert.IsTrue(many.Zip(many.Skip(1), (x, y) => x.Grade >= y.Grade).All(x => x), "by grade");
        }
    }
}
