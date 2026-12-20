import generated from "./promo.generated.json";
import timing from "./chapters.json";
import timeline from "./timeline-long.generated.json";
import recapClips from "./recap.generated.json";

export type Slide = { file: string; caption?: string; name?: string };
/** A chapter of a video: a card (title over its first picture, blurred), then its scenes: one picture each, or the
 *  pictures of one feature (cards coming to the front in turn). */
export type Part = { title: string; subtitle: string; glyph: string; number: number; backdrop?: string; scenes: Slide[][] };
/** A video (written by scripts/prepare-assets.mjs): intro, recap and outro in beats, the chapters. */
export type Plan = { intro: number; recap: number; outro: number; parts: Part[] };

/** An earlier video remembered in the recap: its clips (public/recap, scripts/render-recap.mjs), label, title, glyph. */
export type Memory = { dir: string; label: string; title: string; glyph: string; clips: string[]; number: number };
const recapConf = (timing as any).recap as { clipBeats: number; eraBeats: number; videos: { dir: string; label: string; title: string; glyph: string; clips: number }[] };
export const CLIP = recapConf.clipBeats;
export const ERA = recapConf.eraBeats;
export const MEMORIES: Memory[] = recapConf.videos.map((v, i) => ({ dir: v.dir, label: v.label, title: v.title, glyph: v.glyph, number: i + 1,
  clips: ((recapClips as Record<string, string[]>)[v.dir] ?? []).slice(0, v.clips) }));

export const plans = generated as { long: Plan };

/** The game's ink paintings behind the intro, the recap, the new era and the end card (public/ink/bg). */
export const PAINTINGS = (timing as any).ink as { intro: string; recap: string; era: string; outro: string };

export const FPS = timing.fps;
export const BPM = timing.music.bpm;
export const CREDIT = timing.music.credit;
/** The big drum hits of the song (accents, beats of the song) at their beats in the video: the music is the song's
 *  pieces put end to end (src/timeline-long.generated.json, a part of the song may play twice), a stroke of sword light on each. */
export const ACCENTS: number[] = (() => {
  const song: number[] = (timing.music as any).accents ?? [];
  const rs: number[] = [];
  let at = 0;
  for (const [src, n] of (timeline as { pieces: number[][] }).pieces) {
    for (const a of song) if (a >= src && a < src + n) rs.push(at + a - src);
    at += n;
  }
  return rs;
})();
/** The tagline of the intro (its last word in gold) and the line above TAOIST in the end card. */
export const TAGLINE: [string, string] = ((timing as any).tagline ?? ["Your cultivation journey,", "ascended."]) as [string, string];
export const ENDLINE: string = (timing as any).endline ?? "A LIVING CULTIVATION WORLD";
/** The version the video promotes (the era title after the recap). */
export const VERSION = "6.6.7";
/** Frames of a beat (19.12 at 30 fps and 94.15 BPM): a scene starts on the nearest frame of its beat. */
export const BEAT = (FPS * 60) / BPM;
/** The frame of a beat of the video. */
export const frameOf = (beats: number) => Math.round(beats * BEAT);
export const CHAPTER = timing.chapterBeats;
export const SLIDE = timing.slideBeats;

/** Beats of a video: intro + recap + (chapter card + pictures) per part + outro; no overlap, so the music stays on the beat. */
export const beatsOf = (plan: Plan) =>
  plan.intro + plan.recap + plan.parts.reduce((s, p) => s + CHAPTER + p.scenes.flat().length * SLIDE, 0) + plan.outro;

/** Number of features shown (pictures), for the outro. */
export const featureCount = (plan: Plan) => plan.parts.reduce((s, p) => s + p.scenes.flat().length, 0);

/** Every picture of a video, in order (backgrounds of the intro and the outro). */
export const picturesOf = (plan: Plan) => plan.parts.flatMap((p) => p.scenes.flat().map((s) => s.file));

const NUMERALS = ["一", "二", "三", "四", "五", "六", "七", "八", "九", "十"];
/** "第一卷" (volume one, as in a cultivation novel). */
export const volumeOf = (n: number) => `第${NUMERALS[n - 1] ?? n}卷`;
/** "第一章" (chapter one). */
export const chapterOf = (n: number) => `第${NUMERALS[n - 1] ?? n}章`;
const ROMAN = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X"];
export const romanOf = (n: number) => ROMAN[n - 1] ?? `${n}`;
