#ifndef DEADLANE_RETRO_RASTER
#define DEADLANE_RETRO_RASTER
// A quarter-pixel grid keeps the near road steady and lets distant silhouettes step.
float4 RetroSnap(float4 clip) {
    float2 screen = float2(240.0 * _ScreenParams.x / _ScreenParams.y, 240.0);
    if (clip.w > .05) {
        float2 grid = screen * 2.0;
        clip.xy = round(clip.xy / clip.w * grid) / grid * clip.w;
    }
    return clip;
}
#endif
