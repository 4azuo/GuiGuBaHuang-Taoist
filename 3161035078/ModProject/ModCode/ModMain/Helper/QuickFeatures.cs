using MOD_nE7UL2.Mod;
using ModLib.Helper;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MOD_nE7UL2.Helper
{
    /// <summary>
    /// The features used often, opened from the quick panel of the world map (QuickPanelEvent) and by the hotkeys of
    /// Taoist Settings (AnimaWeaponEvent: a binding row per feature, ids from FIRST_ID). The ids are saved with the
    /// hotkeys: never change the id of a feature, add new ones at the end.
    /// </summary>
    public static class QuickFeatures
    {
        public class Feature
        {
            /// <summary>Saved id of the feature (its hotkey); outside the artifacts of the game and the damage row (1000).</summary>
            public int Id { get; set; }
            /// <summary>LocalText key of its label.</summary>
            public string Label { get; set; }
            /// <summary>The feature is on (S&amp;M switches, a spouse...): the panel shows it, the hotkey works.</summary>
            public Func<bool> Available { get; set; }
            /// <summary>Why it cannot be used now (LocalText key; null: it can): the panel greys its row with the reason, the
            /// hotkey does nothing. Null: always usable while on.</summary>
            public Func<string> Blocked { get; set; }
            public Action Open { get; set; }
        }

        public const int FIRST_ID = 1001;

        private static WorldUnitBase Player => g.world.playerUnit;

        // not a static field: built on use (the features read the game; the class must load in the unit tests)
        public static List<Feature> All => new List<Feature>
        {
            new Feature { Id = 1001, Label = "ui_quick_log", Available = () => TaoistLogEvent.Instance != null, Open = () => TaoistLogEvent.Instance?.OpenLog() },
            new Feature { Id = 1002, Label = "merit_button", Available = () => MeritEvent.Enabled, Open = MeritEvent.OpenWindow },
            new Feature { Id = 1003, Label = "ui_quick_donate", Available = () => MeritEvent.Enabled, Blocked = DonateBlocked, Open = Donate },
            new Feature { Id = 1004, Label = "sense_button", Available = () => SpiritSenseEvent.Enabled, Open = SpiritSenseEvent.OpenWindow },
            new Feature { Id = 1005, Label = "ui_quick_scan", Available = () => SpiritSenseEvent.Enabled, Blocked = ScanBlocked, Open = () => SpiritSenseEvent.TryScan() },
            new Feature { Id = 1006, Label = "const_title", Available = () => ConstitutionEvent.Enabled, Open = ConstitutionEvent.Open },
            new Feature { Id = 1007, Label = "body_button", Available = () => BodyCulEvent.Enabled, Open = BodyCulEvent.OpenWindow },
            new Feature { Id = 1008, Label = "heart_button", Available = () => DaoHeartEvent.Enabled, Open = DaoHeartEvent.OpenWindow },
            new Feature { Id = 1009, Label = "artisan_button", Available = () => ArtisanEvent.Enabled, Open = ArtisanEvent.OpenWindow },
            new Feature { Id = 1010, Label = "conceal_button", Available = () => NpcConcealEvent.Enabled, Open = NpcConcealEvent.OpenWindow },
            new Feature { Id = 1011, Label = "ui_quick_team", Available = () => true, Blocked = () => HirePeopleEvent.GetTeamMember(Player).Length == 0 ? "ui_quick_no_team" : null, Open = HirePeopleEvent.OpenUIManageTeam },
            new Feature { Id = 1012, Label = "fund_button", Available = () => FamilyFundEvent.ShowButton, Open = FamilyFundEvent.OpenAccounts },
            new Feature { Id = 1013, Label = "ui_quick_settings", Available = () => UISettingScreenEvent.Instance != null, Open = () => UISettingScreenEvent.Instance?.OpenTaoistSettings() },
            new Feature { Id = 1014, Label = "politics_map_button", Available = () => TownPoliticsEvent.Enabled, Open = TownPoliticsEvent.OpenTerritories },
            new Feature { Id = 1015, Label = "commission_title", Available = () => MissionDeclareEvent.Instance != null, Open = MissionDeclareEvent.OpenWindow },
            new Feature { Id = 1016, Label = "family_watch_title", Available = () => FamilyEvent.Instance != null && !FamilyEvent.Disabled, Open = FamilyEvent.OpenWindow },
        };

        public static Feature Get(int id) => All.FirstOrDefault(x => x.Id == id);

        public static bool IsFeature(int id) => id >= FIRST_ID && All.Any(x => x.Id == id);

        public static string Name(int id)
        {
            var f = Get(id);
            return f == null ? "?" : GameTool.LS(f.Label);
        }

        /// <summary>Why the feature cannot be used now (LocalText key), null when it can; "ui_quick_off" when it is off.</summary>
        public static string BlockedBy(Feature f)
        {
            if (f == null) return "ui_quick_off";
            try
            {
                if (!f.Available()) return "ui_quick_off";
                return f.Blocked?.Invoke();
            }
            catch (Exception ex)
            {
                DebugHelper.WriteIgnoredError($"QuickFeatures.BlockedBy {f.Id}", ex);
                return "ui_quick_off";
            }
        }

        public static string BlockedBy(int id) => BlockedBy(Get(id));

        private static string DonateBlocked()
        {
            if (Player?.GetMapBuild<MapBuildTown>() == null) return "ui_quick_need_town";
            return MeritEvent.Get(Player)?.LastDonateMonth == GameHelper.GetGameTotalMonth() ? "ui_quick_done_month" : null;
        }

        private static string ScanBlocked()
        {
            if (NpcConcealEvent.IsSenseWounded) return "ui_quick_wounded";
            return SpiritSenseEvent.Get(Player)?.LastScanMonth == GameHelper.GetGameTotalMonth() ? "ui_quick_done_month" : null;
        }

        /// <summary>Opens a feature (the quick panel, a hotkey): false when it is off or cannot be used now (its condition).</summary>
        public static bool Open(int id)
        {
            var f = Get(id);
            if (f == null || !GameHelper.IsInGame() || GameHelper.IsInBattlle()) return false;
            if (BlockedBy(f) != null) return false;
            f.Open();
            DebugHelper.WriteLine($"QuickFeatures: {f.Label}");
            return true;
        }

        /// <summary>A donation to the town the player stands in (the merit window tells the rules; DonateBlocked: in a town, once a
        /// month); a message either way.</summary>
        private static void Donate()
        {
            var town = Player.GetMapBuild<MapBuildTown>();
            if (town == null) return;
            if (MeritEvent.Donate(Player))
                InfoDialog.Msg(GameTool.LS("merit_title"), string.Format(GameTool.LS("ui_quick_donated"), town.name, MeritEvent.DONATE_MERIT * Math.Max(1, Player.GetGradeLvl())));
            else
                InfoDialog.Msg(GameTool.LS("merit_title"), GameTool.LS("enc_nomoney"));
        }
    }
}
