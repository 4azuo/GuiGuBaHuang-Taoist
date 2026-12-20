// The clips of the recap (the 6.6.7 video opens on the earlier videos): a few seconds of picture scenes of each earlier
// video (chapters.json "recap".videos: ../video-5.5.45, ../video-6.0.0), rendered from their own Remotion projects
// (only the frames needed: a whole video takes an hour) to public/recap/<dir>-<n>.mp4, muted. A clip already there is
// kept (delete public/recap to render them again).
//
// The scenes are found from the plan of the earlier video (its src/promo.generated.json, written by its own
// prepare-assets): intro, then per chapter a card and its pictures, in beats of its song; the clips are spread evenly
// over its picture scenes (or taken from the scenes "scenes" names: indexes of its picture scenes), each starting once
// the scene is in (1.5 beats after its start).
import fs from "node:fs";
import path from "node:path";
import { execFileSync } from "node:child_process";
import { fileURLToPath } from "node:url";

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, "..");
const timing = JSON.parse(fs.readFileSync(path.join(root, "src", "chapters.json"), "utf8"));
const recap = timing.recap;
const out = path.join(root, "public", "recap");
fs.mkdirSync(out, { recursive: true });
const npm = process.platform === "win32" ? "npm.cmd" : "npm";
const remotion = path.join(root, "node_modules", "@remotion", "cli", "remotion-cli.js");

const clips = {};
for (const v of recap.videos) {
  const dir = path.resolve(root, "..", v.dir);
  const files = Array.from({ length: v.clips }, (_, i) => path.join(out, `${v.dir}-${i + 1}.mp4`));
  clips[v.dir] = files.map((f) => `recap/${path.basename(f)}`);
  if (files.every((f) => fs.existsSync(f))) continue;
  // the earlier project: its own assets (pictures, fonts, plan; the 6.0 avenue layers)
  if (!fs.existsSync(path.join(dir, "node_modules")))
    throw new Error(`${v.dir}: no node_modules (a junction to ../video-6.0.0/node_modules, see docs/Taoist/04-Autotest.md)`);
  execFileSync(npm, ["run", "prepare-assets"], { cwd: dir, stdio: "inherit", shell: true });
  const pkg = JSON.parse(fs.readFileSync(path.join(dir, "package.json"), "utf8"));
  if (pkg.scripts.layers) execFileSync(npm, ["run", "layers"], { cwd: dir, stdio: "inherit", shell: true });
  const t = JSON.parse(fs.readFileSync(path.join(dir, "src", "chapters.json"), "utf8"));
  const plan = JSON.parse(fs.readFileSync(path.join(dir, "src", "promo.generated.json"), "utf8")).long;
  const beat = (t.fps * 60) / t.music.bpm;
  // the start (in beats) of every picture scene of the earlier video
  const starts = [];
  let at = plan.intro;
  for (const p of plan.parts) {
    at += t.chapterBeats;
    for (const sc of p.scenes) {
      starts.push(at);
      at += sc.length * t.slideBeats;
    }
  }
  const len = Math.round(v.seconds * t.fps);
  files.forEach((f, i) => {
    if (fs.existsSync(f)) return;
    const s = Array.isArray(v.scenes) ? starts[v.scenes[i]] : starts[Math.min(starts.length - 1, Math.floor(((i + 0.5) * starts.length) / v.clips))];
    if (s === undefined) throw new Error(`${v.dir}: no picture scene ${v.scenes[i]} (${starts.length} scenes)`);
    const from = Math.round((s + 1.5) * beat);
    console.log(`${v.dir}: clip ${i + 1} frames ${from}-${from + len - 1}`);
    execFileSync(process.execPath, [remotion, "render", "TaoistPromo", f, `--frames=${from}-${from + len - 1}`, "--muted", "--timeout=180000"], { cwd: dir, stdio: "inherit" });
  });
}
fs.writeFileSync(path.join(root, "src", "recap.generated.json"), JSON.stringify(clips, null, 2));
