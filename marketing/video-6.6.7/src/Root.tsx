import { Composition } from "remotion";
import { Promo, PromoProps } from "./Promo";
import { FPS, beatsOf, frameOf, plans } from "./data";

export const Root: React.FC = () => (
  <>
    {/* the 6.6.7 video: the recap of the earlier videos, then the features new since 6.0 (Steam Workshop / Ko-fi / YouTube) */}
    <Composition
      id="TaoistPromo"
      component={Promo}
      durationInFrames={frameOf(beatsOf(plans.long))}
      fps={FPS}
      width={1920}
      height={1080}
      defaultProps={{ plan: plans.long, music: "music-long.wav" } satisfies PromoProps}
    />
  </>
);
