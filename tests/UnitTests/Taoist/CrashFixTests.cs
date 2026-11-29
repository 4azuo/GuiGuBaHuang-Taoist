using Microsoft.VisualStudio.TestTools.UnitTesting;
using MOD_nE7UL2.Mod;
using System.IO;

namespace UnitTests.Taoist
{
    /// <summary>Fixes of the crashes reported to BugSplat (6.4.1) that do not need the running game.</summary>
    [TestClass]
    public class CrashFixTests
    {
        [TestMethod, Description("BugSplat 15: S&M configs import checks the chosen file (was the current one), empty / \"null\" refused")]
        public void SMConfigs_Importable()
        {
            var dir = Path.Combine(Path.GetTempPath(), "taoist-import-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string F(string name, string text) { var p = Path.Combine(dir, name); File.WriteAllText(p, text); return p; }
                Check.True(!SMGlobalConfigsEvent.IsImportable(F("empty.json", "")), "empty file refused");
                Check.True(!SMGlobalConfigsEvent.IsImportable(F("null.json", "null")), "\"null\" refused");
                Check.True(!SMGlobalConfigsEvent.IsImportable(F("broken.json", "{ not json")), "broken JSON refused");
                Check.True(!SMGlobalConfigsEvent.IsImportable(Path.Combine(dir, "missing.json")), "missing file refused");
                // a valid file needs the game (SMGlobalConfigsEvent is made from game types): checked in game only
            }
            finally { Directory.Delete(dir, true); }
        }
    }
}
