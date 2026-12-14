# Painted surfaces for vehicles and infected

[ActorLiveryMaster.png](ActorLiveryMaster.png) is the original ImageGen painting for DEADLANE. The brief called for a flat 4×4 sheet that could wrap directly onto bodywork and clothing. Each tile was downsampled separately, then adjusted for value and saturation so glass, enamel panels, worn rubber, cloth and skin would read at a distance. The [in-game atlas](../Assets/Resources/ActorLivery.png) uses 64×64-pixel tiles with up to 44 colors per tile.

| Row | Tiles from left to right |
| --- | --- |
| 1 | Sedan taillights and license plate, rear glass with defroster lines, scratched rally door, headlight and radiator |
| 2 | Orange racing stripes, van cargo panel and warning stripe, teal motorbike fairing, rider's jacket |
| 3 | Mechanic's coveralls, walker face, runner's vest and harness, runner face with goggles |
| 4 | Brute's purple armor plate, Crusher's orange warning panel, tire tread, engine vents and housing |

Dedicated polygons form the wheel arches, spoilers, intakes and raised van roof, along with the infected characters' cheeks, shoulders and aprons. The model builders assign a tile and UV region to each face. A chest painting follows three bands of torso geometry and two faces across the sternum. Each portrait wraps across four faces from cheek to cheek.

The first driving review led to wider lenses on both sedan taillights. The rear glass was repainted in 20 colors with a dark sill, reflected skyline, diagonal highlight and two defroster lines. The two side windows use the left and right halves of the same painting.

The final infected portraits use [four hand-drawn 24×24-pixel faces](InfectedPortraits.png). Blocks of light and shadow define the walker's clouded eye, the runner's cracked goggles and scarf, the brute's broken left brow and the Crusher's amber eyes and steel jaw. The lower part of the runtime atlas holds these four faces plus cloth, skin and boot tiles for the limbs.
