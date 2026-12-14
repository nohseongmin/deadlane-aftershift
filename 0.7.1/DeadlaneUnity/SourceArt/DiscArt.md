# DEADLANE AFTERSHIFT 0.5.0

## Display and models

In version 0.5.0, the game world used 240 virtual scanlines, with the horizontal resolution derived from the aspect ratio. The renderer applied ordered dithering, five bits per color channel, limited vertex snapping and texture-coordinate distortion. The Korean interface text was drawn separately at window resolution. Each of the three vehicle meshes had wheel pivots aligned to its axles, and each of the four infected meshes had articulated limbs. [Vehicle geometry](../Assets/Scripts/VehicleSculpt.cs) · [Infected geometry](../Assets/Scripts/InfectedSculpt.cs) · [World renderer](../Assets/Scripts/DiscDisplay.cs)

The team modeled the exchange, repair kits, road barriers, streetlights and desert props. Each face received a color from a small material palette. Grouping faces by color made the vehicle's type and heading recognizable at a glance. [Editable prop OBJ files](../Assets/Resources/DiscModels)

## Environment paintings

Two originals made with OpenAI's built-in ImageGen supplied the terrain and building materials and panoramic skies. Both were generated from text prompts without reference-game images or logos.

- [Badlands and industrial surfaces](DiscSurfaces.png). The brief specified a 3×2 orthographic sheet. The top row contained ocher sand, banded sandstone and a packed dirt trail. The lower row contained steel shutters with lit windows, a red-brick plant and a tar roof. The requested look was a muted 1990s console rally palette, with large light and dark shapes legible at 64 pixels and no margins or lettering. Each tile was resampled to 64×64.
- [Sky panoramas](DiscSkies.png). The upper panorama depicted a southwestern wasteland with distant mesas under an indigo-to-apricot sunset. The lower panorama depicted a violet industrial port with faint smokestacks and cranes. The cylindrical panoramas matched at the horizon on both ends, with silhouettes confined to the lowest fifth of the image and no close objects or text. Each stage sky was saved at 512×144.

The title and store assets shared an original rally wordmark. The garage showed the in-game vehicle model through the world camera. [Store graphics](../Steam/StoreArt/README.md)

## Music and sound

Five original tracks covered the garage, desert, city, chase and boss. The team composed the score and synthesized ignition, shift, nitro, tire, weapon and menu sounds. [Score and synthesis source](AudioScore.py) · [Audio credits](../Assets/Resources/Sfx/CREDITS.md)

