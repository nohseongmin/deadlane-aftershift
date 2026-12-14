# Relay Plate and Relay Plate Display

The two original English bitmap faces share punctuation and the same 116-character repertoire. Relay Plate is the small cut for instructions, inventory and signs. Relay Plate Display carries the speed, clock and headings in DEADLANE Aftershift 0.7.2. The printable [A4 specimen](RelayPlate-Proof.pdf) and its [PNG preview](RelayPlate-Proof.png) show both cuts.

## The drawings

Relay Plate has nine-row capitals, low lowercase bowls, separate ascenders and descenders, and seven-pixel tabular figures. A cool reflection on the bottom of selected upright strokes gives the small lettering relief. Its one-pixel keyline separates pale strokes from the road. The simple, flat sign treatment is available from the original `word(text, ink, keyline=False)` interface.

Relay Plate Display leans four pixels across the height of a capital. The 18-row figures have broad faces, punched counters, a white upper catchlight and a blue-steel lower bevel above two pixels of dark extrusion. Each figure was drawn on a separate nine-column grid. The zero has one long opening, the eight has two, and the one carries a wide foot and a rising flag. All ten figures have a sixteen-pixel advance. The capitals, lowercase and symbols use broader cuts of the small face with their own stroke expansion, slope and bearings.

## Runtime assets

| Cut | Unity texture | Atlas | Cell | Digit advance |
| --- | --- | --- | --- | --- |
| Relay Plate | ironType.png | 256 × 128 | 16 × 16 | 7 px |
| Relay Plate Display | ironDisplay.png | 512 × 256 | 32 × 32 | 16 px |

Each atlas is row-major with sixteen columns. The companion files `ironMetrics.bytes` and `ironDisplayMetrics.bytes` contain one little-endian UTF-16 code unit and one byte of advance per cell, in ascending code-point order. Both include every printable ASCII character plus eight arrows, multiplication, superscript two, middle dot, star, square, two dashes, typographic quotations, ellipsis and bullet. A display figure occupies rows 2 through 19. The rim and extrusion extend from rows 1 through 22. Neutral white tint preserves the authored metal colours.

The title lockup combines the display cut with a small AFTERSHIFT line. The 106 × 57 dashboard has engraved 0, 60, 120, 180 and 240 km/h marks. Its needle rotates about (54, 32), measured from the top left. The lower bezel houses the live gear, tabular speed and unit.

## Regeneration

Run `python SourceArt/PitType.py` from the Unity project root with Python 3.9 or later and Pillow. The generator checks glyph coverage, both atlases and their advances, ambiguous character pairs, and timer and speed widths.

Add `--proof` with PyMuPDF installed to write the A4 PDF and its PNG preview. Add `--web-font` with fontTools installed to generate [Relay Plate](../Steam/LocalAudio/RelayPlate.woff) and [Relay Plate Display](../Steam/LocalAudio/RelayPlateDisplay.woff). The WOFFs reproduce the solid glyph silhouettes and spacing. The game atlases add the painted bevel and extrusion. After export, the generator reopens both fonts and checks every glyph advance and pixel centre against its source mask.
