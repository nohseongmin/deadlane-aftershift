# Port storefronts and Badlands trail signs

The garage, diner, post office and electrical repair shop use facades cut from [PortFrontages.png](PortFrontages.png), an original ImageGen painting for the Port. Each 160×128 UV texture includes signage, upper and lower windows, painted framing and a doorway. The diner and repair shop have projecting awnings. In version 0.7.1, the MOTOR, DINER, MAIL, JUNK and VOLT signs are lettered with the same Relay Plate pixel alphabet as the HUD. The DRY DOCK and ORE / 07 boards also use Relay Plate.

[BasinSurfaces.png](BasinSurfaces.png) is the original ImageGen sheet for cactus skin, sandstone strata, prickly pears and timber. [BasinSculpt.py](BasinSculpt.py) uses hand-placed cross sections and branch coordinates to generate editable OBJ models for three cacti, two rocks, a port signal and a barrier. [RoadsidePaint.py](RoadsidePaint.py) divides the two source sheets and paints the wooden launch ramps, red trail markers, fabric awnings and signal surfaces.

The scrap exchange uses a separate 128×128 enamel atlas. Its monitor, sheet-metal sides, rear vent and double-sided nut sign each occupy a different UV region. To regenerate the models, run `python SourceArt/BasinSculpt.py` from the project root. To rebuild the textures, install Pillow and run `python SourceArt/RoadsidePaint.py`. The game runs independently of Python.
