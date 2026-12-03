# Taoist - Build, deploy, release

The scripts are shared by the mods: [07-Build-Deploy](../../GuiGuBaHuang-ModLib/docs/guide/07-Build-Deploy.md) of ModLib.
What is specific to this repository:

| Item | Taoist |
|---|---|
| Project | `3161035078` (`Mod_nE7UL2`, namespace `MOD_nE7UL2`), version `TAOIST_VERSION` of `ModProject/ModCode/ModMain/Const/ModConst.cs` |
| `scripts/settings.json` | `"projects": ["3161035078"]`, `"dependencies": ["GuiGuBaHuang-ModLib/3385996759"]` (the ModLib build of the submodule, deployed with Taoist, not built), `modProject` / `modName` / `modId` (`nE7UL2`) for the game tools |
| ModLib.dll | `GuiGuBaHuang-ModLib/3385996759/debug/Mod_flQrxq/ModCode/dll/` (committed in the submodule): referenced by `ModMain.csproj` and the unit tests |
| Build + deploy | task **All: Rebuild & Deploy** (`GuiGuBaHuang-ModLib/scripts/rebuild-and-deploy-all.ps1`): rebuilds 3161035078, copies ModLib + Taoist to the Workshop folder |
| Release | task **Release: Tag Taoist** → tag `Taoist-<TAOIST_VERSION>` → `.github/workflows/release.yml` (zip of `3161035078/debug/Mod_nE7UL2`, notes "Taoist needs ModLib": `releaseRequires`; + `Taoist-<ver>-ml-<MelonLoader ver>.zip` per version of `"melonLoaderVersions"`) |
| Other MelonLoader (0.6+) | `"melonLoaderVersions": ["0.7.3"]` of `scripts/settings.json`: the committed `3161035078/debug-ml-<ver>/Mod_nE7UL2/ModCode/dll/MOD_nE7UL2.dll` + `build.json`, built against the ModLib of the submodule for that MelonLoader (task **Project: Build MelonLoader Variant**; **Release: Tag Taoist** builds it again and refuses the tag when it is not committed). Test: task **Game: Run on Another MelonLoader** (ModLib + Taoist in a sandbox copy of the game). A new version: task **Setup: Add MelonLoader Version** (ModLib first). Players install the ModLib `-ml-` zip, then this one (`INSTALL.txt`); the Steam Workshop keeps the 0.5.4 build |
| Nexus | variables `NEXUS_TAOIST_FILE_ID` / `NEXUS_TAOIST_URL` + secret `NEXUSMODS_API_KEY` of this repository: task **Setup: Nexus Mods (CI)**; `NEXUS_TAOIST_ML_<ver with _>_FILE_ID` for each `-ml-` zip (job `nexus-ml`) |
| ModLib | built and released by its own repository GuiGuBaHuang-ModLib (open it in VS Code: tasks **ModLib: Build**, **Release: Tag ModLib**, **Setup: Nexus Mods (CI)**); this repository has no ModLib task (the MelonLoader tasks above build ModLib only for the sandbox). When Taoist needs a new ModLib: change ModLib in the submodule, build it (`GuiGuBaHuang-ModLib/3385996759/scripts/build-project.ps1`), commit + push there with its DLLs, release it, then commit the submodule here |
