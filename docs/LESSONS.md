# Lessons learnt while working on the game

What earlier work found out the hard way and what no check enforces: how the tools behave, how to prove that a change
left the valley as it was, and what was measured and tried for the frame rate. A new lesson gets a `###` section of its
own here, with the date it was found; what a check can enforce goes into a check instead (`repo-checks`,
`contract-checks`, `unit-checks`).

## Running the game and the checks

### A fresh worktree is built first

A new git worktree has no `.godot` and no built assembly, and even `./test.ps1 -List` hangs there, because it asks the
unbuilt game for its suites. The first command in a new worktree is `./test.ps1 -Build ...` or `./build.ps1`. A Godot
left over from a bare `-List` may be stopped.

### Stray Godot processes may be stopped

Nobody runs the game by hand beside an agent, so a Godot process that is left over (`Godot_v4.7.2-stable_mono_win64*`)
may be stopped with `Stop-Process`. The `.claude/hooks/guard.ps1` hook lets such commands through.

### A capture can stay alive after it saved its picture

`./run.ps1 -Capture -View NAME` writes `artifacts/NAME.png` and prints `CAPTURE: Ok`, but the Godot process sometimes
stays alive and the command hangs until its timeout (2026-11-23, 2026-11-24). What works: start the capture in its own
process, wait until the picture exists, read it, then stop the Godot processes:

```powershell
$capture = './run.ps1 -Capture -SkipBuild -View line -Seed 1'
Start-Process powershell -ArgumentList '-NoProfile', '-Command', $capture -WindowStyle Hidden
```

Never pipe or redirect the output of `run.ps1 -Capture` in Windows PowerShell 5.1 (`2>&1`, `*>`, `| Select-Object`):
Godot's harmless lines on stderr become terminating errors and the run stops before the picture is written. The status
views of the museum and the toymaker were dropped because their captures hung; the collector panels are captured with
`farm-status` and `garden-status`.

### One seed listed twice in one run shares a folder

`./test.ps1 -Suite X -Seeds 7,7` gives both cases the same label and so the same folder under `artifacts/game-tests`,
and they fail each other. Repeating a seed means running the command again, not listing the seed twice.

### Calling the scripts from an agent's shell

The PowerShell tool of Claude Code reports exit code 1 for `./test.ps1` and `./build.ps1` even when every case passed,
because the Godot import writes to stderr (2026-11-28). Read the summary line (`Hotovo za …: N OK, 0 selhalo`), or call
the script from the Bash tool as `powershell -NoProfile -ExecutionPolicy Bypass -Command "./test.ps1 -Suite a, b"`,
whose exit code is the script's. With `-File` instead of `-Command` a list such as `-Suite a, b` or `-Seeds 1, 42` is
bound as one string and the run picks the wrong suites.

### Hooks start with the next session

Claude Code reads `.claude/settings.json` when a session starts and watches only folders that had a settings file then.
The hooks and permissions written into a new `.claude` folder do nothing in the session that wrote them (2026-11-28);
test a hook by piping a sample of its JSON input into it, and expect it to run from the next session on.

### A suite runs on one seed unless it drives over generated land

Every case is a Godot process that spends most of its half minute generating the valley, so the cost of a run is the
number of cases, not the number of checks in them. On 2026-12-09 the full run had 179 cases, 4 730 CPU-seconds and
five minutes of wall time. A feature suite (a character, a panel, a save section) checks the same code on every seed,
so it now runs on one seed (`DiagnosticSuites.Seed1`, `Seed42` or `Seed7421`, spread so that each seed carries a
share); only the suites that drive over generated land or compare the generated world (track, ford, outland, route,
mainline, football, world fingerprints) keep `ThreeSeeds`. Where a place depends on the seed, `content-checks` over
seeds 1 to 300 is the sweep, and a failure on another seed is repeated with `-Seeds`, not by adding seeds to the list.

### Git hooks run the checks

`.githooks/pre-commit` builds and runs `repo`, `contract` and `unit`. There is no hook before a push: the whole
run (`./build.ps1 -Test`) is made before a task is finished anyway, and running it again on every push cost minutes
(removed 2026-12-09). `build.ps1` points `core.hooksPath` at `.githooks` the first time it runs in a clone, so a
fresh clone has them after its first build. A hook that fails is mended, never skipped with `--no-verify`.

The hook leaves CSharpier out (`-Argument '--no-format'`, 2026-12-14): Windows Smart App Control blocks the unsigned
`CSharpier.dll` on the author's machine, from a shell and from Godot alike, so `repo-checks` failed every commit on
the formatting alone. There the C# code is formatted by hand to the rules CSharpier would apply (120 columns, one
argument per line once a call does not fit); `repo-checks` without the flag still asks CSharpier wherever it runs.

### A check of the game for two keeps the second car from leading

`split-screen-checks` failed on some seeds without any fault of the game (2026-12-09): the second car took the lead
when it was put near a character (that is how `Game.Lead` works), so the keys tested afterwards belonged to the wrong
player, and on another seed the car drove over two coins that lay close together. The check now puts the cars where no
character is within reach before it divides the screen, picks a coin with no other coin and no character near it,
counts every coin that went, and asserts after each drive that the first car still leads. A check of the game for two
that puts a car somewhere puts it away from characters, or asserts who leads.

## Generating the world

### Proving that a speed-up leaves the valley as it was

The world fingerprints (`Tests/Worlds`) do not cover the visual parts of the vegetation or the road field. When world
generation was made faster (2026-11-19), exactness was proven in two ways, both temporary code that was not committed:

- the old and the new computation ran side by side and any bitwise difference was logged (used for
  `Roads.SampleField`);
- an FNV hash of every vegetation batch transform was printed as `VEGHASH` and compared with a detached baseline
  worktree at `HEAD`, on the seeds 1, 42 and 7421.

Godot's debug GodotSharp is not optimised, so hot loops are rewritten in plain floats (`FlatMath`, `FlatBasis`,
`FlatRandom`), and any reordering of float operations would move trees without a word. A rewrite of Godot maths in
generation code therefore gets a bit-exact check on random inputs in `unit-checks` (as `FlatMathMatchesGodot` and
`FlatRandomMatchesGodot` do) and a before and after hash of what it generates on several seeds.

### A feature planned late misses some valleys

Each feature beyond the old valley is placed after everything planned before it, so the later it comes, the less room
is left. On 7 December 2026 a sweep of `content-checks` over the seeds 1 to 300 found the ship missing on one valley in
eight (no beach level enough), a beacon of the castle on one in seven (the check asked for three of four) and the great
line on four (no level place for its forge or its hub); the three seeds of the fingerprints had all of it, so no
feature check saw it. Each search now ends with looser passes that run only when the strict one found nothing, which
keeps every fingerprint. A new feature is added to `ContentChecks` with all of its parts and swept on 1 to 300 seeds
before it is called done (`.claude/skills/outland-feature/SKILL.md`).

### No generated Godot resource in a static field

A generated `AudioStreamWav` cached in a `static` field of a node class, and so shared by every world the checks build,
made the headless game crash at quit on some seeds (exit codes -1073741819 and -1073741795 after `..._PASSED`), seen as
an occasional failure of `world-pet-checks-7421` (2026-11-26, the shepherd's `SheepFlock`). Keeping the stream in an
instance field fixed it, as `Game.Treasure`'s beeper does. Static materials and meshes elsewhere are fine. When a check
fails only by a crash after it printed that it passed, compare with a baseline worktree at the parent commit and suspect
a static Godot resource.

Such a crash also happens once in a while with no static resource behind it: `event-checks-42` crashed at quit with
-1073741795 after `EVENT_CHECKS_OK` in one full run of 146 cases under load (2026-11-28), then passed four times alone
and in the next full run, on a change that only moved code into new classes. Run the case again first, alone and in a
full run; look for a static resource only when the crash comes back.

### A crash at quit after the check passed

The shape yard made `content-checks-54` crash at quit after `CONTENT_CHECKS_PASSED` in about half of its runs, with the
same two codes, while the parent commit passed it 16 times of 16 (2026-12-08). No static resource was behind it. Taking
away any one of three unrelated parts (the calf's model, the giraffe's dress, the yard's outline), a few dozen meshes
each, made it pass 16 times of 16, so it was a threshold and not a part. A full garbage collection just before
`GetTree().Quit()` made it pass 16 of 16 as well: the crash was a collection that came while Godot tore its objects
down, and enough new objects only made one come then. `Game._ExitTree` now collects the garbage before the engine
falls (`GC.Collect`, `WaitForPendingFinalizers`, `GC.Collect`), which holds for every check and for the game itself.
It also ended the older crash of `balloon-checks-7421`, which had crashed in about half of its runs alone since
33a3e63 and then passed 8 runs of 8, one at a time.

How it was found, for the next one: a switch read from an environment variable (`BISECT`) in the code under suspicion,
one build, and 16 runs of the one case per switch through `./test.ps1 -Seeds (@(54)*16)`; the runner passes its
environment to Godot. Duplicate runs of one case share its folder, so this works only for a check that writes no files;
`balloon-checks` writes a save and its copies spoilt each other's (exit code 1). A switch that makes the check fail
proves nothing either, because a check that throws quits by another way.

### A Godot cylinder has four sides at least

`CylinderMesh.RadialSegments` below 4 is taken as 4, so a cylinder of three segments laid on its side, meant as the
triangle of a road sign, is a square turned on its corner. The traffic park's warning signs were diamonds until the
Czech signs were drawn (2026-12-07), and nobody saw it in the captures from far away. A triangle is a thin
`PrismMesh` (`TrafficSigns.Triangle`); its box is centred a quarter of the corner radius above the triangle's middle.
Look at a new sign from in front, in a capture made for it (`traffic-signs`), before calling it done.

### The frame of a site is mirrored as seen from above

The frames of `TrafficParkSite`, `RecyclingSite` and `ClockSite` have +Y (along) from the road into the place and +X
(across) `Up × Inward`. Drawn on paper with X to the right and Y up they are mirrored: driving along +Y, the right
hand is towards -X. The clock plaza's dial was first laid out with `(sin a, cos a)`, which put the three on +X, and
the numbers ran anticlockwise as seen from above (2026-12-08); it was found only by asking which hand the three is on
when one drives in. A ring, a dial or anything with a handedness takes the angle with `(-sin a, cos a)`
(`ClockPlans.OnCircle`) and turns models by `ClockPlans.Yaw`; `clock-checks` tests that the three is on the right hand
of a car coming in at the six.

### Paint on a sloped yard needs its layers well apart

The shape yard lies on ground up to 4 m from its lowest to its highest point, and its paint is cut into pieces of two
metres that follow the ground at their corners (2026-12-08). With the floor 3 cm above the ground and the board's frame
and cells 2 cm apart, the first captures showed green patches of grass through the floor, where the terrain bulges
between the corners, and brown shards of the frame fighting the cells from far away. `ShapeYard.Rect` now lifts every
layer 6 cm above the ground and keeps the layers 6 cm apart; look at a new floor in a capture from above and from the
gate before calling it done.

### Paint follows the triangles of the ground, and the far land sinks under a yard

Lifting the layers was not enough (2026-12-14): the floors of the rescue station, the collection yard, the traffic park
and the clock plaza still showed patches and wedges of grass. The ground is flat only within each triangle of its
2.5 m grid, so paint cut into pieces of its own size cuts across the triangles' folds. `GroundCover` now clips every
piece of paint along the grid's lines and its diagonals and lays each corner at the ground's own height there, which
puts it exactly over the ground. The wedges that stayed were the coarse far land (a point every 10 m, drawn under the
near land): its chords run straight over a hollow and poke through a yard. The far land now takes the lowest ground
round a point of a yard (`Terrain.FarHeight`). The world fingerprints hash the heights of the ground, not the far mesh
drawn from them, so none changed. A level prop on a slope (a fence rail, a pad, a crate) clips the same way; it is cut
into pieces from post to post or tilted to the ground under it (`GroundRun`, `GroundTilt`).

### A crown hangs over a fence a zone keeps clear

The zone of a yard keeps the foot of a tree off it, but the collection yard's zone ends 2 m behind its fence, and two
crowns stood inside it (2026-12-14). Widening the zones would have moved the places searched after them, which ask the
same zones, and so the fingerprints. Only the plants now keep a margin of 4.5 m round the yards
(`World.PlantCleared`); the zones are as they were.

### A level place cannot dig into the ground beyond the old valley

The football pitch was first made level by flattening the outland's grid of heights under it (2026-12-09).
`world-fingerprint-checks` failed on every seed: the fingerprint hashes the outland heights every 25 m and the homes of
its animals, and a place 44 by 28 m always covers some of those points. Any change of the ground beyond the old
valley changes an old fingerprint, however far it is from everything else. The pitch now lies on a level deck over the
ground (`FootballDeck`): a top above the highest ground under it, a ramp from the road and banks, with collision, and
the cars are told its top (`Vehicle.Deck`) as they are told a bridge's. A ramp from a deck high over the road side was
too steep for a car on seed 15; `football-checks` drives up it with the car's physics, and the search turns down a
place where the deck would stand too high over the ways in.

### Grass on a steep hill follows the slope

Steep hills looked bare (2026-12-09). A tuft of grass was an upright mesh on one point, and the shader flattened its
blades toward the level of that point, so on a steep slope the uphill part of every tuft was under the ground. Each
tuft is now sheared to the slope where it grows (`Grass.Slope`, the basis of the instance), and the shader reads the
slope back from `MODEL_MATRIX` and flattens toward that plane instead of the level one. The capture view
`grass-slope` finds the steepest meadow of a seed and looks at it; compare it before and after a change of the grass.

### A broken shader passes every check

A varying of `LeafHeap.gdshader` had the name of a function of `Season.gdshaderinc` (`snowed`), so the shader did not
compile (2026-12-15). Godot only printed `SHADER ERROR` and drew nothing, and `year-checks` passed, because no check
looks at what is drawn. After a change of a shader, take a capture that shows it and look for `SHADER ERROR` in its
output, not only at the picture. The same goes for a view that needs the car to drive: calling `_PhysicsProcess` by
hand during the staging of a capture did not move the car, so such a view plays over the game's own frames
(`YearCaptures.Play`).

## Saves

### A save the game wrote can still be refused

On 29 November 2026 a player's game could not be loaded: a lamp was put down facing the car's heading, which grows
with every turn the car has made, and the rule of the lamps refuses a turn above 100, so the save the game itself had
written was refused. The game set the file aside (`progress.nenacteno-HASH.json`) and showed the title screen of a new
game, which looked as if the child had started one over the old. `Validate` now names the rule in the log (`Cannot load
…: Invalid save data: glass lamps and the lamp maker's shop.`); look there first. To find out why a player's save does
not load, copy it out of `user://` and run `./test.ps1 -Tool load-save -Seeds SEED -Argument '--save-file=COPY'`. A
value that the game takes from the car (a heading, a position) is kept within what the rule allows where it is made,
and a repair in `SaveMigrations.Repair` mends the files already written.

## Frame rate

### What a frame costs and what was tried

Measured with `./benchmark.ps1` on a GTX 1060 and an i5-14600KF at 1080p. Resolution hardly matters; geometry and draw
calls do.

- 2026-11-20: vegetation has a far level of detail (`Vegetation.FarDistance` 130 m, on 64 m block centres: simpler
  meshes, no outline, no flowers). The stutter while driving was the streaming of grass tiles, about 0.7 ms a tile in
  Godot's `RandomNumberGenerator` interop; `FlatRandom` (bit-exact PCG32, checked in `unit-checks`) and a time slice of
  1.5 ms a frame in `Grass._Process` fixed it. `DistantDetails` gives small plain meshes a visibility range of 250 times
  their size (at least 60 m). The square went from 45 to 89 FPS, day driving from 66 to 100.
- 2026-11-23, after the valley grew six times: the game is bound by the GPU, scripts take 1.8 to 2.3 ms a frame. What
  `-Off` showed: shadows 3.3 to 3.6 ms of GPU, plants 2.6 to 4.5 ms (triangles, not draw calls), the village about 3 900
  draw calls, grass 1.2 to 2.4 ms, wildlife almost nothing. Commit `156cdab` then brought two shadow splits, no shadow
  below half a metre, a ring buffer for `WheelTracks`, sleeping far wildlife, shared outland batch meshes and
  `StaticMeshes`: day 92 → 114 FPS, square 85 → 106, night 80 → 107, borders 134 → 162.
- What did not help: low-poly shadow casters (a shadows-only proxy gave patches of self-shadow on near crowns for about
  3 %), a softer shadow filter, and merging the village's parts beyond `StaticMeshes` (about 900 draw calls fewer; the
  rest are characters, pets, the zoo, the hidden friends and the playground).
- 2026-12-09: outland plant blocks are freed again. A drive to the borders used to add 17 000 nodes and 660 MB that
  stayed; now a block more than `OutlandFreeDistance` (the build distance and 150 m) from both cars gives back its
  nodes, its batches and its trampled plants (`FreeOutlandBlock`) and is built again from its own seed when a car comes
  back. `outland-checks` frees a block and proves that it is built again with the same bodies.