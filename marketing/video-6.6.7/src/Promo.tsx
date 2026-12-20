import { AbsoluteFill, Audio, Easing, Img, interpolate, OffthreadVideo, Sequence, staticFile, useCurrentFrame, useVideoConfig } from "remotion";
import {
  ACCENTS, BEAT, CHAPTER, CLIP, CREDIT, ENDLINE, MEMORIES, Memory, PAINTINGS, Part, Plan, SLIDE, Slide, TAGLINE, VERSION, chapterOf, frameOf, romanOf,
  volumeOf,
} from "./data";
import { BRUSH, DISPLAY, SERIF } from "./fonts";
import {
  BrushStroke, Cranes, Enso, INK, INK_SOFT, InkDefs, Mist, Motes, PAPER_LIGHT, Painting, Paper, Roller, Seal, SwordLight, VERMILION, Written,
  maskOf, rand, span, transitionFrame,
} from "./Ink";

export type PromoProps = { plan: Plan; music: string };

/**
 * The 6.6.7 video, ink-wash (水墨) theme of the immortals: each scene a painting of the game brushed onto rice paper,
 * mist drifting over it, cranes, motes of spirit light; the titles written with the brush and sealed in vermilion.
 * The intro, the recap - the two earlier videos remembered in hanging scrolls (clips rendered from their own
 * projects), "A NEW ERA" and the version -, then the chapters, the most striking features first; scenes change with ink
 * (drops spreading, great brush strokes, rolling mist, ink smoke, a sword stroke cutting the scene, a scroll let down),
 * every one on a beat of the song.
 */

const clamp = { extrapolateLeft: "clamp", extrapolateRight: "clamp" } as const;
const outCubic = Easing.out(Easing.cubic);
const inOutCubic = Easing.inOut(Easing.cubic);
const outBack = Easing.out(Easing.back(1.7));

/** A wash of pale paper behind text (readable over the painting). */
const Wash: React.FC<{ x: number; y: number; w: number; h: number; o?: number }> = ({ x, y, w, h, o = 1 }) => (
  <div style={{ position: "absolute", left: x - w / 2, top: y - h / 2, width: w, height: h, opacity: o, pointerEvents: "none",
    background: "radial-gradient(ellipse at 50% 50%, rgba(244,238,224,0.92) 0%, rgba(244,238,224,0.7) 40%, rgba(244,238,224,0) 70%)" }} />
);

/** A small shake of the whole frame (a seal stamped, a blade striking) for a few frames after `at`. */
const shake = (frame: number, at: number, power = 10) => {
  const t = frame - at;
  if (t < 0 || t > 9) return "none";
  const k = power * (1 - t / 9);
  return `translate(${(rand(t, 1) - 0.5) * k}px, ${(rand(t, 2) - 0.5) * k}px)`;
};

/** TAOIST in pale letters inside a great stroke of ink (stroke 0 -> 1, then the letters one after another). */
const TaoistInStroke: React.FC<{ stroke: number; letters: number; size?: number; style?: React.CSSProperties }> = ({ stroke, letters, size = 200, style }) => (
  <div style={{ position: "relative", width: size * 6.4, height: size * 1.5, ...style }}>
    <BrushStroke p={stroke} style={{ left: -size * 0.45, top: -size * 0.05, width: size * 7.3, height: size * 1.6 }} />
    <div style={{ position: "absolute", inset: 0, display: "flex", justifyContent: "center", alignItems: "center",
      fontFamily: DISPLAY, fontWeight: 900, fontSize: size, letterSpacing: size * 0.1, color: PAPER_LIGHT }}>
      {[..."TAOIST"].map((c, i) => {
        const q = span(letters, i * 0.1, 0.5 + i * 0.1);
        const e = outCubic(q);
        return <span key={i} style={{ display: "inline-block", opacity: q, transform: `translateY(${(1 - e) * 40}px) scale(${1.3 - 0.3 * e})`,
          filter: `blur(${(1 - q) * 8}px)`, textShadow: "0 0 18px rgba(255,240,210,0.35)" }}>{c}</span>;
      })}
    </div>
  </div>
);

// ---------------------------------------------------------------------------------------------------------------- intro

/** The cut of the sword through the game's title: a line across the screen (pixels). */
const CUT = { x1: -100, y1: 700, x2: 2020, y2: 380 };
const cutY = (x: number) => CUT.y1 + ((CUT.y2 - CUT.y1) * (x - CUT.x1)) / (CUT.x2 - CUT.x1);

/**
 * A drop of ink spreads into the mountains in the mist; the game's name written with the brush, cut in two by a stroke
 * of sword light; TAOIST in a great stroke of ink, its seal stamped; the tagline.
 */
const Intro: React.FC<{ beats: number }> = ({ beats }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const t = frame / (beats * B);
  const ink = transitionFrame("ink", frame / (B * 1.8));
  const cut = span(frame, B * 6.0, B * 7.0);
  const apart = outCubic(span(frame, B * 6.25, B * 7.4));
  const sealAt = B * 8.7;
  const tag = span(frame, B * 9.8, B * 11);
  const title = (
    <AbsoluteFill style={{ justifyContent: "center", alignItems: "center" }}>
      <Wash x={960} y={470} w={1500} h={560} o={span(frame, B * 0.8, B * 2)} />
      <div style={{ display: "flex", gap: 22, marginTop: -110 }}>
        {[..."鬼谷八荒"].map((c, i) => (
          <Written key={i} p={span(frame, B * (1.2 + i * 0.45), B * (1.9 + i * 0.45))} dir="down">
            <span style={{ fontFamily: BRUSH, fontSize: 176, color: INK, lineHeight: 1 }}>{c}</span>
          </Written>
        ))}
      </div>
      <div style={{ position: "absolute", top: 610, fontFamily: DISPLAY, fontSize: 40, letterSpacing: 26 - 10 * span(frame, B * 3.2, B * 5), color: INK_SOFT,
        opacity: span(frame, B * 3.2, B * 4) }}>TALE OF IMMORTAL</div>
    </AbsoluteFill>
  );
  const top = `polygon(0 0, 1920px 0, 1920px ${cutY(1920)}px, 0 ${cutY(0)}px)`;
  const bottom = `polygon(0 ${cutY(0)}px, 1920px ${cutY(1920)}px, 1920px 1080px, 0 1080px)`;
  return (
    <AbsoluteFill style={{ transform: shake(frame, sealAt, 12) }}>
      {/* the painting, opened by a drop of ink */}
      <AbsoluteFill style={frame < B * 1.8 ? maskOf(ink.mask) : undefined}>
        <Painting name={PAINTINGS.intro} t={t} from={1.12} to={1.3} dx={-60} dy={20} />
        <Mist frame={frame} layer="b" speed={1.1} opacity={0.75} />
        <Mist frame={frame + 900} layer="a" speed={0.6} opacity={0.55} y={-120} />
      </AbsoluteFill>
      {frame < B * 1.8 && <Img src={staticFile(ink.rim)} style={{ position: "absolute", inset: 0, width: "100%", height: "100%" }} />}
      <Sequence from={Math.round(B * 0.6)} layout="none"><CranesNow y={250} /></Sequence>
      <Motes frame={frame} count={34} seed={4} opacity={0.8} />
      {/* the game's title, cut in two by the blade */}
      {frame < B * 6.25 ? title : (
        <>
          <AbsoluteFill style={{ clipPath: top, transform: `translate(${-220 * apart}px, ${-120 * apart}px) rotate(${-2 * apart}deg)`, opacity: 1 - span(frame, B * 6.6, B * 7.4) }}>{title}</AbsoluteFill>
          <AbsoluteFill style={{ clipPath: bottom, transform: `translate(${220 * apart}px, ${120 * apart}px) rotate(${2 * apart}deg)`, opacity: 1 - span(frame, B * 6.6, B * 7.4) }}>{title}</AbsoluteFill>
        </>
      )}
      <SwordLight p={cut} {...CUT} width={12} />
      <AbsoluteFill style={{ backgroundColor: "#fffaf0", opacity: 0.55 * Math.exp(-Math.max(0, frame - B * 6.3) / 6) * (frame >= B * 6.3 ? 1 : 0) }} />
      {/* TAOIST in a stroke of ink, its seal */}
      <AbsoluteFill style={{ justifyContent: "center", alignItems: "center" }}>
        <Wash x={960} y={520} w={1900} h={760} o={span(frame, B * 6.6, B * 7.4) * (1 - 0.3 * tag)} />
        <div style={{ display: "flex", alignItems: "center", gap: 46, marginTop: -60 }}>
          <TaoistInStroke stroke={span(frame, B * 6.8, B * 7.6)} letters={span(frame, B * 7.3, B * 8.5)} />
          <Seal text="道" size={150} p={outBack(span(frame, sealAt - 6, sealAt))} style={{ position: "relative", visibility: frame >= sealAt - 6 ? "visible" : "hidden" }} />
        </div>
        <div style={{ position: "absolute", top: 735, fontFamily: SERIF, fontStyle: "italic", fontSize: 58, color: INK, opacity: tag, transform: `translateY(${(1 - tag) * 24}px)` }}>
          {TAGLINE[0]} <span style={{ color: VERMILION, fontWeight: 700 }}>{TAGLINE[1]}</span>
        </div>
      </AbsoluteFill>
    </AbsoluteFill>
  );
};

/** Cranes from the start of their Sequence. */
const CranesNow: React.FC<{ y: number; dir?: 1 | -1; count?: number; speed?: number }> = ({ y, dir = 1, count = 6, speed = 2.6 }) => {
  const frame = useCurrentFrame();
  return <Cranes frame={frame} y={y} dir={dir} count={count} speed={speed} size={1.1} opacity={0.8} />;
};

// ---------------------------------------------------------------------------------------------------------------- recap

/** The clip of a memory on the screen (inside its hanging scroll). */
const SCROLL = { left: 150, top: 200, width: 1180, height: 664 };

/**
 * An earlier video remembered: its clips one after another (CLIP beats each) in a hanging scroll let down from its
 * roller, faded to ink like a memory; beside it an ensō with the brush character, the version and what it brought.
 */
const MemoryScene: React.FC<{ memory: Memory; first: boolean; beats: number }> = ({ memory, first, beats }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const per = frameOf(CLIP);
  const unroll = inOutCubic(span(frame, B * 0.1, B * 1.1));
  const label = outCubic(span(frame, B * 0.8, B * 1.8));
  const k = Math.floor(frame / per);
  const flash = k > 0 ? 1 - span(frame - k * per, 0, 8) : 0;
  const h = (SCROLL.height + 80) * unroll;
  return (
    <AbsoluteFill>
      <Paper />
      <Painting name={PAINTINGS.recap} t={frame / (beats * B)} from={1.1} to={1.2} dx={memory.number % 2 ? 40 : -40} opacity={0.75} dim={0.04} />
      <Mist frame={frame + memory.number * 700} layer="b" speed={0.9} opacity={0.6} />
      <Motes frame={frame} count={20} seed={7 + memory.number} opacity={0.6} />
      {/* the header of the recap */}
      <Wash x={740} y={120} w={1300} h={200} />
      <div style={{ position: "absolute", top: 72, left: SCROLL.left, width: SCROLL.width, display: "flex", justifyContent: "center", alignItems: "baseline", gap: 26 }}>
        <Written p={first ? span(frame, 0, B) : 1}><span style={{ fontFamily: BRUSH, fontSize: 62, color: INK }}>前情回顾</span></Written>
        <span style={{ fontFamily: DISPLAY, fontSize: 28, letterSpacing: 14, color: INK_SOFT, opacity: first ? span(frame, B * 0.5, B * 1.2) : 1 }}>THE STORY SO FAR</span>
      </div>
      {/* the hanging scroll: silk mount, the clip, the rollers */}
      <div style={{ position: "absolute", left: SCROLL.left - 34, top: SCROLL.top - 40, width: SCROLL.width + 68, height: h, overflow: "hidden",
        background: "linear-gradient(180deg, #cdd3c4, #dfe2d4 50%, #cdd3c4)", boxShadow: "0 26px 50px rgba(40,30,20,0.35), inset 0 0 0 3px rgba(80,70,50,0.25)" }}>
        <div style={{ position: "absolute", left: 34, top: 40, width: SCROLL.width, height: SCROLL.height, background: "#222", overflow: "hidden",
          boxShadow: "0 0 0 2px #8f8466, 0 0 0 6px #e8e3d0" }}>
          {memory.clips.map((c, i) => (
            <Sequence key={i} from={i * per} durationInFrames={i === memory.clips.length - 1 ? 100000 : per + 8} layout="none">
              <AbsoluteFill style={{ filter: "grayscale(0.55) sepia(0.4) contrast(1.06) brightness(1.02)", transform: `scale(${1.05 - 0.05 * span(frame - i * per, 0, per)})` }}>
                <OffthreadVideo src={staticFile(c)} muted style={{ width: "100%", height: "100%", objectFit: "cover" }} />
              </AbsoluteFill>
            </Sequence>
          ))}
          {/* a memory: the edges soaked in ink, a flash of pale light between the clips */}
          <AbsoluteFill style={{ background: "radial-gradient(ellipse at 50% 50%, rgba(0,0,0,0) 55%, rgba(30,24,16,0.55) 100%)" }} />
          <AbsoluteFill style={{ backgroundColor: PAPER_LIGHT, opacity: flash * 0.7 }} />
        </div>
      </div>
      <Roller length={SCROLL.width + 120} style={{ left: SCROLL.left - 60, top: SCROLL.top - 58 }} />
      <Roller length={SCROLL.width + 120} style={{ left: SCROLL.left - 60, top: SCROLL.top - 46 + h }} />
      {/* the label: brush character in an ensō, the version, what it brought */}
      <Wash x={1640} y={540} w={620} h={900} o={label} />
      <div style={{ position: "absolute", left: 1430, top: 200, width: 420, height: 300 }}>
        <Enso size={300} p={span(frame, B * 0.3, B * 1.3)} style={{ left: 60, top: 0 }} />
        <div style={{ position: "absolute", left: 60, top: 0, width: 300, height: 300, display: "flex", justifyContent: "center", alignItems: "center" }}>
          <Written p={span(frame, B * 0.8, B * 1.6)} dir="down"><span style={{ fontFamily: BRUSH, fontSize: 180, color: INK, lineHeight: 1 }}>{memory.glyph}</span></Written>
        </div>
      </div>
      <div style={{ position: "absolute", left: 1430, top: 540, width: 420, textAlign: "center", opacity: label, transform: `translateY(${(1 - label) * 30}px)` }}>
        <div style={{ fontFamily: DISPLAY, fontWeight: 900, fontSize: 56, letterSpacing: 6, color: INK }}>{memory.label}</div>
        <div style={{ fontFamily: SERIF, fontStyle: "italic", fontSize: 34, color: INK_SOFT, marginTop: 10 }}>{memory.title}</div>
        <Seal text={volumeOf(memory.number)} size={84} p={outBack(span(frame, B * 1.4, B * 1.9))} style={{ position: "relative", margin: "28px auto 0" }} />
      </div>
    </AbsoluteFill>
  );
};

/** After the memories: the floating palaces in the clouds, "A NEW ERA", the version written in ink, the seal 新. */
const EraTitle: React.FC<{ beats: number }> = ({ beats }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const a = outCubic(span(frame, B * 0.2, B * 1.1));
  const v = span(frame, B * 0.6, B * 1.6);
  const sub = span(frame, B * 1.9, B * 2.6);
  const sealAt = B * 1.7;
  return (
    <AbsoluteFill style={{ transform: shake(frame, sealAt, 10) }}>
      <Paper />
      <Painting name={PAINTINGS.era} t={frame / (beats * B)} from={1.06} to={1.22} dy={-30} />
      {/* rays of light through the clouds */}
      <AbsoluteFill style={{ mixBlendMode: "screen", opacity: 0.55 * a,
        background: `repeating-conic-gradient(from ${-20 + frame * 0.05}deg at 50% -10%, rgba(255,246,220,0.0) 0deg, rgba(255,246,220,0.32) 3deg, rgba(255,246,220,0) 7deg)`,
        WebkitMaskImage: "linear-gradient(180deg, #000 0%, transparent 85%)", maskImage: "linear-gradient(180deg, #000 0%, transparent 85%)" }} />
      <Mist frame={frame * 2} layer="a" speed={1.5} opacity={0.75} y={60} />
      <Mist frame={frame * 2 + 500} layer="b" speed={1.0} opacity={0.8} />
      <Motes frame={frame} count={50} seed={23} color="255,226,160" />
      <Wash x={960} y={520} w={1700} h={760} o={a} />
      <AbsoluteFill style={{ justifyContent: "center", alignItems: "center", textAlign: "center" }}>
        <div style={{ fontFamily: DISPLAY, fontSize: 46, letterSpacing: 30 * a + 8, color: INK_SOFT, opacity: a }}>A NEW ERA</div>
        <div style={{ display: "flex", alignItems: "center", gap: 44, marginTop: 6 }}>
          <Written p={v}><div style={{ fontFamily: DISPLAY, fontWeight: 900, fontSize: 250, letterSpacing: 8, color: INK, lineHeight: 1.05 }}>{VERSION}</div></Written>
          <Seal text="新" size={140} p={outBack(span(frame, sealAt - 6, sealAt))} style={{ position: "relative", visibility: frame >= sealAt - 6 ? "visible" : "hidden" }} />
        </div>
        <div style={{ fontFamily: SERIF, fontStyle: "italic", fontSize: 44, color: INK, opacity: sub, transform: `translateY(${(1 - sub) * 20}px)` }}>
          Everything new since Taoist 6.0
        </div>
      </AbsoluteFill>
    </AbsoluteFill>
  );
};

// -------------------------------------------------------------------------------------------------------- chapter card

/**
 * A chapter: its painting of the game, the great brush character written, the chapter number
 * and the title with a stroke of the brush beneath, the seal.
 */
const ChapterCard: React.FC<{ part: Part }> = ({ part }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const title = outCubic(span(frame, B * 0.7, B * 1.4));
  const sub = span(frame, B * 1.5, B * 2.2);
  const sealAt = B * 1.9;
  return (
    <AbsoluteFill style={{ transform: shake(frame, sealAt, 8) }}>
      <Paper />
      <Painting name={part.backdrop ?? PAINTINGS.recap} t={frame / (CHAPTER * B + B * 1.6)} from={1.08} to={1.2} dx={-50} />
      <Mist frame={frame + part.number * 400} layer="b" speed={1.2} opacity={0.7} />
      <Mist frame={frame + part.number * 900} layer="a" speed={0.7} opacity={0.45} y={-160} />
      <Motes frame={frame} count={26} seed={30 + part.number} opacity={0.7} />
      <Wash x={620} y={560} w={1500} h={820} />
      <Wash x={1440} y={520} w={760} h={820} o={0.85} />
      {/* the great character */}
      <div style={{ position: "absolute", left: 1240, top: 270, width: 420, textAlign: "center" }}>
        <Written p={span(frame, B * 0.4, B * 1.4)} dir="down"><span style={{ fontFamily: BRUSH, fontSize: 400, color: INK, lineHeight: 1 }}>{part.glyph}</span></Written>
      </div>
      <div style={{ position: "absolute", left: 1690, top: 300, writingMode: "vertical-rl", fontFamily: BRUSH, fontSize: 56, color: INK, letterSpacing: 6,
        opacity: span(frame, B * 1.0, B * 1.6) }}>{chapterOf(part.number)}</div>
      <Seal text={part.glyph} size={96} p={outBack(span(frame, sealAt - 6, sealAt))} style={{ position: "absolute", left: 1680, top: 620, visibility: frame >= sealAt - 6 ? "visible" : "hidden" }} />
      {/* the title */}
      <div style={{ position: "absolute", left: 150, top: 330, width: 1050 }}>
        <div style={{ fontFamily: DISPLAY, fontSize: 32, letterSpacing: 16, color: VERMILION, fontWeight: 700, opacity: span(frame, B * 0.6, B * 1.0) }}>
          CHAPTER {romanOf(part.number)}
        </div>
        <div style={{ fontFamily: DISPLAY, fontWeight: 900, fontSize: part.title.length > 18 ? 86 : 100, lineHeight: 1.05, color: INK, marginTop: 14,
          opacity: title, transform: `translateX(${(1 - title) * 50}px)`, letterSpacing: `${0.01 + (1 - title) * 0.15}em` }}>
          {part.title}
        </div>
        <div style={{ position: "relative", height: 70, marginTop: 8 }}>
          <BrushStroke p={span(frame, B * 1.0, B * 1.7)} style={{ left: -20, top: 0, width: 760, height: 64 }} color={INK} />
        </div>
        <div style={{ fontFamily: SERIF, fontStyle: "italic", fontSize: 42, color: INK_SOFT, marginTop: 10, opacity: sub, transform: `translateY(${(1 - sub) * 16}px)` }}>
          {part.subtitle}
        </div>
      </div>
    </AbsoluteFill>
  );
};

// ------------------------------------------------------------------------------------------------------------- pictures

/** The picture on the screen, brushed onto the paper; the caption below it, the chapter on the right. */
const CARD = { left: 90, top: 56, width: 1480, height: 833 };
/** Frames of the next picture of a scene coming in. */
const CARD_MOVE = Math.round(BEAT * 1.2);
/** How the next picture of a scene of several comes in: the scenes take them in turn. */
type Swap = "ink" | "mist";
const SWAPS: Swap[] = ["ink", "mist"];

/** A picture of the game, its edges brushed into the paper, the camera closing in slowly on the window in it. */
const Picture: React.FC<{ file: string; zoom: number; style?: React.CSSProperties }> = ({ file, zoom, style }) => (
  <div style={{ position: "absolute", ...CARD, filter: "drop-shadow(0 16px 26px rgba(40,30,20,0.35))", ...style }}>
    <div style={{ position: "absolute", inset: 0, overflow: "hidden", ...maskOf("ink/edge.png") }}>
      <Img src={staticFile(`steam/${file}`)} style={{ width: "100%", height: "100%", objectFit: "cover", transform: `scale(${zoom})`, transformOrigin: "50% 46%" }} />
    </div>
  </div>
);

/** A scene: one picture, or the pictures of one feature (each SLIDE beats). */
const FeatureScene: React.FC<{ slides: Slide[]; part: Part; swap: Swap; inFrames: number; beats: number }> = ({ slides, part, swap, inFrames, beats }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const per = SLIDE * B;
  const k = Math.min(slides.length - 1, Math.floor(frame / per));
  const local = frame - k * per;
  const moving = k > 0 && local < CARD_MOVE;
  const q = moving ? local / CARD_MOVE : 1;
  const zoom = (i: number) => 1.07 + 0.08 * Math.min(1, Math.max(0, (frame - i * per) / (per + CARD_MOVE)));
  const shown = k > 0 && local < CARD_MOVE * 0.5 ? k - 1 : k;
  const capIn = k === 0 ? span(frame, inFrames * 0.6, inFrames * 0.6 + B) : Math.abs(1 - 2 * Math.min(1, local / CARD_MOVE));
  const text = slides[shown].caption ?? "";
  const size = Math.min(42, Math.floor(1420 / Math.max(1, text.length * 0.52)));
  const tf = transitionFrame(swap, q);
  return (
    <AbsoluteFill>
      <Paper />
      <Painting name={part.backdrop ?? PAINTINGS.recap} t={frame / (beats * B)} from={1.1} to={1.18} blur={3} opacity={0.42} dim={0.05} />
      <Mist frame={frame + part.number * 300} layer="b" speed={0.8} opacity={0.4} y={120} />
      {/* an ink wash beneath the picture */}
      <BrushStroke p={span(frame, 0, B)} style={{ left: 20, top: CARD.top + CARD.height - 120, width: 1600, height: 200, opacity: 0.16 }} />
      {moving && <Picture file={slides[k - 1].file} zoom={zoom(k - 1)} style={{ filter: `drop-shadow(0 16px 26px rgba(40,30,20,0.35)) brightness(${1 - 0.25 * q})` }} />}
      {moving ? (
        <>
          <AbsoluteFill style={maskOf(tf.mask)}><Picture file={slides[k].file} zoom={zoom(k)} /></AbsoluteFill>
          <Img src={staticFile(tf.rim)} style={{ position: "absolute", inset: 0, width: "100%", height: "100%", filter: swap === "mist" ? "invert(1) blur(4px)" : undefined }} />
        </>
      ) : <Picture file={slides[k].file} zoom={zoom(k)} />}
      {/* the chapter on the right: its character in an ensō, its number, the count */}
      <div style={{ position: "absolute", left: 1610, top: 70, width: 270, height: 270 }}>
        <Enso size={250} p={span(frame, inFrames * 0.3, inFrames * 0.3 + B)} style={{ left: 10, top: 0 }} />
        <div style={{ position: "absolute", left: 10, top: 0, width: 250, height: 250, display: "flex", justifyContent: "center", alignItems: "center",
          fontFamily: BRUSH, fontSize: 150, color: INK, lineHeight: 1 }}>{part.glyph}</div>
      </div>
      <div style={{ position: "absolute", left: 1712, top: 360, writingMode: "vertical-rl", fontFamily: BRUSH, fontSize: 50, color: INK, letterSpacing: 6 }}>{chapterOf(part.number)}</div>
      {slides.length > 1 && (
        <div style={{ position: "absolute", left: 1610, top: 610, width: 270, textAlign: "center", fontFamily: DISPLAY, fontSize: 34, letterSpacing: 4, color: INK_SOFT }}>
          {shown + 1} / {slides.length}
        </div>
      )}
      <Seal text="道" size={84} style={{ position: "absolute", left: 1703, top: 700 }} />
      {/* the caption */}
      <div style={{ position: "absolute", left: CARD.left + 20, width: CARD.width + 300, top: CARD.top + CARD.height + 22, opacity: k === 0 ? capIn : 1 }}>
        <div style={{ fontFamily: DISPLAY, fontSize: 21, letterSpacing: 7, color: VERMILION, fontWeight: 700 }}>{part.title.toUpperCase()}</div>
        <div style={{ fontFamily: SERIF, fontSize: size, fontWeight: 700, color: INK, whiteSpace: "nowrap", marginTop: 6,
          opacity: k === 0 ? 1 : capIn, transform: `translateY(${(1 - capIn) * 10}px)` }}>
          {text}
        </div>
      </div>
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------------------------------------------------------- outro

/** End card on the last chord: the moon over the sea, cranes, the end line, TAOIST in its stroke of ink, where to get it. */
const Outro: React.FC<{ beats: number }> = ({ beats }) => {
  const frame = useCurrentFrame();
  const B = BEAT;
  const a = outCubic(span(frame, B * 0.4, B * 1.6));
  const b = span(frame, B * 2.8, B * 3.8);
  const sealAt = B * 2.6;
  const fade = 1 - span(frame, beats * B - B * 1.4, beats * B);
  return (
    <AbsoluteFill style={{ transform: shake(frame, sealAt, 10) }}>
      <Paper />
      <AbsoluteFill style={{ opacity: fade }}>
        <Painting name={PAINTINGS.outro} t={frame / (beats * B)} from={1.08} to={1.24} dy={-40} />
        <Mist frame={frame} layer="b" speed={0.9} opacity={0.7} />
        <Cranes frame={frame} y={240} dir={-1} count={5} speed={2.2} opacity={0.75} seed={9} />
        <Motes frame={frame} count={40} seed={61} color="255,236,190" />
        <Wash x={960} y={540} w={1900} h={860} o={a} />
        <AbsoluteFill style={{ justifyContent: "center", alignItems: "center", textAlign: "center" }}>
          <div style={{ fontFamily: DISPLAY, fontSize: 46, fontWeight: 700, letterSpacing: 12, color: INK_SOFT, opacity: a, marginTop: -40 }}>{ENDLINE}</div>
          <div style={{ display: "flex", alignItems: "center", gap: 40, margin: "10px 0 0" }}>
            <TaoistInStroke stroke={span(frame, B * 0.8, B * 1.6)} letters={span(frame, B * 1.3, B * 2.4)} size={170} />
            <Seal text="道" size={130} p={outBack(span(frame, sealAt - 6, sealAt))} style={{ position: "relative", visibility: frame >= sealAt - 6 ? "visible" : "hidden" }} />
          </div>
          <div style={{ fontFamily: SERIF, fontSize: 52, color: INK, opacity: b, marginTop: 10 }}>Subscribe on the Steam Workshop</div>
          <div style={{ fontFamily: SERIF, fontStyle: "italic", fontSize: 32, marginTop: 12, opacity: b, color: VERMILION }}>Requires the ModLib framework mod</div>
        </AbsoluteFill>
        <div style={{ position: "absolute", bottom: 30, width: "100%", textAlign: "center", fontFamily: SERIF, fontSize: 24, color: INK_SOFT, opacity: b * 0.9 }}>
          {CREDIT}
        </div>
      </AbsoluteFill>
    </AbsoluteFill>
  );
};

// ---------------------------------------------------------------------------------------------------------- transitions

/**
 * The ways a scene comes in over the previous one, all of ink: "ink" (drops of ink spreading), "brush" (great strokes
 * of the brush painting across, the scene inside them), "mist" (clouds rolling over), "smoke" (the old scene blown
 * away as ink smoke), "sword" (a blade of light cuts the old scene in two, its halves sliding apart), "scroll" (the new
 * scene let down like a hanging scroll).
 */
type Kind = "ink" | "brush" | "mist" | "smoke" | "sword" | "scroll";
const MASKED: Kind[] = ["ink", "brush", "mist", "smoke"];
/** Frames of a transition. */
const TRANS = Math.round(BEAT * 1.6);
/** The cut of a sword transition. */
const SLASH = { x1: -100, y1: 860, x2: 2020, y2: 220 };
const slashY = (x: number) => SLASH.y1 + ((SLASH.y2 - SLASH.y1) * (x - SLASH.x1)) / (SLASH.x2 - SLASH.x1);

/** A scene coming in (its first TRANS frames). */
const Enter: React.FC<{ kind: Kind; children: React.ReactNode }> = ({ kind, children }) => {
  const frame = useCurrentFrame();
  const p = Math.min(1, frame / TRANS);
  if (p >= 1) return <AbsoluteFill>{children}</AbsoluteFill>;
  const e = inOutCubic(p);
  if (MASKED.includes(kind)) {
    const tf = transitionFrame(kind, p);
    return (
      <>
        <AbsoluteFill style={maskOf(tf.mask)}>
          <AbsoluteFill style={{ transform: `scale(${1.06 - 0.06 * e})` }}>{children}</AbsoluteFill>
        </AbsoluteFill>
        <Img src={staticFile(tf.rim)} style={{ position: "absolute", inset: 0, width: "100%", height: "100%", opacity: kind === "smoke" ? 0.55 : 1,
          filter: kind === "mist" ? "invert(1) blur(10px)" : kind === "smoke" ? "blur(3px)" : undefined }} />
      </>
    );
  }
  if (kind === "scroll") {
    const h = 1110 * e;
    const m = `linear-gradient(180deg, #000 ${h - 4}px, transparent ${h}px)`;
    return (
      <>
        <AbsoluteFill style={{ WebkitMaskImage: m, maskImage: m }}>{children}</AbsoluteFill>
        <div style={{ position: "absolute", left: 0, top: h - 8, width: 1920, height: 40, background: "linear-gradient(180deg, rgba(40,30,20,0.35), rgba(40,30,20,0))" }} />
        <Roller length={1980} style={{ left: -30, top: h - 22 }} />
      </>
    );
  }
  // sword: the new scene behind the halves of the old one, lit by the stroke
  return <AbsoluteFill style={{ transform: `scale(${1.08 - 0.08 * e})`, filter: `brightness(${1.25 - 0.25 * e})` }}>{children}</AbsoluteFill>;
};

/** A scene leaving while the next one comes in its way (frames start .. start + dur of the scene). */
const Exit: React.FC<{ kind: Kind; start: number; dur: number; children: React.ReactNode }> = ({ kind, start, dur, children }) => {
  const frame = useCurrentFrame();
  const q = Math.max(0, Math.min(1, (frame - start) / dur));
  if (q <= 0) return <AbsoluteFill>{children}</AbsoluteFill>;
  if (kind === "sword") {
    // in front of the new scene: the blade crosses, the halves slide apart and fade
    const s = inOutCubic(span(q, 0.28, 1));
    const fade = 1 - span(q, 0.55, 1);
    const top = `polygon(0 0, 1920px 0, 1920px ${slashY(1920)}px, 0 ${slashY(0)}px)`;
    const bottom = `polygon(0 ${slashY(0)}px, 1920px ${slashY(1920)}px, 1920px 1080px, 0 1080px)`;
    return (
      <AbsoluteFill style={{ zIndex: 5 }}>
        <AbsoluteFill style={{ clipPath: top, transform: `translate(${-380 * s}px, ${-560 * s}px) rotate(${-3 * s}deg)`, opacity: fade }}>{children}</AbsoluteFill>
        <AbsoluteFill style={{ clipPath: bottom, transform: `translate(${380 * s}px, ${560 * s}px) rotate(${3 * s}deg)`, opacity: fade }}>{children}</AbsoluteFill>
        <SwordLight p={span(q, 0, 0.55)} {...SLASH} width={14} />
        <AbsoluteFill style={{ backgroundColor: "#fffaf0", opacity: q > 0.25 ? 0.5 * Math.exp(-(q - 0.25) * 12) : 0 }} />
      </AbsoluteFill>
    );
  }
  const e = inOutCubic(q);
  return <AbsoluteFill style={{ transform: `scale(${1 + 0.05 * e})`, filter: `brightness(${1 - 0.15 * e})` }}>{children}</AbsoluteFill>;
};

// ---------------------------------------------------------------------------------------------------------------- video

/** Transitions of the chapter cards (the climax enters on the sword at chapter IV) and of the pictures, in turn. */
const CARD_KINDS: Kind[] = ["ink", "brush", "mist", "sword", "smoke", "brush"];
const SCENE_KINDS: Kind[] = ["smoke", "mist", "scroll", "ink", "brush"];

/** The video: the scenes on the beats of the song, a stroke of sword light on each big drum hit. */
export const Promo: React.FC<PromoProps> = ({ plan, music }) => {
  const { durationInFrames } = useVideoConfig();
  type Item = { beats: number; kind: Kind; node: (inFrames: number) => React.ReactNode };
  const items: Item[] = [];
  // the recap: the earlier videos, then the new era (cut in by the sword)
  if (plan.recap > 0) {
    MEMORIES.filter((m) => m.clips.length > 0).forEach((m, i) => {
      const beats = m.clips.length * CLIP;
      items.push({ beats, kind: i === 0 ? "brush" : "scroll", node: () => <MemoryScene memory={m} first={i === 0} beats={beats} /> });
    });
    const used = items.reduce((s, it) => s + it.beats, 0);
    items.push({ beats: plan.recap - used, kind: "sword", node: () => <EraTitle beats={plan.recap - used} /> });
  }
  let groups = 0, n = 0;
  plan.parts.forEach((part, pi) => {
    items.push({ beats: CHAPTER, kind: CARD_KINDS[pi % CARD_KINDS.length], node: () => <ChapterCard part={part} /> });
    part.scenes.forEach((slides) => {
      const swap = SWAPS[slides.length > 1 ? groups++ % SWAPS.length : 0];
      let kind = SCENE_KINDS[n++ % SCENE_KINDS.length];
      if (kind === items[items.length - 1].kind) kind = SCENE_KINDS[n++ % SCENE_KINDS.length];
      const beats = slides.length * SLIDE;
      items.push({ beats, kind, node: (inFrames) => <FeatureScene slides={slides} part={part} swap={swap} inFrames={inFrames} beats={beats} /> });
    });
  });
  const outroKind: Kind = "ink";
  const kindOf = (i: number): Kind => (i < items.length ? items[i].kind : outroKind);
  let at = plan.intro;
  const scenes = items.map((it, i) => {
    const from = frameOf(at);
    const own = frameOf(at + it.beats) - from;
    const seq = (
      <Sequence key={i} from={from} durationInFrames={own + TRANS}>
        <Exit kind={kindOf(i + 1)} start={own} dur={TRANS}>
          <Enter kind={kindOf(i)}>{it.node(TRANS)}</Enter>
        </Exit>
      </Sequence>
    );
    at += it.beats;
    return seq;
  });
  const outroFrom = frameOf(at);
  // a stroke of sword light across the sky on each big drum hit
  const strikes = ACCENTS.map((a, i) => (
    <Sequence key={`s${i}`} from={frameOf(a)} durationInFrames={Math.round(BEAT * 1.2)}>
      <Strike i={i} />
    </Sequence>
  ));
  return (
    <AbsoluteFill style={{ backgroundColor: "#ece4d2" }}>
      <InkDefs />
      <Audio src={staticFile(music)} volume={(f) => interpolate(f, [0, 4, durationInFrames - 10, durationInFrames], [0, 1, 1, 0], clamp)} />
      <Paper />
      <Sequence from={0} durationInFrames={frameOf(plan.intro) + TRANS}>
        <Exit kind={kindOf(0)} start={frameOf(plan.intro)} dur={TRANS}><Intro beats={plan.intro} /></Exit>
      </Sequence>
      {scenes}
      <Sequence from={outroFrom} durationInFrames={durationInFrames - outroFrom}>
        <Enter kind={outroKind}><Outro beats={plan.outro} /></Enter>
      </Sequence>
      <AbsoluteFill style={{ zIndex: 10, pointerEvents: "none" }}>{strikes}</AbsoluteFill>
    </AbsoluteFill>
  );
};

/** A blade of light across the top or the bottom of the screen, a faint flash. */
const Strike: React.FC<{ i: number }> = ({ i }) => {
  const frame = useCurrentFrame();
  const p = frame / (BEAT * 1.2);
  const up = i % 2 === 0;
  const y1 = up ? 60 + rand(i, 1) * 120 : 900 + rand(i, 2) * 120;
  const y2 = up ? 260 + rand(i, 3) * 120 : 760 + rand(i, 4) * 100;
  return (
    <AbsoluteFill>
      <SwordLight p={p} x1={i % 3 === 0 ? 2020 : -100} y1={y1} x2={i % 3 === 0 ? -100 : 2020} y2={y2} width={9} />
      <AbsoluteFill style={{ backgroundColor: "#fffaf0", opacity: 0.18 * Math.exp(-frame / 5) }} />
    </AbsoluteFill>
  );
};
