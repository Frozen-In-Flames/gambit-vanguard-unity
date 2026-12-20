# Gambit Vanguard, Unity rebuild

Developed by Aries Drake Hilton.

Tactical chess where a capture drops both pieces into a 1v1
first-person arena duel. Win the duel as attacker and the capture
stands; lose and your piece falls. Defender holds the square if the
45 second duel clock expires. The duel winner picks one of three
perks, and the perk stays with that piece for the match. Match ends
when a king falls in a duel.

This is the Unity rebuild of the game first rebuilt inside the
Polyglot Procedural Engine (v3.38.2). Same rules, weapons, perks,
and campaign data. The indie original is preserved as-is; this
build adapts it, never replaces it.

## How it is built

- `Assets/GambitVanguard/Scripts/GambitCore.cs`: pure C# rules,
  no UnityEngine dependency. Board, legal moves (pawn double step,
  capture diagonals, promotion; no castling or en passant, matching
  the Polyglot build), capture-to-duel flow, perks, campaign
  chapters, opponent AI move choice, duel stat scaling.
- `Assets/GambitVanguard/Scripts/GambitGame.cs`: one bootstrap
  MonoBehaviour builds the whole game procedurally at runtime:
  board, pieces, arena, pillars, projectiles, HUD. Zero imported
  asset files. White pieces are white, Black pieces are black, on
  the board and in the duel.
- `Assets/Scenes/Main.unity`: single scene, one GameObject with
  the bootstrap component. Open the project in Unity 6000.0 and
  press Play, or build for WebGL/Android/standalone.

## Content

Weapons: Pawn Pulse Carbine, Knight Volt Scattergun, Bishop Chrono
Beam Railgun, Rook Heavy Fortress Mortar, Queen Twin Plasma
Repeater, King Imperial Gilded Hand-Cannon. Perks: Nanite Plating,
Hyper-Chamber, Hollow-Point Rounds, Kinetic Thrusters, Vampiric
Core, Extended Capacitor. Campaign: Chapter I The Ivory Bastion,
Chapter II Crimson Citadel, Chapter III Void Grandmaster, with
enemy HP, fire rate, speed, and AI aggression scaling per chapter.

## Controls

Board: click or tap your piece, then a highlighted square.

Duel, desktop: WASD or arrows move, mouse drag or Q/E turn,
Space fire, R reload.

Duel, touch: two virtual joysticks side by side. Left WALK stick
walks and strafes (analog). Right AIM stick, beside WALK and left
of FIRE, turns at an analog rate and pitches the view. Hold FIRE,
tap Reload. Walk, aim, and fire work at the same time, each
tracked by its own touch.

## Verification

Headless compile and rule tests, Dec 20, 2026: both C# files
compile under .NET 8 (Unity layer against API stubs in `Tests/`,
core with no stubs), 18 rule checks pass, 0 fail: setup, pawn
double step, knight moves, blocked bishop, quiet moves,
capture-to-duel, attacker takes square, perk draw and pick, AI
move, weapon/perk/campaign data parity, 45 second clock, timer
defender holds, promotion.

## Honest limits

Built Dec 20, 2026 without a Unity Editor in the build
environment, so no WebGL player build and no in-Unity capture
exist yet. Proof images and video in `proof/` are layout proof
renders of the scene design, labeled as such, not Unity captures.
The project is complete source ready to open in Unity 6000.0 or
Unity Spark; first Play session and WebGL build are the next
verification step. Single player against the Grandmaster AI. No
castling or en passant.

## Unity Spark

Prepared for Aries Hilton's Unity Spark closed beta seat
(20,000 promo credits, expiring Jun 7, 2027). Import this project
in the Spark editor to run and extend it with Spark credits.

## v0.2.0 Unity-native improvements

Built and captured on Azure with Unity Editor 6000.0.64f1 under
Unity Personal. Real gameplay video in the v0.2.0 release:
board moves, capture duel, projectile fire, perk flow, 527 frames
at 30 fps, 17.6 seconds.

- Lighting: warm directional sun with soft shadows, ice-blue and
  fire-orange accent point lights, trilight ambient, exponential
  fog, HDR camera, dark graded background.
- Materials: Standard-shader material asset in Resources so the
  shader ships in the player; metallic and smoothness per part,
  emissive bases, crowns, highlights, and projectiles.
- Particles: procedural burst effects on projectile hits and
  player damage, zero particle assets.
- Audio: synthesized procedural clips for select, fire, hit, and
  hurt, zero audio files.
- Animation: selected piece hover and turn, idle piece bob,
  pulsing move highlights, camera shake on fire and damage.
- Capture: RenderTexture frame capture driver plus editor
  playmode capture entry, used for the proof video.

Linux player build is attached to the release as a tar.gz.

## v0.3.0 Fun, balance, and polish

- Balance: enemy damage and spread now scale by chapter (Chapter I
  enemy damage 0.62x with 2.8x spread, Chapter III 0.95x with 1.7x
  spread), enemy fire has burst discipline with a breathing pause,
  a 0.9 second duel-opening grace, and range-keeping movement.
  Stationary pawn-versus-pawn melt is gone; dodging and cover pay.
- Fixed: on AI-initiated captures the player now fights as their
  own White piece (defender holding the square), not as the Black
  attacker. Turn order after duels and perk picks is correct for
  both initiators. AI perk choice is scored, and AI capture choice
  prices in the attacking piece and avoids cheap King gambles.
- Dash dodge: Shift on desktop, DASH button on touch, 2.2 second
  cooldown, brief invulnerability, FOV kick, particles, sound.
- Arena: symmetric cover pillars with real collision for player,
  enemy, and projectiles; contested center health orb (+25,
  12 second respawn); health regen after 4 seconds unhurt.
- Feel: hitmarker, hurt flash, HP and reload bars, duel intro
  banner, low-HP warning, muzzle burst, victory/defeat/perk/dash/
  pickup sounds, material score and last-move highlight on board.
