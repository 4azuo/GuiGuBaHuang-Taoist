using HarmonyLib;
using ModLib.Helper;
using ModLib.Object;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MOD_nE7UL2.Mod
{
    /// <summary>
    /// Destiny picker Name/Description boxes (UI.AddInput) can't keep a caret on create-player —
    /// create-player's UIOperationGroup clears anything that isn't a prefab field, and ModLib
    /// rewrites InputField.enabled every Update which also kills focus.
    ///
    /// Fix while the picker is open: turn those op groups off, skip the enabled slam on our two
    /// fields, and shove Input.inputString into whichever box you last clicked. Don't re-Activate
    /// every frame or the whole sheet strobes.
    /// </summary>
    public static class DestinyFilterFocusPatches
    {
        private static readonly HashSet<int> FilterFieldIds = new HashSet<int>();
        private static readonly List<UIOperationGroup> DisabledOpGroups = new List<UIOperationGroup>();
        private static bool _opGroupsDisabled;
        private static bool _loggedDisableGroups;
        private static bool _loggedTyped;
        private static bool _loggedInputProtect;
        private static int _lastActiveId;
        private static string _lastFedText;

        public static InputField NameField { get; private set; }
        public static InputField DescField { get; private set; }
        public static InputField ActiveFilter { get; private set; }

        public static void Clear()
        {
            RestoreOpGroups();
            FilterFieldIds.Clear();
            NameField = null;
            DescField = null;
            ActiveFilter = null;
            _loggedDisableGroups = false;
            _loggedTyped = false;
            _loggedInputProtect = false;
            _lastActiveId = 0;
            _lastFedText = null;
        }

        public static void Register(InputField field, bool isName)
        {
            if (field == null) return;
            try
            {
                FilterFieldIds.Add(((Component)field).GetInstanceID());
                if (isName) NameField = field;
                else DescField = field;
                field.readOnly = false;
                ((Behaviour)field).enabled = true;
                field.interactable = true;
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        public static bool IsPickerOpen() =>
            CustomDestinyEvent.Window != null && g.ui.HasUI(UIType.TextInfoLong);

        private static bool IsFilterField(InputField field)
        {
            if (field == null || FilterFieldIds.Count == 0) return false;
            try { return FilterFieldIds.Contains(((Component)field).GetInstanceID()); }
            catch { return false; }
        }

        private static int IdOf(InputField field)
        {
            if (field == null) return 0;
            try { return ((Component)field).GetInstanceID(); }
            catch { return 0; }
        }

        public static void Tick()
        {
            try
            {
                if (!IsPickerOpen())
                {
                    RestoreOpGroups();
                    ActiveFilter = null;
                    _lastActiveId = 0;
                    return;
                }

                DisableOpGroupsForPicker();
                UpdateActiveFromPointerOrSelection();
                EnforceSingleCaretIfChanged();
                FeedKeyboardToActive();
            }
            catch (Exception ex) { DebugHelper.WriteLine(ex); }
        }

        private static void UpdateActiveFromPointerOrSelection()
        {
            // Click only. Polling EventSystem every tick made the parchment flash like crazy.
            if (!Input.GetMouseButtonDown(0)) return;

            var under = FilterUnderMouse();
            if (under != null)
            {
                ActiveFilter = under;
                return;
            }

            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            if (sel == null) return;
            if (NameField != null && sel == ((Component)NameField).gameObject)
                ActiveFilter = NameField;
            else if (DescField != null && sel == ((Component)DescField).gameObject)
                ActiveFilter = DescField;
        }

        private static InputField FilterUnderMouse()
        {
            InputField Hit(InputField field)
            {
                if (field == null) return null;
                var rt = ((Component)field).transform as RectTransform;
                if (rt == null) return null;
                if (RectTransformUtility.RectangleContainsScreenPoint(rt, Input.mousePosition, null))
                    return field;
                return null;
            }
            return Hit(NameField) ?? Hit(DescField);
        }

        private static void EnforceSingleCaretIfChanged()
        {
            var active = ActiveFilter;
            var id = IdOf(active);
            if (id == 0 || id == _lastActiveId) return;
            _lastActiveId = id;

            void QuietDeactivate(InputField field)
            {
                if (field == null || IdOf(field) == id) return;
                try
                {
                    if (field.isFocused)
                        field.DeactivateInputField();
                }
                catch { /* */ }
            }

            QuietDeactivate(NameField);
            QuietDeactivate(DescField);

            try
            {
                var es = EventSystem.current;
                var go = ((Component)active).gameObject;
                if (es != null)
                    es.SetSelectedGameObject(go);
                active.ActivateInputField();
                ((Behaviour)active).enabled = true;
                active.interactable = true;
            }
            catch { /* */ }
        }

        private static void FeedKeyboardToActive()
        {
            var active = ActiveFilter;
            if (active == null) return;

            string typed;
            try { typed = Input.inputString; }
            catch { return; }
            if (string.IsNullOrEmpty(typed)) return;

            var text = active.text ?? string.Empty;
            foreach (var ch in typed)
            {
                if (ch == '\b')
                {
                    if (text.Length > 0)
                        text = text.Substring(0, text.Length - 1);
                }
                else if (ch == '\n' || ch == '\r' || ch == '\t')
                {
                    // ignore
                }
                else
                {
                    text += ch;
                }
            }

            if (text == (active.text ?? string.Empty)) return;
            // Same string again → don't poke .text (onValueChanged would Refresh the list for nothing).
            if (text == _lastFedText) return;
            _lastFedText = text;
            active.text = text;
            if (!_loggedTyped)
            {
                _loggedTyped = true;
                DebugHelper.WriteLine($"DestinyFilterFocus: typing works, len={text.Length}");
            }
        }

        private static void DisableOpGroupsForPicker()
        {
            if (_opGroupsDisabled) return;

            void Capture(Component root)
            {
                if (root == null) return;
                var groups = ((Component)root).GetComponentsInChildren<UIOperationGroup>(true);
                if (groups == null) return;
                foreach (var og in groups)
                {
                    if (og == null || !((Behaviour)og).enabled) continue;
                    ((Behaviour)og).enabled = false;
                    DisabledOpGroups.Add(og);
                }
            }

            Capture(g.ui.GetUI<UICreatePlayer>(UIType.CreatePlayer));
            Capture(g.ui.GetUI<UITextInfoLong>(UIType.TextInfoLong));
            _opGroupsDisabled = true;
            if (!_loggedDisableGroups)
            {
                _loggedDisableGroups = true;
                DebugHelper.WriteLine($"DestinyFilterFocus: parked {DisabledOpGroups.Count} UIOperationGroups (CreatePlayer + picker)");
            }
        }

        private static void RestoreOpGroups()
        {
            if (!_opGroupsDisabled) return;
            foreach (var og in DisabledOpGroups)
            {
                try
                {
                    if (og != null)
                        ((Behaviour)og).enabled = true;
                }
                catch { /* UI gone */ }
            }
            DisabledOpGroups.Clear();
            _opGroupsDisabled = false;
            DebugHelper.WriteLine("DestinyFilterFocus: UIOperationGroups back on");
        }

        [HarmonyPatch(typeof(UIItemInput), nameof(UIItemInput.Update))]
        public static class UiItemInputUpdatePatch
        {
            // ModLib does field.enabled = Enable every Update. Fine for buttons; death for these inputs.
            public static bool Prefix(UIItemInput __instance)
            {
                try
                {
                    if (!IsPickerOpen() || __instance?.Item == null) return true;
                    if (!IsFilterField(__instance.Item)) return true;
                    if (!_loggedInputProtect)
                    {
                        _loggedInputProtect = true;
                        DebugHelper.WriteLine("DestinyFilterFocus: not letting ModLib touch filter.enabled");
                    }
                    return false;
                }
                catch (Exception ex)
                {
                    DebugHelper.WriteLine(ex);
                    return true;
                }
            }
        }

        [HarmonyPatch(typeof(UIOperationGroup), nameof(UIOperationGroup.Update))]
        public static class UiOperationGroupUpdatePatch
        {
            public static void Prefix(UIOperationGroup __instance)
            {
                try
                {
                    if (!IsPickerOpen() || __instance == null) return;
                    if (__instance.framCancelSelect)
                        __instance.framCancelSelect = false;
                }
                catch { /* */ }
            }
        }
    }
}
