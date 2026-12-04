# Unity Top Down Shoot 'Em Up

A top-down shooter game inspired by the classic arcade game 1942, created in Unity.

## Features

- Parallax scrolling background
- Player-controlled aircraft with shooting capabilities
- Modular weapon system
- Enemy aircraft with various flight patterns
- Ground enemies with projectile attacks
- Power-ups with limited durations
- Boss battle
- Health and fuel system with UI

### Extra lives and the UNIFRANZ plane

- The player starts with **3 extra lives**. When health reaches zero, one
  life is spent and the ship comes back with a short blinking invulnerability.
- A **UNIFRANZ banner plane** crosses the arena every few seconds. It does not
  shoot back: shoot it down (30 HP) to earn **+1 life**.
- Every enemy you destroy gives **+5 fuel**, so staying aggressive keeps you
  flying.
- Enemy planes **aim at the player** and their shots only hurt the player;
  friendly fire between enemies is disabled, and your shots only damage
  enemies.

### UNIFRANZ letters and the final boss

- Destroyed enemies randomly drop one of the **U N I F R A N Z** letters as a
  falling pickup (the HUD at the bottom shows your progress).
- Every letter unlocks a **different weapon** (triple shot, rapid fire, heavy
  shot, homing missiles, fan shot, twin shot and more).
- Weapons use **sprite-based shots**: fire-streak bullets, starburst muzzle
  flashes and smoke explosion impacts (each letter's weapon has its own set).
- When you collect all eight letters, the **big enemy plane appears as the
  final boss**.
- Each letter **drops only once**: if you miss it, it will not appear again.
  Missing letters costs you a star on the results screen.

### UNIFRANZ allied drones

- Press the **ALIADOS [Q]** button on the HUD (or `Q` / `E`, or the left shoulder
  on a gamepad) to call in UNIFRANZ support drones. You get **2 charges per
  level**.
- Against small planes and alien minions **2 drones** arrive; while a final boss
  is on screen **4 drones** arrive.
- They fly in from below, line up in a **V formation**, then disperse on their
  own and hunt the **big plane / alien ship** (or the nearest enemy), firing
  plasma orbs.
- Each drone survives exactly **3 enemy shots**. Alien minions can target them
  with their red rays, so the drones draw fire away from you.

### Results screen

- Defeating the final boss pauses the game and **always** shows a results
  screen with the final score and 1–3 stars based on the lives you finished
  with.
- **3 stars** (2+ lives left and all 8 UNIFRANZ letters collected) also award
  the **“la papa” trophy**; 2 stars for 1 life left and 1 star when you finished
  with none. Missing any letter lowers the rating by one star (minimum 1).
- Buttons to **retry the level** or **return to the lobby** (`R` / `L` also
  work).

### Time of day by level

- The game has **three levels**: level 1 is **day**, level 2 is **afternoon**
  and level 3 is **night**.
- Each level loads its own map from `Assets/Resources`: level 1 uses
  `ForestBackground`, level 2 uses `SantaCruzBackground` (the
  `SantaCruz_Nivel2` artwork) and level 3 uses `ElAltoBackground` (the
  “Batalla nocturna en El Alto - La Paz” artwork). The map is listed in
  [`LevelTheme.cs`](Assets/_Project/Scripts/LevelTheme.cs) and scrolls
  infinitely under the action.
- Destroying the boss at the end of a level shows **“NIVEL X COMPLETADO”** and
  moves on to the next level (automatically after 3 seconds or with the
  button), keeping the score and lives.
- The **final level** ends with the star results screen.
- The camera is clamped to the tiled battlefield, so it never flies out of the
  map.

### Level 3 – El Alto and Godzilla

- The level opens with a **city-wide screen shake** and neon explosions while
  the **UNIFRANZ drones arrive to help** (free, no charges spent).
- **Godzilla** is the boss: he is several times larger than the player plane
  and patrols **from right to left**, shaking the screen with every step.
- His attacks:
  - **Atomic ray:** while charging, the city gets **darker and darker** and
    Godzilla moves to the **center of the screen no matter what**. When the
    ray fires, the beam **glows**, the night brightens and the screen flashes.
  - **Neon fan:** a wide spread of purple energy shots.
  - **Shockwave:** a radial burst with a neon ring and a heavy screen shake.
- Godzilla falls after exactly **120 player shots**. Drone shots only count
  occasionally so the player still has to do most of the work.
- If **Godzilla destroys one of your drones**, the drone explodes with the
  purple neon effect and **drops a UNIFRANZ letter** where it fell.
- During the boss fight, the squadron receives **automatic reinforcements**
  every few seconds, and the manual **ALIADOS [Q]** button keeps working.

### Debug shortcuts (optional)

- In the level picker, keys `2`–`5` also jump straight to that level.
- Launching the game with `-level 3` skips the menu and starts level 3.
- Adding `-boss` makes the boss appear after the first kill (useful to test
  the fight quickly).
- `-showboss` makes the player invulnerable and jumps directly to the level
  boss after a few seconds.
- These command-line shortcuts only affect the **first** run of the process.
  After using **VOLVER AL LOBBY** the menu behaves normally (no forced level 3).

## Dependencies

To use this repository, you'll need to have the following dependencies installed:

- [DOTween (Free Version)](https://assetstore.unity.com/packages/tools/animation/dotween-hotween-v2-27676)
- NEW Unity Input System
- Unity Splines Package
- TextMesh Pro

DOTween is used for creating animations and tweening effects in the game, while the Unity Input System provides a more streamlined way of handling user input. Unity Splines is used
for enemy flight paths.

## Installation

To get started with the Shoot 'Em Up game development tutorial series, create your own URP project in Unity and follow along with the video. This repository will serve as a reference for anyone who gets stuck, or if any mistakes are found in the video recording. Once you have created your project, be sure to install the dependencies listed above.

## Contributing

If you find a bug or would like to contribute to the development of this repository, please feel free to submit a pull request. We're always looking for ways to improve the tutorial series and make it more accessible to developers of all skill levels.

[**Watch the tutorial video here**](https://www.youtube.com/watch?v=XzgTl6MPz-E)

You can also check out my [YouTube channel](https://www.youtube.com/@git-amend?sub_confirmation=1) for more Unity content.
