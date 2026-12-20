using EGameTypeData;
using MOD_nE7UL2.Const;
using MOD_nE7UL2.Helper;
using ModLib.Attributes;
using ModLib.Enum;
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
    /// Quick panel of the world map, at the right edge of the screen (the look of the arts panel of Dao of Creation): its
    /// title "Taoist" folds / unfolds it, then one compact row per feature used often (QuickFeatures: log, merit, donate,
    /// spirit sense, scan, constitutions...): its name and its state - ready (with its hotkey), or greyed with the reason it
    /// cannot be used now (Donate: in a town only, once a month; Scan: once a month...). A click on a usable row opens it.
    /// Only the features on have a row. A child of the map window (the windows opened over the map cover it); the states
    /// read every 500 ms. Hidden while a sect is open (the game's sect panel stands at the right edge: the rows ran over it).
    /// Folded or not is kept with the save. The same features have hotkeys in Taoist Settings (the
    /// same conditions).
    /// </summary>
    [Cache(ModConst.QUICK_PANEL_EVENT)]
    public class QuickPanelEvent : ModEvent
    {
        public static QuickPanelEvent Instance { get; set; }

        /// <summary>The panel is unfolded (saved).</summary>
        public bool Expanded { get; set; } = true;

        private const float ROW = 34f, TITLE = 24f, WIDTH = 158f, OPEN = 20f;
        /// <summary>The line of the land the player stands on (two lines at most), under the title while the territories are on the world map.</summary>
        private const float LAND = 30f;
        /// <summary>Top of the panel (share of the map window height from its bottom): below the quest tracker of the game.</summary>
        private const float TOP = 0.68f;
        private const string GOOD = "#8fe08f", BAD = "#ff8a80", KEY = "#f0c070";
        private static Color NameOn => Color.white;
        private static Color NameOff => new Color(0.62f, 0.62f, 0.62f);

        private class Row
        {
            public int Id;
            public RectTransform Rect;
            public Button Button;
            public Image Open;
            public Text Name, State, OpenMark;
            public string Blocked;
        }

        private static GameObject _root;
        private static RectTransform _panel;
        private static Text _title;
        private static Text _land;

        /// <summary>The land line shown (tests): null when hidden.</summary>
        public static string LandText => _land != null && _land.gameObject.activeSelf ? _land.text : null;
        private static readonly List<Row> _rows = new List<Row>();

        /// <summary>Rows shown now (tests).</summary>
        public static int ShownCount { get; private set; }
        /// <summary>The title text (tests).</summary>
        public static string TitleText => _title != null ? _title.text : null;
        /// <summary>The state text of each row shown (feature id -> text, tests).</summary>
        public static Dictionary<int, string> States => _rows.Where(x => x.Rect != null && x.Rect.gameObject.activeSelf).ToDictionary(x => x.Id, x => x.State.text);
        /// <summary>Why the row of a feature cannot be clicked (LocalText key; null: it can, tests).</summary>
        public static string BlockedOf(int id) => _rows.FirstOrDefault(x => x.Id == id)?.Blocked ?? "ui_quick_off";
        /// <summary>The row of a feature is shown and its button usable (tests).</summary>
        public static bool Clickable(int id)
        {
            var r = _rows.FirstOrDefault(x => x.Id == id);
            return r != null && r.Rect != null && r.Rect.gameObject.activeInHierarchy && r.Button.interactable;
        }
        /// <summary>A click on the row of a feature (tests): only a usable row opens it.</summary>
        public static bool Click(int id)
        {
            if (!Clickable(id)) return false;
            _rows.First(x => x.Id == id).Button.onClick.Invoke();
            return true;
        }

        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnOpenUIEnd(OpenUIEnd e)
        {
            base.OnOpenUIEnd(e);
            if (e.uiType.uiName == UIType.School.uiName)
            {
                Refresh();
                return;
            }
            if (e.uiType.uiName != UIType.MapMain.uiName)
                return;
            try { Build(e.ui.transform); }
            catch (Exception ex) { DebugHelper.WriteIgnoredError("QuickPanelEvent.Build", ex); }
        }

        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnCloseUIEnd(CloseUIEnd e)
        {
            base.OnCloseUIEnd(e);
            if (e.uiType.uiName == UIType.School.uiName)
                Refresh();
        }

        /// <summary>The game's sect window is open: its panel takes the right edge of the screen.</summary>
        public static bool Covered => g.ui.HasUI(UIType.School);

        private void Build(Transform map)
        {
            Clear();
            _root = new GameObject("Taoist_QuickPanel");
            _root.transform.SetParent(map, false);
            var rt = _root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            // the panel: right edge, a light shade (the rows read on any map)
            _panel = Box(_root.transform, "Taoist_QuickPanelBox", new Color(0f, 0f, 0f, 0.45f), false);
            _panel.anchorMin = _panel.anchorMax = new Vector2(1f, TOP);
            _panel.pivot = new Vector2(1f, 1f);
            _panel.anchoredPosition = new Vector2(-6f, 0f);
            // the title folds / unfolds
            var title = Box(_panel, "Taoist_QuickPanelTitle", new Color(1f, 1f, 1f, 0f), true);
            Place(title, 0f, WIDTH, TITLE);
            MakeButton(title, Toggle);
            _title = Label(title, "Taoist_QuickPanelTitleText", 0f, TITLE, 15, FontStyle.Bold);
            // the land the player stands on (TownPoliticsEvent.LandHere): only while the territories are on the world map
            _land = Label(_panel, "Taoist_QuickPanelLand", TITLE, LAND, 11, FontStyle.Bold);
            _land.horizontalOverflow = HorizontalWrapMode.Wrap;
            _land.color = new Color(0.95f, 0.8f, 0.45f);
            var lr = _land.rectTransform;
            lr.sizeDelta = new Vector2(WIDTH - 10f, LAND);
            lr.anchoredPosition = new Vector2(4f, -TITLE);
            _land.gameObject.SetActive(false);
            var i = 0;
            foreach (var f in QuickFeatures.All)
            {
                var id = f.Id;
                var r = new Row { Id = id };
                r.Rect = Box(_panel, "Taoist_QuickPanelRow" + id, new Color(1f, 1f, 1f, 0f), true);
                Place(r.Rect, TITLE + ROW * i, WIDTH, ROW);
                r.Button = MakeButton(r.Rect, () => QuickFeatures.Open(id));
                r.Name = Label(r.Rect, "Taoist_QuickPanelName", 1f, 18f, 14, FontStyle.Bold);
                r.Name.text = GameTool.LS(f.Label);
                r.State = Label(r.Rect, "Taoist_QuickPanelState", 18f, 15f, 12, FontStyle.Normal);
                // the "<" button at the left of the row: opens the window (a click on the text does too)
                var open = Box(r.Rect, "Taoist_QuickPanelOpen", Color.white, true);
                open.anchorMin = open.anchorMax = new Vector2(0f, 0.5f);
                open.pivot = new Vector2(0f, 0.5f);
                open.sizeDelta = new Vector2(OPEN, OPEN);
                open.anchoredPosition = new Vector2(5f, 0f);
                r.Open = open.GetComponent<Image>();
                var ob = open.gameObject.AddComponent<Button>();
                ob.targetGraphic = r.Open;
                ob.onClick.AddListener(ActionHelper.TracedUnityAction(() => { if (r.Button.interactable) r.Button.onClick.Invoke(); }));
                r.OpenMark = Label(open, "Taoist_QuickPanelOpenMark", 0f, OPEN, 14, FontStyle.Bold);
                r.OpenMark.alignment = TextAnchor.MiddleCenter;
                var mr = r.OpenMark.rectTransform;
                mr.sizeDelta = new Vector2(OPEN, OPEN);
                mr.anchoredPosition = Vector2.zero;
                r.OpenMark.text = "<";
                _rows.Add(r);
                i++;
            }
            Refresh();
        }

        private static void Clear()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            _root = null;
            _panel = null;
            _title = null;
            _land = null;
            _rows.Clear();
            ShownCount = 0;
        }

        public void Toggle()
        {
            Expanded = !Expanded;
            Refresh();
        }

        /// <summary>Rows of the features on (unfolded), packed from the title; their states; the size of the panel.</summary>
        public void Refresh()
        {
            if (_root == null) return;
            try
            {
                var visible = !Covered;
                if (_panel.gameObject.activeSelf != visible) _panel.gameObject.SetActive(visible);
                var land = TownPoliticsEvent.LandHere();
                var landOn = land != null;
                if (_land.gameObject.activeSelf != landOn) _land.gameObject.SetActive(landOn);
                if (landOn && _land.text != land) _land.text = land;
                var head = TITLE + (landOn ? LAND : 0f);
                var shown = 0;
                foreach (var r in _rows)
                {
                    var f = QuickFeatures.Get(r.Id);
                    var why = QuickFeatures.BlockedBy(f);
                    var on = Expanded && why != "ui_quick_off";
                    if (r.Rect.gameObject.activeSelf != on) r.Rect.gameObject.SetActive(on);
                    r.Blocked = why;
                    if (!on) continue;
                    Place(r.Rect, head + ROW * shown, WIDTH, ROW);
                    shown++;
                    var usable = why == null;
                    if (r.Button.interactable != usable) r.Button.interactable = usable;
                    r.Name.color = usable ? NameOn : NameOff;
                    r.Open.color = usable ? new Color(0.85f, 0.7f, 0.4f, 0.55f) : new Color(0.5f, 0.5f, 0.5f, 0.25f);
                    r.OpenMark.color = usable ? NameOn : NameOff;
                    var state = usable ? Paint(GOOD, GameTool.LS("ui_quick_ready")) + KeyText(r.Id) : Paint(BAD, GameTool.LS(why));
                    if (r.State.text != state) r.State.text = state;
                }
                ShownCount = shown;
                _panel.sizeDelta = new Vector2(WIDTH, head + ROW * shown + (shown > 0 || landOn ? 4f : 0f));
                _title.text = $"{GameTool.LS("ui_quick_title")} {(Expanded ? "▾" : "◂")}";
            }
            catch (Exception ex)
            {
                // the map was closed (its objects destroyed): built again on the next opening
                Clear();
                DebugHelper.WriteIgnoredError("QuickPanelEvent.Refresh", ex);
            }
        }

        /// <summary>"  [F7]" when the feature has a hotkey.</summary>
        private static string KeyText(int id)
        {
            var a = AnimaWeaponEvent.Instance;
            if (a == null) return string.Empty;
            var key = a.GetKey((GameAnimaWeapon)id);
            return key == KeyCode.None ? string.Empty : "  " + Paint(KEY, $"[{AnimaWeaponEvent.KeyName(key)}]");
        }

        private static string Paint(string color, string text) => $"<color={color}>{text}</color>";

        private static void Place(RectTransform rt, float top, float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = new Vector2(0f, -top);
        }

        private static RectTransform Box(Transform parent, string name, Color color, bool raycast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img.rectTransform;
        }

        /// <summary>A button on a transparent box: a light shade under the mouse.</summary>
        private static Button MakeButton(RectTransform box, Action act)
        {
            var img = box.GetComponent<Image>();
            img.color = Color.white;
            var b = box.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = new Color(1f, 1f, 1f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.14f);
            cb.pressedColor = new Color(1f, 1f, 1f, 0.24f);
            cb.selectedColor = new Color(1f, 1f, 1f, 0f);
            cb.disabledColor = new Color(1f, 1f, 1f, 0f);
            b.colors = cb;
            b.onClick.AddListener(ActionHelper.TracedUnityAction(() => { act(); Instance?.Refresh(); }));
            return b;
        }

        /// <summary>A text right-aligned in its row (the panel is at the right edge).</summary>
        private static Text Label(Transform parent, string name, float top, float height, int fontSize, FontStyle style)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = UISampleHelper.TextSample?.font ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.alignment = TextAnchor.MiddleRight;
            t.color = Color.white;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(1f, -1f);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            // right of the "<" button of the row
            rt.sizeDelta = new Vector2(WIDTH - OPEN - 14f, height);
            rt.anchoredPosition = new Vector2(OPEN + 8f, -top);
            return t;
        }

        /// <summary>A town entered or left, a feature turned on / off, a donation done: the panel follows.</summary>
        [ErrorIgnore]
        [EventCondition(IsInGame = HandleEnum.True, IsInBattle = HandleEnum.False)]
        public override void OnTimeUpdate500ms()
        {
            base.OnTimeUpdate500ms();
            Refresh();
        }
    }
}
