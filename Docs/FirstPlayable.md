# Ten-stage campaign playtest

Open `Assets/_Game/Boot/Boot.unity` in Unity 6000.7.0f1 and press Play. For the macOS development player, use **Space Girl → Build macOS Playtest**. It writes `Builds/TwoStageCampaign/Space Girl.app` and reports build size in the Console.

For a language check, launch the player with `-sg-language zh-Hant` or another [supported locale](Localization.md). Missing translations display English. Use `-sg-language en` to match the labels in this guide.

## Play

The concert poster and title are separate. To replace or hide the title, assign or clear **Wordmark** on the Garden Menu component of `Assets/_Game/UI/GardenCanvas.prefab`. The editable lettering and focus marker are in `ArtSource/UI/UltravioletChrome.svg` and `ArtSource/UI/Selection.svg`.

Choose **Play** with Enter or the controller's south button (Xbox A). By default, move with WASD, arrows, D-pad or the left stick. Hold Z, Space or the south button for forward fire. Hold X or the west button for Ground Bomb. Press C or the north button to spend a stored Prism charge. Esc or Start opens Pause. Retry Level restarts the current stage with the score and equipment you had on entry. Main Menu → Play starts with three hearts, zero score and Power 1.

Open **Settings** from the main menu or Pause. Choose **Keyboard** or **Controller**, select an action (or **Movement**), then press the new control. A duplicate offers **Swap** or **Cancel**. Changes save immediately and apply across launches. **Restore defaults** resets the selected device. Menu navigation always uses its original controls.

Select **Settings → Controller → Controller rumble** to cycle through Off, Low, Medium and High. High is the original intensity and the default. Each enabled level gives a brief preview on a connected controller. Off stops vibration immediately. The choice saves separately from button bindings and survives **Restore defaults**.

Under **Settings → Audio**, use up/down to choose Master, Music, or Sound effects and left/right to adjust by 5%. Changes take effect immediately. Easy Save keeps the three percentages in `Audio.es3` across launches.

Under **Settings → Display**, use left/right to scale the flight HUD from 80% to 115% in 5% steps. Use up/down and the confirm button to switch **Reduce flashes** and **Screen shake** independently. Reduced flashes holds the dance floor and record lights steady, keeps the pilot visible after damage and dims impacts, Sunburst, and the Warden’s rail shot. Screen shake starts on and can be turned off for both hits and the final explosion. Reduce flashes starts off and the HUD starts at 100%. Changes save immediately in `Display.es3`.

**Play** opens the record collection. Move left or right to choose a heroine. Move up or down or tap the difficulty label to choose Easy, Normal or Hard. Normal is the default. Confirm to play the opening and start Midnight Garden. Press Enter or the controller’s Submit button to skip immediately. Retry, Next Level and Continue keep both choices and bypass the opening. Destroy the first Petal Punk and collect its green Prism to upgrade the selected heroine’s primary fire. The five authored sections teach open fire, a lone floating island, canopy routing, combined threats, then Solar Bloom. Solid islands have a bright rim, damage the torso once per continuous overlap, and stop friendly shots and hostile seeds. Dim planters and the scrolling hill strips are decorative. Bomb the rooted Snaptraps or fly through the gap in their rings. Each heroine can defeat Solar Bloom with starting gear. Top-row **0** saves one PNG per press under the player's persistent data directory in `Screenshots/`.

### Opening prototype

Only fresh campaigns play the 12-second opening. The menu song continues through the theft. **Opening - chrome claw** clicks on closure and **Opening - Earth goes dark** winds down with the daylight. Both use the Sound effects volume and can be adjusted in the Sound Library. The lighting cue reuses the **Groove ×5** bass riff on the music channel. The chase uses the chosen record’s flight cels and dissolves into the actual Garden at tick zero. Skip and completion both start the stage playlist and hand over control through `GardenGame.StartFlight`.

Edit **Opening Seconds** on `Assets/_Game/Levels/MidnightGarden/ShortGarden/ShortGardenArt.asset` to change the theft, reveal and chase durations (X, Y, Z). The placeholder illustrations are separate named groups in `ArtSource/Opening/StolenSun.svg`. Export at 2048 × 2048 with transparency to `Assets/_Game/Opening/StolenSun.png`. The reveal shares the DJ and decks from [LastDance.svg](../ArtSource/Ending/LastDance.svg) and the Run Ended booth and glow from [SignalLost.svg](../ArtSource/Failure/SignalLost.svg). Keep the cell positions or update the matching rectangles in `CampaignOpening.Play`. Clearing **Opening** on the asset disables the sequence.

### Heroine records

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

Edit the layered pilot SVGs in `ArtSource/MidnightGarden/ShortGarden/`. Run `python3 ArtSource/MidnightGarden/ShortGarden/flight_poses.py` on macOS to bake all three flight sheets. Each row has six 384 × 224 cells with a chest pivot at (236, 112). The first 30 frames loop through steering changes, followed by six hit frames and six independent firing gestures. All three fire with the far arm behind the torso. Disco Queen’s eighth row animates the mirror cape behind both arms. The album covers still use `Sleeves.png`.

`FlightMagic` traces each boot's recent path on the simulation clock. The wake drifts left during a hover and shortens its history at speed to keep turns compact. Keep boot positions and hip rotations aligned with the SVGs and exporter when changing the legs. The ribbons and sparks are decorative, freeze on pause and dim with Reduced Flashes.

Shoot a floating Prism with forward fire to cycle green → amber → cyan → violet → green, then fly into it. The first green tutorial drop and rare obsidian drops are fixed. Green upgrades regular fire independently. Collecting a different special replaces the current one at Level 1. Matching pickups raise it to Level 2 and then Level 3. The HUD shows the level of the **next** release, which also equals the remaining charge count. Each release spends one level. Level 1 empties the slot. The table shows levels in ascending order. All three obsidian specials clear visible enemy shots.

Midnight Garden has two optional kitten rescues. Collect the face icon to gain a bubble-helmeted companion. The first kitten is an orange tabby, the second is white and the third is black. Each kitten orbits the pilot every three seconds and emits a small bolt from its visible position while Fire is held. Kittens rock back on each support volley. When a boss or mid-boss falls, they take turns somersaulting through the fireworks. Reduced flashes replaces the spin with a hop. Kitten shots cannot cycle a Prism. Current configurable defaults in `MidnightGardenFull.json` are a three-kitten cap, one lost per damaging hit, and one support volley every 36 ticks. These are prototype choices, not settled loss or balance rules.

## Weapon test scene

Open `Assets/_Game/Development/WeaponTest.unity` and press Play. Use the Game view buttons to change Power 1–3, set 0–3 kittens, and arm any special at Level 3. Click the same Prism again to refill it. Fire, Ground Bomb, movement, and Prism Release use the usual keyboard and gamepad defaults.

**Hostile volley** places near and far projectiles for Sunburst and Spectrum Break. The air and ground targets let you see projectile hits and bomb splashes. **Freeze** or **Esc** holds the current frame. **Reset range** restores the targets, hearts, and selected loadout. The readout shows her live movement or damage state, Power, remaining charges, kittens, active projectiles, and last weapon fired. Kittens keep their own support bolts at every Power tier. The scene uses no saved profile and is outside the Campaign build.

### Combat effects

Across the campaign, mobile enemies travel at least 120 pixels per second on screen, including during dives and turns. The nearest decorative layer scrolls at up to 100 pixels per second. Mounted enemies, attack windups, mid-bosses and bosses keep their scripted motion. Solid terrain follows the stage camera.

Glam Rock glows red, Disco Queen purple and Space Racer blue. A matching flash fades from the muzzle over seven ticks after each shot. The **Reduced flashes** setting dims both effects.

Each regular shooter keeps one projectile core radius, from 4 to 10 pixels. After the first 20 seconds, eligible volleys can send curved pairs around the original shot. One more pair becomes available every eight seconds. The target number of visible hostile shots rises with stage and difficulty and drops by a third in tunnels. Only these extra pairs count against the remaining space. Flyers also spread along tunnel walls when the ceiling or floor pushes them together.

Boot and Weapon Test share the same projectile and hit rendering. The three record sleeves correspond to lightning bolts, spinning mirror diamonds and chrome darts with rainbow exhaust. Kittens fire small four-pointed gold stars. Round seeds, diamonds, comets and ripples remain dangerous even when an explosion overlaps them. Debris, muzzle flashes and fading trails are harmless.

A surviving regular enemy recoils and flashes red for 0.15 seconds. A hit sends two sparks out from the impact, pitches the heroine back around her chest star and flashes both body and firing arm red for 0.25 seconds before the protection blink. The playfield shakes briefly on a hit and more strongly on defeat. Reduced Flashes keeps the reactions, suppresses the red pulses and dims the bursts. Screen Shake is independent.

A defeat opens with a starburst and a scalloped ring. Petals, vinyl wedges, tape curls, shards or stars fly outward and tumble away. Final bosses erupt in a chain of blasts, expanding rings and stage-themed fireworks. The effects follow the gameplay clock during flight. If the stage clears before the last sparks fade, the game holds the final pose and score until the display finishes.

The flight sheet in `ArtSource/MidnightGarden/SpaceKittens.svg` has three rows of 128 × 96 cells. Each row contains eight paddling poses and a blink. Export with `swift ArtSource/MidnightGarden/export_svg.swift ArtSource/MidnightGarden/SpaceKittens.svg Assets/_Game/Levels/MidnightGarden/Art/SpaceKittens.png`.

The editable attack and impact sheets are `ArtSource/MidnightGarden/ShortGarden/Attacks.svg` (three rows of twelve 64 px cells, with projectiles on the bottom, weapon effects in the middle and ten beam frames plus the taper and ripple on top) and `ArtSource/MidnightGarden/CombatFX.svg` (seven rows of six 192 px cells followed by two rows of twelve 96 px Groundwave frames). Groundwave rolls through the 24 frames once every 0.4 seconds, starting independently at each launch. Keep the cell order in sync with `FlightCels` and `GardenField.Effects.cs`. Re-export both from the repository root with `swift ArtSource/MidnightGarden/export_svg.swift ArtSource/MidnightGarden/ShortGarden/Attacks.svg Assets/_Game/Levels/MidnightGarden/ShortGarden/Attacks.png ArtSource/MidnightGarden/CombatFX.svg Assets/_Game/Combat/Art/CombatFX.png`.

## Enemy formations

Each campaign timeline has a `patrols` track alongside its hand-placed enemies. A patrol's `tick` starts the formation, `lanes` lists entry heights measured in pixels from the top of the playfield, and `spacing` sets the delay between members in 60 Hz ticks. The list order determines who enters first. Ordinary patrol members take one direct Power 1 bolt. The signed `risePixels` offset brings some formations in from above or below. They settle into their lanes over `riseTicks` while moving left. Campaign and Practice share these formations.

Set `singleVolley` on a patrol to limit each member to one attack per pass. A burst still includes every delayed shot in that attack.

Sun Skates sweep across the Garden in fast gold chevrons. Bell Blooms drift in slower, bobbing trios. Both formations deal contact damage and can be shot down before they cross your lane. Neither fires projectiles.

Each Garden flyer has one display size across formations, from the 72 × 52 Lantern Midge to the 128 × 96 Tape Wasp. The first six rows of `EnemyPoses.png` follow the order in `MidnightGarden.asset`. The collision radius is a quarter of the display width, rounded down. The long-tailed Sun Skate uses height instead. Wings, petals and record grooves animate independently of these cores. Rows seven and eight show the Snaptrap resting and attacking. Echo Bud and Thorn Crown have their own cycles in rows nine and ten. Each SVG has editable parts, a visible first pose and eleven further poses in the poses definition. After editing the enemy SVGs, run `python3 ArtSource/MidnightGarden/enemy_poses.py` on macOS to regenerate the twelve poses per row.

`GardenMotion.shader` uses the stage clock for the moon bands and the two layers of swaying flowers. Keep the disk center and radius aligned with `GardenSky.svg`. The panorama edges and flower roots stay fixed during the sway.

The first Flare Pod opens and launches three gold-and-pink seeds about seven seconds into the Garden. Watch for them arcing back down. Pods return in the canopy and fissure. The single Ribbon Worm enters about twelve seconds in. Its head and nine trailing segments share 96 health. Eight standard starter bolts anywhere along the body earn one defeat and 500 points.

In Midnight Garden, four patrols fire diamond pairs that bounce once off the upper or lower edge. Lantern Midges open with a fan of five round seeds. After 22 ticks, three orange comets accelerate through the gaps. Destroy the midge before the second beat to stop the comets.

Vinyl Flies bank across the Garden in staggered pairs. They aim two ripples at your position as they dive. The ripples weave across that line, so move off it before the gap closes. Tape Wasps take two starter bolts and fire an aimed shot followed by an echo on the same bearing 24 ticks later. Move off that line and wait for the second shot before returning.

Ground and island plants show their seed before firing, then recoil as the petals open. Snaptraps scatter spinning burrs. Ribbon-topped Echo Buds launch two rings with a second windup between them. Thorn Crowns aim a fan of three barbed seeds. The center thorn starts slow and accelerates past the others. Move between the seeds or bomb the plant before it opens. The first and last island guards drop cycling Prisms that start on cyan and amber. The island stays solid after its guard falls. Look below the ledge for the cream kitten and above the last guard for the mint kitten.

| Stage | Patrol | Featured attack | Boss arrives | Enemies/min | Shooters/min |
| --- | --- | --- | ---: | ---: | ---: |
| Midnight Garden | Lantern Midge, Sun Skate, Bell Bloom, Vinyl Fly, Tape Wasp, Ribbon Worm | Ricochets, pollen comets, weaving pairs, arcs and echoes | 3:50 | 79.3 | 53.2 |
| Chrome Canyon | Reel Runner, Scrap Claw, Jack Boot, Chain Worm | Bass Cabs fire accelerating pairs around your position | 3:44 | 97.5 | 62.7 |
| The Great Balloon Race | Balloon Bandits, wingmen, stunt aircraft and kites | Weather balloons split and Zeppelins launch planes | 3:40 | 97.1 | 91.9 |
| The Sky Is an Ocean | Fish schools, crustaceans, sharks, eels and sea cucumbers | Electric Eels and Velvet Jellies aim weaving pairs across your flight path | 3:52 | 172.5 | 95.2 |
| The Electric City | Arc Cicadas, street traffic, electrical gear and disco dancers | Neon Bats, Mirror Balls and Vinyl Wheels bank shots off the top and bottom once | 3:59 | 97.4 | 97.4 |
| Pinball Paradise | Pop Star, Flip Jack, Sling Shot, Eight Ball, Jackpot, Short Circuit, Tilt, Ball Hog, Double Trouble, Hot Quarter, Chrome Comet and Pin Wizard | Pin Wizards launch two orbiting balls in opposite directions | 4:00 | 209.8 | 122.5 |
| The Haunted Drive-In | Boo Crew, Phantom Cruisers, Popcorn Poltergeists, Ushers, Flying Saucers, Graveyard Greasers, Scream Crawlers and Double Vision | Ghosts alternate between solid and transparent every second | 4:00 | 195.0 | 124.0 |
| Saturn’s Roller Disco | 22 types including Orbit Aces, Moon Mods, Black Holes and Quasars | Staggered lane shots, echo volleys and spinning spokes | 4:00 | 220.5 | 124.5 |
| The Sun Factory | 25 types including Sun Sparks, Mirror Crowns and DKIST | Locked rays, arcing fireballs and echoes | 4:00 | 236.3 | 125.3 |
| Inside the Prism | Tripwing | Fuzz King releases a rotating record wheel | 4:08 | 125.6 | 125.6 |

During longer gaps between dodges, watch for a lone attacker arriving high or low. On Normal it usually aims at your position one second after entry. Electric City's opening attacker takes aim after half a second. Both shots follow the same line, 0.4 seconds apart. Shift lanes and let both shots pass before returning.

Both rates count scheduled arrivals before the boss. Shooters exclude contact-only formations, rotors and gates. After the opening lessons in levels 3–5, watch for a second pair entering across the screen from the first formation. Ocean alternates weaving shots and fans, City adds delayed echoes, and Prism mixes fans with accelerating comets.

The four later stages use editable camera paths. Canyon descends once. The last three stages also climb and double back. Watch for bright platform rims sweeping into the playfield. The record, light beams, and dance floor are decorative. Mid-bosses retreat on a stage-specific timer if they survive. Enemies slide around solid obstacles without taking damage. Guards ride their own platforms.

Before Solar Bloom, 204 shooters and 100 contact-only enemies enter Midnight Garden. On the recorded Garden route, enemies are visible 98% of the time. The longest empty stretch lasts 1.2 seconds.

Echo Buds and a Thorn Crown guard the three records above the islands. Clear the guard early or let its volley pass before approaching. For the two records below the islands, watch for Petal Punks firing along the lower rim. A second attacker aims across the exit. The cream kitten has an escort behind it, while the mint kitten follows a Petal Punk.

Sunbud sends scalloped walls and paired rosettes across the canopy. The mint arrows mark a gap. In the clearing, Solar Bloom spins its nested petals and releases drifting dandelion seeds. Stay between the seed rows and dodge the aimed shots.

## Grazing and Perfect Albums

Fly within 16 pixels of the damage boundary and get clear for a gold sparkle and chime. A hostile shot pays 50 points, a rotor pays 250 and a live gate or rail laser pays 500. Warnings, hits and invulnerability do not pay. Each shot or machine pays once, and each new rail volley has a fresh opportunity.

Each campaign stage has five spinning gold records worth 500 points apiece. Fly the torso marker within 21 pixels to collect one. All five in a single attempt earn an extra **10,000 points** for a Perfect Album. Retry resets the set. Practice uses the same placements and keeps its results separate. In Chrome Canyon, watch the first low rotor, the descending crossbeam, the freight loft, the gate in Hot Wax Bend and the low rim at Gold Rush Express. Destroying the generator leaves its record in flight.

### Groove and one-credit clears

Each defeat, safe graze and record pickup adds one step to Groove. The next award pays double after 12 steps, triple after 32 and five times the usual points after 64. The Perfect Album bonus stays at 10,000. Damage breaks Groove even when a reserve heart replaces the lost heart. Boss grazes pay during the first 30 seconds of each fight.

Earn a heart at 100,000, 250,000, 450,000, 700,000 and 1,000,000 points. Each later gap grows by another 50,000. At full health, Easy banks every extra heart, Normal banks one and Hard banks none. The heart counter shows the reserve when one is available. [Sound effects](SoundEffects.md) lists the individual cues.

For a ranked one-credit clear, finish all ten stages without retrying. You may spend earned hearts and quit between stages. Once you start a saved stage, loading that entrance again counts as a retry.

## From Garden to Chrome Canyon

Between campaign levels, the results screen compares **This level** with **Campaign total** for score, flight time, enemies defeated, hits taken and rescues. The loadout is shown separately. **Next Level** has initial focus. Press Enter or the controller’s south button to enter **Level 2 · Chrome Canyon**. Score, remaining hearts, Power, stored Prism charges and surviving kittens carry over.

Results show Fire and Ground Bomb accuracy as successful discharges over total discharges. A spread or blast that damages several enemies counts as one success. Terrain impacts, Prism cycles and damage from Prisms or kittens earn no accuracy credit. A dash marks an unused weapon or an earlier save with missing counts. Practice shows only the current flight’s accuracy.

Canyon opens with Boiler Trains in **The Chrome Cut**. Flying cassette decks spin their reels. Scrap Claws snap shut and Jack Boots march in trios on glittering platforms. When a moving ledge blocks a guard’s downward shot, the shot travels around the edge before resuming its original heading. Other terrain still blocks it. Watch the twin speakers of the Bass Cabs pump in time with the lights. Watch for the Chain Worm about 15 seconds in. Its whole body takes damage and stays dangerous until it breaks. Forge Pods launch arcs of sparks. Eleven of the twenty platforms carry guards. Arc Coils fire twice and Spike Presses fan out three spikes. Four guards drop Prisms, and four kitten rescues reward detours.

Look for the green lightning bolt at the center of each rotor and at one end of each gate. Shoot the generator to disable the attached hazard for 500 points. It drops a cycling Prism if there isn't one already on screen. Shots pass through the arms and beams. Fly around the red blade tips or slip between sweeps. The 11 rotors turn once every four seconds, in both directions across the level.

The first of 10 vertical gates appears during the descent. A dashed amber line marks the path for one second before a solid red beam fires for one second. Cross while the beam is off or fly past its far end. The machines keep a fixed 120 BPM tempo even with the decorative lights disabled.

The mirror ball, sweeping beams and chase lights follow a 120 BPM stage clock. Cyan and pink lights run along the ceiling and floor behind the striped edges of the bends. **Reduce Flashes** holds the rig steady and keeps the edge lights at a constant teal. The amber warning strip and solid cutter beam remain active.

**Copper Viaduct** introduces high and low rail platforms, a rescue and a fixed cyan Groundwave courier. Collect the fixed cyan Prism and keep it until both rail batteries are visible ahead in **Switchback Foundry**. Press Y on Xbox, Triangle on PlayStation, or C on keyboard. If you miss the pickup, use Ground Bomb.

Two **Chrome Cutter** tanks lock onto your position when the dashed amber line appears. The line pivots through that spot as the tank rolls forward. You have 0.8 seconds to dodge across the line before the beam fires for 0.2 seconds. The fading sparks are safe. Other rail batteries fire a fast shot directly at you with two slower shots on either side. Slip between them after the muzzle flashes.

The Rail Warden locks its warning onto your current lane during Brass Elevator. Dodge the beam before returning to attack. In **The Switchyard**, watch the dashed line, retreat past the tip and let the giant press sweep through.

### Edit the Canyon descent

Select `Assets/_Game/Levels/ChromeCanyon/ChromeCanyonRoute.asset` in the Project window and click **Frame route in 2D**. Drag the cyan waypoints in the Scene view. The yellow rectangle previews the 1280 × 720 playfield at the Inspector’s **Preview tick**. Edit arrival ticks under **Waypoints** at 60 ticks per second. **Landmarks** holds the decorative scenery sprites, their positions, dimensions and draw layers. One Unity unit is 100 playfield pixels.

The bridge lip is at 39 seconds. The camera travels 19 units right and 19 down at 45° through a diagonal shaft until 57.5 seconds, then travels straight through the foundry to the Warden arena. Steel presses close the ceiling and floor around the pilot. Follow the striped rims up to the first opening, dive under the next press and climb back through the laser gate. Contact costs a heart once per scrape, and the walls stop ordinary shots on both sides. The bright strips on the piston heads are solid. The descent hoist and casting galleries are decorative landmarks. The pale rims identify the solid crossbeam and sill. Their entry coordinates and sizes use playfield pixels, and `anchoredToRoute` makes their collisions and sprites follow the same camera displacement. The Canyon timeline’s `passage` profiles are ceiling and floor heights in playfield pixels, sampled every 100 pixels. Each adjacent pair must be level or differ by 100. Orange lines in the Canyon editor show the collision edges. The two low batteries rise into their firing lanes on entry.

To check the turn into the shaft, open **Space Girl → Level Editor → Chrome Canyon**, scrub to frame **2680** (0:44.667), and choose **Play From Here**. Boot reconstructs the lead-in from the current asset and gives you live control at that frame. Pause → Retry goes back to the handoff. See the [editor controls](../README.md#edit-chrome-canyon).

## The Great Balloon Race

Fly through the checkered gates and steer against the arrows in the updrafts and downdrafts. The windmill blades, tethered balloons and swinging baskets are indestructible. Only the basket hurts on a pendulum, while a tethered balloon's cable is solid.

Watch the left edge for the Red Baroness overtaking you. Wait for a Pinwheel's shield to drop, and shoot Weather Balloons before they split. All five records travel with Weather Balloons.

Follow the running lights up into the clouds at 1:09. Gale Guppy arrives at 1:47.5. In Storm Front, leave the dotted lines before the lightning strikes. Descend at 2:41.7 and weave through the last gates before Baron Bellows arrives at 3:40. The stage uses the temporary Garden Groove track.

## The Sky Is an Ocean

Collect the violet spear in **Violet Shoal**, then line up your firing hand with the row of Ribbon Rays. With two or more rays on your firing line, press your Prism Release binding to pierce the formation. **Drifting Reef** offers another charge and a second row of rays. Clownfish fire three shots at different speeds along the same lane. Watch for an accelerating center shot between the Sun Angelfish’s weaving pairs.

Look for 29 mixed schools of seven fish. The first and last fish shoot, with five contact hazards swimming between them. Schools travel at 180–374 pixels per second. Watch for the faster ones overtaking the slower groups.

At **0:38.7**, the camera turns 45° down and right into **Pearl Dive**. The bright coral rims run diagonally across the field. Stay left of the descending ceiling to leave room for horizontal fire. The shells, starfish and coral behind the rims are scenery. Both walls block shots and cost one heart per continuous scrape. The camera levels out at **0:48.7**. The later backward scroll in Blue Vinyl Whirlpool is a separate turn.

During the dive, dodge the Sailfish’s first shot and wait for the second along the same heading. Save a Star Lance for the four Hammerheads swimming single file below center. Blue arcs crawl along each Electric Eel’s extended body. You can hit its tail even after the head swims offscreen. The two pink sparks it fires weave across your position at launch. Move off that line before the pair crosses again. Cuttlefish trail a moving band of color across their backs and fire ripples straight down their lanes.

In **Foam Fanfare**, Snap Crabs spread out from the middle and fire forked volleys. Rock Lobsters repeat their shot along the same line. In **Blue Vinyl Whirlpool**, Sun Angelfish dive from above as the camera doubles back, then rise from below as it moves forward. Neon Tetras aim weaving pairs, and Star Puffers fire fans with an accelerating center shot.

In **Jellyfish Jive**, dodge the upper jelly’s aimed volley, then watch for ripples from below. **Breakwater Boogie** sends vertical lines of Reef Sharks with a wide gap that shifts between formations. Their three-shot streams stay in the sharks’ lanes. The Tidekeeper Ray appears near the turn into Blue Vinyl Whirlpool. At **The Tide Line**, dodge Madame Inkwell’s stretching arms and the spreading ink.

Six reef guards ride the shelves. A Snap Crab lifts both claws before firing a forked pair. At the first guarded reef, bomb the crab from above or slip underneath for the record. A Garden Eel rises from its burrow to aim a single shot, then ducks back down. A Giant Clam opens to fire five slow pearls. Its closed shell deflects ordinary forward fire and kitten shots. Time your fire for the exposed pearl or drop two Ground Bombs through its armor.

Watch the reef for three signals in open water.

- Cyan bubbles lift the pilot without doing damage. Steer down to resist the current or ride it above a low formation.
- Orange Jet Squid stop for one second under rising arrows, then dart straight up. Move sideways before they launch.
- Purple Volt Urchins mark a lane with yellow dashes for one second. Their blue-white arc is live for the next second. Fly above its tip, wait for it to fade or bomb the urchin.

Look for 117 green Sea Cucumbers in 26 beds of four to six along the coral floor. They bob as they pass the coral at 244 pixels per second. They hurt on contact and never fire. A single well-placed Ground Bomb can destroy one. Groundwave can sweep the whole bed.

After editing the animated enemy drawings, run `python3 ArtSource/SkyOcean/ocean_poses.py` on macOS to rebuild `EnemyPoses.png`. Keep the row order in `SkyOcean.asset` aligned with the exporter. Each row specifies the enemy ID, cycle length in ticks and display size in pixels. The shelf guards use frames 0–6 to open in sync with their volley and reverse those frames to close.

## The Electric City

Lime running lights sweep inward during the second before each 45° turn. The two rails guide the pilot along the slope without costing a heart. Shots and enemies can cross them. The normal flight area returns when the camera levels out. **Penthouse Funk** climbs at 0:44.8, **Neon Fire Escape** dives at 1:22.1, **Radio Freefall** drops again at 1:59.5 and **Electric Slide** climbs back at 2:36.8. The passenger tram and the cables beyond the running lights are scenery. Dodge the striped platforms and watch for a short backward scroll after each descent.

Watch the City patrols for four cues.

- **Taxi Cab** shows two yellow chevrons, changes lanes and fires straight ahead from its new lane.
- **Power Plugs** mark a dashed line between them. Break either plug or fly around the ends before the line turns solid cyan. Both plugs also fire down their lanes.
- **Boom Box** fires an expanding ring of bullets. Slip through the opening on its left.
- **Mix Tape** records one second of flight. Red brackets close on the first point for 0.8 seconds. Move off the dotted trail before a hostile shot retraces it. Destroy the tape during the countdown to cancel playback.

Six striped turnstiles sweep across the route starting in **Penthouse Funk**. The padlock marks indestructible terrain. Fly around the glowing tips or wait for an arm to swing past. The arms block ordinary shots from both sides.

Metro Cars and Ticket Meters shoot straight down their lanes. Signal Bots and Road Cones aim at you. Broadcast Bots send weaving pairs. Roller Skates and Neon Arrows fire comets. Disco Stars and Pinwheel Fans hide a slower comet between two faster shots.

Run `python3 -B ArtSource/ElectricCity/city_poses.py` on macOS after editing the patrol SVGs. Keep the twelve-frame rows in the same order as `enemyRows` in `ElectricCity.asset`.

In **Last Tram Home**, fly into the rooftop kitten’s bubble to rescue it. In **Blackout Arcade**, shoot the courier on the center lane and collect the black Prism with the rainbow rim. Its color is fixed. When the switchbanks fill the screen with shots, press Prism Release. Spectrum Break removes visible hostile bullets and awards 10 points per bullet. The HUD shows the points you actually earned. The Switchmaster brings its second bank of coils online at half health. At the **Live Grid**, move away from the dashed paths before the Grid Conductor energizes the lightning.

## Pinball Paradise

The starfield, illustrated backglass, wire ramps, score reels and lower apron scroll at five speeds. The brass wheels behind the wire ramps turn in opposite directions. These layers are decorative. The bright running lights mark the edges of the playable lanes on climbs and dives.

Watch for winding strings of Hot Quarters and diving Chrome Comets. A Pin Wizard spins two balls around his hat before launching them high and low. Ball Hogs pull loose pinballs in and spit them back in a spread.

Shoot a steel ball to turn its rim turquoise. It flies back toward the enemy for 2¼ seconds and can hit one regular attacker. Aim just above or below its center to change the return angle. Shoot all three drop targets in a bank for a 500-point finish before Groove.

Bumpers shove you aside. Watch the warning lights before a flipper swings and dodge the striped spinners. Magnets draw you in before they push you away. Follow the running lights through the diagonal lanes.

King Bumper appears at 1:50. At 2:55 the table dims for **Multiball**. On each of four calls, five balls fan out on Easy, six on Normal and seven on Hard. The gold rings shrink for 1.4 seconds while the balls are safe. Shoot or dodge them as they break formation. Lucky Sevens takes over the table at 4:00.

## The Haunted Drive-In

Fly through transparent ghosts. Your shots pass through them too. Watch for the bright eyes before the Boo Crew turns solid and can fire. Some formations take turns becoming solid as they cross the screen. An Usher’s flashlight can bring a ghost into play early. Destroy the Usher to cut the light. Phantom Cruisers flash their headlights before charging.

When a Scream Crawler shivers, the yellow dashes mark its lunge. Slip across that line before it springs. Double Vision’s 3D glasses fire a red and blue beam that opens vertically as it travels. Move above or below the glowing ends after the lenses flash.

Dodge the green saucer rays and bomb the jumping bikers and popcorn buckets. Each bucket throws five kernels. Watch for the outer pair to fall first. The signs, tall speakers, floating cars, film strips and rising claws block both sides’ shots. The striped asphalt, short speakers along the curb, parked cars and movie screen are scenery.

In **Dead Man’s Curve**, follow the marquee lights through two 45-degree climbs and dives. The gap tightens from 340 to 240 pixels on the return. Both walls damage you on contact and catch incoming fire.

Aim for the Spectral Projector’s lens at 1:50. Its green beam also exposes ghosts. When a movie frame stops near you, watch the countdown ring and dodge between the sparks as it bursts. At 2:46 **Double Feature** alternates solid rows every second. The rows swap at 3:10. At 4:00 the Reel Monster breaks through the screen. Its head fades as it takes damage. It fires paired frames, fans out spinning fangs, then strikes with a claw. Follow the dashed warning and slip through the claw on its transparent return.

The 5:19 track *The Haunted Drive-In* plays at roughly 131 BPM. Ghosts follow a separate 120 BPM combat clock so replays and muted play keep the same timing. Use their eyes to time your shots. Editable art lives in `ArtSource/HauntedDriveIn/`.

## Saturn’s Roller Disco

Follow the staggered Meteorites through **Stardust Shuffle**. Moon Boots flash two chevrons before changing lanes. Dodge the second shot from Twin Suns on the same line as the first. Black Holes swallow sparks and bounce shots off the rims. Quasars fire pairs of accelerating comets. Vinyl Vortex spins six shots outward. Stay clear of the lit edges of the satellites, meteors and speaker towers. Both ends of a pulsar can hit you.

Rocket Skate enters at 1:50. Its armor limits cumulative damage over the first 15 seconds on Normal. Missed shots leave room to catch up with a later burst. The skate starts retreating after 17.5 seconds.

Follow the illuminated rims through **Cassini Division**. Three long dividers split the track. The wide opening goes below, above and below again. The tight opening is on the opposite side each time. Start moving toward the next diagonal before the divider leaves the screen. The planet rings and the purple rink behind you are scenery.

Saturn Ascendant arrives at 4:00. Watch her lips for a moon or a star. The moons arc down across the rink. The stardust fan leaves a gap along your position at launch. The 5:14 track *Saturn’s Roller Disco* plays with the rink lighting set to 120 BPM. Editable art lives in `ArtSource/SaturnDisco/`.

## The Sun Factory

The 24 flyers range from the 68 px Sun Spark to the 160 px Solar Forge. The 196 px observatory is the largest regular enemy. Each type has its own size and a solid core half the sprite width. Each shooter keeps its projectile shape and size across attack patterns. The bright centers of stars, crescents, lances, crystals and molten drops have hit radii from 4 to 10 px.

The white dome takes its shape from the [Inouye Solar Telescope](https://dkist.data.nso.edu/). Watch the aperture. When the gold ring around the aperture contracts, move clear of the dashed line before the ray fires. Bomb the dome or hit it with Groundwave. Floor vents cast fireballs in an arc. Watch where they come down.

Watch the yellow dashes along the pressing line. They show the next stroke for one second. Line up with the gap between the jaws, then look past it for the next molten pour or flare vent. The cable above a magnet is safe. Its cargo can hit you and stop shots from either side.

Kiln Imp arrives at 1:54. His grate launches a flare along the dashed arc. Watch for cracked cinders that bounce once and an aimed shot on alternate volleys. Four burners light up in a new order on each pass, first on the floor and then on the ceiling. Each dashed line marks the full reach of a jet. Slip between the burners or move to the opposite edge. After the fight, follow the gold conveyor rims through the 45° turns. Patrols weave across the moving belt and split around furnace wheels. Both ends of each wheel are hot.

Lady Sol arrives at 4:00. On Normal, plan for at least 28 seconds of fighting even at full power. Slip through the widening spaces in her turning fire rings. When she puckers her lips, watch for a glowing heart. It aims at your lane when she blows the kiss. If it misses, it bursts after 2.25 seconds into a hollow heart of 18 smaller kisses. Slip through the leading gap and plan your exit before the far side reaches you. The two streams of blue darts weave across each other as they fly. Watch for the gold rings closing around two dark suns. Each disc breaks into a fan of crescents, leaving a gap between the fans. Starbursts along the floor or ceiling mark the next diagonal meteor shower. Her paired flares race along the dashed arcs. The white wave runs inside each hot band. Stay between them, then move to the far side of the plasma sweep before it reaches the center. The stage uses *Garden Groove* as a temporary loop. Editable art lives in `ArtSource/SunFactory/`.

### Normal pressure check before the projectile changes

The seed 1971 campaign replay reached the Factory at Power 3 with three kittens. Starting every ten seconds from 0:00 through 3:40, allow two seconds to reach each combination of X = 130, 220 or 380 and Y = 72, 216, 360, 504 or 648. Hold Fire and Bomb without steering for ten seconds. Exclude entries that took damage on approach, missed the target or still had protection. Measure time to the first hit or forced lane change.

| Heroine | Valid entries | Median | Survived ten seconds |
| --- | ---: | ---: | ---: |
| Glam Rock | 195 | 1.53 s | 0 |
| Disco Queen | 232 | 1.87 s | 1 |
| Space Racer | 165 | 1.32 s | 0 |

## Inside the Prism

The Cut Door, Mirror Gallery and Blind Iris bring back the five Prism colors before the Heart of the Prism. Thirty illustrated acts share twelve-frame pose rows in `PrismCast.svg`. Match the row order to `PrismShots.svg` and `InsideThePrism.asset`. The first Fuzz King introduces the six-spoke record wheel. Mirror Cat banks a laser off the rails, Disco Ray splits the reflection, and Palm Hex leaves an opening between portals. Lux Stag and Prism Plume cross two paths. Amber warnings lock for 54 ticks before a 16-tick strike. The larger pinballs can rebound four times. Corona weaves orbiting crystals and rotating spokes between paired diamonds during Double Exposure. During the finale the Hollow Sun rises as a pyramid and splits the light into seven rays. The fan reverses between sweeps. Follow its dark wedge through garden wreaths, pinball rebounds and orbiting crystals. Editable art lives in `ArtSource/InsideThePrism/`.

The iris at the right edge locks onto the pilot every 4.2 seconds outside boss fights. Move off the amber line before its 0.9-second warning ends. The shot follows the marked path even if the pilot changes direction.

### Normal pressure in the Prism

`Tools/Playtests/PrismSolos.json` holds a full Normal Practice input track per heroine. Run `PrismSoloClearsOnNormal` to replay them. Each starts with Power 2 and a Star Lance. For the stationary sample, branch from each track every ten seconds from 0:00 through 3:50. Use the Factory's fifteen positions and two-second approach, holding Fire and Bomb. Count the first hit or displacement of four pixels. Exclude damaged or protected arrivals and approaches that miss by more than three pixels. The desktop simulation used seed 1975.

| Heroine | Valid entries | Median | Survived ten seconds |
| --- | ---: | ---: | ---: |
| Glam Rock | 181 | 1.32 s | 0 |
| Disco Queen | 223 | 1.50 s | 0 |
| Space Racer | 193 | 1.32 s | 0 |

## Boss Revue

| Side | Slot | Stage | Mid-boss | Finale | What to watch |
| --- | ---: | --- | --- | --- | --- |
| A | 01 | Midnight Garden | Sunbud | Solar Bloom | Drifting seeds and pollen |
| A | 02 | Chrome Canyon | Rail Warden | Switchyard Warden | Sweeping press and gear |
| A | 03 | The Great Balloon Race | Gale Guppy | Baron Bellows | Reversing wind and a swinging gondola |
| A | 04 | The Sky Is an Ocean | Tidekeeper Ray | Madame Inkwell | Striking arms and ink |
| A | 05 | The Electric City | Switchmaster | Grid Conductor | Charged lanes |
| B | 06 | Pinball Paradise | King Bumper | Lucky Sevens | Bank shots, bumpers and flippers |
| B | 07 | The Haunted Drive-In | Spectral Projector | Reel Monster | Projector beam, bursting frames, fang fans and reaching claw |
| B | 08 | Saturn’s Roller Disco | Rocket Skate | Saturn Ascendant | Orbiting moons, lunar lobs and stardust fans |
| B | 09 | The Sun Factory | Kiln Imp | Lady Sol | Flare arcs, furnace jets, molten ricochets, fire rings, kisses and plasma sweeps |
| B | 10 | Inside the Prism | Corona | The Hollow Sun | A sweeping rainbow fan |

Each boss wave sets health and `minFightTicks`. On Normal, minimum fight times range from 7 to 15 seconds for mid-bosses and 16 to 29.5 seconds for finales. Easy reduces both health and minimum time by 10%. Hard increases both by 10%. The limit applies to cumulative damage, so a burst can make up for earlier misses.

Finales change at two-thirds and one-third health. Each later slot shortens the main gesture cycle by eight ticks. Easy adds 34 ticks to that cycle and Hard removes 34. A volley fires an extra aimed shot on alternating beats. The three difficulty settings also change the spacing, warning time and number of bullets. Protection after a hit tapers from 177 to 150 ticks on Easy, 118 to 100 on Normal and 109 to 100 on Hard. The combat clock runs at 60 ticks per second.

Each stage’s `BossFaces.svg` uses a centered 256-unit window over the 320-unit portrait. The first four rows animate the mid-boss, followed by four for the finale (tease, glare, triumph and alarm). Each row moves from neutral to full expression across five columns. A gesture lasts 100 combat ticks, including a 30-tick ease at either end. Alarm holds through defeat.

The Balloon Race keeps its finale on a separate sheet. The Baron’s goggles and balloon are on the body cel. Export `BaronFaces.svg` alongside `BossParts.svg` for the animated face. Each row contains five poses. The rows show the wink, inhale, gust, snarl, laugh, wince and panic, in that order.

Each stage’s editable `BossParts.svg` strip contains five square cells in body, crown, attack, detail and support order. Export it with the existing SVG tool, for example `swift ArtSource/MidnightGarden/export_svg.swift ArtSource/SkyOcean/BossParts.svg Assets/_Game/Levels/SkyOcean/Art/BossParts.png`.

## End of a run

Losing the last campaign heart keeps the flight HUD visible through the explosion. The scorecard then shows the final score as the heroine’s signal cuts out and the DJ keeps playing. When the animation finishes, **Main Menu** is selected. Press Right and Enter or D-pad Right and controller South to **Retry Level**. **Continue** on the main menu resumes a saved stage entrance. There is no separate continue prompt after a defeat.

Run **GardenMenuFlowTests.CampaignFailurePreview** in the Unity Test Runner’s PlayMode tab to see the vignette on a disposable checkpoint. Edit **Signal Seconds** on `ShortGardenArt.asset` to change its duration. The [receiver and alien artwork](../ArtSource/Failure/SignalLost.svg) exports at 1024 × 512 with transparency to `Assets/_Game/Failure/SignalLost.png`.

Clearing the campaign saves the result before the sunrise, disco blackout and closing sleeve. The final track continues at the menu mix. Use Enter or controller South to skip from either shot or leave the sleeve. Both paths open **Victory**. Single-stage clears go straight to **Victory**. Press again to **View Stats**. The stats screen offers **Main Menu** and **Retry Level**.

### Preview and edit the ending

Run **GardenMenuFlowTests.CampaignEndingPreview** in the Unity Test Runner’s PlayMode tab and watch Game view. It uses a disposable Disco Queen checkpoint and fast-forwards the final encounter. The ending plays in real time. Use **CampaignEndingControllerExit** to exercise the ten-stage route and controller exit.

In `ShortGardenArt.asset`, **Ending Seconds** sets the sunrise, blackout and sleeve roll in seconds (X, Y, Z). Leave **Credits** empty to display the ten stage titles in campaign order. Adding role and name pairs replaces the track list.

The prototype DJ, mirror ball, dancer, exit sign and dawn rays live in [LastDance.svg](../ArtSource/Ending/LastDance.svg). Export at 1024 × 1024 with transparency to `Assets/_Game/Ending/LastDance.png`. Keep the cell bounds aligned with `CampaignEnding.cs`. The orbits, Earth, sun, cage and crowd reuse the opening atlas.

## Arcade

Open **Main Menu → Arcade** to play a lesson, review local results or start a challenge. Flight School and the challenges leave the campaign checkpoint and its 1CC eligibility alone.

- **Flight School** uses live controls for steering, fire, bombs, Prism cycling and release, grazing and vinyl. Press Pause to skip. Replay it at any time.
- **Records** shows stage bests and the top five one-credit campaign clears for each difficulty. Choose **Next Difficulty** to switch tables. Open **Achievements** to browse 40 local Campaign goals in eight pages. The counter shows how many you have earned. Older clears count wherever the saved data proves the requirement. Ranked scores require a verified no-retry finish.
- **Score Attack** shows campaign unlocks on the same two-row album grid as Practice. Pick a stage, heroine and difficulty. Cancel from heroine selection to return to the same sleeve. Check the table before starting a single attempt.
- **Boss Revue** opens all twenty encounters as individual practices. Choose a side, stage, opponent, heroine and difficulty. Everyone starts at Power 1 with three hearts.
- **Boss Rush** opens after a campaign clear. Fight Solar Bloom, the Switchyard Warden, Baron Bellows, Madame Inkwell, the Grid Conductor, Lucky Sevens, the Reel Monster, Saturn Ascendant, Lady Sol and the Hollow Sun in order. Health, Groove and score carry across all ten fights.

Each challenge starts with three hearts, Power 1, no kittens and no Prism charges. Finishing or losing posts the score. **Restart Attempt** always starts over, including from the first boss in Boss Rush. Abandoning an active attempt from Pause posts nothing. The top five scores per mode and difficulty live in `Arcade.es3`, with a separate Score Attack table for each stage.

In Canyon and Ocean, match the small cyan or violet badge above an enemy with the finishing Prism attack for a 500-point bonus before Groove. The marked formations also fall to ordinary attacks.

## Practice a level

In the Unity Editor and development builds, all levels are available in Practice immediately. This shortcut leaves saved unlocks and Score Attack eligibility unchanged. Release builds use the campaign unlock rules below.

Open **Main Menu → Practice** to browse up to two rows of five sleeves. Move left or right through campaign order and up or down between rows. Down from the last available sleeve in a column reaches Back. When the record slides out, you’ll hear up to six seconds of the first assigned track. Moving away or leaving the grid fades the preview out. Select a cover, pick your heroine’s record, then choose **Easy**, **Normal**, or **Hard**. A level unlocks on its first campaign visit, including arrival through Continue. Unlocks persist after quitting or finishing the campaign. A fresh profile opens its first level by choosing Play. Older checkpoints recover the preceding stages. For campaigns completed before unlock tracking, revisit each level once if the checkpoint has already been cleared.

Every attempt starts with zero score, three hearts, and no kittens. Midnight Garden starts at Power 1. The other levels start at Power 2 with one charge. Canyon grants cyan, Ocean and Inside the Prism grant violet, and Balloon Race, City, Pinball, the Drive-In, Saturn and the Factory grant amber. The difficulty menu previews the effect for your chosen record. Normal uses campaign attack timings. Easy makes the intervals between enemy volleys 25% longer, and Hard makes them 20% shorter. Retry restores the same kit and difficulty. Results show the current attempt and offer **Practice Levels** to choose another.

## Quit at a stage boundary

Clearing Midnight Garden writes the next stage entrance before the Garden results appear. Once the screen says **Checkpoint saved**, choose **Quit Game** or close the player. Relaunch and choose **Continue** to start Chrome Canyon with the same heroine and previous score, hearts, Power, Prism type, charge count and surviving kittens. Clearing Chrome Canyon saves The Great Balloon Race, beating Baron Bellows saves The Sky Is an Ocean, and clearing the Ocean saves The Electric City. Clearing the City saves Pinball Paradise. Beat Lucky Sevens to save The Haunted Drive-In, the Reel Monster to save Saturn’s Roller Disco and Saturn Ascendant to save The Sun Factory. Lady Sol saves the entrance to Inside the Prism. Retry uses that same entrance. A fresh Play run keeps the previous checkpoint until it earns a new one. Clearing the final stage removes the checkpoint. Short Garden, Prism Test and the scenery tour use separate development routes.

**Achievement rules.** Encore covers the final stage and campaign completion. Higher difficulty clears earn the lower difficulty awards. One Night Only and Live and Uncut use the same no-retry rule as ranked scores. Extended Mix counts three consecutive stage clears and resets on a retry or replayed entrance. Complete Discography tracks each stage independently across runs. B-Side and Can’t Touch This count from the stage boss’s entrance until its defeat. Solo Performance requires starting and finishing the stage without ever having a kitten. Full Spectrum combines a green pickup with one release of each special color in the same campaign. Platinum Record requires the other 39 achievements.

Only live Campaign play earns awards. Pickups and combat feats save on pause, defeat, stage clear, backgrounding or normal quit. Clear challenges require a successful stage finish. Practice, Arcade challenges, demos and developer replays are excluded.

The desktop profile keeps its current checkpoint and local Campaign clear history in `Campaign.es3`. The first live Campaign clear of Midnight Garden awards First Light on its results screen. Stage retries share the same run ID and each stage keeps its first recorded clear. Play starts a new run ID. Start a fresh Campaign to earn local records if your checkpoint predates run IDs. A development player can use `SPACE_GIRL_SAVE_DIRECTORY` for a scratch profile. Replays without an explicit scratch directory use the `Replay` subfolder.

## Playtest artwork

See [Art and stage handoff](ArtAndStageHandoff.md) for how to supply art, level sketches, and wave charts, and how to preview the joins across all five Garden panoramas.

### Replace a stage soundtrack

1. Import your track into `Assets/_Game/Levels/<stage>/`. Select the matching Campaign Stage asset, for example [ElectricCity.asset](../Assets/_Game/Levels/ElectricCity/ElectricCity.asset).
2. In **Music Playlist**, replace the track in slot 0 with your clip. Add and reorder slots for multiple tracks. Level entry and retry start the first clip. The list skips empty slots and loops. Clear all slots for silence.
3. In stages 2–6, set **Scenery → Lighting Bpm** to the song’s tempo. The disco lights follow the stage clock. Zero turns the light show off. **Skyline Pulse** uses the audio playback position and stays steady with **Reduce Flashes**. When changing the City song, clear **Skyline Beat Times** to use the new tempo or supply playback times every 32 beats for a track with tempo changes. Enemy timing is independent of the music.

4. Assign **Boss Music** for a single looping track from the moment the boss enters. Leave it empty to keep the playlist playing. Pause and results lower the mix. Retry starts the opening track again. Practice previews always use the stage playlist. Put a theme shared between stages in `Assets/_Game/Audio/` so the demo audit can include it without pulling in another stage.

For new music, use a clean loop without trailing silence. The chart above gives the target length to the boss for each stage. The Great Balloon Race uses a 5:14 track at roughly 136 BPM. Ocean uses the 5:59 version of *The Sky Is an Ocean* with lighting set to 136 BPM. The 4:00 version of *The Electric City* uses 130.3 BPM and measured beat times for the skyline. The four-minute Pinball Paradise theme drives the cabinet lights at 128 BPM. The six-minute *Inside the Prism* track accelerates from roughly 139 to 148 BPM. The stage lights run at a fixed 143 BPM. Boss fights vary in length, so the theme must loop until results or retry.

### Edit stage art

The campaign palettes use the following reference colors. Keep the pilot, HUD, pickups and projectile colors consistent across stages.

| Stage | Palette | Backdrop | Scenery | Terrain | Enemy colors | Accent |
| --- | --- | --- | --- | --- | --- | --- |
| Midnight Garden | Jade Moon | `#041f26` | `#12564e` | `#39a58d` | `#ff765a` and `#ffd438` | `#c3ffcd` |
| Chrome Canyon | Copper Furnace | `#401a23` | `#99412d` | `#c78055` | `#30f8ec` and `#ffcc47` | `#fff3b0` |
| The Great Balloon Race | Sunset Grandstand | `#38225e` | `#995691` | `#231751` | `#ff3139` and `#ffca49` | `#43ffe6` |
| The Sky Is an Ocean | Daybreak | `#136794` | `#52aece` | `#96dfdc` | `#ff6047` and `#5e32b9` | `#fff6ae` |
| The Electric City | Neon Boulevard | `#100824` | `#391271` | `#9761f2` | `#29ffd7` and `#ffa72d` | `#ffff89` |
| Pinball Paradise | Burgundy Backglass | `#260f2d` | `#5e112e` | `#f4aa37` | `#ef304c` and `#43ffe6` | `#ffefc5` |
| The Haunted Drive-In | Twilight Matinee | `#120e32` | `#473064` | `#ffbf43` | `#ff416b` and `#4dffda` | `#cafff9` |
| Saturn’s Roller Disco | Stardust | `#090837` | `#361674` | `#ffb829` | `#ff507f` and `#62fff0` | `#fff9ca` |
| The Sun Factory | Liquid Gold | `#141622` | `#512954` | `#ff9225` | `#ff4148` and `#66ffe4` | `#fff3b5` |
| Inside the Prism | Blacklight Vault | `#06040f` | `#432a80` | `#e63583` | `#64fff1` and `#fadd5b` | `#fffaff` |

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

In Prefab Mode, hide **Menu overlay** and show **Flight HUD** to inspect the base bands. Start **Play** from Boot and select a record to preview the counters and ribbons. `UI/GardenMenu.Hud.cs` uses the tile sheet exported from [SunsetVinyl.svg](../ArtSource/UI/SunsetVinyl.svg). Notices temporarily replace the bottom ribbons. Graze points replace the upper right ribbon.

The menu uses [gold vinyl](../ArtSource/UI/GoldRecord.svg) behind the cast. The results portraits use [black vinyl](../ArtSource/UI/Record.svg). Keep each disc square when composing the text-free backgrounds. The results card combines the selected heroine’s portrait with [Scorecard.svg](../ArtSource/UI/Scorecard.svg). `UI/GardenMenu.Results.cs` positions live stats, loadout and actions over those layers. Left and right move between actions. Up and down still work.

The heroine carousel uses three equal square panels in `Levels/MidnightGarden/ShortGarden/Sleeves.png`, ordered Glam Rock, Disco Queen and Space Racer. Its backdrop and disc share the [Practice](../ArtSource/UI/Practice.svg) and [Practice vinyl](../ArtSource/UI/PracticeVinyl.svg) designs. Keep the heading, difficulty, abilities and [Play button](../ArtSource/UI/PlayButton.svg) caption in the localization catalog.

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

In Test Runner, run the **SpaceGirl.EditorTests** Edit Mode assembly. Replay tests exercise tick-stamped movement and weapon commands, including hits, safe gaps, bomb kills and clean resets. Full-stage tests cover a starter-kit Solar Bloom clear, island contact and shot blocking, kitten support and loss, and continuous parallax over more than thirty screens. Prism tests exercise Power 3, charges and moving fire origins. The Input System fixture exercises keyboard and gamepad bindings with synthetic devices. Run **SpaceGirl.PlayModeTests** for the Boot → Play → Pause → Main Menu → Play route on both device types. The uGUI tests also exercise pointer clicks, Cancel and initial Continue focus. Campaign Edit Mode tests read the stage order from the Boot scene, clear all ten finales, check carryover and retry state, and spend one collected cyan charge against the two low batteries. Starter-weapon tests also clear Canyon and both Hollow Sun phases. The finale runs on Easy, Normal and Hard with no charges or kittens.

For desktop review, launch the development player at 1280 × 800. Check short taps, reversals and diagonal flight on a physical controller. Hold each weapon, collect Power, pause, return to the menu and play again. Hold 0 during flight and check for one capture. At ultrawide resolution the combat area should keep the same proportions and the HUD should remain inside it. Record hardware, build size and any timing or readability issues with the playtest.

To repeat the recorded ten-stage flight on macOS, run this command from the project root after building. Press Enter on **Play** and again on **Next Level**. The development player replays movement and weapons through the same input contract used for live flight. Launch the app normally for manual control.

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
