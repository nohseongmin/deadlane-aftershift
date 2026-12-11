#ifndef DEADLANE_RETRO_RASTER
#define DEADLANE_RETRO_RASTER
// Snap to half a native pixel. The single-sample framebuffer rasterizes the hard silhouette.
float4 RetroSnap(float4 clip) {
    float2 screen = _ScreenParams.xy;
    if (clip.w > .05) {
        float2 grid = screen;
        clip.xy = round(clip.xy / clip.w * grid) / grid * clip.w;
    }
    return clip;
}
#endif
