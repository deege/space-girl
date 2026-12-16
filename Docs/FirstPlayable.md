# Five-stage campaign playtest

Open `Assets/_Game/Boot/Boot.unity` in Unity 6000.7.0f1 and press Play. For the macOS development player, use **Space Girl → Build macOS Playtest**. It writes `Builds/TwoStageCampaign/Space Girl.app` and reports build size in the Console.

For a language check, launch the player with `-sg-language zh-Hant` or another [supported locale](Localization.md). Missing translations display English. Use `-sg-language en` to match the labels in this guide.

## Play

The concert poster and working title are separate. To replace or hide the title, assign or clear **Wordmark** on the Garden Menu component of `Assets/_Game/UI/GardenCanvas.prefab`. The editable lettering and focus marker are in `ArtSource/UI/`.

Choose **Play** with Enter or the controller's south button (Xbox A). By default, move with WASD, arrows, D-pad or the left stick. Hold Z, Space or the south button for forward fire. Hold X or the west button for Ground Bomb. Press C or the north button to spend a stored Prism charge. Esc or Start opens Pause. Retry Level restarts the current stage with the score and equipment you had on entry. Main Menu → Play starts with three hearts, zero score and Power 1.

Open **Settings** from the main menu or Pause. Choose **Keyboard** or **Controller**, select an action (or **Movement**), then press the new control. A duplicate offers **Swap** or **Cancel**. Changes save immediately and apply across launches. **Restore defaults** resets the selected device. Menu navigation always uses its original controls.

Under **Settings → Audio**, use up/down to choose Master, Music, or Sound effects and left/right to adjust by 5%. Changes take effect immediately. Easy Save keeps the three percentages in `Audio.es3` across launches.

Under **Settings → Display**, use left/right to scale the flight HUD from 80% to 115% in 5% steps. Use up/down and the confirm button to switch **Reduce flashes** and **Screen shake** independently. Reduced flashes holds the dance floor and record lights steady, keeps the pilot visible after damage and dims impacts, Sunburst, and the Warden’s rail shot. Screen shake starts on and can be turned off for both hits and the final explosion. Reduce flashes starts off and the HUD starts at 100%. Changes save immediately in `Display.es3`.

**Play** opens the record collection. Move left or right to choose a heroine. Move up or down or tap the difficulty label to choose Easy, Normal or Hard. Normal is the default. Confirm to start Midnight Garden. Retry, Next Level and Continue keep both choices. Destroy the first Petal Punk and collect its green Prism to upgrade the selected heroine’s primary fire. The five authored sections teach open fire, a lone floating island, canopy routing, combined threats, then Solar Bloom. Solid islands have a bright rim, damage the torso once per continuous overlap, and stop friendly shots and hostile seeds. Dim planters and the scrolling hill strips are decorative. Bomb the rooted Snaptraps or fly through the gap in their rings. Each heroine can defeat Solar Bloom with starting gear. Top-row **0** saves one PNG per press under the player's persistent data directory in `Screenshots/`.

Browse the records with Left and Right, confirm with Enter or the south button, or go back with Esc or the east button. Retry keeps the selected heroine. Return to the Main Menu to switch.

| Record | Flight | Fire at Power 1 → 2 → 3 | Ground Bomb |
| --- | --- | --- | --- |
| Glam Rock | Balanced | One bolt → two parallel bolts → center and angled pair | Explosive fireball |
| Disco Queen | Slower | Three-way fan → five-way fan → seven-way fan | Bouncing disc |
| Space Racer | Faster | Three-shot burst → four-shot burst → twin four-shot bursts | Vertical energy drop |

Each volley counts as one Fire attempt. A fan or burst can change a given Prism only once, even if the shots land several ticks apart. Press C or gamepad north to spend one charge.

| Prism | Glam Rock | Disco Queen | Space Racer |
| --- | --- | --- | --- |
| Amber | Sunburst clears a 220 / 360 / 500 px radius | Mirrors gives the pilot 3 / 5 / 7 orbiting shields | Slipstream stacks 1 / 2 / 3 shield panels |
| Cyan | Groundwave sends 1 / 2 / 3 sweeps | Bass Drop hits up to 4 / 6 / 8 roots for 68 / 102 / 136 damage | Pile Driver strikes each of 1 / 2 / 3 roots four times |
| Violet | Star Lance fires one lance, three parallel lances, then a 1.5-second piercing rainbow beam | Chain Flash hits up to 5 / 7 / 9 flyers for 75 / 100 / 125 damage | Laser Line tracks the hand for one second with 1 / 2 / 3 beams |
| Obsidian | Spectrum Break awards 10 / 20 / 30 points per cleared shot | Star Party creates 50 / 100 / 150 point stars with increasing pull | Time Warp slows new shots to 35% / 20% / 5% speed for 2.5 seconds |

The editable flight sheets in `ArtSource/MidnightGarden/ShortGarden/` have six 384 × 224 cells per row. Cruise, climb, dive, accelerate, brake and hit share a chest pivot at (236, 112). Composite the seventh row behind the body, using its first frame for the resting arm. Export with `swift ArtSource/MidnightGarden/export_svg.swift source.svg output.png`. The three album covers share a separate raster texture, `Sleeves.png`.

Shoot a floating Prism with forward fire to cycle green → amber → cyan → violet → green, then fly into it. The first green tutorial drop and rare obsidian drops are fixed. Green upgrades regular fire independently. Collecting a different special replaces the current one at Level 1. Matching pickups raise it to Level 2 and then Level 3. The HUD shows the level of the **next** release, which also equals the remaining charge count. Each release spends one level. Level 1 empties the slot. The table shows levels in ascending order. All three obsidian specials clear visible enemy shots.

Midnight Garden has two optional kitten rescues. Collect the face icon to gain a bubble-helmeted companion. The first kitten is an orange tabby, the second is white and the third is black. Each kitten orbits the pilot every three seconds and emits a small bolt from its visible position while Fire is held. Kitten shots cannot cycle a Prism. Current configurable defaults in `MidnightGardenFull.json` are a three-kitten cap, one lost per damaging hit, and one support volley every 36 ticks. These are prototype choices, not settled loss or balance rules.

## Weapon test scene

Open `Assets/_Game/Development/WeaponTest.unity` and press Play. Use the Game view buttons to change Power 1–3, set 0–3 kittens, and arm any special at Level 3. Click the same Prism again to refill it. Fire, Ground Bomb, movement, and Prism Release use the usual keyboard and gamepad defaults.

**Hostile volley** places near and far projectiles for Sunburst and Spectrum Break. The air and ground targets let you see projectile hits and bomb splashes. **Freeze** or **Esc** holds the current frame. **Reset range** restores the targets, hearts, and selected loadout. The readout shows her live movement or damage state, Power, remaining charges, kittens, active projectiles, and last weapon fired. Kittens keep their own support bolts at every Power tier. The scene uses no saved profile and is outside the Campaign build.

### Combat effects

Boot and Weapon Test share the same projectile and hit rendering. The three record sleeves correspond to lightning bolts, spinning mirror diamonds and chrome darts with rainbow exhaust. Kittens fire small four-pointed gold stars. Round seeds, diamonds, comets and ripples remain dangerous even when an explosion overlaps them. Debris, muzzle flashes and fading trails are harmless.

A surviving regular enemy recoils and flashes red for 0.15 seconds. A hit sends two sparks out from the impact, pitches the heroine back around her chest star and flashes both body and firing arm red for 0.25 seconds before the protection blink. The playfield shakes briefly on a hit and more strongly on defeat. Reduced Flashes keeps the reactions, suppresses the red pulses and dims the bursts. Screen Shake is independent.

A defeat opens with a starburst and a scalloped ring. Petals, vinyl wedges, tape curls, shards or stars fly outward and tumble away. Boss defeats add three staggered bursts. All movement follows the gameplay clock, including pause and retry.

The flight sheet in `ArtSource/MidnightGarden/SpaceKittens.svg` has three rows of 128 × 96 cells. Each row contains eight paddling poses and a blink. Export with `swift ArtSource/MidnightGarden/export_svg.swift ArtSource/MidnightGarden/SpaceKittens.svg Assets/_Game/Levels/MidnightGarden/Art/SpaceKittens.png`.

The editable attack and impact sheets are `ArtSource/MidnightGarden/ShortGarden/Attacks.svg` (twelve 64 px cells) and `ArtSource/MidnightGarden/CombatFX.svg` (seven rows of six 192 px cells followed by two rows of twelve 96 px Groundwave frames). Groundwave rolls through the 24 frames once every 0.4 seconds, starting independently at each launch. Keep the cell order in sync with `FlightCels` and `GardenField.Effects.cs`. Re-export both from the repository root with `swift ArtSource/MidnightGarden/export_svg.swift ArtSource/MidnightGarden/ShortGarden/Attacks.svg Assets/_Game/Levels/MidnightGarden/ShortGarden/Attacks.png ArtSource/MidnightGarden/CombatFX.svg Assets/_Game/Combat/Art/CombatFX.png`.

## Enemy formations

Each campaign timeline has a `patrols` track alongside its hand-placed enemies. A patrol's `tick` starts the formation, `lanes` lists entry heights measured in pixels from the top of the playfield, and `spacing` sets the delay between members in 60 Hz ticks. The list order determines who enters first. Ordinary patrol members take one direct Power 1 bolt. The signed `risePixels` offset brings some formations in from above or below. They settle into their lanes over `riseTicks` while moving left. Campaign and Practice share these formations.

Sun Skates sweep across the Garden in fast gold chevrons. Bell Blooms drift in slower, bobbing trios. Both formations deal contact damage and can be shot down before they cross your lane. Neither fires projectiles.

Garden enemies animate from their own age in simulation ticks. Wings, petals and record grooves move independently of the collision bodies. The rooted plants keep their leaves fixed across the resting and attack loops. After editing the enemy SVGs, run `python3 ArtSource/MidnightGarden/enemy_poses.py` on macOS to regenerate the twelve poses per row in `EnemyPoses.png`.

The first Flare Pod opens and launches three gold-and-pink seeds about seven seconds into the Garden. Watch for them arcing back down. Pods return in the canopy and fissure. The single Ribbon Worm enters about twelve seconds in. Its head and nine trailing segments share 96 health. Eight standard starter bolts anywhere along the body earn one defeat and 500 points.

In Midnight Garden, four patrols fire diamond pairs that bounce once off the upper or lower edge. Lantern Midges open with a fan of five round seeds. After 22 ticks, three orange comets accelerate through the gaps. Destroy the midge before the second beat to stop the comets.

Vinyl Flies bank across the Garden in staggered pairs. They aim two ripples at your position as they dive. The ripples weave across that line, so move off it before the gap closes. Tape Wasps take two starter bolts and fire an aimed shot followed by an echo on the same bearing 24 ticks later. Move off that line and wait for the second shot before returning.

Ground and island plants show their seed before firing, then recoil as the petals open. Snaptraps scatter spinning burrs. Ribbon-topped Echo Buds launch two rings with a second windup between them. Thorn Crowns aim a fan of three barbed seeds. The center thorn starts slow and accelerates past the others. Move between the seeds or bomb the plant before it opens. The first and last island guards drop cycling Prisms that start on cyan and amber. The island stays solid after its guard falls. Look below the ledge for the cream kitten and above the last guard for the mint kitten.

| Stage | Patrol | Featured attack | Boss arrives | Enemies/min | Shooters/min |
| --- | --- | --- | ---: | ---: | ---: |
| Midnight Garden | Lantern Midge, Sun Skate, Bell Bloom, Vinyl Fly, Tape Wasp, Ribbon Worm | Ricochets, pollen comets, weaving pairs, arcs and echoes | 3:50 | 79.0 | 53.0 |
| Chrome Canyon | Reel Runner, Scrap Claw, Jack Boot, Chain Worm | Bass Cabs fire accelerating pairs around your position | 3:44 | 97.2 | 62.4 |
| The Sky Is an Ocean | Fish schools, crustaceans, sharks, eels and sea cucumbers | Electric Eels and Velvet Jellies aim weaving pairs across your flight path | 3:52 | 172.0 | 94.7 |
| The Electric City | Arc Cicada | Neon Bats bank shots off the top and bottom once | 3:59 | 96.9 | 96.9 |
| Inside the Prism | Splinter Wasp | Mirror Spiders spin six shots outward, then release them in straight lines | 4:08 | 125.4 | 125.4 |

During longer gaps between dodges, watch for a lone attacker arriving high or low. It aims at your position one second after entry on Normal and repeats the shot along the same line 0.4 seconds later. Shift lanes and let both shots pass before returning.

Both rates count scheduled arrivals before the boss. Shooters exclude contact-only formations, rotors and gates. After the opening lessons in levels 3–5, watch for a second pair entering across the screen from the first formation. Ocean alternates weaving shots and fans, City adds delayed echoes, and Prism mixes fans with accelerating comets.

The four later stages use editable camera paths. Canyon descends once. The last three stages also climb and double back. Watch for bright platform rims sweeping into the playfield. The record, light beams, and dance floor are decorative. After half health the Tidekeeper, Grid Conductor, and Hollow Sun mix their stage’s featured attack into every other volley.

Before Solar Bloom, 203 shooters and 100 contact-only enemies enter Midnight Garden. On the recorded Garden route, enemies are visible 99% of the time. The longest empty stretch lasts 1.2 seconds.

Echo Buds and a Thorn Crown guard the three records above the islands. Clear the guard early or let its volley pass before approaching. For the two records below the islands, watch for Petal Punks firing along the lower rim. A second attacker aims across the exit. The cream kitten has an escort behind it, while the mint kitten follows a Petal Punk.

Solar Bloom alternates scalloped walls with paired rosettes. Follow the mint arrows through each wall, then return to the center between the rosettes. At half health the crown reverses, the gaps narrow and the rosettes grow five lobes.

## Grazing and Perfect Albums

Fly within 16 pixels of the damage boundary and get clear for a gold sparkle and chime. A hostile shot pays 50 points, a rotor pays 250 and a live gate or rail laser pays 500. Warnings, hits and invulnerability do not pay. Each shot or machine pays once, and each new rail volley has a fresh opportunity.

Each campaign stage has five spinning gold records worth 500 points apiece. Fly the torso marker within 21 pixels to collect one. All five in a single attempt earn an extra **10,000 points** for a Perfect Album. Retry resets the set. Practice uses the same placements and keeps its results separate. In Chrome Canyon, watch the first low rotor, the descending crossbeam, the freight loft, the gate in Hot Wax Bend and the low rim at Gold Rush Express. Destroying the generator leaves its record in flight.

### Groove and one-credit clears

Each defeat, safe graze and record pickup adds one step to Groove. The next award pays double after 12 steps, triple after 32 and five times the usual points after 64. The Perfect Album bonus stays at 10,000. Damage breaks Groove even when a reserve heart replaces the lost heart. Boss grazes pay during the first 30 seconds of each fight.

Earn a heart at 100,000, 250,000, 450,000, 700,000 and 1,000,000 points. Each later gap grows by another 50,000. At full health, Easy banks every extra heart, Normal banks one and Hard banks none. The heart counter shows the reserve when one is available. [Sound effects](SoundEffects.md) lists the individual cues.

For a ranked one-credit clear, finish all five stages without retrying. You may spend earned hearts and quit between stages. Once you start a saved stage, loading that entrance again counts as a retry.

## From Garden to Chrome Canyon

Between campaign levels, the results screen compares **This level** with **Campaign total** for score, flight time, enemies defeated, hits taken and rescues. The loadout is shown separately. **Next Level** has initial focus. Press Enter or the controller’s south button to enter **Level 2 · Chrome Canyon**. Score, remaining hearts, Power, stored Prism charges and surviving kittens carry over.

Results show Fire and Ground Bomb accuracy as successful discharges over total discharges. A spread or blast that damages several enemies counts as one success. Terrain impacts, Prism cycles and damage from Prisms or kittens earn no accuracy credit. A dash marks an unused weapon or an earlier save with missing counts. Practice shows only the current flight’s accuracy.

Canyon opens with Boiler Trains in **The Chrome Cut**. Flying cassette decks spin their reels. Scrap Claws snap shut and Jack Boots march in trios on glittering platforms. When a moving ledge blocks a guard’s downward shot, the shot travels around the edge before resuming its original heading. Other terrain still blocks it. Watch the twin speakers of the Bass Cabs pump in time with the lights. Watch for the Chain Worm about 15 seconds in. Its whole body takes damage and stays dangerous until it breaks. Forge Pods launch arcs of sparks. Eleven of the twenty platforms carry guards. Arc Coils fire twice and Spike Presses fan out three spikes. Four guards drop Prisms, and four kitten rescues reward detours.

Look for the green lightning bolt at the center of each rotor and at one end of each gate. Shoot the generator to disable the attached hazard for 500 points. It drops a cycling Prism if there isn't one already on screen. Shots pass through the arms and beams. Fly around the red blade tips or slip between sweeps. The 11 rotors turn once every four seconds, in both directions across the level.

The first of 10 vertical gates appears during the descent. A dashed amber line marks the path for one second before a solid red beam fires for one second. Cross while the beam is off or fly past its far end. The machines keep a fixed 120 BPM tempo even with the decorative lights disabled.

The mirror ball, sweeping beams and chase lights follow a 120 BPM stage clock. Cyan and pink lights run along the ceiling and floor behind the striped edges of the bends. **Reduce Flashes** holds the rig steady and keeps the edge lights at a constant teal. The amber warning strip and solid cutter beam remain active.

**Copper Viaduct** introduces high and low rail platforms, a rescue and a fixed cyan Groundwave courier. Collect the fixed cyan Prism and keep it until both rail batteries are visible ahead in **Switchback Foundry**. Press Y on Xbox, Triangle on PlayStation, or C on keyboard. If you miss the pickup, use Ground Bomb.

Two **Chrome Cutter** tanks lock onto your position when the dashed amber line appears. The line pivots through that spot as the tank rolls forward. You have 0.8 seconds to dodge across the line before the beam fires for 0.2 seconds. The fading sparks are safe. Other rail batteries fire a fast shot directly at you with two slower shots on either side. Slip between them after the muzzle flashes.

In **The Switchyard**, the Warden locks the same warning onto your current lane. Below half health the Warden deploys two visibly separate outer railguns and adds flanking shots. Its defeat saves the entrance to Level 3 and opens the Canyon results with **Next Level** selected.

### Edit the Canyon descent

Select `Assets/_Game/Levels/ChromeCanyon/ChromeCanyonRoute.asset` in the Project window and click **Frame route in 2D**. Drag the cyan waypoints in the Scene view. The yellow rectangle previews the 1280 × 720 playfield at the Inspector’s **Preview tick**. Edit arrival ticks under **Waypoints** at 60 ticks per second. **Landmarks** holds the decorative scenery sprites, their positions, dimensions and draw layers. One Unity unit is 100 playfield pixels.

The bridge lip is at 39 seconds. The camera travels 19 units right and 19 down at 45° through a diagonal shaft until 57.5 seconds, then travels straight through the foundry to the Warden arena. Steel presses close the ceiling and floor around the pilot. Follow the striped rims up to the first opening, dive under the next press and climb back through the laser gate. Contact costs a heart once per scrape, and the walls stop ordinary shots on both sides. The bright strips on the piston heads are solid. The descent hoist and casting galleries are decorative landmarks. The pale rims identify the solid crossbeam and sill. Their entry coordinates and sizes use playfield pixels, and `anchoredToRoute` makes their collisions and sprites follow the same camera displacement. The Canyon timeline’s `passage` profiles are ceiling and floor heights in playfield pixels, sampled every 100 pixels. Each adjacent pair must be level or differ by 100. Orange lines in the Canyon editor show the collision edges. The two low batteries rise into their firing lanes on entry.

To check the turn into the shaft, open **Space Girl → Level Editor → Chrome Canyon**, scrub to frame **2680** (0:44.667), and choose **Play From Here**. Boot reconstructs the lead-in from the current asset and gives you live control at that frame. Pause → Retry goes back to the handoff. See the [editor controls](../README.md#edit-chrome-canyon).

## The Sky Is an Ocean

Collect the violet spear in **Violet Shoal**, then line up your firing hand with the row of Ribbon Rays. With two or more rays on your firing line, press your Prism Release binding to pierce the formation. **Drifting Reef** offers another charge and a second row of rays. Clownfish fire three shots at different speeds along the same lane. Watch for an accelerating center shot between the Sun Angelfish’s weaving pairs.

Look for 29 mixed schools of seven fish. The first and last fish shoot, with five contact hazards swimming between them. Schools travel at 180–374 pixels per second. Watch for the faster ones overtaking the slower groups.

At **0:38.7**, the camera turns 45° down and right into **Pearl Dive**. The bright coral rims run diagonally across the field. Stay left of the descending ceiling to leave room for horizontal fire. The shells, starfish and coral behind the rims are scenery. Both walls block shots and cost one heart per continuous scrape. The camera levels out at **0:48.7**. The later backward scroll in Blue Vinyl Whirlpool is a separate turn.

During the dive, dodge the Sailfish’s first shot and wait for the second along the same heading. Save a Star Lance for the four Hammerheads swimming single file below center. Blue arcs crawl along each Electric Eel’s extended body. You can hit its tail even after the head swims offscreen. The two pink sparks it fires weave across your position at launch. Move off that line before the pair crosses again. Cuttlefish trail a moving band of color across their backs and fire ripples straight down their lanes.

In **Foam Fanfare**, Snap Crabs spread out from the middle and fire forked volleys. Rock Lobsters repeat their shot along the same line. In **Blue Vinyl Whirlpool**, Sun Angelfish dive from above as the camera doubles back, then rise from below as it moves forward. Neon Tetras aim weaving pairs, and Star Puffers fire fans with an accelerating center shot.

In **Jellyfish Jive**, dodge the upper jelly’s aimed volley, then watch for ripples from below. **Breakwater Boogie** sends vertical lines of Reef Sharks with a wide gap that shifts between formations. Their three-shot streams stay in the sharks’ lanes. Follow the opening into **The Tide Line**, where the Tidekeeper Ray fires denser curtains of shots. The gap narrows at half health. Defeating the Ray saves the City entrance and opens the Ocean results.

Six reef guards ride the shelves. A Snap Crab lifts both claws before firing a forked pair. At the first guarded reef, bomb the crab from above or slip underneath for the record. A Garden Eel rises from its burrow to aim a single shot, then ducks back down. A Giant Clam opens to fire five slow pearls. Its closed shell deflects ordinary forward fire and kitten shots. Time your fire for the exposed pearl or drop two Ground Bombs through its armor.

Watch the reef for three signals in open water.

- Cyan bubbles lift the pilot without doing damage. Steer down to resist the current or ride it above a low formation.
- Orange Jet Squid stop for one second under rising arrows, then dart straight up. Move sideways before they launch.
- Purple Volt Urchins mark a lane with yellow dashes for one second. Their blue-white arc is live for the next second. Fly above its tip, wait for it to fade or bomb the urchin.

Look for 117 green Sea Cucumbers in 26 beds of four to six along the coral floor. They hurt on contact and never fire. A single well-placed Ground Bomb can destroy one. Groundwave can sweep the whole bed.

After editing the animated enemy drawings, run `python3 ArtSource/SkyOcean/ocean_poses.py` on macOS to rebuild `EnemyPoses.png`. Keep the row order in `SkyOcean.asset` aligned with the exporter. Each row specifies the enemy ID, cycle length in ticks and display size in pixels. The shelf guards use frames 0–6 to open in sync with their volley and reverse those frames to close.

## The Electric City

In **Last Tram Home**, fly into the rooftop kitten’s bubble to rescue it. In **Blackout Arcade**, shoot the courier on the center lane and collect the black Prism with the rainbow rim. Its color is fixed. When the switchbanks fill the screen with shots, press Prism Release. Spectrum Break removes visible hostile bullets and awards 10 points per bullet. The HUD shows the points you actually earned. At the **Live Grid**, the Grid Conductor opens with its upper coil and brings the lower coil online at half health. Its defeat opens City stats and saves the entrance to Inside the Prism.

## Inside the Prism

The Cut Door, Mirror Gallery and Blind Iris bring back the five Prism colors before the Heart of the Prism. The Hollow Sun sends paired diamond volleys down the hall. At half health its corona opens, turns gold and fires denser diamonds with a narrower central gap. Editable art lives in `ArtSource/InsideThePrism/`.

## End of a run

Losing your last heart freezes the encounter while the pilot explodes. **DEFEATED** appears briefly, then stats open automatically. Beating the Hollow Sun or clearing a single-stage run opens **Victory**. Press Enter or the controller’s south button to **View Stats** after a victory. The stats screen offers **Main Menu** and **Retry Level**.

## Arcade

Open **Main Menu → Arcade** to play a lesson, review local results or start a challenge. Flight School and the challenges leave the campaign checkpoint and its 1CC eligibility alone.

- **Flight School** uses live controls for steering, fire, bombs, Prism cycling and release, grazing and vinyl. Press Pause to skip. Replay it at any time.
- **Records** shows stage bests and the top five one-credit campaign clears for each difficulty. Choose **Next Difficulty** to switch tables. Achievements cover the Garden, Ocean, campaign finish, 1CC and Perfect Album. Old clears still count toward achievements. Ranked scores require a verified no-retry finish.
- **Score Attack** offers the same reached stages as Practice. Pick a stage, heroine and difficulty. Check the table before starting a single attempt.
- **Boss Rush** opens after a campaign clear. Fight Solar Bloom, the Switchyard Warden, the Tidekeeper, the Grid Conductor and the Hollow Sun in order. Health, Groove and score carry across all five fights.

Each challenge starts with three hearts, Power 1, no kittens and no Prism charges. Finishing or losing posts the score. **Restart Attempt** always starts over, including from the first boss in Boss Rush. Abandoning an active attempt from Pause posts nothing. The top five scores per mode and difficulty live in `Arcade.es3`, with a separate Score Attack table for each stage.

In Canyon and Ocean, match the small cyan or violet badge above an enemy with the finishing Prism attack for a 500-point bonus before Groove. The marked formations also fall to ordinary attacks.

## Practice a level

In the Unity Editor and development builds, all levels are available in Practice immediately. This shortcut leaves saved unlocks and Score Attack eligibility unchanged. Release builds use the campaign unlock rules below.

Open **Main Menu → Practice** and move left or right to browse level albums. When the record slides out, you’ll hear up to six seconds of the first assigned track. Moving away or leaving the album row fades the preview out. Select a cover, pick your heroine’s record, then choose **Easy**, **Normal**, or **Hard**. A level unlocks on its first campaign visit, including arrival through Continue. Unlocks persist after quitting or finishing the campaign. A fresh profile opens its first level by choosing Play. Older checkpoints recover the preceding stages. For campaigns completed before unlock tracking, revisit each level once if the checkpoint has already been cleared.

Every attempt starts with zero score, three hearts, and no kittens. Midnight Garden starts at Power 1. The other levels start at Power 2 with one charge. Canyon grants cyan, Ocean and Inside the Prism grant violet, and City grants amber. The difficulty menu previews the effect for your chosen record. Normal uses campaign attack timings. Easy makes the intervals between enemy volleys 25% longer, and Hard makes them 20% shorter. Retry restores the same kit and difficulty. Results show the current attempt and offer **Practice Levels** to choose another.

## Quit at a stage boundary

Clearing Midnight Garden writes the next stage entrance before the Garden results appear. Once the screen says **Checkpoint saved**, choose **Quit Game** or close the player. Relaunch and choose **Continue** to start Chrome Canyon with the same heroine and previous score, hearts, Power, Prism type, charge count and surviving kittens. Clearing Chrome Canyon saves The Sky Is an Ocean, clearing the Ocean saves The Electric City, and clearing the City saves Inside the Prism. Retry uses that same entrance. A fresh Play run keeps the previous checkpoint until it earns a new one. Clearing the final stage removes the checkpoint. Short Garden, Prism Test and the scenery tour use separate development routes.

The desktop profile keeps its current checkpoint and local Campaign clear history in `Campaign.es3`. The first live Campaign clear of Midnight Garden awards First Light on its results screen. Stage retries share the same run ID and each stage keeps its first recorded clear. Play starts a new run ID. Start a fresh Campaign to earn local records if your checkpoint predates run IDs. A development player can use `SPACE_GIRL_SAVE_DIRECTORY` for a scratch profile. Replays without an explicit scratch directory use the `Replay` subfolder.

## Playtest artwork

See [Art and stage handoff](ArtAndStageHandoff.md) for how to supply art, level sketches, and wave charts, and how to preview the joins across all five Garden panoramas.

### Replace a stage soundtrack

1. Import your track into `Assets/_Game/Levels/<stage>/`. Select the matching Campaign Stage asset, for example [ElectricCity.asset](../Assets/_Game/Levels/ElectricCity/ElectricCity.asset).
2. In **Music Playlist**, replace the track in slot 0 with your clip. Add and reorder slots for multiple tracks. Level entry and retry start the first clip. The list skips empty slots and loops. Clear all slots for silence.
3. In stages 2–5, set **Scenery → Lighting Bpm** to the song’s tempo. The lights run from the stage clock. They don’t detect beats, follow playlist changes, or alter enemy timing. Zero turns the light show off.

4. Assign **Boss Music** for a single looping track from the moment the boss enters. Leave it empty to keep the playlist playing. Pause and results lower the mix. Retry starts the opening track again. Practice previews always use the stage playlist. Put a theme shared between stages in `Assets/_Game/Audio/` so the demo audit can include it without pulling in another stage.

For new music, use a clean loop without trailing silence. The chart above gives the target length to the boss for each stage. Ocean uses the 5:59 version of *The Sky Is an Ocean* with lighting set to 136 BPM. The Electric City and Inside the Prism still need about 3:59 and 4:08 of music respectively before that transition. Boss fights vary in length, so the theme must loop until results or retry.

### Edit stage art

The stage folders under `ArtSource/` contain editable SVGs. Export the runtime PNGs to the matching `Assets/_Game/Levels/<stage>/Art/` folder. The Garden uses five continuous SVG panoramas, a separate night sky and scrolling ribbon layers. The section masters and combat icons live under `ArtSource/MidnightGarden/`. Export each panorama with `swift ArtSource/MidnightGarden/export_svg.swift --panorama source.svg Section.png` to produce numbered 640 × 540 panels.

The chest star marks the center of the 13 px circular hitbox. In level flight the forward hand fires 50 playfield pixels ahead and 10 above it. Automated tests start Short Garden and Prism Test directly. Prism Test uses the legacy rig and cape.

## Code map

| Area | Entry point |
| --- | --- |
| Player flow | `Boot/GardenGame.cs` connects input, the encounter, the UI and audio. The Boot scene supplies the ordered campaign and shared assets. |
| Campaign saves | `Persistence/IRunSaveStore.cs` defines the checkpoint and storage contract. `Persistence/EasySaveRunStore.cs` commits the next entrance and `CampaignClearLedger` together in the local profile. |
| Input | `Input/GardenControls.inputactions` defines gameplay. The project's existing UI actions handle menu navigation. Human controls and test routes supply one `FlightCommand` per tick. |
| Encounter | `Levels/MidnightGarden/MidnightGardenFull.json` defines the five-section main stage; `MidnightGarden.json` retains the short development encounter and `PrismTest.json` the weapon wave. `Levels/ChromeCanyon/ChromeCanyon.json` defines eight sections ending at the Warden. Garden uses seed 1971, Canyon uses 1972 and both simulate at 60 Hz. `Combat/GardenEncounter.cs` owns collision, damage, pickup and completion. Prototype weapon values are grouped in `GardenTuning` there. |
| Presentation | Edit the title, pause, stats and flight HUD in `UI/GardenCanvas.prefab`. The Boot scene references its `GardenMenu` presenter. The Canvas uses the project’s UI action map for navigation, selection, Cancel and pointer clicks. `Levels/MidnightGarden/GardenField.cs` renders the playfield with SpriteRenderers. `Player/FlightCape.cs` draws the fabric as a native TrailRenderer and keeps its sections at a fixed length through turns. Each stage asset supplies its own scenery, enemies and boss. SVG masters are outside Unity under `ArtSource/`. Export one with `swift ArtSource/MidnightGarden/export_svg.swift source.svg destination.png` at its declared dimensions with transparency. |
| Audio | Open **Space Girl → Sound Library** to [preview and edit sounds](SoundEffects.md). `Audio/GardenAudio.cs` plays the cues and stage playlists. |

Paths in the table are relative to `Assets/_Game/` unless they begin with `ArtSource/`.

In Prefab Mode, hide **Menu overlay** and show **Flight HUD** to inspect the base bands. To preview Sunset Vinyl, start **Play** from Boot and select a record. `UI/GardenMenu.Hud.cs` lays out the tabs, counters and ribbons at runtime using the tile sheet exported from [SunsetVinyl.svg](../ArtSource/UI/SunsetVinyl.svg). Pickup and stage notices temporarily replace the ribbons.

## Verify

### Build a local one-stage demo

Select a Campaign Stage asset in the Project window and choose **Space Girl → Build Selected Stage macOS Demo**. In batch mode use `-executeMethod SpaceGirl.Editor.DemoPlaytestBuild.BuildMac -sg-demo-stage <id> -sg-source-revision <commit>`. The stage IDs for the two initial demo checks are `midnight-garden` and `chrome-canyon`.

Open `Builds/Demo/<id>/Space Girl Demo.app` and choose **Play**. The stage starts at its Normal Practice loadout and ends at its own results. The demo has its own settings directory and keeps no Campaign checkpoint or Practice unlocks. The build reports install size and writes `packed-assets.tsv` alongside the app after auditing the selected dependencies, other stage ownership folders, and loose StreamingAssets files.

### Run the Midnight Garden batch on macOS

From the repo root with Python 3.9+ and the Space Girl Editor closed, build the pinned development player and run eight attempts locally.

```sh
python3 Tools/Playtests/garden.py --build --out Builds/GardenPlaytest/baseline
```

The build helper uses the existing macOS development build method. It writes `Builds/GardenPlaytest/Space Girl.app`, `build.log` and a Git revision stamped with the Unity build GUID. A different development app built with the harness can be supplied via `--player 'path/to/Space Girl.app'`. Without a matching stamp, the player GUID identifies the revision. Keep the app with the report for same-build reproduction.

Run again against the existing app, compare to the saved batch, or replay one recorded failure. Each command creates a fresh timestamped folder unless you give a new path with `--out`.

```sh
python3 Tools/Playtests/garden.py
python3 Tools/Playtests/garden.py --baseline Builds/GardenPlaytest/baseline/report.json
python3 Tools/Playtests/garden.py --replay Builds/GardenPlaytest/baseline/pilot-1973/replay.json
```

Each process boots the full campaign with a fresh scratch profile, selects Glam Rock on Normal and enters Garden with three hearts, Power 1, zero score, zero charges and no kittens. It batches ordinary 60 Hz ticks between renders. The player stops after Results on clear or defeat. Continue resumes a later stage in this campaign, so Garden attempts have zero continues. This checks gameplay and Results entry. Use the manual checks below for menu navigation, frame pacing and physical devices.

* **Scripted fixtures** use only the Garden track from `Campaign.json` and the stationary `GardenDeath.json`, twice each at seed 1971. The runner checks movement, Fire and Bomb on the clear route and confirmed damage on the death route. It compares ordered receipts exactly, including positions, wave boundaries, damage sources and Results. A mismatch reports the first differing zero-based tick and both records.
* **Pilot** `dodge-v1` tracks the nearest visible enemy ahead, fires both weapons and sidesteps nearby incoming seeds. It ignores terrain and has no timeline access. Seeds 1971–1974 measure this policy's failure patterns. Scripted runs and the pilot have separate statistics.
* **Evidence** includes `summary.txt`, `report.json` and per-attempt `result.json`, `replay.json`, `events.jsonl`, player and process logs. Pilot command changes also stream to `commands.jsonl`. Keep the attempt directory intact for automatic replay comparison. Input changes hold from their tick until replaced, except one-tick Prism release. `Power` records confirmed pickups and `PrismRelease` records spending.
* **Timing** uses completed flight ticks divided by 60. Only clears enter clear-time statistics. Clear rate uses all attempts in each group. Wall time includes launch and shutdown. Splits count both spawn and removal ticks, can overlap and remain open on interruption. The summary shows median completed lengths and completed/reached counts. JSON includes individual patrol members. Death clusters use the last authored wave or boss reached. The damaging source can be a different enemy or island.
* **Failures** return a nonzero exit for fixture violations, drift, crashes and timeouts. Pilot deaths are observations. The external watchdog allows 60 wall seconds per process by default (`--timeout 90` changes it). A killed process leaves the last flushed event and available inputs. A timeout before the first pilot command has no flight to replay. Run the report tests with `python3 -B Tools/Playtests/test_garden.py`.

### Test the campaign

In Test Runner, run the **SpaceGirl.EditorTests** Edit Mode assembly. Replay tests exercise tick-stamped movement and weapon commands, including hits, safe gaps, bomb kills and clean resets. Full-stage tests cover a starter-kit Solar Bloom clear, island contact and shot blocking, kitten support and loss, and continuous parallax over more than thirty screens. Prism tests exercise Power 3, charges and moving fire origins. The Input System fixture exercises keyboard and gamepad bindings with synthetic devices. Run **SpaceGirl.PlayModeTests** for the Boot → Play → Pause → Main Menu → Play route on both device types. The uGUI tests also exercise pointer clicks, Cancel and initial Continue focus. Campaign Edit Mode tests read the stage order from the Boot scene, clear all five bosses, check carryover and retry state, and spend one collected cyan charge against the two low batteries. Starter-weapon tests also clear Canyon and both Hollow Sun phases. The finale runs on Easy, Normal and Hard with no charges or kittens.

For desktop review, launch the development player at 1280 × 800. Check short taps, reversals and diagonal flight on a physical controller. Hold each weapon, collect Power, pause, return to the menu and play again. Hold 0 during flight and check for one capture. At ultrawide resolution the combat area should keep the same proportions and the HUD should remain inside it. Record hardware, build size and any timing or readability issues with the playtest.

To repeat the recorded five-stage flight on macOS, run this command from the project root after building. Press Enter on **Play** and again on **Next Level**. The development player replays movement and weapons through the same input contract used for live flight. Launch the app normally for manual control.

```sh
open -n 'Builds/TwoStageCampaign/Space Girl.app' --args -screen-width 1280 -screen-height 800 -screen-fullscreen 0 -sg-replay "$PWD/Tools/Playtests/Campaign.json"
```

### Level 5 desktop playtest, 2 December 2026

At 1280 × 800 on macOS, a virtual controller cleared Electric City and selected **Quit Game** from its stats screen. **Continue** in a fresh process restored 26,330 points, one heart, Power 3, one Groundwave and one kitten at the Prism entrance. The Hollow Sun clear earned 6,710 points with zero hits and brought the campaign total to 33,040. Normal Practice cleared for 6,510 points from its fixed kit and left the campaign slot empty.

### Level 4 desktop playtest, 2 December 2026

A virtual gamepad cleared the Tidekeeper Ray and selected **Quit Game** from Ocean stats at 1280 × 800 on macOS. In a new process, **Continue** restored 20,150 points, two hearts, Power 3 and one kitten at the City entrance. The rooftop rescue brought the team to two kittens. Spectrum Break converted 13 bullets for 130 points, and the Grid Conductor clear brought the campaign to 26,330 points. Normal Practice started from its fixed kit and cleared for 5,980 points. The completed campaign slot stayed empty. Both runs used the HUD without instructional banners.

### Level 3 desktop playtest, 2 December 2026

At 1280 × 800 on macOS, a virtual gamepad cleared the Warden and selected **Quit Game** from Canyon stats. A second process loaded the same test profile. **Continue** restored 13,950 points, two hearts, Power 2, one Groundwave, and one orbiting kitten in The Sky Is an Ocean. Star Lance pierced the ray formation and the Tidekeeper clear brought the campaign to 20,150 points. Normal Practice started at zero with three hearts, Power 2 and one Star Lance, and cleared for 6,200 points. The completed campaign slot stayed empty.

### Desktop playtest, 1 December 2026

The 1280 × 800 macOS development player used the checked-in flight replay and native keyboard Submit for Play and Next Level. Garden cleared at 4:28 with 7,450 points, two hearts and one kitten. The pilot blinked and the torso marker stayed visible after the hit. Canyon inherited the Garden exit state, cleared the Warden at 1:47 and finished at 14,200 total points. Retry Level restored the Canyon entry score and hearts. Physical Steam Deck verification remains open.

The tuned Canyon was also played in a 1280 × 800 macOS test player through Unity’s virtual gamepad. South selected Play and Next Level. The Garden exit and Canyon entrance both showed 7,100 points, three hearts and one kitten. North released Groundwave at the rail battery pair. The pilot moved below the Warden’s live rail and finished Canyon with zero hits and 13,600 total points. This run used the gameplay action map for movement and weapons.

The checkpoint pass used a fresh local profile and two separate macOS player launches. After Garden cleared, **Quit Game** exited from stats. On relaunch, **Continue** had focus and opened Chrome Canyon. The Garden exit, Easy Save file, and Canyon HUD agreed on 7,450 points, two hearts, Power 1, zero charges and one kitten.

The uGUI migration repeated the quit-and-Continue route at 1280 × 800. The title, pause menu and HUD were also checked at 1280 × 720 and 1720 × 720. The ultrawide window kept both HUD bands within the centered playfield. Play Mode coverage includes a mouse click on Play, gamepad Cancel from Pause, and a two-stage flight with a virtual gamepad.
