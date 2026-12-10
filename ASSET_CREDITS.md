# Asset credits

- **Noto Sans Arabic** by Google Noto Fonts contributors, SIL Open Font License 1.1. The bundled regular-weight instance and its license are in Resources. [Google Fonts source and license](https://github.com/google/fonts/tree/main/ofl/notosansarabic)
- **Adult characters** by the MakeHuman community, exported under CC0 with MPFB 2.0.18 and Blender. The FBX exports use the Game Engine rig and MakeHuman system assets. Clothing includes male_casualsuit04, male_worksuit01, male_casualsuit01, female_casualsuit01, male_casualsuit06 and shoes01. The skins, short hairstyles, bob and eyes are from the same system pack. [Export workflow](https://static.makehumancommunity.org/mpfb/docs/exporting/index.html) · [CC0 system assets](https://static.makehumancommunity.org/assets/assetpacks/makehuman_system_assets.html)
- **Room geometry, finishes, equipment meshes, injury and water effects, skeletal control rig animation, and audio** were authored for the project. The room material textures were generated with `Tools/build_room_materials.py`. Built-in Unity shaders and the included fluid shader are used.

**Game creator:** MOSTAFA AL-TILMISANI.

The continuous faucet, folding slip-warning pictogram, handsaw and credits wardrobe were modeled for this game. The original instrumental hub music and the synthesized door-hinge sound were created for this release and are dedicated to the public domain under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The objective-confirmation and caution tones are synthesized at runtime in `SoundBank.cs` and fall under the same CC0 dedication. The visual revision of December 2026 adds the CC0 Poly Haven furniture, props and surface textures listed below, and Unity's Post Processing package (com.unity.postprocessing, Unity Companion License) for tonemapping, bloom, ambient occlusion and anti-aliasing. The clinic sheet vinyl, acoustic ceiling tiles, painted blockwork, area rug and AED location sign are generated in code by `Assets/FirstResponse/Editor/Procedural.cs` and fall under the same CC0 dedication. The in-game Credits page (main menu) lists every Poly Haven model and texture that the scene builder places; the builder writes that list to `Assets/FirstResponse/Resources/AssetCredits.txt` on each generation, so it always matches the build.

## Sound recordings (Freesound, CC0 1.0)

Real recordings from [Freesound](https://freesound.org), each released by its author under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) (licence checked on each sound's page in December 2026). The HQ previews were trimmed, looped with an equal-power crossfade and levelled by `Tools/prepare_sounds.py`; the results are in `Assets/FirstResponse/Resources`. Credit is given as a courtesy.

| Game clip | Used for | Title | Author | Source |
| --- | --- | --- | --- | --- |
| TapWater | Kitchen tap (burn cooling) | Kitchen Faucet / Water Tap / Running Water Sound | olehenriksen | https://freesound.org/s/771248/ |
| PourWater | Jug rinse in the laundry | Pouring a glass of water | giddster | https://freesound.org/s/336526/ |
| RegularAirway | Normal breathing check | Breathing, calm, mouth exhale | giddster | https://freesound.org/s/336532/ |
| AgonalAirway | Agonal gasps in cardiac arrest | Gasping for breath sound effects (free to use) | DontCallMeTwinky | https://freesound.org/s/877938/ |
| Wheeze | Anaphylaxis wheeze | Heavy Breath Wheezing | Borgory | https://freesound.org/s/353663/ |
| Cough | Choking and anaphylaxis cough | Man Coughing | ckvoiceover | https://freesound.org/s/401334/ |
| MainsHum | Faulty washer hum | 60Hz electrical mains hum | chungus43A | https://freesound.org/s/733737/ |
| ElectricCrackle | Arcing at the damaged lead | ELECArc_Sparking Electricity Bed | harrisonlace | https://freesound.org/s/871766/ |

## Poly Haven (CC0 1.0)

Models and textures downloaded by `Tools/fetch_polyhaven.py` into `Assets/FirstResponse/Art/PolyHaven`. All Poly Haven assets are released under CC0 1.0 (public domain); credit is given as a courtesy.

| Asset | Type | Authors | Source |
| --- | --- | --- | --- |
| Vintage Electric Kettle | model | SV Garip | https://polyhaven.com/a/vintage_electric_kettle |
| Pot Enamel 01 | model | Kuutti Siitonen | https://polyhaven.com/a/pot_enamel_01 |
| Wooden Cutting Board | model | Kuutti Siitonen | https://polyhaven.com/a/wooden_cutting_board |
| Wooden Bowl 01 | model | Oliver Harries | https://polyhaven.com/a/wooden_bowl_01 |
| Lemon | model | Kuutti Siitonen | https://polyhaven.com/a/lemon |
| Food Apple 01 | model | Oliver Harries | https://polyhaven.com/a/food_apple_01 |
| Vintage Microwave | model | Adam Nekola | https://polyhaven.com/a/vintage_microwave |
| Jug 01 | model | Kuutti Siitonen | https://polyhaven.com/a/jug_01 |
| Multi Cleaner Bottle | model | James Ray Cock | https://polyhaven.com/a/multi_cleaner_bottle |
| Potted Plant 04 | model | James Ray Cock | https://polyhaven.com/a/potted_plant_04 |
| Wall Clock | model | PierreB3D | https://polyhaven.com/a/wall_clock |
| Korean Fire Extinguisher 01 | model | UM JOORIN | https://polyhaven.com/a/korean_fire_extinguisher_01 |
| Metal Tool Chest | model | Yann Kervran, John Hutcheson | https://polyhaven.com/a/metal_tool_chest |
| Metal Toolbox | model | Mateusz Sadek | https://polyhaven.com/a/metal_toolbox |
| Old Drill Press | model | Harsh Vardhan Singh | https://polyhaven.com/a/old_drill_press |
| Bench Vice 01 | model | Yann Kervran, Antanas Kep | https://polyhaven.com/a/bench_vice_01 |
| Steel Frame Shelves 02 | model | James Ray Cock | https://polyhaven.com/a/steel_frame_shelves_02 |
| Cardboard Box 01 | model | Rahul Chaudhary | https://polyhaven.com/a/cardboard_box_01 |
| Plastic Crate 02 | model | Fabi_G | https://polyhaven.com/a/plastic_crate_02 |
| Cross Pein Hammer | model | Tics | https://polyhaven.com/a/cross_pein_hammer |
| Pliers | model | PierreB3D | https://polyhaven.com/a/pliers |
| Adjustable Wrench | model | Mateusz Sadek | https://polyhaven.com/a/adjustable_wrench |
| Drill 01 | model | Fernando Quinn | https://polyhaven.com/a/Drill_01 |
| Measuring Tape 01 | model | Kuutti Siitonen | https://polyhaven.com/a/measuring_tape_01 |
| Hanging Industrial Lamp | model | Kuutti Siitonen | https://polyhaven.com/a/hanging_industrial_lamp |
| Spray Paint Bottles | model | James Ray Cock | https://polyhaven.com/a/spray_paint_bottles |
| Industrial Wall Lamp | model | Kuutti Siitonen | https://polyhaven.com/a/industrial_wall_lamp |
| Painted Wooden Chair 01 | model | Kuutti Siitonen | https://polyhaven.com/a/painted_wooden_chair_01 |
| Cash Register 01 | model | Joe Seabuhr | https://polyhaven.com/a/CashRegister_01 |
| Tea Set 01 | model | James Ray Cock, Rico Cilliers, Jurita Burger | https://polyhaven.com/a/tea_set_01 |
| Carved Wooden Plate | model | Jan Martens | https://polyhaven.com/a/carved_wooden_plate |
| Croissant | model | Greg Zaal, Dario Barresi | https://polyhaven.com/a/croissant |
| Hamburger Buns | model | Alexander Shulha | https://polyhaven.com/a/hamburger_buns |
| Potted Plant 02 | model | Rico Cilliers | https://polyhaven.com/a/potted_plant_02 |
| Modern Ceiling Lamp 01 | model | James Ray Cock | https://polyhaven.com/a/modern_ceiling_lamp_01 |
| Bar Chair Round 01 | model | Dairon Sanchez | https://polyhaven.com/a/bar_chair_round_01 |
| Hanging Picture Frame 02 | model | James Ray Cock | https://polyhaven.com/a/hanging_picture_frame_02 |
| Sofa 02 | model | Kirill Sannikov | https://polyhaven.com/a/sofa_02 |
| Modern Arm Chair 01 | model | Vibrant Nordic | https://polyhaven.com/a/modern_arm_chair_01 |
| Modern Coffee Table 01 | model | Amin | https://polyhaven.com/a/modern_coffee_table_01 |
| Potted Plant 01 | model | Rico Cilliers | https://polyhaven.com/a/potted_plant_01 |
| Throw Pillows 01 | model | Serhii Khromov | https://polyhaven.com/a/throw_pillows_01 |
| Wooden Display Shelves 01 | model | James Ray Cock | https://polyhaven.com/a/wooden_display_shelves_01 |
| Fancy Picture Frame 01 | model | Rob Tuytel, Rico Cilliers | https://polyhaven.com/a/fancy_picture_frame_01 |
| Ceiling Fan | model | Ulan Cabanilla | https://polyhaven.com/a/ceiling_fan |
| Side Table Tall 01 | model | James Ray Cock | https://polyhaven.com/a/side_table_tall_01 |
| Book Encyclopedia Set 01 | model | John Malcolm | https://polyhaven.com/a/book_encyclopedia_set_01 |
| Ceramic Vase 01 | model | James Ray Cock | https://polyhaven.com/a/ceramic_vase_01 |
| Painted Wooden Bench | model | Kirill Sannikov | https://polyhaven.com/a/painted_wooden_bench |
| Medical Box | model | Ulan Cabanilla | https://polyhaven.com/a/medical_box |
| Classic Laptop | model | Arrangemonk | https://polyhaven.com/a/classic_laptop |
| Wheelchair 01 | model | Garreth Dean | https://polyhaven.com/a/wheelchair_01 |
| Fire Alarm | model | Slinc | https://polyhaven.com/a/fire_alarm |
| Binder Notebook | model | DaDrood | https://polyhaven.com/a/binder_notebook |
| Marble 01 | texture | Rob Tuytel | https://polyhaven.com/a/marble_01 |
| Long White Tiles | texture | Jenelle van Heerden, Sergej Majboroda | https://polyhaven.com/a/long_white_tiles |
| Granite Tile | texture | Charlotte Baglioni | https://polyhaven.com/a/granite_tile |
| Painted Concrete 02 | texture | Rob Tuytel | https://polyhaven.com/a/painted_concrete_02 |
| Herringbone Parquet | texture | Jenelle van Heerden, Sergej Majboroda | https://polyhaven.com/a/herringbone_parquet |
| Painted Brick | texture | Amal Kumar | https://polyhaven.com/a/painted_brick |
| Laminate Floor 02 | texture | Dario Barresi, Charlotte Baglioni | https://polyhaven.com/a/laminate_floor_02 |
| Rubber Tiles | texture | Amal Kumar | https://polyhaven.com/a/rubber_tiles |
| Plastered Wall | texture | Amal Kumar | https://polyhaven.com/a/plastered_wall |
| Painted Plaster Wall | texture | Amal Kumar | https://polyhaven.com/a/painted_plaster_wall |
| Oak Veneer 01 | texture | Jenelle van Heerden | https://polyhaven.com/a/oak_veneer_01 |
