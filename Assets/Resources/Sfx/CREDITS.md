# DEADLANE AFTERSHIFT music and sound

Five original pieces were composed and arranged in stereo for the game. Each uses synthesized FM keys, metal strings, reeds, pads, bass and drums sequenced in a tracker-style arrangement. Each piece has an introduction, theme, bridge and final reprise.

| Piece | Scene | Tempo | Arrangement |
| --- | --- | --- | --- |
| Garage Afterglow | Boot and garage | 94 BPM | FM keys and soft bass, 24 bars |
| Dry Signal | Desert | 112 BPM | Plucked metal strings and syncopated bass, 32 bars |
| Ring Road | City | 129 BPM | FM lead and offbeat keys, 32 bars |
| Boundary Run | Pursuit | 151 BPM | Distorted fifths and breakbeats, 32 bars |
| Dawn Breaker | The Crusher arrives | 140 BPM | Chromatic reed lead and low stabs, 32 bars |

The same synthesis project produced 12 engine RPM bands, gear changes, tire noise, impacts, autocannon shots, boost, startup and menu sounds. The music was rendered in 32 kHz stereo and the effects as 32 kHz mono PCM masters. [Composition and synthesis source](../../../SourceArt/AudioScore.py)

## Effects playback

The bank builder band-limits the 43 original mono effects at 11,025, 14,700 or 22,050 Hz, then packs them into SPU ADPCM. Each 16-byte block holds predictor and shift settings, loop flags and 28 four-bit samples. The builder also shapes exhaust pulses, tire friction, impact bass and menu transients. [Bank builder](../../../SourceArt/SpuBank.py)

On load, the game reconstructs samples from signed residuals and the previous two samples. Its 24-voice effects bus uses 12 fractional pitch bits and four-tap interpolation. The vehicle's lateral speed controls tire panning. Selected effects feed a short stereo reverb. The Gaussian kernel, attack and release, and reverb approximate the hardware. [PSX-SPX hardware reference](https://psx-spx.consoledev.net/soundprocessingunitspu/) · [DuckStation SPU implementation](https://github.com/stenzek/duckstation/blob/master/src/core/spu.cpp)

The 1996 PlayStation edition of *Twisted Metal 2* was the audio design reference. Sony's manual documents separate music and effects levels as well as the game's weapons and vehicles. DEADLANE mixes its original engine, weapon and menu sounds separately from the score. The original game's sample rates, voice assignments and reverb settings could not be verified. [Original manual](https://www.gamesdatabase.org/Media/SYSTEM/Sony_Playstation/Manual/formated/Twisted_Metal_2_-_1996_-_Sony_Computer_Entertainment.pdf#page=5) · [PlayStation product page](https://store.playstation.com/en-tw/product/UP9000-PPSA16429_00-SCUS943060000000/)