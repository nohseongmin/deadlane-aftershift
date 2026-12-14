# Relay Plate

Relay Plate is the original English bitmap typeface for DEADLANE Aftershift 0.7.1. The garage, menus, dashboard, timer and road signs use the same hand-drawn character patterns. The [print specimen](RelayPlate-Proof.pdf) and its [PNG preview](RelayPlate-Proof.png) show the complete alphabet, numerals, punctuation and dashboard.

## Character set

The atlas contains **116 characters**. It includes all 95 printable ASCII characters, from space through tilde, plus eight directional arrows, multiplication, a superscript two, a middle dot, a star, a square, short and long dashes, curved quotation marks, an ellipsis and a bullet.

Each capital occupies nine ink rows. The lowercase has a shorter x-height and separate ascenders and descenders. The zero has a diagonal slash, uppercase O has an open counter, the one has a flag and a foot, and uppercase I has full horizontal bars. All digits advance seven native pixels. Changing a digit in a timer, speed or counter preserves its total width.

## Game assets

The 256 × 128 atlas holds 16 columns of 16 × 16 cells. A one-pixel dark keyline keeps the glyphs legible over moving scenery. The advance widths account for the side bearings. PitLettering renders at integer positions and a 15-pixel line advance. The metrics file stores one little-endian UTF-16 code unit and one byte of advance for each cell in atlas order.

The title lettering uses a wider, stepped version of the capital outlines. The 94 × 54 speedometer has fixed 0, 60, 120, 180 and 240 km/h markings drawn as compact engraved numerals. The floating needle uses the same pivot and angular sweep as those marks. The live speed uses the main numerals at twice their native size.

## Rebuild and verify

Run `python SourceArt/PitType.py` from the Unity project root with Python 3.9 or later and Pillow installed. The script regenerates the type atlas, binary metrics, title, dial, needle frames and selector plate under `Assets/Resources/Art`. It checks every saved cell and advance against its source pattern, the full printable ASCII repertoire, representative ambiguous pairs, and constant widths for clocks and speed readouts.

To recreate both specimen files, install PyMuPDF and run `python SourceArt/PitType.py --proof`. The PDF uses vector pixel outlines for the specimen alphabet; the gauge at the bottom is taken from the game textures. Print on A4 paper at actual size to preserve the native-grid sample scale.

The optional sound archive uses [RelayPlate.woff](../Steam/LocalAudio/RelayPlate.woff). Install fontTools and run `python SourceArt/PitType.py --web-font` to regenerate it from the same masks. The export traces the outer boundaries of the painted pixels and checks all 29,696 pixel centres and all 116 advance widths after reopening the file. At 16 CSS pixels, each grid square occupies one CSS pixel.
