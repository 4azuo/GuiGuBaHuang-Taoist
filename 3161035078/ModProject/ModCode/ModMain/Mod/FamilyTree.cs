using MOD_nE7UL2.Helper;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// The descendants on the family tab of the NPC info: a tree of texts (name, age), no portraits, on the free right part
    /// of the game's family tree: the unit, its children (the NPCs and the children not grown up yet, named at birth,
    /// greyed), and their children. Lines join a parent to its children. Hidden NPC info (NpcConcealEvent): the
    /// children from I3, the grandchildren from I4 (full view: all).
    /// </summary>
    public static class FamilyTree
    {
        /// <summary>A person of the tree (an NPC or a child record).</summary>
        public class Node
        {
            public string Name;
            public int Age;
            public bool Young;
            public int Depth;
            public List<Node> Kids = new List<Node>();
        }

        public const int MAX_ROWS = 18;
        public const float ROW_H = 22f, INDENT = 26f, WIDTH = 300f, TOP = 70f, LINE_W = 2f;

        /// <summary>The descendants of a unit, 2 generations (NPC children and the records not grown up).</summary>
        public static Node Build(WorldUnitBase u, int depth = 0)
        {
            var n = new Node { Name = u.GetName(), Age = FamilyEvent.AgeYears(u), Depth = depth };
            if (depth >= 2) return n;
            var m = FamilyEvent.Family(u);
            foreach (var id in m.Children)
            {
                var c = FamilyEvent.Unit(id);
                if (c != null && !c.isDie) n.Kids.Add(Build(c, depth + 1));
            }
            var cur = GameHelper.GetGameTotalMonth();
            foreach (var c in m.Unborn.OrderBy(x => x.BirthMonth))
                n.Kids.Add(new Node { Name = FamilyEvent.ChildName(c), Age = Math.Max(0, (cur - c.BirthMonth) / 12), Young = true, Depth = depth + 1 });
            n.Kids = n.Kids.OrderByDescending(x => x.Age).ToList();
            return n;
        }

        /// <summary>The rows of the tree in drawing order (a person, then its children), cut at MAX_ROWS.</summary>
        public static List<Node> Rows(Node root, int maxDepth)
        {
            var r = new List<Node>();
            void Walk(Node n)
            {
                if (r.Count >= MAX_ROWS || n.Depth > maxDepth) return;
                r.Add(n);
                foreach (var k in n.Kids) Walk(k);
            }
            Walk(root);
            return r;
        }

        private static Color TextColor => new Color(0.92f, 0.88f, 0.78f, 1f);
        private static Color YoungColor => new Color(0.65f, 0.65f, 0.65f, 1f);
        private static Color LineColor => new Color(0.72f, 0.62f, 0.45f, 0.9f);

        /// <summary>The tree on the family tab of the window (a cover; nothing when the unit has no descendant).</summary>
        public static void Draw(UINPCInfo ui)
        {
            var rel = ui?.uiRelation1;
            if (rel?.goGroupRoot == null || ui.unit == null) return;
            var root = Build(ui.unit);
            if (root.Kids.Count == 0) return;
            var v = NpcConcealEvent.ViewOf(ui.unit);
            var maxDepth = v.Full || v.Tier(4) ? 2 : v.Tier(3) ? 1 : 0;
            if (maxDepth == 0) return;
            var rows = Rows(root, maxDepth);
            var cover = new UICover<UINPCInfo>(ui);
            var parent = rel.goGroupRoot.transform;
            var view = rel.srItemRoot?.GetComponent<RectTransform>();
            if (view == null) return;
            var corners = new Vector3[4];
            view.GetWorldCorners(corners);
            var s = view.lossyScale;
            // the top right part of the tree view (under the game's "View Details" button)
            var origin = new Vector3(corners[2].x - WIDTH * s.x, corners[2].y - TOP * s.y, corners[2].z);
            Vector3 At(float dx, float dy) => origin + new Vector3(dx * s.x, -dy * s.y, 0f);

            var title = cover.AddText(0, 0, GameTool.LS("family_tree_title")).Align(TextAnchor.MiddleLeft).Format(TextColor, 16).SetParentTransform(parent);
            title.Component.transform.position = At(0, 0);
            var pos = new Dictionary<Node, int>();
            for (var i = 0; i < rows.Count; i++)
            {
                var n = rows[i];
                pos[n] = i;
                var text = n.Depth == 0 ? n.Name : string.Format(GameTool.LS(n.Young ? "family_tree_young" : "family_tree_node"), n.Name, n.Age);
                var t = cover.AddText(0, 0, text).Align(TextAnchor.MiddleLeft).Format(n.Young ? YoungColor : TextColor, 14).SetParentTransform(parent);
                var rt = t.Component.GetComponent<RectTransform>();
                if (rt != null) { rt.pivot = new Vector2(0f, 0.5f); rt.sizeDelta = new Vector2(WIDTH - n.Depth * INDENT, ROW_H); }
                t.Component.transform.position = At(n.Depth * INDENT + 10f, (i + 1) * ROW_H);
            }
            // the lines: down from a parent, then right to each child shown
            foreach (var n in rows)
            {
                var kids = n.Kids.Where(pos.ContainsKey).ToList();
                if (kids.Count == 0) continue;
                var x = n.Depth * INDENT + 14f;
                var y0 = (pos[n] + 1) * ROW_H + ROW_H / 2f - 2f;
                var y1 = (pos[kids.Last()] + 1) * ROW_H;
                Line(cover, parent, At(x, (y0 + y1) / 2f), LINE_W, y1 - y0, s);
                foreach (var k in kids)
                    Line(cover, parent, At(x + (INDENT - 6f) / 2f, (pos[k] + 1) * ROW_H), INDENT - 6f, LINE_W, s);
            }
            int Count(Node n) => n.Depth > maxDepth ? 0 : 1 + n.Kids.Sum(Count);
            if (Count(root) > rows.Count)
            {
                var more = cover.AddText(0, 0, GameTool.LS("family_tree_more")).Align(TextAnchor.MiddleLeft).Format(YoungColor, 13).SetParentTransform(parent);
                more.Component.transform.position = At(10f, (MAX_ROWS + 1) * ROW_H);
            }
        }

        /// <summary>A line: a plain image of a size (canvas units) centred at a world position.</summary>
        private static void Line(UICover<UINPCInfo> cover, Transform parent, Vector3 center, float w, float h, Vector3 s)
        {
            var img = cover.AddImage(0f, 0f, null).SetParentTransform(parent);
            var image = img.Component as UnityEngine.UI.Image;
            if (image != null) { image.color = LineColor; image.raycastTarget = false; }
            var rt = img.Component.GetComponent<RectTransform>();
            if (rt != null) rt.sizeDelta = new Vector2(Mathf.Max(1f, w), Mathf.Max(1f, h));
            img.Component.transform.position = center;
        }
    }
}
