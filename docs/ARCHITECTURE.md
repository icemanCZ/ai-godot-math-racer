# Architecture and extension guide

MathRacer is a code-only Godot 4.7.2 .NET project. The root node in `Main.tscn` runs the `Game` script. C# generates the
world, illustrations and interface at startup. Player-facing text is Czech.

## Source layout

A folder under `Scripts` is a namespace: `Scripts/Saves/SaveStore.cs` is in `MathRacer.Saves`. The names are chosen so
that no namespace has the name of a type (`World`, `Village` and `Game` are classes, hence `Valley`, `Settlement` and
`App`), and `contract-checks` fails when a file is in the wrong namespace, lies loose in `Scripts`, or a namespace
clashes with a type. A class that is written in several files (`Game`, `GameUi`, `World`, `Village`, `BuildProject`,
`Works`, `HousePlot`) has all its parts in the folder of the class, with one exception:
`Diagnostics/Game.Diagnostics.cs` is a part of `Game` and so is in `MathRacer.App`, which is why it can be left out of
the release build together with its folder.

What lives in each folder (namespace `MathRacer.<folder>`):

- `Foundation`: `Settings` (the seed and the tuning constants), `LaunchOptions`, `GameState`; it uses no other
  folder
- `App`: `Game` and every `Game.*.cs`, `GameSession` (the quiz settings carried into a new game), `Texts`,
  `OutlandTexts`, `Interaction`, `GameControls`
- `Ui`: `GameUi` and every `GameUi.*.cs`, `UiIntent`, `DeliveryPicture`, `TaskMarker`, `ClapPicture`, `SpeakerMark`,
  `SidePicture`
- `Graphics`: `Art` (procedural meshes and icons), `Obstacles` (collision helpers), `Celebration`, `DistantDetails`
  (visibility ranges of small meshes, no shadow below half a metre), `StaticMeshes` (merges the village's plain parts
  per parent and look)
- `Quizzes`: `IChallenge` and the generators of the eight kinds of question (`Mathematics`: arithmetic, comparing
  numbers and filling in a row of numbers; `Letters`: initial letters, syllables, reading and clapping a word;
  `Sides`: left and right), `QuizType`, `QuizSession`
- `Saves`: `SaveData` and its sections, `SaveDataV4`, `SaveRules`, `TripRules`, `OutlandRules`, `SaveMigrations`,
  `SaveStore`, `PostcardProgress`
- `Valley`: `World` and every `World.*.cs`, the terrain, roads, river, vegetation, grass, weather, wildlife
- `Settlement`: `Village` and every `Village.*.cs`, `HousePlot`, `PlotPlans`
- `Buildings`: `BuildProject`, `BuildPlans`, the mill, the tower, the jetty, the ford, the boat, the works
- `Tasks`: `HaulTrip`, `ITripTarget`, `Expedition`, `RouteGuide`, `TaskSlot`, `DrivingEvents`
- `Vehicles`: `Vehicle`, `VehicleModel`, `FollowCamera`, `WheelTracks`, `Trailer`, `DriveControls`, `SplitScreen`
- `Garage`: the car items and looks (`Customization` of old), `CarRewards`, `Economy`
- `Characters`: `Character`, the roles, `ActorIds`, `CharacterCatalog`, the companions and the golem
- `Diagnostics`: the headless checks, the capture views and `DiagnosticSuites`

Dependencies point down: `App`, `Ui` and `Diagnostics` use the folders, every folder may use `Foundation`, and
`Foundation` uses none. The files below `App` that still reach up to it (the trips call `Game` to finish a dump, the
roles open its flows, the save rules read its constants and `Departure`, the outland buildings take signs from
`OutlandTexts`) are listed in `ContractChecks.CheckDependencies`, and the list may only get shorter: a new file
that needs `App` fails `contract-checks`, and so does a listed file that no longer needs it. `Settings.Seed` asks
the save for its seed through `Settings.SavedSeed`, which `Game` sets, so that `Foundation` does not know the saves.

## Module boundaries

### `Game` and its feature partials

Compose the scene, handle input and state transitions, coordinate activities and restore the active panel. The state
that more than one feature shares is in four small objects that hold no scene nodes: `Interaction` (the state, the state
before a pause, the character the player is talking to), `QuizSession` (which quiz kinds are on, the seeded generators,
the open question, the new question after a wrong answer and the trip that waits for it), `TaskSlot` (the one delivery,
collection or trailer trip under way, and how a new one replaces it) and `Economy` (coins, owned garage items, the coins
of the open reward panel). `Game` keeps the properties its features already used (`State`, `Delivery`, `Haul`,
`CurrentChallenge`, `Coins`), which forward to them. Per-frame work is a list (`Game.Systems.cs`, `RegisterSystems`) and
the panel of each interaction state is registered in `Game.Panels.cs`; a new state or tick is added there, and
`contract-checks` fails when an interaction state has no panel.

### `ActorRole` and its subclasses (`ActorRoles.cs`)

Give each character one role: roadside friend, house resident, trader, witch, sorcerer or collector (farmer, gardener,
gem collector, toymaker). A role picks the `Game` flow for talking to the character and for its solved quiz, and
supplies its marker icon and talk hint. Every builder, source and works role has an icon of its own, drawn as a vector
outline by `Art.RoleTaskIcon`; sites without a worker (the sand pit, every second site) and the two driving courses put
the same kind of icon on a `TaskMarker`. New character types add a role instead of new `Is…` checks in `Game`.

### `CarRewards` and `RoadsideProgress`

Hold the owned garage items and the player's coins that buy them (prices live on `CarReward`), and which roadside
friends have unlocked or finished their expedition. `WorldCoins` scatters collectible coins along the roads; their
positions are not saved. `Game` owns one of each and saves them.

### `GameUi` and its feature partials

Build panels and HUD elements, manage menu focus and emit player intents. The partials are split by area (`Input`,
`Challenges`, `Residents`, `Garage`, `Hints`, `DeliveryHud`, and one per feature); a button never calls the game, it
sends a `UiIntent` through the single `Intended` event and `Game.HandleIntent` (`Game.Intents.cs`) is the one switch
that answers it. A new button is a new `UiIntent` record and a new case there.

### Panels for children who cannot read

The players are small children who do not read yet, so a panel is made to be understood from pictures and the voice;
its text is only for a grown-up looking on. A panel offers a task or a ride with the green check mark
(`GameUi.AcceptButton`, its words read aloud when it is chosen) and leaves with the red X (`BackButton`); no other
picture is used for these two answers. What to do and what the check mark does is said aloud by the character when the
panel opens (`Speak`), not written as a paragraph. Progress is a row of pictures that light up (loads, stamps, sheep,
prints, medals) or a picture with a count; the stamps of a keeper are `KeeperStamps`, and the pet that a task brings is
`PetGoal`: what is counted, how many of how many, an arrow and the pet itself in a small 3D portrait, grey until it is
earned. A place is the picture of its border (`BorderIcon`: the sea, the mountains, the river, the forest), keys are
drawn as key caps with arrows (`BalloonKeys`), and a corner panel during a drive shows its state in pictures as well,
like the strip of a rally stage with its gates and the car (`RallyStrip`).

### `Texts`

The fixed Czech texts of `Game*.cs` and `GameUi*.cs` as constants (names made from the text without diacritics). Texts
with values inside are methods (`Texts.NewPet(name)`). The texts of what lies beyond the old valley (the post, the
lighthouse, the dragon, the balloon, the tracks, the sheep, the rally, the map, the shells, the ferry, the castle and
the great railway) are in `OutlandTexts`, made the same way. The texts of data tables (`CharacterCatalog`, `Works`,
`Village.*`, the word lists of the questions) stay next to the colours and numbers of their entry.

### `World`, `WorldLayout` and `Village`

Generate seeded routes, plots and interactive actors. `World` registers actors under stable save IDs and exposes them
for proximity checks and placement. Every valley has all of the game's content: each search for a place ends with looser
passes that run only when the strict one found nothing, so a valley that had its place keeps it, and `content-checks`
names what a seed lacks (swept with `./test.ps1 -Suite content -Seeds (1..300)`). Names, greetings and colours of
recurring characters live in `CharacterCatalog`; its order assigns actor IDs.

### `LaunchOptions` and `Settings`

`LaunchOptions` is the only reader of the command line. `Settings` holds tuning constants and the world seed, which
outlives a scene reload; the quiz settings carried into a new game are in `GameSession` (`App`).

### `WorldTuning.CoreRadius`, `WorldTuning.CorePlayableRadius` and `ValleyBounds`

The old valley, the core, is the terrain square of ±555 m and the playable circle of 525 m that every saved valley was
made with; its generation keeps to these two constants, so that the valley can grow around it without moving anything
(`docs/MAP_EXPANSION_PLAN.md`). `ValleyBounds` is where the valley ends while it is played, a square of ±1130 m: the car
stops at its edge (and is put back on the road if it ever gets 30 m beyond it), and the grass, the lamps, the fireflies,
the wild animals and the hunt keep inside it. `contract-checks` lists the files that may ask it. Round the core lies the
outland (`Terrain.Outland.cs`): one grid of 2.5 m up to `WorldTuning.OutlandRadius` (±1275 m), worked out once in
`BuildMeshes` from the final core and drawn in 80 m chunks up to 260 m and in 320 m blocks of 10 m beyond, then coarse
scenery of 10 m up to `SceneryRadius` (±1675 m) and a ring of 25 m to the horizon (3 km). Its collision is streamed
round the car (`StreamColliders`, the system "outland colliders"). Its meshes only draw it, so they are built after the
valley, a slice at a time (`BuildOutlandLand`), like the verges of the roads: `World.FarParts` (`DeferredBuild`) runs
them in the system "far parts", a run without a window drops them, and a capture or the benchmark builds them at once.
`RiverCourse` keeps the course of the core and eases the river beyond it onto a slow bend without random numbers.
`ValleyBorders` (made last in `WorldPlan`, with random numbers of its own) shapes the natural borders beyond ±700 m
along either axis and nothing nearer: mountains in the north where both rivers rise, the sea with a beach in the south,
a meandering border river on the river's side (`WorldPlan.Side`) and wooded hills on the other; each line waves within
fixed bounds, so that it never enters `ValleyBounds`. `BorderWater` draws the sea and the border river, `BorderForest`
the trees of the borders in MultiMesh batches without collision. `outland-checks` checks all of it, and the views
`border-*` of `run.ps1 -Capture` show it.

### `World.Outland.cs`, `OutlandLayout`, `OutlandRoadbed` and `Vegetation.Outland.cs`

The land between the core and the borders (`docs/MAP_EXPANSION_PLAN.md`, phase 4) is made after everything of the core,
with random numbers and counters of its own, so that the core's fingerprint stays as it is. `OutlandLayout` (in
`WorldPlan`) places a ring road round the core and its two bridges over the river. `World.PlanOutlandRoads` lays the
roads beyond the core: the ring, up to four joins from the old roads through ground where nothing of the core stands
(`OccupiedSpots`), and a road out to each border. They are a network of their own, `World.OutlandRoutes`, beside
`World.Routes`. `OutlandRoadbed` grades them: it smooths them, keeps the grade gentle both ways, pins their ends to the
old road they join and keeps them above the river's floodplain (`River.ValleyCeiling`). The outland ground is shaped
under them; the core is not, but for one strip: an old road is cut into its slope, so where a join leaves it
`Terrain.GradeJoins` (`Terrain.Joins.cs`) cuts a ramp of its own up out of the cut, off the road's surface and the
river, short of the 500 m grid, and through every point of the fingerprints' 25 m grid at that point's own height, and
`Vegetation.ClearDrawn` takes the flowers and their rocks off the joins; `route-checks` drives every join.
`Vegetation.GenerateOutland` only places the outland's plants at the core's density, with counts and tree positions of
its own (`OutlandTreeCount`, `OutlandTreePositions`, which `NearTrunk`, the grass, the animals and the wayside use), and
draws every tree once as one simple shape (`BuildDistantTrees`, from 300 m). The plants themselves, with their trunks,
rocks and trampling, are built a 64 m block at a time round the camera and then kept (`StreamOutland`, the system
"outland plants"; `BuildOutlandAround` for the checks), with random numbers of the block and batch keys of their own
(`BatchKey.Group`), since their exact shapes need not be the same from one load to the next. A built block shows full
shapes up to 130 m and simpler ones without outline up to `OutlandDetailRange` (300 m). All of it is drawn under
`OutlandPlants`, which `benchmark.ps1 -Off outland-plants` hides. A tree keeps where its parts are as runs in its
batches (`TreeRun`) and reads their resting places back from the batches only when the car hits it.
`Wildlife.GenerateOutland` and the second `Wayside` (`OutlandWayside`) do the same for animals and wayside things, and
the grass grows up to the edge of the valley. `Tests/Worlds/seed-N.outland.txt` (`WorldFingerprint.OutlandLines`) pins
all of it. `outland-checks` checks the roads, the bridges and the plants, and `benchmark.ps1` drives the ring
(`jizda-pas`) and the roads to the borders (`jizda-k-hranicim`).

### `Terrain`, `Roads`, `RoadGrading` and `River`

Provide elevation, road surface and clearance data for meshes, collision, placement, navigation and driving. `Verges`
draws the gravel verge beside every road (`RoadVerge.gdshader`, the same gravel as the road's last metre in
`Gravel.gdshaderinc`): `Roads.BuildVerges` and `Tracks.BuildVerges` build it last in `World.Generate`, on the final
ground; it is no part of the drivable surface, fades out where a field way begins, and field paths open out into a
rounded mouth that turns into the road's dirt (`RoadDirt.gdshaderinc`). The grass is shorter on the verge and absent
from its packed gravel, but `Grass.CanGrow` is unchanged, so nothing placed moves. Buildings cover their wall boxes with
`Art.Facade`/`Art.Wall` (`Facade.gdshader`: plaster with brick patches, bricks, upright boards, overlapping boards, or
shingles on roof panels), cottages and plots use `Art.RoofTiles` (`RoofTiles.gdshader`) and the village walkways
`Walkway.gdshader`; cottage fences have round knobs, hearts and a flowering arch over the gate (`Village.GateArch`,
scenery only). `Wayside` scatters dandelions, toadstools and pebbles just beyond the verges from a random generator of
its own, last in `World.Generate`, so nothing else moves. Characters (`Character._Ready`, deferred until they are
dressed), cars (`VehicleModel.BuildDisplay`) and the trailer get a soft outline from `Art.Outline` (`Outline.gdshader`,
the meshes' overlay); `World.OutlineScenery` gives it to the buildings, fences, rides, zoo, train, boat, pets and hidden
friends (parts smaller than 0.3 m left out on buildings), the plants have `FoliageOutline.gdshader`, which sways with
them (`FoliageSway.gdshaderinc`, shared with `Foliage.gdshader`), and `Wildlife` outlines only the animals within 45 m
of the car. Cottages and finished plot houses smoke (`Art.ChimneySmoke`), `Flutters` keeps butterflies (fine days) and
wind-blown leaves round the car (system `flutters` in `Game.Systems.cs`), the clouds are shaded puffs (`Cloud.gdshader`)
that drift round the valley, and the sun's shadows are softer and lighter.

### `Vehicle`, `FollowCamera` and `VehicleAppearance`

Handle movement, camera and cosmetic state. `VehicleModel` shares geometry between gameplay and garage previews.

### `SplitScreen`, `DriveControls`, `Game.SplitScreen` and the second car

The game for two. A button in the top right corner, under the coins (`GameUi.SplitScreen`, pressed with the mouse
only, never focused), divides the screen: the first car, the one of the save, on the left and a second car on the
right. `SplitScreen` is a canvas layer under the panels with two `SubViewport`s that draw the game's own `World3D`
through cameras of their own, which take the place and the lens of a `FollowCamera` every frame; the follow cameras
stay in the window, so everything that asks for the camera of the game (the arrows of the corner panels, the stars,
the outland plants) still gets the first car's. While it is divided the window itself draws no valley
(`Disable3D`).

Every action of `GameControls` has a copy for each `DriveDevice`: every key, every controller, the left hand of the
keyboard (W A S D, the space bar, E, R) and the right hand (the arrows, Enter, the right Ctrl or 0 of the number pad,
Backspace). A car, its follow camera, the balloon, the punt's telescope and the ship's helm read the device of their
car through `DriveControls`; `DriveDevice.Any` reads the actions themselves, so the game for one reads what it always
read. The second button goes through `Game.SplitLayouts`: the arrows and W A S D, the keyboard and the controller, the
controller and the keyboard. When the screen is divided, the first car keeps what it was driven with just before
(`GameUi.DrivenWithController`, from the keys and the controllers, never the mouse that presses the button): the
controller, the keyboard against a connected controller, or the arrows against W A S D when none is connected. A car
on the arrows talks and confirms with Enter, and the hints say so while it leads (`Texts.SipkyEnterBackspaceEscIi`).

The second car shares the valley, the progress and the coins: it picks coins up for both, and the outland's ground
collision, its plants and the grass are made round it as well (`Terrain.StreamColliders`, `Vegetation.StreamOutland`
with `second`, `Grass.SecondFocus`). Its reset puts it beside the first. It always starts off, a loaded game is for
one, and the button takes it away again. Its place and its look (paint, model, trail, accessories) are
`SaveData.SecondCar`; `TolerantSection` reads a section that is not one as null and `SaveMigrations.Repair` mends a
missing or broken one to the defaults, so it can never stop a save from loading. `split-screen-checks` covers it; the
capture view is `split`.

The second car is a car as the first is: the grass bends under it and keeps its trail (the shader's `car2_` uniforms,
`Grass.SecondCar`), it tramples the outland plants, the wild animals notice and flee the nearer car
(`Wildlife.SecondCar`), it has headlights, rain and fireflies of its own and splashes the puddles
(`Weather.FollowSecond`), and what is drawn or animated by its distance from the eye (the characters' stillness, the
dragon, the task markers, the glint of the coins, the glow of the lamps) asks the nearer of the two eyes
(`Foundation/Viewpoints`, set by `Game.TickSplitScreen`). It helps with the tasks of the leading car without taking the
lead: it picks up what an expedition collects (`Expedition.Helper`, loaded on the leading car's trailer), the treasure
detector listens to the nearer car, its own talk key finds a hidden friend beside it even while the leading car is on a
task, and it picks shells, follows tracking prints, spots the explorer's landmarks, catches fireflies (half of them fly
about it) and finds lost sheep, which wait where they graze until the leading car comes (`SheepHerd.Spot`).

### `GroundCover`, `GroundRun`, `GroundTilt` and `World.StandOn`: the yards on the ground

The yards beyond the old valley that need a flat place (the traffic park, the collection yard, the clock plaza, the
rescue station, the shape yard, the ants' meadow and the market) lie on the ground as it is. Their paint is cut along
the triangles of the ground's grid (`GroundCover.Polygon`, `GroundCover.Rect`), so it follows the ground exactly and
never dips under it; a fence or a long flower box is pieces pitched from post to post (`GroundRun.Boxes`), and a pad,
a crate, a stall or a bed stands tilted to the slope under it (`GroundTilt.At`). The coarse far land, drawn under the
near land, sinks under a yard to the lowest ground round it (`Terrain.Paved`, `World.InPavedYard`), and no plant whose
crown would hang over a yard is built (`World.PlantCleared`, a margin round the zones that leaves the zones and so the
searches of later places as they were). Pets and the golem stand on the deck of the football pitch and the garden maze
and a little over the paint of a yard (`World.StandOn`). `YardGroundChecks`, run by `traffic-park-checks`, holds it.

### The leading car (`Game.Lead`)

Either car of the game for two talks to the characters and leads tasks. `vehicle` in `Game` is the leading car, the
one the valley answers to: the characters, the trips, the trailer, the arrows, the garage and the rewards. `firstCar`
is the car of the save, whose place and look `SaveData.Vehicle` always keeps; the pets and the golem follow it. The
lead passes to the other car when it comes to a character while the leading car is at none, or when it presses its
talk key, but only while the leading car is on nothing of its own (`LeadBusy`: a panel, a task, a trip, a lesson, a
run, a ride): whoever starts a task leads it to its end, and only one task runs at a time, as for one player.
`HandLeadTo` moves the trailer, the cargo, the arrows of the trip (`Follow` of each trip and of `RouteGuide`), the
lantern, the net and the light bar over to the new leader and makes its camera the window's, so that the sounds and
the direction arrows of the panels are its own. A panel covers the whole screen, both cars wait, and
`GameUi.BlockSecondPlayer` keeps the other player's keys from it (`GameUi.SplitLead`). When the screen is made whole
while the second car leads, what rides on it goes over to the first car, which stays where it is; during a ride of the
second car (`LeadRiding`) the button says to finish the ride first.

### `Expedition` and `DrivingEvents`

Handle cargo and vehicle courses.

### `RouteGuide`

Plans the road route to one target and owns the road arrows and the final off-road arrow. Expeditions and ford trips
each create one.

### `Trailer`, `Ford`, `BuildProject` and `World.Ford.cs`

The towed trailer follows the car's hitch along `World.DriveSurface` without collision of its own; it is lent for every
trip and won as the bridge's reward. `BuildPlans` lists the ten deliveries of each of the four buildings. `BuildProject`
holds the stage; `Ford` (the bridge) is one, its deck becomes solid after the tenth. `World.PlanFord` plans the ford,
its sand pit, quarry and clay pit and the beaver. `Game.Ford.cs` runs the trips, which share the single task slot with
expeditions (`Game.TaskActive`).

### `HaulTrip`, `Works` and `World.Works.cs`

`HaulTrip` is one trailer trip (source, loading question, drop ring) for an `ITripTarget`: a `BuildProject` (a
building), a `Works` (raw material), a `HousePlot` (a building plot) or a `HouseTripTarget` (a house's planks or
bricks). The target gives the load, the drop ring and the contractor, and does what the finished delivery does
(`FinishDump`); `Game.Trips.cs` starts every trip (`StartTrip`) and carries on from the quiz that comes before it
(`StartDeparture`). A new kind of trip is a new target, one name in `TripKinds` and a way to find it again from a save
(`Game.TripTarget`). `World.PlanIndustry` places the log yard and three `Works` (sawmill, brickworks, gravel works;
`WorksCatalog` holds what each takes in and makes). The works first try the village edge (`World.WorksBand`, measured
with `Village.PlotDistance`, which the quiet belt around the houses would otherwise forbid) and fall back to passes that
relax their spacing, slope and road rules until all fit. `World.PlanExtraSources` then adds a second site for each raw
material (`ExtraSources`, at least 110 m from the first); `HaulTrip.Source` is the nearest site when the trip starts and
`World.SourceSites` lists them all, so an empty trailer is loaded at whichever one it reaches, and the trip adopts the
site it reached. Each second site has a worker (`SourceRole` for the load, IDs 54–57 for stones, soil, sand and logs;
the sand pit's worker sends the sand to the glassworks and asks the bridge's loading question): `World.PickupActor(load,
source)` names whoever asks, and `World.AskerIds` lists the IDs a saved loading question may come from. The quarry, clay
pit and log yard have workers (`SourceRole`, IDs 51–53) who start supply trips and ask the loading question; each works
has a worker (`WorksRole`, IDs 45–47) who shows the stock and loads goods. A stock of up to 12 units is shown one stack
or heap per unit. `Works.Take` is how a building takes goods.

### `SitedProject`, `Mill`, `Lookout`, `Jetty` and `World.Builds.cs`

The mill, lookout tower and jetty are `SitedProject`s: each stands at a `BuildSite` (unloading ring, road point,
direction, builder spot) and has ten stage nodes, with solid parts that only block the car once built.
`World.PlanBuilds` picks the sites (the tower and mill try the band near the village, `World.LandmarkBand`, preferring
high ground and short distance, then anywhere; the jetty a gentle bank) with a way from a road, in passes that allow
deeper cuts. `PlanWay` keeps the way within `PathMaxGrade` by cutting it into the slope; `Terrain.Grade` applies the
cuts before anything is placed on the terrain, so `PlanFord` plans everything first. Builders (`BuilderRole`, IDs 44 and
48–50) give the work. The special last load comes from a collector, whose quiz loads it (`Game.CompleteChallenge`).
`Game.Rewards.cs` holds the completion rewards (coins, the garage items from `CarAccessory.FlourSack`,
`CarAccessory.Binoculars` and `CarLook.Water`, the baker's bonus and the mill's sails); `Game.Lookout.cs` the look from
the tower (`FollowCamera.ShowPanorama`, `WorldCoins.Flash`, `Character.Ping`): on a starry night the view is lifted to a
`Constellation`, by day `HiddenFriends.Ping` gives every friend who still hides a beam and a fixed-size orange question
mark seen through the trees; the roof is on `Lookout.RoofLayer`, which the camera leaves out while it stands under it
(`run.ps1 -Capture -View lookout-day` or `lookout-night` shows it); `Boat` the jetty's boat. The jetty's duck is a
`CollectorPet` of kind `Duck` owned by the world (`World.Duck`, `World.AllPets`), whose count is the jetty's stage.

### `HousePlot`, `PlotPlans` and `Village.Plots.cs`

The village has six building plots (`PlotPlans.Count`). `Village.GeneratePlots` runs last, after the square and before
the architectural details, so the rest of the village keeps its old positions: it lists lots beside every road, nearest
to the village centre first, takes the first six that are clear (`PlotIsClear`: off roads and the river, clear of
everything reserved so far and of the roadside benches and signs) and reserves it (`IsReserved`, so trees and later
placement avoid it). It tries ground inside the village's existing terrain platform first and leaves the shared `plots`
list alone, so the platform and the search for the works and landmarks are unchanged. `HousePlot` is one lot: a
staked-out site with a newcomer (`PlotResidentRole`, actor IDs from `World.FirstPlotResidentId`,
`CharacterCatalog.PlotResidents`) and six stage nodes (slab, lower walls, upper walls, roof frame, roof, finishing),
with solid parts that block the car once built. `PlotPlans.CargoOf` lists the six loads (gravel, two of bricks, three of
planks), always goods from a works. A plot's trip is a `HaulTrip` whose drop ring lies in front of the lot, on a walkway
to the street; `Game.Plots.cs` runs it in state `PlotStatus`, shares the task slot with the other trailer trips, sends
the player for raw material when the works is empty (`BeginMissingSupply`) and, after the sixth load, pays `PlotCoins`
and lets the newcomer walk to the doorstep.

### `Playground`, `PlaygroundPlans` and `World.Playground`

The village playground, a sixth kind of trailer trip (`TripKinds.Playground`, `Departure.Playground`,
`GameState.PlaygroundStatus` 22, actor ID `ActorIds.Playground` 67 for its keeper, `PlaygroundRole`). It is planned last
in `PlanFord` with its own seeded search (`Settings.Seed + 2390`) and, like the glassworks, the farm and the bakery,
reserves no ground: the plants on `InPlaygroundZone` are taken out afterwards (`Plants.Generate`) and
`CreateHiddenFriends` skips the zone, so no older actor, tree or friend of an existing valley moves. The search tries
the village edge (`WorksBand`, then `PlaygroundBand`) with the strict rules, then looser ones (`PlaygroundPasses`) and
finally anywhere on the bank, so that every valley with works gets one; `YardIsFree` rejects a spot whose yard or whole
field path would touch the yard of a works or of another site (`FindSpur`'s `acceptWay`). `PlaygroundPlans` lists the
six loads, always goods (gravel, planks, planks, bricks, planks, bricks). `Playground` is scene-only: six stage nodes,
each with one toy on a pad of its own and the small animal (a scaled `Character`, never registered as an actor) who
plays on it; `_Process` swings the swings, tilts the seesaw, turns the roundabout and walks the slide's child through
its cycle, and `Tick` makes the children cheer when the car comes within 30 m. The progress is
`SaveData.Playground.Stage` (rule `HasInvalidPlaygroundState`, trips of kind `playground` with index 0,
`LegacySaves.AddedAfterVersion5`). `Game.Playground.cs` runs the trips like `Game.Plots.cs`; finishing pays
`PlaygroundPlans.Coins` and the accessory `CarAccessory.Balloons`. Checked by `playground-checks` (and
`content-checks`).

### `Railway`, `RailwayPlans` and `World.Railway`

The little railway round the playground, a seventh kind of trailer trip (`TripKinds.Railway`, `Departure.Railway`,
`GameState.RailwayStatus` 25, actor ID `ActorIds.Station` 70 for its stationmaster, `StationRole`). It needs no search
of its own: `World.BuildRailway` raises it at the end of `World.Generate` on the playground's site, in the yard's frame
(+Z away from the road), and everything lies inside the ground that `InPlaygroundZone` already clears (a rounded
rectangle of track from x -12 to 12 and z -3.5 to 19.8, the station beside the ring at x 3.6 to 8.8, the tunnel hill on
the front straight at x -7.9 to -3.5, left of the path to the ring), so no tree, friend or older actor moves and the
world fingerprints hold. The ring where the load is tipped out is the playground's own (`Railway.Drop`, `Road`), and the
stationmaster stands on the platform, further from the ring than the playground's keeper so that she is still the one
nearest there. The stationmaster is registered last, next to the mayor and the lamp maker, and left out of the actors
that postcard stops and driving courses keep clear of. `RailwayPlans` lists the six loads, always goods (gravel, planks,
bricks, planks, bricks, planks). `Railway` is scene-only: `BuildTrack` walks the loop once and keeps a point every half
metre with the smoothed height of the ground; the bed, the sleepers and the rails are single meshes built from those
points, so the train (an engine and two wagons that follow it by arc length, wheels turning, steam puffs from a pool of
nine, "Tuuut!" when it leaves the tunnel or when the car arrives) runs on exactly the same line. The parts come with the
deliveries: bed, sleepers and rails with the crossing signs, the station with platform and clock (the engine sets off
after the third delivery), bench, lamp, semaphore and the first wagon, the tunnel, the second wagon with flags. The
station and the tunnel hill are solid once built; the track is not. The progress is `SaveData.Railway.Stage` (rule
`HasInvalidRailwayState`, trips of kind `railway` with index 0, `LegacySaves.AddedAfterVersion5`). `Game.Railway.cs`
runs the trips like `Game.Playground.cs`; finishing pays `RailwayPlans.Coins` and earns the pet
`CollectorPetKind.Stationmaster` (Výpravčí Píšťalka, a world pet owned once `Railway.Stage` is 6, made in
`World.BuildRailway` and waiting on the platform; the kind is saved by name). Checked by `railway-checks` (and
`content-checks`, `contract-checks`); `run.ps1 -Capture -View railway-N` or `railway-close` shows it.

### `Zoo`, `ZooPlans` and `World.Zoo`

The village zoo, an eighth kind of trailer trip (`TripKinds.Zoo`, `Departure.Zoo`, `GameState.ZooStatus` 26, actor ID
`ActorIds.ZooKeeper` 71 for its keeper, `ZooRole`). It is planned last in `PlanFord`, after the playground, with its own
seeded search (`Settings.Seed + 2391`) and, like the playground, reserves no ground: the plants on `InZooZone` are taken
out afterwards and `CreateHiddenFriends` skips the zone, so no older actor, tree or friend moves and the world
fingerprints hold. It is much larger than a works (31 m deep, 28 m wide), so besides `FindSpur`'s rules the search tests
the whole area (`ZooFootprintFits`: water, houses, roads, steep ground, friends) and keeps clear of the playground
(`AreaIsFree`, which `YardIsFree` now shares). The keeper is registered last, after the stationmaster. `ZooPlans` lists
twelve loads of goods: **every one of the six enclosures needs two deliveries of two different goods**
(`ZooPlans.PenOf`); the first builds its fence and ground (`stages[2 * pen]`), the second brings the animals and their
fittings (`stages[2 * pen + 1]`); `ZooPens` builds the enclosures and their animals into those stages. `Zoo` is
scene-only: it begins as a construction site (`marks`: tape, barrier,
counting sign, heaps, mixer, hut and a digging excavator) that is cleared with the last delivery, when the gate (`gate`)
appears. Every animal is a `Beast` (home, pacing, an `Animate` callback that moves its parts: waddling penguins, a
swinging monkey, an elephant whose spray is a pool of twelve drops, a nodding giraffe, flamingos that dip their necks, a
panda that rolls over) and all of them hop when the car comes within 34 m. Three visitors walk the path. The progress is
`SaveData.Zoo.Stage` (rule `HasInvalidZooState`, trips of kind `zoo` with index 0, `LegacySaves.AddedAfterVersion5`).
`Game.Zoo.cs` runs the trips like `Game.Playground.cs`; finishing pays `ZooPlans.Coins` and earns the pet
`CollectorPetKind.PandaCub` (Pandička Bambulka). Checked by `zoo-checks` (and `content-checks`, `contract-checks`);
`run.ps1 -Capture -View zoo-N`, `zoo-close` or `zoo-pet` shows it.

### `TreasureRole`, `TreasureHunt`, `TreasureSite` and `World.Treasure`

The pirate captain's treasure hunt, an activity without building. The captain (`ActorIds.Treasurer` 72, `TreasureRole`,
`GameState.TreasureStatus` 27, `Village.Treasurer`) stands on the village square behind the fountain, in the square's
frame and without random draws like the mayor and the lamp maker (more than `InteractionRange` from both), is registered
after the lamp maker and is left out of the actors that postcard stops and driving courses keep clear of. Talking to her
opens a panel with a green check mark (`UiIntent.StartTreasureHunt`) that gives out **one** treasure: `TreasureHunt`
(scene-free; `Found` and `Active`) is `Active` from then until its chest is open, and a new treasure is given out only
when the player drives back to her, never by itself. The place of treasure n is `World.TreasureSpot(n)`: the valley's
seed and the places before it decide (golden angle round the village, four distances, off roads, clear of everything
built, level enough to drive up), computed from a list that is built on demand, so only `SaveData.Treasure` (`Found`,
`Active`; rule `HasInvalidTreasure`; `LegacySaves.AddedAfterVersion5`) is saved and no generated object moves (the world
fingerprints hold). While a hunt is on, `Game.TickTreasure` shows the detector in the corner (`GameUi.TreasureHud`:
word, colour and bar from `TreasureHunt.WarmthAt` and `Closeness`) and beeps (`MakeBeep`, a generated tone; pitch and
rate grow as the car nears). `TreasureSite` is scene-only: a heap of earth, a red cross that shows within 22 m, a chest
with a swinging lid and sparkles. Within `TreasureHunt.DigRadius` the talk button digs (`Game.Interact`,
`TreasureDigAvailable`): the chest asks an ordinary question on the captain's behalf (`nearby` is the captain, state
`Challenge`, saved like any question; `TreasureRole.CompleteQuiz`), and the right answer opens the chest, pays 20 coins
(40 for every fifth, `TreasureHunt.Coins`) and ends the hunt. Checked by `treasure-checks` (and `contract-checks`);
`run.ps1 -Capture -View treasure-captain`, `treasure-hunt` or `treasure-chest` shows it.

### `FireflyHunt`, `FireflyField`, `World.Fireflies`, `Game.Fireflies` and `StarPicture`

The witch's firefly hunt on a starry night, an activity without building and without a new character: it is switched on
only at the witch, with a button of its own. When `Weather.StarsOut` the witch opens a panel (`GameState.FireflyStatus`
28, `Game.OpenWeatherChallenge` → `OpenFireflies`; by day she still asks the weather question at once) with the
collection (`GameUi.FireflyPanel`, one `StarPicture` for every `Constellation`), a green check mark
(`UiIntent.StartFireflyHunt`, `BeginFireflyHunt`), a sun (`UiIntent.ChangeWeather`, `BeginWeatherQuiz`: the old question
and weather choice) and the way back. `FireflyHunt` (scene-free) counts what is caught: `Caught` (saved as
`SaveData.Fireflies`, rule `HasInvalidFireflies`, `LegacySaves.AddedAfterVersion5`) gives the stars that shine
(`PerStar` 10 fireflies each, in the order of the points of the pictures in `Constellation.All`: `StarAt`, `LitStars`),
the lantern's strength and whether the collection is `Complete`; `Active` is never saved and ends with the night
(`Game.TickFireflies`, which also draws the collection once the stars are out and after every load). `FireflyField` (a
child of the world, `World.Sparks`; `Setup(vehicle)` is called in `Game._Ready`) holds the lantern on a pole above the
car (a halo and an `OmniLight3D` that grow with the strength) and six catchable fireflies that blink and drift above
ground that `World.FireflySpot` finds 14 to 38 m from the car (open ground, off the water and the sites; a random
generator of its own, nothing is generated from the seed, so the world fingerprints hold); driving within `CatchRadius`
catches one, which flies into the lantern, and a new one appears. `Atmosphere.ShowCollection` hangs the collection in
the night sky, each picture at its own turn of the sky (`CollectionAzimuth`): shining stars are bright and joined by
lines, the others are faint dots, and the newest swells for five seconds. Checked by `firefly-checks` (and
`contract-checks`); `run.ps1 -Capture -View fireflies`, `fireflies-sky` or `fireflies-witch` shows it.

### `HunterRole`, `AnimalHunt`, `HunterPen`, `HutPlans`, `HuntField` and `World.Hunter`

The hunter at the edge of the village (`ActorIds.Hunter` 73, `HunterRole`, `GameState.HunterStatus` 29, Jezevec lovec
Hubert), with a big fenced pen beside a road. `PlanHunter` runs after `PlanFord` and before the plants with its own
seeded search (`Settings.Seed + 2393`; the village's edge first, 35–150 m from the houses, then wider and steeper) and
reserves no ground: the plants on `InHunterZone` are taken out afterwards and hidden friends and fireflies skip it, so
nothing older moves and the world fingerprints hold. **The hut comes first**: `HutPlans` lists four loads of goods
(gravel, planks, planks, bricks) that raise the log hut in the pen in stages (`HunterPen.SetStage`: stakes, foundation,
walls with door and window, roof, smoking chimney), a ninth kind of trailer trip (`TripKinds.Hunter`,
`Departure.Hunter`, `HunterPen` is the `ITripTarget`, `Game.HunterHut.cs` like the zoo's, coins `HutPlans.Coins`); a
valley without the works has the hut standing. Then the hunter's panel (`UiIntent.StartHunt`) sends the player out with
a net: `AnimalHunt` (scene-free: the animals in the pen by kind, whether a hunt is on, the animal on the car) and
`HuntField` (the herd of three rabbits, foxes or deer in a meadow 170–320 m away that flee a close car, the net bundle
on the roof, the flying, lying or wrapping net and its beacon). The space bar throws the net (`Game.Interact`,
`NetThrowAvailable`; aimed at the animal ahead within 20 m, else 11 m ahead): on an animal it wraps it, the talk button
loads it (`LoadCatch`) and driving to the gate (or talking to the hunter) takes it into the pen, which ends the hunt; a
miss lies in the grass to be picked up (`PickUpNet`), one in the river is lost, and the hunter gives a new net for a
lost or abandoned one. `GameUi.HuntHud` points to the next goal. Eight animals earn the pet `CollectorPetKind.Fawn`
(Koloušek Puntík). Saved as `SaveData.Hunt` (`Penned`, `Active`, `Carrying`, `Hut`; rule `HasInvalidHunt`, trips of kind
`hunter` with index 0, `LegacySaves.AddedAfterVersion5`); where the net and the herd are is not saved, so after a load
the net is on the car and the herd runs in a new meadow. Checked by `hunt-checks` (and `contract-checks`).

### `BorderSites`, `World.Borderfolk`, `BorderKeeperRole`, `BorderHome` and `RouteGuide` over both networks

The four keepers of the borders (`ActorIds.FirstBorderKeeper` 74 to 77 in the order of `Border`: Sea, Mountains, River,
Forest; `BorderKeeperRole`, `GameState.KeeperStatus` 30, `CharacterCatalog.BorderKeepers`). `PlanBorderfolk` runs after
the outland roads are laid and before their plants, without random numbers: each keeper's homestead (`BorderHomeSite`,
`BorderHome`) stands at the end of the road to its border (`World.BorderRoads`), the lighthouse's place
(`LighthouseSite`) on the shore beyond the keeper of the sea and the coast quarry (`CoastQuarrySite`, `CoastQuarry`)
beside the road to the sea. `InBorderfolkZone` keeps the outland's plants, grass, wayside things and wild animals off
them; trees are still planned there, so `OutlandTreePositions` and the outland fingerprint do not change, and the new
places are held by `Tests/Worlds/seed-N.coast.txt`. `RouteGuide` runs Dijkstra over the core's and the outland's roads
at once, so every arrow leads to the borders. Checked by `borderfolk-checks` and `route-checks`.

### `Post`, `LetterTrip`, `PostmanRole`, `PostOffice`, `World.PostOffice` and `Game.Post`

The post to the four corners (`docs/POST_AND_LIGHTHOUSE_PLAN.md`). The postman (`ActorIds.Postman` 78, Zajíc pošťák
Pepa, `GameState.PostStatus` 31) stands in front of his post office (`Buildings/PostOffice.cs`) beside a village road.
`PlanPostOffice` runs after `PlanHunter` and before the plants, without random numbers, nearest the square, with every
point of the house within 90 m of a house of the village (hidden friends, treasures, fireflies and herds keep
`Village.TaskAnimalClearance` from every house, so none of them moves); the plants on `InPostOfficeZone` are taken out,
and grass, wayside things and wild animals skip it. Without a place the postman stands on the square
(`Village.PlacePostmanOnSquare`). His panel shows the album of stamps and gives out one letter (`UiIntent.TakeLetter`)
for the keeper with the fewest; `LetterTrip` draws the arrows and `GameUi.LetterHud` the envelope. At the keeper an
ordinary question hands the letter over (`Game.CompleteKeeperQuiz`: a stamp, `Post.LetterCoins`, the full album
`Post.AlbumCoins`) and gives a reply for a house of the village (`Post.ReplyCoins` when it is brought). A stamp from
every keeper earns the pigeon (`CollectorPetKind.Pigeon`). Scene-free `Post` is saved as `SaveData.Post` (`Delivered`,
`Carrying`, `Reply`; rule `HasInvalidPost`, `LegacySaves.AddedAfterVersion5`). Checked by `post-checks`.

### `Lighthouse`, `LighthousePlans`, `NightBoat`, `Game.Lighthouse` and `ITripTarget.SourceFor`

The lighthouse on the shore. The first letter to the keeper of the sea makes him want it; from then his panel
(`GameState.LighthouseStatus` 32, `UiIntent.LighthouseTrip`, `Departure.Lighthouse`) raises it in eight trailer trips
(`TripKinds.Lighthouse`): five of stone loaded at the coast quarry, where the keeper asks the loading question
(`ITripTarget.SourceFor` gives a trip a source of its own, and `HaulTrip.Asker` is then the target's contractor;
`CompleteKeeperQuiz` loads the stone when the car stands at the quarry), then planks, bricks and glasses from the works.
The eighth pays `LighthousePlans.Coins` and earns the gull (`CollectorPetKind.Gull`). By night (`Weather.Darkness`) the
lantern turns a beam (`Shaders/LighthouseBeam.gdshader`) and a boat with lit windows sails past (`NightBoat`);
`benchmark.ps1 -Off lighthouse` measures them. A valley without the works has it standing from the start. Saved as
`SaveData.Lighthouse` (`Stage`; rule `HasInvalidLighthouse`: no stage before the first letter). Checked by
`lighthouse-checks`.

### `Dragon`, `DragonLair`, `DragonPlans`, `MountainSlope`, `DragonFlight`, `World.Dragon` and `Game.Dragon`

The dragon under the mountains (`docs/DRAGON_PLAN.md`). `World.PlanDragon` chooses his ledge (`DragonSite`) from the
roads alone, without random numbers: beside the homestead at the end of the road to the mountains, looking back down the
valley, where the car can drive there from the road's end; else, where the road ends in a cut, on the bank above its
last stretch, looking down at it, with the drop ring and the place under his chin on the road. The mountain slope
(`MountainSlopeSite`, `MountainSlope`) lies beside the same road near the ring; a valley without a slope has no dragon.
Both are left out of the plants, the grass and the wayside things through `InDragonZone`, which `InBorderfolkZone` asks
first, so nothing that was there before moves. The places are held by `Tests/Worlds/seed-N.dragon.txt`.

He is two nodes: `Dragon` (`Characters`) is the body, which breathes, blinks, looks at the car, puffs rings of smoke
while he has a cold and a little flame once he is well, sneezes (`Sneeze`) and flies; a `Character` without a body of
its own (`Character.CreateDragon`, `DragonRole`, `ActorIds.Dragon` 79) stands under his chin, so that the car meets him
where it can drive. `DragonLair` holds the ledge, the cave and every solid part, so the body can leave it.

His panel (`GameState.DragonStatus` 33, `GameUi.DragonPanel`) has three stages. Six trailer trips (`TripKinds.Dragon`,
`Departure.Dragon`, `UiIntent.DragonTrip`) raise the nest with sand, stones and logs from the slope, where the dragon
asks the loading question from afar (`ITripTarget.SourceFor`, `CompleteDragonQuiz`). Then the riddle
(`UiIntent.DragonRiddle`) is three quizzes in a row; each answer is saved at once and makes him breathe in deeper, and
the third makes him sneeze: the fire by the nest catches, the egg hatches, `DragonPlans.Coins` are paid and the little
dragon comes (`CollectorPetKind.Dragonling`). From then on `UiIntent.DragonFlight` takes the player round the valley on
his back: `DragonFlight` is a closed curve high above the ground that `TickDragon` follows for `DragonFlight.Duration`
seconds, the camera rides on his neck (`FollowCamera.Ride`), the coins, the animals and the hidden friends below are
lit, and the pedals end it early. Only the first flight pays (`DragonPlans.FlightCoins`). Saved as `SaveData.Dragon`
(`Stage`, `Riddle`, `Flown`; the egg has hatched when `Riddle` is 3; rule `HasInvalidDragon`,
`LegacySaves.AddedAfterVersion5`). A flight is not saved: a load puts him back on his ledge. Checked by `dragon-checks`;
`run.ps1 -Capture` shows him with the views `dragon`, `dragon-nest` and `dragon-flight`.

### `HotAirBalloon`, `BalloonStation`, `BalloonStars`, `BalloonFlight`, `BalloonRide` and `World.Balloon`

The balloon station far from the village (`docs/BALLOON_PLAN.md`). `World.PlanBalloon` tries both sides of every road
of the land beyond the old valley every 8 m and, of the places where the station fits (`BalloonFits`: 480 m from the
village, off the roads, the rivers, the sand and the bridges, 160 m from the homesteads, the lighthouse and the dragon,
a nearly level field the car can drive onto), takes the one whose field lies highest, without random numbers. The
station is left out of the plants, the grass and the wayside things through `InBalloonZone`, which `InBorderfolkZone`
asks, so nothing that was there before moves; `Tests/Worlds/seed-N.balloon.txt` holds the place and the flight.

`BalloonStation` is the landing target, the hut, the windsock, the supplies, the sign and the four ropes. The balloon
(`HotAirBalloon`, a node of its own, about 25 m tall with a rainbow envelope whose small shader glows in its own colours
by night) floats on the ropes `BalloonStation.Hover` (9 m) above the target, over the trees, so that it is seen from
the village; after a landing it stands on the target and rises on the ropes again (`TouchDown`, `Moor`). Seen from
afar, the balloonist's marker rides above the balloon (`Character.RaiseFarMarker`).

Liška balonářka Amálka (`BalloonistRole`, `ActorIds.Balloonist` 80) opens her panel (`GameState.BalloonStatus` 34,
`GameUi.BalloonPanel`); the green check mark (`UiIntent.BalloonFlight`) asks a question, and the right answer
(`CompleteBalloonQuiz`) lets the balloon go. `BalloonFlight` is the fixed way the wind takes, a closed curve from the
field towards the middle of the valley and back, its floor 14 m above the highest ground near it; `BalloonRide` is one
flight without scene nodes, stepped by the system `balloon` (`Game.TickBalloon`): the pedal is the burner, reverse the
valve (the space bar is the talk button, which lands the balloon at once after a grace of 1.5 s), and the eight stars of
`BalloonStars` hang along the way at heights that change from flight to flight (`BalloonFlight.StarHeight`). The
camera rides behind the basket (`FollowCamera.Ride` with an eye and a look of its own), and the coins, the animals and
the hidden friends below are lit. Every star pays a coin, all eight a bonus, the first flight more
(`BalloonPlans`), and twenty stars bring the rooster (`CollectorPetKind.Rooster`). Saved as `SaveData.Balloon`
(`Flights`, `Stars`; rule `HasInvalidBalloon`); a flight is not saved, a load puts the balloon back on its ropes.
Checked by `balloon-checks`; `run.ps1 -Capture` shows it with the views `balloon`, `balloon-night`, `balloon-far`,
`balloon-far-night`, `balloon-panel` and `balloon-flight`.

### `TrackingTrail`, `TrackingPath`, `TrackingPrints`, `TrackingDens`, `TrackingHunt` and `World.Tracking`

The forest keeper's book of tracks (`docs/TRACKING_PLAN.md`). `World.PlanTracking` runs once every plant of the land
beyond the old valley is planned, with random numbers of its own (`Settings.Seed + 8123`), and lays six trails
(`TrackingTrail`, the animals of `TrackingAnimal`) one after another: from beside the end of the forest keeper's road
(`TrailStarts`, `StartOpen`) to a den some 270 to 440 m further round the valley, and from each den to the next. A den
(`DenFits`) lies on level dry ground between the ring road and the borders, off the roads, the rivers, the sand and the
bridges, 200 m from the other dens and 90 m from the homesteads, the lighthouse, the dragon and the balloon, with no
planned tree anywhere on it; a den after which none fits is chosen again elsewhere, and where the six cannot be found
from one start, the next start is tried. The dens are left out of the plants, the grass and the wayside things through
`InTrackingZone`, which `InBorderfolkZone` asks, so nothing that was there before moves;
`Tests/Worlds/seed-N.tracking.txt` holds the dens and the ways.

`TrackingPath` finds a way with A* on a grid of 4 m over the cells where the car can drive (`TrailOpen`: out of the
water, the sand and the bridges, 3.2 m from every trunk, slopes up to 0.3), with the roads and the woods costing more,
searches only the ellipse in which the way can be at most 1.6 times the straight line (so a search with no way ends
soon), pulls the way straight where the straight line is open, rounds its corners and walks every finished piece metre
by metre; a way that fails is turned down. The whole plan takes 0.2 to 0.6 s.

`TrackingPrints` lays the prints of the trail followed along its way at the animal's stride, left and right in turn,
drawn 3.2 times larger than life in one MultiMesh, and shows only 40 in front of the furthest one reached and 8 behind
it; the next four pulse golden and golden sparkles (a billboard MultiMesh) hover over the next stretch, above the grass
that hides the prints from afar. `TrackingDens` builds the six dens (a bush, a burrow in a bank, a birch with ferns, a
burrow under a stump, a wallow, rocks with a fallen trunk) with their animals, which peep out of the den of the trail
followed and sit in front of it once found.

Medvědice hajná Božena, the keeper of the forest border, shows the book in her panel once the post has brought her a
letter (`TrackingWanted`; `GameState.TrackingStatus` 35, `GameUi.TrackingPanel`), and her green check mark
(`UiIntent.TrackingStart`) sends the player out. `TrackingHunt` is the hunt without scene nodes: whether she has sent
the player out, how many animals are found and the furthest print reached (`Step`, 6 m), with the arrow of the corner
panel (`GameUi.TrackingHud`) back to the trail when the car is 24 m from it (`Lost`, `Lead`); it is stepped by the
system `tracking` (`Game.TickTracking`). At the den a bodiless voice (`Character.CreateTrackingVoice`,
`TrackingAnimalRole`, `ActorIds.TrackingAnimal` 81) stands where the animal is talked to; `Character.Away` keeps it out
of the characters beside the car while no trail is followed. Its question (`CompleteTrackingQuiz`) pays coins and starts
the next trail, and the sixth animal pays a bonus (`TrackingPlans`) and brings the squirrel
(`CollectorPetKind.Squirrel`). Saved as `SaveData.Tracking` (`Started`, `Found`; rule `HasInvalidTracking`); the
furthest print is found again from where the car stands. Checked by `tracking-checks`; `run.ps1 -Capture` shows it with
the views `tracking`, `tracking-panel`, `tracking-trail`, `tracking-night`, `tracking-lost`, `tracking-den`,
`tracking-dens` and `tracking-dens-night`.

### `SheepHerd`, `SheepFlock`, `SheepPlans`, `World.Sheep` and `Game.Sheep`

The shepherd's lost sheep (`docs/SHEEP_PLAN.md`). `World.PlanSheep` runs after the trails are planned, with random
numbers of its own (`Settings.Seed + 8311`), and chooses eight meadows, one in every eighth of the land round the valley
between the ring road and the borders (anywhere round the valley where none fits in its eighth). A meadow
(`SheepSpotFits`) lies on open, nearly level, dry ground off the roads, the rivers, the sand and the bridges, 160 m from
the other meadows, 150 m from the shepherd's homestead and 80 m from the other homesteads, the lighthouse, the dragon
and the balloon, with no trunk on it; `SheepWay` asks `TrackingPath` for a way the car can drive to it from the nearest
open point of a road beyond the old valley. The meadows take no ground: no plant and no grass is left out for them, so
nothing that was there moves. A valley where the eight cannot all be found gets no sheep.
`Tests/Worlds/seed-N.sheep.txt` holds the meadows; planning takes some 40 ms.

Zajíc pastýř Bohouš, the keeper of the mountain border, shows his fold from the start, with no letter needed
(`SheepWanted`; `GameState.ShepherdStatus` 36, `GameUi.ShepherdPanel`), and his green check mark (`UiIntent.SheepStart`)
sends the player out. `SheepHerd` is the herd without scene nodes: the status of every sheep (`SheepStatus`: lost,
following, waiting, home) and how far the followers are behind the car along its way, kept in a `CompanionPath` of 480
points. A lost or waiting sheep within `FindRadius` (9 m) joins; the followers line up behind the car at `Slot` and run
at most `Run` (12 m/s), so a car that drives faster leaves them behind: past `LagWarning` the corner panel asks for a
slower drive, and a sheep `StrayDistance` (60 m) behind its place stops and waits with a beacon over it until the car
comes back. It is stepped by the system `sheep` (`Game.TickSheep`), whose corner panel (`GameUi.SheepHud`) points to a
sheep left behind first, then home once three sheep follow or none is left to find, else to the nearest lost sheep.

`SheepFlock` draws the eight sheep with bells, bleats and beacons, grazing on their meadows (hidden until the player is
sent out), trotting behind the car or waiting. The shepherd's second button (`UiIntent.SheepPen`) asks a question first
(`Departure.Sheep`); then the followers run to the fold of his homestead (`SheepPlans.FoldSpots`, beside the three sheep
of the model that never ran off), jump over the front rail one after another and count themselves. Every sheep pays
`SheepPlans.CoinsPerSheep`, the whole flock `FlockCoins` and the sheepdog puppy (`CollectorPetKind.Sheepdog`). Saved as
`SaveData.Sheep` (`Started`, `Home`, `Following`; rule `HasInvalidSheep`); a following or waiting sheep is put right
behind the car after a load. Checked by `sheep-checks`; `run.ps1 -Capture` shows it with the views `sheep`,
`sheep-panel`, `sheep-herd`, `sheep-lost` and `sheep-fold`.

### `RallyCourse`, `RallyRun`, `RallyGates`, `RallyPlans`, `World.Rally` and `Game.Rally`

The ferrywoman's rally round the land beyond the old valley (`docs/RALLY_PLAN.md`). `World.PlanRally` runs after the
sheep are planned, with no random numbers, and samples the ring road every 2 m into a `RallyCourse` (position, forward
and right at a distance along it, wrapping round; `Project` finds where the car is on it, `LaneAt` which of the three
lanes it is in). Four start arches stand some 30 m past the roads to the borders (`ArchFits`: off and 25 m from the
bridges, 22 m from every junction, on dry, open posts), the river's first, and cut the ring into four stages
(`RallyStage`). Each stage gets three gates near its quarters (`PlanGates`, `GateFits`): 190 m past its start, 150 m
apart, 90 m before its finish, on a straight stretch 40 m from the bridges and junctions, away from the sheep, dens,
balloon, quarry and lighthouse, with all three lanes over 13 m across dry, free of trunks and near the height of the
road. The course takes no ground and its gates have no collision, so nothing that was there moves.
`Tests/Worlds/seed-N.rally.txt` holds it; planning takes some 15 ms.

Liška převoznice Vendula, the keeper of the river border, shows her race card once the postman has brought her a letter
(`RallyWanted`; `GameState.RallyStatus` 37, `GameUi.RallyPanel`), with every stage's medal, the pictures of the borders
it runs between, its best time and a green check mark for each (`UiIntent.RallyStart`). `RallyRun` is the drive of one
stage without scene nodes: it waits for the car to cross the start arch forwards, then reports the gates crossed with
the lane taken and the finish (`RallyEventKind`), counts the time driven plus `RallyPlans.PenaltySeconds` for each wrong
or missed gate, gives up when the car is 45 m off the course for 4 s or 30 m behind the start, and goes on into the next
stage after a finish. It is stepped by the system `rally` (`Game.TickRally`): within `RallyQuestionAhead` (170 m) of the
next gate it asks `QuizSession.NextGate` (any enabled kind but syllables, which are put together, not chosen), and
`RallyGates` draws the three answers on the boards of that gate with small viewports (text or a `WordPicture`) while the
corner panel (`GameUi.RallyHud`, on the left so the gate ahead stays in sight) shows the question with the lanes'
colours above the strip of the stage (`RallyStrip`). A finish earns a medal by the average speed with the penalties
(`MedalFor`: 11.5 m/s gold, 8.5 m/s silver), coins by the medal, `NewMedalCoins` for a better medal, `LapCoins` for four
stages in one go and, with gold on all four, the otter (`CollectorPetKind.Otter`). Saved as `SaveData.Rally` (`Best`,
tenths of a second per stage, 0 when not driven; rule `HasInvalidRally`); medals are worked out from the times, and a
drive under way is not saved. Checked by `rally-checks`; `run.ps1 -Capture` shows it with the views `rally`,
`rally-gate` and `rally-panel`.

### `ExplorerLog`, `LandmarkModels`, `CartographerStand`, `World.Explorer` and `Game.Explorer`

The owl's map of the valley (`docs/EXPLORER_PLAN.md`). `World.PlanExplorer` runs after the rally, with random numbers of
its own (`ExplorerSeed`). It first places the owl's stand (`PlanCartographer`, `CartographerSite`) beside the first
stretch beyond the old valley of the road that joins the ring nearest the village, then one wonder of each of the eight
kinds of `ExplorerPlans` beside the roads of the land beyond the old valley: the kinds are shuffled over the eight
directions round the valley (`EighthOf`), and for each a random one of the places along both sides of every road where
it fits is taken (`LandmarkFits`: open, nearly level, dry ground off the roads, rivers, beach and bridges, 220 m from
the other wonders, 140 m from the owl, away from the homesteads, the lighthouse, the dragon, the balloon, the dens and
ways of the trails, the sheep's meadows and the rally's gates); a second pass allows any direction. A valley where the
stand or a wonder does not fit has no map. The stand and the wonders are left out of the plants, the grass and the
wayside things through `InExplorerZone`, which `InBorderfolkZone` asks, so nothing that was there moves.
`Tests/Worlds/seed-N.explorer.txt` holds them; planning takes some 20 ms.

`LandmarkModels` builds the eight wonders (an oak with a door, a rock arch, a ruined tower, a giant toadstool, standing
stones, a dinosaur's skeleton, a well and a scarecrow), with collision, and a blue flag of the owl beside each that
shows once it is written into her map. Sova kartografka Mapka (`CartographerRole`, `ActorIds.Cartographer` 82,
`Character.DressAsOwl`) opens her panel (`GameState.ExplorerStatus` 38, `GameUi.CartographerPanel`) with the map drawn
by `ValleyMapPicture` (mountains, sea, both rivers, the forest, the roads, the village, her stand, the car and the
wonders: a question mark while hidden, its `LandmarkPicture` with an exclamation mark once seen, with her flag once
written in). `ExplorerLog` holds the map without scene nodes: whether she has shown it, the wonders seen and written in,
and the one her road arrows lead to. The system `explorer` (`Game.TickExplorer`) sees a wonder when the car comes within
its radius and `ExplorerPlans.SpotReach`, from the very start of a game; `ExplorerTrip` (a `RouteGuide`) draws the
arrows to the nearest wonder not yet seen (`UiIntent.ExplorerGuide`) while no delivery, trailer trip or letter shows its
own, and the corner panel (`GameUi.ExplorerHud`) shows its picture and distance. Her green check mark
(`UiIntent.ExplorerRecord`) asks a question (`Departure.Explorer`) and writes every wonder seen into the map for
`CoinsPerLandmark` each and `MapCoins` for the full map, which brings the little owl (`CollectorPetKind.Owlet`). Saved
as `SaveData.Explorer` (`Started`, `Spotted`, `Recorded`, `Guided`; rule `HasInvalidExplorer`). Checked by
`explorer-checks`; `run.ps1 -Capture` shows it with the views `explorer`, `explorer-panel`, `explorer-hud` and
`landmark-0` to `landmark-7`.

### `Tide`, `ShellsLog`, `BeachShells`, `World.Shells` and `Game.Shells`

The shells of the beach (`docs/SHELLS_PLAN.md`). `Tide` turns the clock of the day into the level of the sea: high at
the start and the middle of the day, `Tide.Range` (1.5 m) lower a quarter of a day later. `World.SetTide` moves the
sea's mesh (`BorderWater.SetTide`) and the night boat; the border river keeps its level. The beach lies beyond the edge
where the valley is played (`ValleyBounds`), so `Vehicle.SeaDepth` (`World.SeaDepth`) lets the car on past the edge by
the sea only, down the beach as far as the water is at most 0.3 m deep; caught by the rising tide it may still drive
out. `World.PlanShells` runs after the owl's map and takes the cove below the homestead of the keeper of the sea (or
where the coast comes nearest) and the place of its sign at the edge of the valley. `World.ShellsOfTide` works out the
shells a high tide leaves, with random numbers of their own from the valley and the tide's number (`ShellSeed`), so they
are not saved: `ShellPlans.PerTide` shells of the eight kinds, drawn by `ShellPlans.Weights`, on the wet sand of the
cove that only the low tide uncovers, off the river's mouth and the lighthouse. `Tests/Worlds/seed-N.shells.txt` holds
the cove, the sign and the first two tides.

`BeachShells` lays out the shells of the tide with a twinkle above each and shows those not yet picked up while the sea
leaves them uncovered. `ShellsLog` holds the shells without scene nodes: the tide's number, its shells picked up and how
many of each kind the player has. The system `shells` (`Game.TickShells`) follows the tide, takes the next tide's shells
at every high tide (`Tide.HalfOfDay` changes), picks up a shell the car drives to (`ShellPlans.PickReach`) for
`CoinsPerShell`, more for the first of a kind (`NewKindCoins`) and `AllKindsCoins` for the eighth kind, which brings the
crab (`CollectorPetKind.Crab`, waiting by the keeper of the sea), and by the cove shows the corner panel
(`GameUi.ShellsHud`) with the arrow to the nearest shell uncovered and the eight kinds in pictures (`ShellPicture`).
Saved as `SaveData.Shells` (`Tide`, `Picked`, `Kinds`; rule `HasInvalidShells`). Checked by `shell-checks` and
`outland-checks` (the car goes down the beach and stops at the water); `run.ps1 -Capture` shows it with the views
`shells`, `shells-close` and `shells-high`.

### `FerryLanding`, `BirdIsland`, `FerryRoute`, `FerryLog`, `World.Ferry` and `Game.Ferry`

The ferry to the bird island (`docs/FERRY_PLAN.md`). `World.PlanFerry` runs after the shells, with no random numbers of
its own except the birds' (`FerrySeed`), so nothing planned before it moves. It takes the landing (`FerrySite`) beside
the homestead of the river border on open ground inside the valley, the pier from the edge of the valley straight on to
the water of the border river (`Berth`), the island in the sea before the river's mouth (`Island`, beyond the edge),
the way of the punt down the middle of the river (`FerryRoute`, a Catmull-Rom curve, 20 to 40 seconds) and twelve
clumps of reeds round the island (`World.ReedSpots`). `World.BirdsOfVisit` works out the four birds of a crossing, of
different kinds drawn by `FerryPlans.Weights` and in different reeds, from the valley and the crossing's number, so they
are not saved. `Tests/Worlds/seed-N.ferry.txt` holds the landing, the pier, the island, the way, the reeds and the birds
of the first two crossings; the island is a model of its own, so no older fingerprint changes.

`FerryLanding` is an `ITripTarget` (`TripKinds.Ferry`): five trailer trips of logs and planks (`FerryPlans.CargoOf`)
raise the landing's deck, the pier's piles and boards and the punt; a valley without the log yard or the sawmill has it
finished from the start (`World.FerryBuildable`). `BirdIsland` is the island's mesh with its collision, the pier, the
hide with its telescope, the reeds and the eight birds' models (`Lay`, `HeadOf`, `Cheer`). The heron Klárka
(`BirdwatcherRole`, `ActorIds.Birdwatcher`) opens the panel `GameState.FerryStatus` (`GameUi.BirdwatcherPanel`) in one
of three modes: the loads still to bring, the atlas with the crossing, or the island's telescope and punt home. A
crossing (`Departure.FerrySail`, then `Game.BeginCrossing`) carries the car (`Vehicle.Carry`) and the heron on the punt
along the way while the camera rides behind (`FollowCamera.Ride`); the pedals cut it short. On the island
`World.IslandOpen` lets `World.SeaDepth` allow the car on the island only. The telescope (`FollowCamera.ShowTelescope`,
`SteerPanorama`) is turned by the steering or the mouse; the system `ferry` (`Game.TickFerry`) writes a bird kept within
`FerryPlans.SpotAngle` of the middle for `SpotSeconds` into `FerryLog` with its coins, more for the first of a kind, and
the full atlas brings the kingfisher (`CollectorPetKind.Kingfisher`). `TelescopeOverlay` draws the lens, the filling
ring, the arrow to the nearest bird still hidden and the birds of the crossing (`BirdPicture`). Saved as
`SaveData.Ferry` (`Stage`, `Visit`, `Spotted`, `Kinds`; rule `HasInvalidFerry`); a crossing and a stay on the island are
not, so such a save puts the car back at the landing (`Game.CarPoseToSave`). Checked by `ferry-checks`; `run.ps1
-Capture` shows it with the views `ferry`, `ferry-0`, `ferry-2`, `ferry-panel`, `ferry-ride`, `ferry-island` and
`ferry-telescope`.

### `Castle`, `BeaconTower`, `CastleGuestTrip`, `CastlePlans`, `World.Castle` and `Game.Castle`

The castle on the hill (`docs/CASTLE_PLAN.md`). `World.PlanCastle` runs after the ferry, with no random numbers, so
nothing planned before it moves. Like the balloon, it tries both sides of every road beyond the old valley every 8 m,
highest courtyard first, and takes the first `CastleSite` whose zone (`CastleFits`) is off the roads, the rivers, the
sand and the bridges, clear of everything planned before (`InBorderfolkZone`, `NearCastleSights`: the dens and trails,
the sheep's meadows and ways, the owl's wonders), 480 m from the village, 300 m from the balloon and 160 m from the
homesteads, the lighthouse, the dragon and the landing, with the ground under the walls within 3 m (then 4.5, 6 and 8 m)
and a way from the road to the gate no steeper than 25 degrees. `PlanBeacons` puts a `BeaconSite` beside the homestead
of each border, with the place of its logs towards the road's end; a homestead with no place for it on ground within
2.2 m tries more places further round on ground within 3.5 and then 5.5 m (`BeaconPasses`). `InCastleZone` (part of
`InBorderfolkZone`) keeps the plants, the grass and the wild animals off the castle, its way and the beacons; the plants
are planned as before and only left out (`Vegetation.OutlandCleared`). The wayside flowers were placed earlier and still
stand. `Tests/Worlds/seed-N.castle.txt` holds the castle, the princess, the beacons and the guests, and no older
fingerprint changes.

`Castle` is one node in the castle's frame (local -Z to the gate). Its parts follow the stage, each shown and made solid
(`Obstacles.Add`) from its own delivery: the plinth, two courses of the walls, the walk with its merlons, four round
towers, the gatehouse, the drawbridge on its hinge, the palace, the keep, the roofs and windows, the well and the table
with seven chairs, and the lanterns. Until it is finished a building site stands before it (the stakes of the plan, a
treadwheel crane with a squirrel, heaps of stone and a sign with the count). Its tick (`Game.TickCastle`, system
`castle`) turns the wheel, waves the flags, lowers the drawbridge while the car is near the gate or inside, lights the
lanterns at night, burns the great fire on the keep (`KeepFire`) and sends up fireworks (`Fireworks`;
`CastleFireworks` keeps the three pooled bursts).

`Castle` is the `ITripTarget` of sixteen deliveries (`TripKinds.Castle`, `CastlePlans.CargoOf`). Its four loads of stone
come from the coast quarry and the mountain slope in turn (`StoneSource`, `ITripTarget.SourceFor`), whose loading
question the princess asks from afar (`CompleteCastellanQuiz`). Each `BeaconTower` is a trip of its own with one load of
logs (`TripKinds.CastleBeacon`, index the border). Once all burn, so does the keep. `CastleGuestTrip`
(`TripKinds.CastleGuest`, index the chair) takes the empty trailer to a guest's home. There the guest asks the question
(`ITripTarget.AskerFor`, a `HaulLoad.Guest` handed over like a special load), and the trailer comes back with a copy of
the guest (`Character.Figure`) on its bench (`Trailer.SetPassenger`). At the castle the figure goes to the guest's chair
(`Castle.Seat`) while the guest stays at home. The guests are the four keepers, the balloonist, the owl and the heron
(`World.CastleGuests`, `World.CastleGuestId`). The full table holds the feast with its coins and fireworks and brings
the ghost Bubáček (`CollectorPetKind.CastleGhost`). A valley without the works or the log yard has the castle and the
beacons finished from the start (`World.CastleBuildable`, `BeaconsBuildable`).

Lvice kněžna Libuše (`CastleRole`, `ActorIds.Castellan` 84, registered after the heron and left out of the postcard
stops and the driving courses) opens the panel `GameState.CastleStatus` (`GameUi.CastlePanel`). Its four modes are the
loads, the beacons by their borders, the guests' portraits with the ghost, and the feast held. One green check mark
(`UiIntent.CastleStart`, `Departure.Castle`) sends the trailer for whatever comes next. The castle is saved as
`SaveData.Castle` (`Stage`, `Beacons`, `Guests`, `Feast`; rule `HasInvalidCastle`). `OutlandRules.AsksAsGuest` lets a
guest's question at home be saved. Checked by `castle-checks`; `run.ps1 -Capture` shows it with the views `castle-0`,
`castle-4`, `castle-8`, `castle-12`, `castle`, `castle-close`, `castle-night`, `castle-panel`, `castle-guests`,
`castle-far` and `beacon`.

### `MainLine`, `LineForge`, `LineTrain`, `LineRoute`, `MainLinePlans`, `World.MainLine` and `Game.MainLine`

The great railway across the valley (`docs/MAINLINE_PLAN.md`). `World.PlanMainLine` runs after the castle, with no
random numbers, so nothing planned before it moves. It first finds the forge beside the mountain slope (`PlanLineForge`,
with wider and steeper passes in `LineForgePasses` for a slope that has no level place beside it) and the hub beside the
first join road that leaves an old road (`PlanLineHub`, then `PlanLineHubAnywhere` along every road beyond the old
valley on steeper ground for a valley where no join has room; a `LineStationSite`: a frame with the track along +Z, the
platform and the road on the side `Side`), then for each of three arms a terminal beside the road to its border
(`PlanLineTerminal`) and the track to it. The track is the cheapest path over ground cells of 10 m (`LineSearch`, A*
over `LineCell`: free, the valley's river, or ground it may not cross; `LineWhy` names the reasons: the sea, the border
river, the bridges, everything planned or made, the trees of the old valley and the old valley's middle). The first arm
starts at the hub, every other starts at any point of the track already planned (`LineRoute.Parent`, `Trunk`,
`JunctionAlong`). The path is pulled straight (`LineShortcut`), rounded (Chaikin) and resampled every 2.5 m, and
`LineRoute.Make` gives it a bed that follows the ground, rides on an embankment through dips and on a deck of its own
over the river. No ground changes. `InMainLineZone` (part of `InBorderfolkZone`, so the plants, the grass, the wayside
things and the wild animals of the land beyond the old valley keep off) is a grid of the track's segments plus the
station rectangles and the forge; the flowers and rocks of the old valley in it are hidden (`Vegetation.ClearDrawn`),
its trees are avoided. `Tests/Worlds/seed-N.railway2.txt` holds the places and a hash of every arm, and no older
fingerprint changes. A valley where a place is still not found would have no line; none of the seeds 1 to 300 is such.

`MainLine` is one node at the origin that makes everything in world coordinates at once and only shows and hides it
(`SetStage`): the hub's bed and platform, its station and canopy, for each arm three stretches (a bed, sleepers, two
rails and pillars as `MultiMesh` boxes, without collision), its terminal and its lamps and semaphores. Stakes mark every
stretch still to come, and a flag stands at `Front(step)`, the end of the track laid so far, where the next load is
tipped out. `LineForge` is the hut with its furnace, hammer and chimney (`Forge`), the stack of rails (`SetRails`) and
the stone. `LineTrain` is the engine, tender and flatbed that run along a `LineRoute` (`Stand`, `Run`).

`MainLine` is the `ITripTarget` of seventeen deliveries (`TripKinds.MainLine`, `MainLinePlans.Step`). The rails come
from the forge's own pick-up place (`SourceFor`, `HaulLoad.Rails`), whose loading question the engine driver asks from
afar. `LineForgeTrip` (`TripKinds.MainLineForge`) takes stone to the forge, which makes two rails of it
(`MainLinePlans.RailsPerStone`) and holds four. `Game.MainLine` runs the panel, both kinds of trip, the ride and the
forge: `UiIntent.MainLineRide` asks the ticket question (`Departure.MainLineRide`), then `BeginRide` puts the car on the
flatbed (`Vehicle.Carry`, `FollowCamera.Ride`) and `TickMainLine` (system `mainline`) moves the train along
`MainLine.RideTo(arm)`. At the terminal the car and the driver are put down, and the driver goes home when the car
drives off (`SendEngineerHome`).

Jezevec strojvůdce Kuba (`EngineerRole`, `ActorIds.Engineer` 85, registered after the princess and left out of the
postcard stops and the driving courses) opens the panel `GameState.MainLineStatus` (`GameUi.EngineerPanel`). The line is
saved as `SaveData.MainLine` (`Stage`, `Rails`; rule `HasInvalidMainLine`); a ride is not saved (the car stands on the
hub's apron). Checked by `mainline-checks`; `run.ps1 -Capture` shows it with the views `line`, `line-0`, `line-2`,
`line-5`, `line-9`, `line-14`, `line-far`, `line-night`, `line-forge`, `line-panel`, `line-panel-4`, `line-panel-9` and
`line-ride`.

### `Ship`, `Shipyard`, `TurtleIsland`, `ShipHelm`, `ShipPlans`, `World.Ship` and `Game.Ship`

The ship Albatros and the turtle island (`docs/SHIP_PLAN.md`). `World.PlanShip` runs after the great railway, with no
random numbers, so nothing planned before it moves. It walks the coast 160 to 470 m either way from the homestead of the
sea and keeps a place (`ShipSite`: a frame from the waterline with +Seaward out to sea, the yard's `Edge` 16 m inside
the valley, the drop, the captain's place, the return and the anchorage) whose beach is low and at least 40 m wide, far
from the lighthouse, the cove of the shells, both rivers and the bird island, and whose ground on the edge is dry, open,
within 3.2 m from its lowest to its highest point and near a road (`ShipyardFits`, which logs the reasons it refused);
of those it takes the one nearest the great line's station by the sea whose island fits. A coast with no such ground
tries again with 5, 7.5 and 11 m (`ShipyardLevels`), which about one valley in eight needs. `PlanTurtleIsland` puts the
island 250 to 400 m out at sea and along the coast, off the bird island, and four buoys evenly along the way from the
anchorage to the island's pier, each pushed out until it lies in deep water at low tide. No ground changes: the island
has a mesh and a collision of its own. `InShipZone` (part of `InBorderfolkZone`) keeps the plants off the yard's ground.
`ShipDepth` is the water the ship may sail on: negative on land, on both islands and beyond 380 m from the way.
`Tests/Worlds/seed-N.ship.txt` holds the places, the captain and the treasures of the first three voyages, and no older
fingerprint changes.

`Ship` is the ship's model (local +Z the bow), shown part by part by `SetStage`: the keel, the ribs, four rows of
strakes, the deck, the cabin with the wheel, the lanterns, the anchor, the masts and two sets of sails, which `SetSails`
fills or furls; the shelf of treasures (`SouvenirModels`) and the cat Kormidlík on the bow follow `SetTreasures`, and
`Float` rocks it on the water. `Shipyard` is the shed on the edge, the slipway with its cradle and scaffolding, the
pier, the hedgehog Hoblík (hammering while the ship is built, fishing from the pier after) and the buoys (`Ring`).
`TurtleIsland` is the island with its palms, pier and three nests (`Lay`, `Waiting`, `Reveal`).
`TrailerModel.AnchorPile` draws the anchor on the trailer and beside the forge (`World.ForgedAnchor`).

`Ship` is the `ITripTarget` of fourteen deliveries (`TripKinds.Ship`, `ShipPlans.Step`), tipped out on the edge of the
yard. The anchor (`HaulLoad.Anchor` 16) comes from the forge of the great line (`SourceFor`), whose loading question the
captain asks from afar; `ShipForgeTrip` (`TripKinds.ShipForge`) takes stone there first and the forge forges the anchor.
In a valley without that forge the anchor's step is skipped, and without the log yard, the sawmill or the glassworks the
ship floats from the start (`ShipBuildable`). The cloth of the sails is a special load the farmer gives. The last
delivery launches the ship down the slipway to its anchorage (`TickLaunch`).

The voyage is steered by the child. `ShipHelm` (scene-free, so the checks sail it with any input) turns the rudder with
the steering, fills the sails with the accelerator and furls them with the brake, hands the helm to an autopilot towards
the next buoy when the steering is left alone, and turns the bow away from water shallower than `LeastDepth`, so the
ship can neither ground nor leave the sea. `ShipVoyage` rings the buoys it passes (`BuoyReach`, a coin each), skips
those left behind and docks by itself near the berth. `Game.Ship` puts the car on the deck (`Vehicle.Carry`,
`FollowCamera.Ride`), and `TickShip` (system `ship`) sails it; `ShipInputOverride` stands in for the player in the
checks. At the island `World.TurtleIslandOpen` lets `SeaDepth` open the island to the car and nothing else beyond the
valley. Each voyage (`UiIntent.ShipSail`, `Departure.ShipSail`) lays two turtles on treasures drawn by
`World.TreasuresOfVoyage` from the seed, the voyage's number and the kinds already found (the first a missing kind), so
the nests are not saved. A turtle the car stops by asks a question (`Departure.ShipTurtle`, asked in the state
`Exploring` by the captain) and leaves its treasure for the cabin. The voyage home (`UiIntent.ShipHome`) needs no
question and the pedals cut it short.

Mrož kapitán Vojta (`CaptainRole`, `ActorIds.Captain` 86, registered after the engine driver and left out of the
postcard stops and the driving courses) opens the panel `GameState.ShipStatus` 42 (`GameUi.CaptainPanel`, modes
`CaptainMode.Build`, `Sail` and `Island`). The ship is saved as `SaveData.Ship` (`Stage`, `Anchor`, `Voyage`, `Kinds`;
rule `HasInvalidShip`); a voyage and a stay on the island are not saved (the car stands at the yard). Checked by
`ship-checks`; `run.ps1 -Capture` shows it with the views `ship-0`, `ship-4`, `ship-8`, `ship-12`, `ship`, `ship-night`,
`ship-far`, `ship-panel`, `ship-panel-10`, `ship-sail`, `ship-island`, `ship-turtle` and `ship-cabin` (`ShipCaptures`).

### `TrafficPark`, `TrafficLesson`, `TrafficParkPlans`, `World.TrafficPark` and `Game.TrafficPark`

The traffic park of the stork warden (`docs/TRAFFIC_PARK_PLAN.md`), the one task beyond the old valley without a
question. `World.PlanTrafficPark` runs after the ship, with no random numbers: it walks the roads beyond the old valley
every 8 m on both sides and keeps the place nearest to the middle of the village where the whole park fits
(`TrafficParkFits`: inside the valley, off the other roads, the rivers, the sand, the bridges and every zone planned
before it, away from the homesteads, the sights, the sheep and the rally's arches, its ground within 2.5, 4 or 6 m).
`TrafficParkSite` is its frame: +Z (along) from the road into the park, +X (across) `Up × Inward`. `InTrafficParkZone`
(part of `InBorderfolkZone`) keeps plants, grass and wayside things off it; the trees planned there stay in the plan, so
nothing else moves. `Tests/Worlds/seed-N.trafficpark.txt` holds the place and the warden, and no older fingerprint
changes.

`TrafficParkPlans` is the plan in the park's frame: three streets each way that meet at nine crossroads (numbered
`column + 3 * row`), the ways up to the traffic light, the zebra and the STOP line (`TrafficApproach`), the slow street
by the nursery, the routes of the golden arrows, the goals, speeds and coins, and the grid's turns (`MoveOf`, `Turn`:
driving along +Z the right hand is -X). `TrafficPark` builds the fence, the gate with its arch, the houses, the paint on
the ground (one vertex-coloured mesh lying on the terrain), the signs (`TrafficSigns`, after the Czech P 6, IP 6, A 10,
A 12b and IP 2; a triangle is a thin `PrismMesh`, as a Godot cylinder has four sides at least), the light
(`TrafficLight`, a material of its own per lamp), the arrows (a `MultiMesh`), the ducks (`TrafficWalkers`), the flag of
a full licence and the whistle (a sound made per instance).

`TrafficLesson` (scene-free, in `Tasks`) is one lesson (`TrafficRule`: light, crossing, turns, STOP, slow, final). It
is told where the car is and which way it faces in the park's frame, works its speed out from the positions (so the
checks can move the car with `SetPose`), and returns `TrafficEvent`s: a rule kept, a rule broken with the point the car
goes back to, the warden's word for the next crossroads and its reminder, the end, or the car leaving the park.
`Game.TrafficPark` (system `traffic park`) turns them into the warden's words, the coins, the whistle and the car put
back, puts the stamp in the licence and brings the snail Pomalík (`CollectorPetKind.Snail`) with the sixth.

Čáp strážník Kamil (`TrafficWardenRole`, `ActorIds.TrafficWarden` 87, registered after the captain and left out of the
postcard stops and the driving courses) opens the panel `GameState.TrafficParkStatus` 43 (`GameUi.TrafficParkPanel`,
the licence with a picture per lesson; `UiIntent.TrafficLesson`). A lesson is open once all before it are stamped. The
corner panel (`GameUi.TrafficParkHud`) shows the lesson's sign, a ring per place, the speedometer from the snail to the
hare and the hand with an arrow after a wrong turn (`TrafficPicture`, `TrafficDial`, `TrafficDots`). The licence is
saved as `SaveData.TrafficPark.Stamps` and `Earned` (rule `HasInvalidTrafficPark`: six stamps in order, the panel only
at the warden; the licence can be begun again, see `StampCard` below); a lesson under way is not saved. Checked by
`traffic-park-checks`; `run.ps1 -Capture` shows it with the views `traffic`, `traffic-full`, `traffic-close`,
`traffic-panel`, `traffic-light`, `traffic-zebra`, `traffic-turns`, `traffic-stop` and `traffic-nursery`
(`TrafficCaptures`).

### `RecyclingYard`, `RecyclingRun`, `RecyclingPlans`, `World.Recycling` and `Game.Recycling`

The collection yard of the raccoon dustman (`docs/RECYCLING_PLAN.md`), a second task beyond the old valley without a
question: the child learns which coloured container each kind of waste goes in, by colour and by picture, with nothing
to read. `World.PlanRecyclingYard` runs after the traffic park with a random generator of its own (`RecyclingSeed`): it
tries places every 8 m on both sides of the roads beyond the old valley, nearest the village first, with ever looser
slopes, and takes the first where the yard fits (`RecyclingYardFits`, the traffic park's tests and 70 m from its gate)
and fourteen piles can lie on the verges round it (`PlanLitter`, 80 to 500 m away and apart, the eight nearest for the
first row). `RecyclingSite` is the frame: +Z (along) from the road into the yard, +X (across) `Up × Inward`; a driver
going in has the right hand on -X, so the lane in and the first row are on -X. The yard and the piles take no tree out
of the plan; `InRecyclingZone` leaves the trees of the yard unbuilt. `Tests/Worlds/seed-N.recycling.txt` holds the
place, the order of the containers and the piles, and no older fingerprint changed.

`RecyclingPlans` holds the seven kinds (`WasteKind`, `WasteSpec`: colour, three things, the raccoon's words and what
is made of it), the piles (two of each kind, the first row's four kinds first), the layout and the coins.
`RecyclingYard` builds the fence, the gate with a board of the seven colours, the paint, the containers with their
lids, glows and the tarps of the second row, the golden arrow over a pad, the things made of a kind
(`RecyclingProducts`) and the clink and buzz, made per instance. `LitterPiles` are the piles by the roads
(`WasteModels`) and the flowers with a butterfly that grow where one was taken away. `RecyclingRun` (scene-free, in
`Tasks`) is one run of piles or the big clean-up: it loads a pile where the car stands still by it, answers once per
stop on a pad and returns `RecyclingEvent`s. `Game.Recycling` (system `recycling`) turns them into the raccoon's
words, the coins, the stamps, the golden arrow for a kind carried for the first time and the blinking of the right
container after a mistake; the trailer carries a load of its own (`Trailer.SetCargo`, not saved) and tips it out.
`RecyclingTrip` leads the road arrows to the nearest pile and back to the gate.

Mýval popelář Metoděj (`RecyclerRole`, `ActorIds.Recycler` 88, left out of the postcard stops and the driving courses)
opens the panel `GameState.RecyclingStatus` 44 (`GameUi.RecyclingPanel`: the eco card, a container and two stamps per
kind with a star for the first try, the cup; `UiIntent.RecyclingStart` and `UiIntent.RecyclingCleanup`). The corner
panel (`GameUi.RecyclingHud`, `WastePicture`) shows what the trailer carries and, after a mistake, the container where
it belongs. The eighth pile opens the second row, the second load of a kind makes its thing, and the big clean-up with
at most one mistake brings the cup and the cub Šustík (`CollectorPetKind.Raccoon`). Saved as `SaveData.Recycling`
(`Cleared`, `FirstTry`, `Cup`; rule `HasInvalidRecycling`: fourteen piles, a star only on a cleared pile, the second
row only after the first, the cup only with every pile, the panel only at the raccoon); a run under way is not saved.
Checked by `recycling-checks`; `run.ps1 -Capture` shows it with the views `recycling`, `recycling-full`,
`recycling-close`, `recycling-panel`, `recycling-pile`, `recycling-tip`, `recycling-wrong` and `recycling-mixed`
(`RecyclingCaptures`).

### `ClockTower`, `ClockLesson`, `ClockPlans`, `World.ClockTower` and `Game.ClockTower`

The clock plaza of the cat clockmaker (`docs/CLOCK_TOWER_PLAN.md`), a third task beyond the old valley without a
question: the child learns the clock, the hours and the parts of a day, with nothing to read. The car is the hour
hand: a round plaza has a one-way ring driven clockwise with a pad before each of twelve stones with the numbers and
their dots (the six is the arch over the way in), and a golden hand on the lawn points from the tower at the car.
`World.PlanClockTower` runs after the collection yard with a random generator of its own (`ClockSeed`): it tries places
every 8 m along the roads beyond the old valley, nearest the village first, and takes the first where the plaza fits
(`ClockTowerFits`, 70 m from the traffic park and the yard), with passes of ever steeper ground that run only when the
strict one found nothing; `PlanStoppedClocks` puts four stopped clocks on posts by the roads, 100 to 600 m away and
apart, with a looser pass. `ClockSite` is the frame, mirrored as seen from above like the other sites
(`docs/LESSONS.md`): the three lies on -X, so `ClockPlans.OnCircle` takes `(-sin a, cos a)` and `ClockPlans.Yaw` turns
the models. `InClockZone` leaves the plants of the plaza unbuilt; `Tests/Worlds/seed-N.clock.txt` holds the place, the
stopped clocks with their hours and the cat, and no older fingerprint changed.

`ClockPlans` holds the plan (radii, pads, the angle of an hour, which way is clockwise), the seven lessons
(`ClockLessonKind`), the six scenes of the kitten's day (`DayScene`, `DayActivity`), the hours each lesson draws, the
coins and the mapping between an hour of the whole day and `Weather.Clock` (`ValleyClock`, `HourOfValley`, `Hour24`).
`ClockTower` builds the paint of the dial, the gold pads, the hedge (a `MultiMesh`), the stones with their lamps, the
arch, the tower with four dials, a sky window over each (a disc with the sun and the moon turned to an hour of the
whole day) and the cuckoo's door, the workshop with the clocks set going, the hands on the lawn and the flag; the
cuckoo, the knock and the tick are generated per instance (`ClockModels`). `StoppedClocks` are the posts by the roads.
`ClockLesson` (scene-free, in `Tasks`) is one lesson or the setting of the valley's time: it is told where the car is
in the plaza's frame and which way it faces, counts the numbers of the round, decides a stop on a pad (at most once
per drive), takes a stopped clock when the car stands by its post and returns `ClockEvent`s. `Game.ClockTower` (system
`clock tower`) turns them into the cat's words, the cuckoo's calls (again after a wrong stop or 16 s of nothing in the
lesson of listening), the knocks, the coins and the stamps; it points the hands of the tower at the car's hour, or at
the hour to read, or at the valley's time once the card is full; turns the sky window to a scene's hour; and in the
big day sets `Weather.SetClock` to each scene's hour, and to seven in the morning at the end. The stopped clocks ride
on the trailer as a load of their own (`Trailer.SetCargo`, not saved), led by a `RecyclingTrip` named `ClockTrip`;
`ClockUsesTrailer` keeps the raccoon, the stork and the idle trailer away meanwhile, and a lesson ends when a trailer
trip, a delivery, a run of the raccoon or a lesson of the stork begins.

Kocour hodinář Tobiáš (`ClockmakerRole`, `ActorIds.Clockmaker` 89, left out of the postcard stops and the driving
courses) opens the panel `GameState.ClockStatus` 45 (`GameUi.ClockPanel`: the card of seven pictures with their
stamps, a green check mark under each open lesson, `UiIntent.ClockLesson`; with a full card the sun and the moon,
`UiIntent.ClockSetTime`, set the valley's hour: the sun from six in the morning to five in the afternoon, the moon from
six in the evening to five in the morning). The corner panel (`GameUi.ClockHud`, `ClockPicture`) shows the lesson's
picture, what is wanted now (a number with its dots, a dial, the cuckoo, a scene of the day, the clock on the
trailer), a ring per hour and a note. The seventh stamp brings the cuckoo Kukulka (`CollectorPetKind.Cuckoo`). Saved as
`SaveData.ClockTower` (`Stamps`, `Fixed`; rule `HasInvalidClockTower`: seven stamps in order, a clock going only after
the first five stamps, the stamp of the stopped clocks exactly when all four go, the panel only at the cat); a lesson
under way is not saved. Checked by `clock-checks`; `run.ps1 -Capture` shows it with the views `clock`, `clock-full`,
`clock-night`, `clock-close`, `clock-panel`, `clock-round`, `clock-hand`, `clock-day` and `clock-stopped`
(`ClockCaptures`).

### `RescueStation`, `RescueLesson`, `RescuePlans`, `World.Rescue` and `Game.Rescue`

The rescue station of the St. Bernard (`docs/RESCUE_PLAN.md`), a fourth task beyond the old valley without a question:
the child learns the emergency numbers (150 the fire brigade, 155 the ambulance, 158 the police, 112 for everything),
which service helps when, to tell where a place is by what is seen there and to drive carefully with someone hurt, with
nothing to read but the numbers. `World.PlanRescueStation` runs after the clock plaza with a random generator of its
own (`RescueSeed`): it tries places beside the roads beyond the old valley, nearest the village first, and takes the
first where the yard fits (`RescueStationFits`, 70 m from the traffic park, the collection yard and the clock plaza),
with passes of steeper ground that run only when the strict one found nothing; `PlanRescueSpots` puts eight places on
the verges, 100 to 700 m away and apart (looser passes after the first), each with a hydrant 12 m along its road.
`RescueSite` is the frame (X across, Y inward from the road), mirrored as seen from above like the other sites; the
fire brigade's garage is on +X. `World.RescueLandmarkPoint` is a point on the verge of the road a wonder of the valley
is seen from, where a caller by a wonder waits and where a lost young one's mother waits at home. `InRescueZone` leaves
the plants of the yard unbuilt; `Tests/Worlds/seed-N.rescue.txt` holds the place, the eight places with their hydrants
and the St. Bernard, and no older fingerprint changed.

`RescuePlans` holds the services (`RescueService`, their numbers, colours, `Reaches` and `ServiceOf`), the plan of the
yard (the fence, the gate, three garages with their pads, the infirmary, the hydrant, the tower of 112), the driving
(a stop, the reach, the water, what a rough drive is, when the arrows come), the seven lessons (`RescueLessonKind`),
their calls drawn from a seed (`Calls`, `RescueCall`: a service, a place by a road or a wonder, the animal, the
strength of a fire, the home of a lost young one, a call for 112 alone) and the coins. `RescueStation` builds the
paint, the gold pads, the fence, the building with three garages whose doors roll up over their parked cars, the tower
with its blue lamp, the infirmary, the hydrant and the phone post; `RescueScenes` keeps the hydrants by the roads and
shows what a call needs (a burning haystack with its flames and smoke, the spray of the hose, a hurt little animal, a
lost young one and its mother); `RescueModels` makes the models. No sound of the station is recorded or generated:
the station, the scenes and the livery raise a `RescueSound` (the three sirens, the ring, the busy tone, a shut door,
the water, the crying and a cry of pain) and the game's voice says it as a child would (`RescueTexts.Sound`: a siren
"Húúú, húúú", the phone "Crrr", the crying "Bú hú hú"), higher or lower (`Game.SayRescueSound`, `Game.SpeakSound`).
The ring, the water and the crying are left out while anyone speaks, the crying as loud as the car is near; the words
said right after any other sound wait for it.

`RescueLesson` (scene-free, in `Tasks`) is one lesson: it is told where the car is, in the yard's frame and on the
flat, and which way it heads; it works out how fast the car goes and how hard it brakes and turns (a jump of the game
is no drive, `RescuePlans.Jump`), and leads each call through its phases (`RescuePhase`: the number dialled, the
garage, the water, out, carried to the infirmary or home, back) returning `RescueEvent`s; the lessons of the garages
and of the phone end when the car leaves the yard. `Game.Rescue` (system `rescue`) turns them into the St. Bernard's
words, the busy tone, the doors, the sirens, the glowing pads, the scenes and their cries (louder as the car comes
nearer), the coins and the stamps; while a call waits in the yard the phone rings, and once the car stands it is
answered. The car becomes a rescue car (`RescueLivery`, a child of the vehicle: a light bar with two blue lamps on top
of the highest visible part of whatever model the car is, its base in the service's colour, the number on plates and
the siren). The tank, the stretcher and the little cage ride on the trailer (`Trailer.SetCargo`, not saved), led by a
`RecyclingTrip` named `RescueTrip`; `RescueUsesTrailer` keeps the raccoon, the stork, the cat and the idle trailer away
meanwhile, and a lesson ends when a trailer trip, a delivery, a run or another lesson begins.

Bernardýn záchranář Barry (`RescuerRole`, `ActorIds.Rescuer` 90, left out of the postcard stops and the driving
courses) opens the panel `GameState.RescueStatus` 46. It is the card (`GameUi.RescuePanel`: seven pictures with their
stamps, a green check mark under each open lesson, `UiIntent.RescueLesson`; with a full card the beacon,
`UiIntent.RescueBeacon`), or while a call waits the phone (`GameUi.RescuePhone`: a picture of what happened, with the
wonder the caller sees, the digits dialled, the keys from 0 to 9, `UiIntent.RescueKey`, those of the number lit gold in
the first two calls of the lesson of the phone, the green handset `UiIntent.RescueDial` and the red one
`UiIntent.RescueClear`, which wipes the digits or puts the phone down and so ends the lesson). The corner panel
(`GameUi.RescueHud`, `RescuePicture`) shows the lesson's picture, what is wanted now (the phone, the door, the tank and
its water, what happened, an ear that hears the cry, three hearts of a careful drive, the wonder of a home, the
station), a ring per call and a note. The seventh stamp brings the dalmatian puppy Flíček
(`CollectorPetKind.Dalmatian`). Saved as `SaveData.Rescue` (`Stamps`, `Beacon`; rule `HasInvalidRescue`: seven stamps
in order, the beacon only with all of them, the panel only at the St. Bernard); a lesson under way is not saved.
Checked by `rescue-checks`; `run.ps1 -Capture` shows it with the views `rescue`, `rescue-full`, `rescue-close`,
`rescue-panel`, `rescue-phone`, `rescue-garage`, `rescue-fire`, `rescue-ambulance` and `rescue-police`
(`RescueCaptures`).

### `ShapeYard`, `ShapeLesson`, `ShapeBoard`, `ShapePlans`, `World.ShapeYard` and `Game.ShapeYard`

The shape yard of the giraffe crane driver (`docs/SHAPES_PLAN.md`), a fifth task beyond the old valley without a
question: the child learns the solids (a cube, a block, a ball, a cylinder, a cone and a roof), what rolls, the faces
they print and the holes they go through, *on, under, beside, in front of* and *behind*, left and right, patterns and
towers counted by a plan, with nothing to read but the numbers of a plan. `World.PlanShapeYard` runs after the rescue
station and draws no random number: of the places beside the roads beyond the old valley it takes the one nearest the
village where the yard fits (`ShapeYardFits`: 75 m from the gates of the traffic park, the collection yard, the clock
plaza and the rescue station, clear of the piles, the stopped clocks and the rescue places by the roads), with passes
of steeper ground (2.5 to 15 m) that run only when the stricter ones found nothing. `ShapeYardSite` is the frame (X
across, Y inward from the road), mirrored as seen from above like the other sites, so +X is on the left seen from the
gate. `InShapeYardZone` leaves the plants of the yard unbuilt; `Tests/Worlds/seed-N.shapes.txt` holds the place, the
hedgehogs' plot and the giraffe, and no older fingerprint changed.

`ShapePlans` (in `Buildings`) holds the solids and their colours (`ShapeSolid`, `ShapeColor`, `ShapePiece` with the
code it is saved as), what rolls, the face a solid prints (`ShapeHole`) and the holes it fits, the plan of the yard (six
shelves and four bins of little cubes, the board of 3 × 3 cells, the ramp with ten skittles, the paint pad, the wall
with four holes, nine posts, three golden circles and the hedgehogs' plot by the gate), the driving (a stop, a bin that
loads while the car stands, a jump of the game) and the eight lessons (`ShapeLessonKind`, with the free building as a
ninth kind without a stamp), whose tasks (`ShapeTask`) are drawn from a seed, the rows of the posts, the house and the
coins. `ShapeYard` builds the paint (its layers well above a sloped ground, `docs/LESSONS.md`), the gold glows of the
pads, the cells and the circles, the fence with a crane beam over the gate, the store, the board with its stacks, the
posts, the plot with its house and the flag; `ShapeRamp` lets a solid go (a ball and a cylinder roll straight and
knock skittles down, a cone turns in a circle, the rest slides and stops), `ShapeWall` pushes a solid at a hole where a
little hedgehog waits and `ShapeSolids` makes the meshes. No sound is recorded or generated: the yard raises a
`ShapeSound` (a knock, a roll, a crash, a drop, through) and the game's voice says it (`ShapeTexts.Sound`).

`ShapeBoard` (scene-free, in `Tasks`) is the board, nine stacks of at most five pieces, with the pure rules: where a
relation stands, whether the towers match a plan, which piece of the house comes next, and the codes of the save.
`ShapeLesson` (scene-free) is one lesson: it is told where the car is in the yard's frame and on the flat, works out
how fast it goes, acts once on a pad when the car stops after a drive (a bin and a tower of a plan go on while it
stands), judges a turn at a golden circle against the way the car came in, keeps the pieces on the trailer and returns
`ShapeEvent`s. `Game.ShapeYard` (system `shapes`) turns them into the giraffe's words and her bending neck, the stacks
on the trailer (`Trailer.SetCargo`, not saved), the ramp, the prints, the wall, the glowing pads, the corner panel, the
coins and the stamps; the house of the last lesson is built on the board, appears at the plot and golden arrows (a
`RecyclingTrip` named `ShapeTrip`) lead the car to the hedgehogs. `ShapesUseTrailer` keeps the raccoon, the stork, the
cat, the St. Bernard and the idle trailer away meanwhile, and a lesson ends when the car leaves the yard or another
trailer task begins.

Žirafa jeřábnice Žofie (`CraneRole`, `ActorIds.Crane` 91, dressed by `Character.DressAsGiraffe`, left out of the
postcard stops and the driving courses) stands behind the board and opens the panel `GameState.ShapesStatus` 47: the
card (`GameUi.ShapesPanel`: eight pictures with their stamps and a green check mark under each open lesson,
`UiIntent.ShapesLesson`, and with a full card a big button of the free building). The corner panel (`GameUi.ShapesHud`,
`ShapePicture`) shows the lesson's picture, what is wanted now (a solid, the skittles, a hole, the board seen from the
gate with the cells lit and the piece ghosted, an arrow turning left or right, a row with its question, a plan with
numbers and dots, a picture of towers, the house), a ring per task and a note. The eighth stamp brings the giraffe calf
Kostička (`CollectorPetKind.GiraffeCalf`, model `GiraffeCalfModel`). Saved as `SaveData.Shapes` (`Stamps`, `Board`;
rule `HasInvalidShapes`: eight stamps in order, nine cells of at most five known pieces, a building only with a full
card, the panel only at the giraffe); a lesson under way is not saved, the free building is. Checked by
`shapes-checks` and the rules of the board by `unit-checks`; `run.ps1 -Capture` shows it with the views `shapes`,
`shapes-full`, `shapes-close`, `shapes-panel`, `shapes-store`, `shapes-ramp`, `shapes-places`, `shapes-posts`,
`shapes-towers` and `shapes-house` (`ShapesCaptures`).

### `DuoMeadow`, `DuoLesson`, `DuoRules`, `DuoPlans`, `World.Duo` and `Game.Duo`

The ants' meadow for two (`docs/DUO_PLAN.md`), the first task only for the game for two: both cars play it together,
one alone cannot. `ActorRole.ForTwo` marks such a task, and `Character.Guide` gives it a red marker (`ff3b30`) instead
of the yellow one, so that a later task for two needs one line for it. The ants show the marker only while the screen
is divided (`DuoRole.TwoPlaying`, set by `Game.ShowAntsMarker` from `UpdatePostGuides`, which the division and its end
call), have no talk hint in the game for one (`RewardAvailable` is off, `DuoRole.ShowHint` and `InvitesTalk` answer only
two) and, when talked to there, only say that two cars are wanted while the button of the game for two blinks
(`GameUi.BlinkSplitButton`).

`World.PlanDuoMeadow` runs after the shape yard and draws no random number: of the places beside the roads beyond the
old valley it takes the one nearest the village where the meadow fits (`DuoMeadowFits`: 75 m from the gates of the
traffic park, the collection yard, the clock plaza, the rescue station and the shape yard), with passes of steeper
ground that run only when the stricter ones found nothing; `DuoStore` then looks for the ants' store along the same road
70 to 210 m away, then with looser passes every 10 m from 60 to 300 m and farther from the road (seed 16), and puts
it in a corner of the meadow only when none fits. `DuoSite` is the frame (X across, Y inward from
the road, +X on the left seen from the gate). `InDuoZone` leaves the plants of the meadow and of the store unbuilt;
`Tests/Worlds/seed-N.duo.txt` holds the place, the store and the ants, and no older fingerprint changed.

`DuoPlans` (in `Buildings`) holds the plan of the meadow (two grids of eleven leaves, 0 to 10, Tik's on the left for
the first car and Tak's on the right for the second, the board, the anthill and the pile of logs), the six lessons
(`DuoLessonKind`: together, the same number, five, ten, more and less, the log, with the free play as a seventh kind
without a stamp), their rounds (`DuoTask`) drawn from a seed, the distances of the log and the coins. `DuoMeadow` builds
the fence of twigs, the red gate, the leaves with their numbers and dots and their glows, the board, the anthill, the
pile, the log carried across the two roofs or lying where it fell, the store with its logs, the flag and the little ant
Zrnko. `DuoRules` (scene-free, in `Tasks`) says which pair answers a round, what the other car needs once one has
chosen and how far apart the cars hold the log. `DuoLesson` (scene-free) is one lesson: told where both cars are, it
finds the leaf each stands on (each car only in its own grid), judges a round when both stand, says when one chose
first, and carries the log, lets it slide down and lays it down at the store; it returns `DuoEvent`s.

`Game.Duo` (system `duo`) turns them into the ants' words, the glowing leaves, the board, the log, the red arrows (a
`RecyclingTrip` named `DuoTrip` with a red `RouteGuide.Tint`), the panel at the top (`GameUi.DuoHud`, one over both
halves of the screen, with `DuoPicture` drawing the round), the coins and the stamps. The first car is always Tik and
the second Tak, whichever leads; a lesson is in `LeadBusy`, sets both cars at the gate when it begins and ends when both
cars leave the meadow (with the log, when the leading car is far from the meadow and the store), when another task
begins, when a game is loaded and when the screen is made whole (`EndSplitScreen`). Mravenci nosiči Tik a Tak
(`DuoRole`, `ActorIds.Ants` 92, dressed as two ants by `Character.DressAsAnts`, left out of the postcard stops and the
driving courses) open the panel `GameState.DuoStatus` 48: the card for two (`GameUi.DuoPanel`, six pictures with their
stamps and a green check mark under each open lesson, `UiIntent.DuoLesson`, and with a full card a button of the free
play). The sixth stamp brings the little ant Drobek (`CollectorPetKind.Ant`, a world pet after the first car, model
`AntModel`) and lets Zrnko run after the second car while the screen is divided. Saved as `SaveData.Duo` (`Stamps`;
rule `HasInvalidDuo`: six stamps in order, the panel only at the ants); a lesson under way is not saved. Checked by
`duo-checks` and the rules by `unit-checks`; `run.ps1 -Capture` shows it with the views `duo`, `duo-close`,
`duo-panel`, `duo-sum`, `duo-log` and `duo-pets` (`DuoCaptures`).

### `FootballPitch`, `FootballMatch`, `FootballBall`, `FootballRules`, `World.Football` and `Game.Football`

The football pitch for two (`docs/FOOTBALL_PLAN.md`), the second task for two (`ActorRole.ForTwo`, red marker): the two
cars push a big ball into each other's goal, and a goal counts only when its scorer answers a question right. Kohout
rozhodčí Kryštof (`FootballRole`, `ActorIds.Referee` 93, dressed by `Character.DressAsRooster`, left out of the postcard
stops and the driving courses) shows his marker only while the screen is divided; in the game for one he says that two
cars are wanted and the button of the game for two blinks, and the ball can still be pushed round the pitch.

`World.PlanFootballPitch` runs after the ants' meadow and draws no random number: of the places beside the roads beyond
the old valley it takes the one nearest the village where the pitch fits (`FootballPitchFits`: also 75 m from the ants'
meadow), with passes of steeper ground that run only when the stricter ones found nothing. `FootballSite` is the frame
(X along the road, Y inward), and `InFootballZone` keeps plants off it. `Tests/Worlds/seed-N.football.txt` holds the
place and the referee; no older fingerprint changed.

The pitch is level, but the ground under it is not changed: the world fingerprints hash the heights of the outland every
25 m and the homes of its animals, so digging the pitch into the ground would change them. It lies instead on
`LevelDeck` (shared with the garden maze), a level top 20 cm above the highest ground under it, with an even ramp from
the road side (the apron) and banks of earth on the other sides, all with collision. `FootballPitch.Floor` is the deck's
top there and the ground elsewhere; the cars are told the top (`Vehicle.Deck`, set to `World.DeckTop`), as they are told
a bridge's, so that they lean with the deck and not with the ground under it. The search takes no place where the deck
would stand more than `FootballPlans.MaxRise` (2.5 m) over the ground at the ways in, so that the cars can drive up.

`FootballPlans` (in `Buildings`) holds the sizes (a pitch 44 by 28 m, goals 8 m wide, 11 m when wider), the starting
places, the coins and the five goals that win. `FootballPitch` builds the striped grass and its lines, the low boards
with two ways in from the road, the goals with their nets (a usual and a wider one at each end), the scoreboard and the
ball. `FootballBall` (scene-free, in `Tasks`) is the ball's own physics on the plane of the pitch, without the engine,
because the cars are `CharacterBody3D` and could not be pushed back: it rolls and hops, the grass slows it, it bounces
off the oriented box of each car (a car's speed is taken from how far it moved, so it works for driven and set cars
alike), off the boards, the posts and the nets, and returns the end whose goal it went into once the whole ball is over
the line. `FootballRules` says who scores at an end (own goals too), when a goal is wider (its owner two goals ahead)
and which results a save may hold. `FootballMatch` (scene-free) is the match: the kick-off with both cars in their
halves, a goal that waits for its question (`Waiting`), `Count`, the ball thrown back onto the centre spot when it is
stuck, and, outside a match, the ball rolled back out of a goal.

`Game.Football` (system `football`) moves the ball with the two cars, shows the pitch, the panel at the top over both
halves (`GameUi.FootballHud`, `FootballPicture` draws the score) and the referee's words. A goal hands the lead to the
scorer (`HandLeadTo`), so the scorer's controls answer, and asks a question as `Departure.FootballGoal`; a right answer
counts the goal (`CountFootballGoal`, coins) and a wrong one does not (`MissFootballGoal`, called from `SubmitAnswer`
before `MissAnswer`; the referee says the right answer of a sum or a sign). A match is in `LeadBusy` and ends with five
goals (coins, the chick), when both cars leave the pitch, when the screen is made whole, and when a game is loaded. The
referee opens `GameState.FootballStatus` 49 (`GameUi.FootballPanel`, a green check mark `UiIntent.FootballStart`). The
first match played brings Kuřátko Míček (`CollectorPetKind.Chick`, model `ChickModel`). Saved as `SaveData.Football`
(`Matches`, `LastFirst`, `LastSecond`; rule `HasInvalidFootball`); a match under way is not saved, and a goal's question
is taken out of every save (`Game.WithoutFootballGoal`; `HasInvalidDeparture` refuses one). Checked by
`football-checks` and the rules and the ball by `unit-checks`; `run.ps1 -Capture` shows it with the views `football`,
`football-close`, `football-panel`, `football-play` and `football-goal` (`FootballCaptures`).

### `MazeGarden`, `MazeRun`, `MazeRules`, `World.Maze` and `Game.Maze`

The garden maze for two (`docs/MAZE_PLAN.md`), the third task for two (`ActorRole.ForTwo`, red marker): a garden of low
hedges in which each car has a path of its own (the first car's with blue gates, the second's with orange ones) and the
gate of one car opens only when the other car stands still on the right plate of three on its own path. The gates take
turns between the paths, so the children must tell each other the number: the board over a shut gate shows its number
with dots, the plates show numbers (garden Stejné číslo), sums to ten (Plus) or sums and differences to ten (Plus a
mínus). With every gate open, both cars in the courtyard open the chest. Its character is Kozel zahradník Bertík
(`MazeRole`, `ActorIds.MazeGardener` 94, dressed by `Character.DressAsGoat`, left out of the postcard stops and the
driving courses); in the game for one he has no marker, begins no garden and makes the button of the game for two blink,
and the gates of the garden stay shut.

`World.PlanMaze` runs after the football pitch and draws no random number: of the places beside the roads beyond the old
valley it takes the one nearest the village where the garden fits (`MazeFits`: also 75 m from the football pitch and the
places planned before), with passes of steeper ground that run only when the stricter ones found nothing. `MazeSite` is
the frame (X along the road, Y inward), and `InMazeZone` keeps plants and wild animals off it.
`Tests/Worlds/seed-N.maze.txt` holds the place and the gardener; no older fingerprint changed. The garden lies on a
`LevelDeck` as the football pitch does (the deck that was the pitch's, shared now, with the same numbers for the pitch),
and the cars are told its top through `World.DeckTop`.

`MazePlans` (in `Buildings`) holds the layout: a garden 40 by 40 m split by a middle hedge, five hedge lines across it
(the front one with the two ways in) whose openings alternate between the outer hedge and the middle one, six gates
(`MazePlans.Gates`, in the order they open: blue 1, orange 1, blue 2 …) and for each its three plates on the other path,
where that car comes before it needs its own next gate; the first garden uses the first two gates, the second four, the
third and the free garden all six, and an unused gate stands open. `MazeGarden` builds the lawn, the hedges with
collision, the gates (slats that swing up and a bar whose collision is switched off when open), the boards, the plates
with their faces, the arches of the ways in and the chest. `MazeRules` (in `Tasks`) makes a garden's tasks from a seed:
one right face of three, wrong faces that make other numbers to ten, no two gates in a row with the same number.
`MazeRun` (scene-free) is a garden under way: it is told where both cars are, says when a car waits at its shut gate,
judges a plate only after a car stood on it still for half a second (driving over the plates opens nothing), opens the
gate of the right plate and finishes when both cars are in the courtyard with every gate open.

`Game.Maze` (system `maze`) shows the gates, boards, plates and chest, the panel at the top over both halves
(`GameUi.MazeHud`, `MazePicture` draws whose gate waits and its number) and the gardener's words. A garden is in
`LeadBusy`, sets both cars before their ways in and ends when both cars drive away, the screen is made whole or a game
is loaded; once no garden is on, the gates stand open while a car is still in the garden, so that nobody is shut in, and
the chest stays open until both cars are out. The gardener opens `GameState.MazeStatus` 50 (`GameUi.MazePanel`, a green
check mark `UiIntent.MazeGarden` for each garden open on the card, and the free garden once it is full). A gate pays, a
stamp pays more, a garden driven again less; the third stamp brings Kůzlátko Mekulka (`CollectorPetKind.GoatKid`, model
`GoatKidModel`). Saved as `SaveData.Maze` (`Stamps`, `Free`; rule `HasInvalidMaze`); a garden under way is not saved.
Checked by `maze-checks` (a car drives up the apron with its own physics and is stopped by its shut gate) and the rules
by `unit-checks`; `run.ps1 -Capture` shows it with the views `maze`, `maze-close`, `maze-panel`, `maze-gate` and
`maze-chest` (`MazeCaptures`).

### `MarketYard`, `MarketLesson`, `MarketRules`, `Coins`, `MarketPlans`, `World.Market` and `Game.Market`

The garden and market of the hamster stallholder (`docs/MARKET_PLAN.md`), a task beyond the old valley without a
question: the child learns what a plant needs and how it grows (a seed, water, the sun, a root, a stem, leaves, a
flower and a fruit), that a bumblebee carries pollen, what grows under the ground, above it and on a tree, and the
Czech coins up to 20 Kč: their values, changing small coins for a big one, paying a price exactly, a shopping list and
change counted on to ten. Nothing needs reading but numbers. `World.PlanMarket` runs after the garden maze and draws
no random number: of the places beside the roads beyond the old valley it takes the one nearest the village where the
yard fits (`MarketFits`: 75 m from the gates of the places planned before it, the garden maze too, clear of the things
they set by the roads), with passes of steeper ground (2.5 to 20 m), the last of them loose, that run only when the
stricter ones found nothing. `MarketSite` is the frame (X across, Y inward from the road, +X on the left seen from the
gate). `InMarketZone` leaves the plants of the yard unbuilt and keeps the wild animals that lived there hidden
(`Wildlife`, as for the football pitch and the garden maze); `Tests/Worlds/seed-N.market.txt` holds the place and the
hamster, and no older fingerprint changed. The gold glows of the pads follow the ground, as the paint does.

`MarketPlans` (in `Buildings`) holds the plan of the yard (the well, the apple and pear trees, six beds, four flowers,
three crates under a roof, four stalls with their sellers, the child's own stall, five boxes of the coins and the
hamster's counter, each a pad the car stops on), what grows where, the prices, the driving, the stages of the beds of
the free garden and the eight lessons (`MarketLessonKind`, with the free garden as a ninth kind without a stamp).
`Coins` (in `Tasks`) adds coins up, finds the fewest that make a sum and whether a purse can pay a price exactly;
`MarketRules` draws each lesson's tasks (`MarketTask`) from a seed, every price payable from its wallet and every
change from the till. `MarketYard` builds the paint, the gold glows of the pads, the fence and the gate, the well, the
trees, the beds with their plants (`MarketModels.Plant`, a part for each stage, drooping while thirsty), the flowers
and their fruit, the crates and their boards, the stalls with animals of `RescueModels` as sellers and customers, the
child's stall under its cover and its three decorations, the boxes of the coins and the flag. No sound is recorded or
generated: the yard raises a `MarketSound` and the game's voice says it (`MarketTexts.Sound`).

`MarketLesson` (scene-free) is one lesson: it is told where the car is in the yard's frame and on the flat, acts once
on a pad when the car stops after a drive (a box, a stall and a crate go on loading while it stands), keeps the load
of the trailer (crops, coins, the barrel of water) and the dish of a payment or of change, which the panel fills coin
by coin (`PutCoin`, `TakeCoin`; too much is said once, a dish put away waits for the next stop), and returns
`MarketEvent`s. The free play changes the beds of the free garden, which the game passes in. `Game.Market` (system
`market`) turns the events into the hamster's words (`MarketTexts`, with the Czech forms of numbers and goods), the
load of the trailer (`Trailer.SetCargo`, not saved), the plants, the crates, the glowing pads, the corner panel, the
coins and the stamps; `Game.MarketEvents` holds the events, the dish and the decorations. While a price or change
waits, the game enters `GameState.MarketStatus` with the hamster and her panel is the dish; shutting it cancels the
dish (`CloseInteraction`). `MarketUsesTrailer` keeps the other trailer tasks and the idle trailer away meanwhile, a
lesson is in `LeadBusy`, and it ends when the car leaves the yard or another trailer task begins. The watered beds of
the free garden grow a stage every `StageEvery` seconds wherever the car is.

Křečice trhovkyně Madla (`MarketRole`, `ActorIds.Grocer` 95, dressed by `Character.DressAsHamster`, left out of the
postcard stops and the driving courses) stands behind her counter and opens the panel `GameState.MarketStatus` 51:
the market book (`GameUi.MarketPanel`: eight pictures with their stamps and a green check mark under each open lesson,
`UiIntent.MarketLesson`, and with a full book the free garden, the wallet and the decorations, `UiIntent.MarketDecor`),
or the dish (`GameUi.MarketDish`: the goods and the price with its dots, for change the coin paid with and a frame of
dots, the dish and the purse, `UiIntent.MarketCoin` and `MarketCoinBack`). The corner panel (`GameUi.MarketHud`,
`MarketPicture`) shows the lesson's picture, what is wanted now, a ring per task and a note. The eighth stamp brings
the hamster pup Grošík (`CollectorPetKind.HamsterPup`, model `HamsterPupModel`). The koruny are not the game's coins:
they exist only at the market, the child's stall earns them (the last lesson and the free garden) and the decorations
spend them. Saved as `SaveData.Market` (`Stamps`, `Wallet`, `Beds`, `Decor`; rule `HasInvalidMarket`: eight stamps in
order, a wallet of five counts up to 99, beds of the known stages, koruny, sown beds and decorations only with a full
book, the panel only at the hamster); a lesson under way is not saved. Checked by `market-checks` (every lesson driven
through the game's own entry points) and `unit-checks` (`MarketUnitChecks`: the coins, the tasks of every lesson on
200 seeds, a lesson driven by hand, the saves refused); `run.ps1 -Capture` shows it with the views `market`,
`market-full`, `market-close`, `market-panel`, `market-wallet`, `market-seed`, `market-bee`, `market-harvest`,
`market-dish`, `market-change`, `market-list` and `market-stall` (`MarketCaptures`).

### `DanceYard`, `DanceLesson`, `DanceRules`, `Sides`, `DancePlans`, `World.Dance` and `Game.Dance`

The dance meadow of the centipede dancer Rozárka (`docs/DANCE_PLAN.md`): eight lessons of left and right for a child
who cannot read, with no quiz. Left is the side of the heart and right the hand that holds the pencil; the car wears a
heart flag on its left and a pencil flag on its right (`DanceFlags`, in `Vehicles`) during a lesson, and the dancer has
a heart on her left and a pencil in her right hand (`Character.DressAsCentipede`). `World.PlanDance` runs after the
market with random numbers of its own, so nothing planned before it moves, and finds a place as the market does
(`DanceFits`, its market neighbour included); `InDanceZone` leaves the plants of the yard unbuilt and the wild animals
hidden, and `Tests/Worlds/seed-N.dance.txt` holds the place and the plan.

`DanceSite` is the frame (X across, Y inward from the road, +X is the left of a car driving in). `DancePlans` (in
`Buildings`) holds the plan: the shoe shop and its racks and the mirror lane on the left, the dancer, her pup and the
balloon cones on the right, the boards and the seats of the story row across the far end, the stage with the great
mirror and the butterfly, and a floor of 5 by 5 tiles of 4 m. `DanceYard` builds and lights the yard (paint through
`GroundCover`, fence through `GroundRun`, a heart sign on the left post of the gate and a pencil on the right one) and
`DanceModels` the things in it.

`Sides` (in `Tasks`) is the one place that says which side a point is on (`SideOf`: heart or pencil, seen from a car
or a dancer facing a way) and how a card turns a facing (`Turn`). `DanceRules` makes the tasks of a lesson from a seed
(a strip of steps always stays on the floor, the pup's way goes round its pots) and `DanceLesson` judges a lesson
without a scene: it is fed the car's pose and answers with events (`Asked`, `Reset`, `ProgramOpen`, `Danced`); a wrong
side puts the car back (`Reset`) and is said once. The lessons are `DanceLessonKind`: Sides (balloons and slalom),
Shoes, Row, Mirror (crossing the mirror lane turns a shoe, a number or a wing over), Steps, Face (the dancer faces the
car on the floor, so her left is on the car's right), Program (a strip of cards for the pup, `UiIntent.DanceCard`,
`DanceCardBack` and `DanceGo`) and Ball (all of it, at most `BallMistakes` mistakes for the stamp), with free dances as
a ninth kind without a stamp. `Game.Dance` and `Game.DanceEvents` hold the game's side (the trailer for every lesson
but the free dances, `DanceStatus` and its panel, the corner panel `GameUi.Dance` with `DancePicture`), eight stamps
bring the pup Stonožčátko Cupitko and the flag; saved as `SaveData.Dance` (`Stamps`, `Program`, the strip of the free
dance; rule `HasInvalidDance`; a lesson under way is never saved), checked by `dance-checks` and `DanceUnitChecks` in
`unit-checks`, placed on every seed by `content-checks`, and staged by `DanceCaptures` (views `dance` to `dance-walk`).

### `SeasonsYard`, `SeasonsLesson`, `SeasonsRules`, `Calendar`, `SeasonsPlans`, `World.Seasons` and `Game.Seasons`

The wheel of the year of the dormouse Matylda (`docs/SEASONS_PLAN.md`): eight lessons of the seasons, the weather and
the week for a child who cannot read, with no quiz. `World.PlanSeasons` runs after the dance meadow with random numbers
of its own, so nothing planned before it moves, and finds a place as the dance meadow does (`SeasonsFits`, its dance
neighbour included); `InSeasonsZone` leaves the plants of the yard unbuilt and the wild animals hidden, and
`Tests/Worlds/seed-N.seasons.txt` holds the place and the plan.

`SeasonsSite` is the frame (X across, Y inward from the road, +X is the left of a car driving in). `SeasonsPlans` (in
`Buildings`) holds the plan: a round yard round the hollow Tree of the year (`SeasonTree`, four crowns), four gardens
of the quarters in the year's order clockwise from the spring by the gate (the summer on the left), a ring road round
them with four gates of the year and arrows of the way of the year, the year's basket, the wardrobe, the weather hut
and its boards, a pond, a feeder and the krmelec in the winter quarter, the leaf heaps in the autumn one, and behind
the wheel the street of the week, seven coloured houses from Monday on the left. `SeasonsYard` builds and lights the
yard (paint through `GroundCover`, fence through `GroundRun`), `SeasonsModels` the things in it and `Flurry` (in
`Graphics`) the falling snow, leaves and petals of a quarter.

`Calendar` (in `Tasks`) is the one place that says how the year and the week turn: tomorrow and yesterday, days until,
a gate of the year driven through with the arrows (+1) or against them (−1), and the order of the seasons.
`SeasonsRules` makes the tasks of a lesson from a seed and `SeasonsLesson` judges a lesson without a scene: it is fed
the car's place and answers with events; a stop is a speed held low for a moment, a thing taken to the wrong season
stays on the trailer, a round against the arrows starts again. The lessons are `SeasonsLessonKind`: Gardens, Wheel,
Tree (a job in each season, then the tree's four looks tapped in order in the dormouse's panel, `UiIntent.SeasonsLook`),
Animals (each to its winter place), Weather (the sky of the valley through `Weather.Begin`), Dress (clothes chosen in
the wardrobe's panel, `UiIntent.SeasonsClothes` and `SeasonsLoad`, carried to Hajánek; what does not fit comes back),
Week (the street of the week, tomorrow, yesterday, the schoolbag on school days) and Year (all of it, at most
`YearMistakes` mistakes for the stamp). `Game.Seasons` and `Game.SeasonsEvents` hold the game's side (the trailer for
every lesson, `SeasonsStatus` and its panel, the corner panel `GameUi.Seasons` with `SeasonsPicture`); eight stamps
bring the kit Plšík Hajánek, the flag and the big snowman, and let the child choose the season of the whole valley
(`UiIntent.SeasonsValley`).

The season of the valley is the season of the year (`Year`, described below), which turns by itself each
morning and which a full calendar or the witch can choose; `ValleySeasonLook` (in `Valley`) sets the global shader
uniform `valley_season` (`project.godot`), which `Shaders/Season.gdshaderinc` reads in the grass, the foliage and the
meadow ground to tint only green colours (spring, autumn or white frost), and three `Flurry` nodes follow the car with
petals, leaves or snow. Nothing moves, so no fingerprint changes, and the summer is the valley as it always was. Saved
as `SaveData.Seasons` (`Stamps`, `Valley`, the season of a full calendar, read only from a save that has no
`Day.Season`; rule `HasInvalidSeasons`: stamps in order, a season of the valley only with a full calendar; a lesson
under way is never saved), checked by `seasons-checks` and `SeasonsUnitChecks` in
`unit-checks`, placed on every seed by `content-checks`, and staged by `SeasonsCaptures` (views `seasons` to
`seasons-valley-autumn`).

### `MusicGlade`, `MusicLesson`, `MusicRules`, `MusicTheory`, `MusicPlayer`, `World.Music` and `Game.Music`

The music glade of the blackbird bandmaster Bedřich (`docs/MUSIC_PLAN.md`): eight lessons of listening for a child who
cannot read (high and low, up and down, loud and quiet, fast and slow, the rhythm of *ta* and *ti-ti*, the instruments
by their sound, tunes played back and a great concert), with no quiz. `World.PlanMusic` runs after the wheel of the
year with random numbers of its own, so nothing planned before it moves, and finds a place as the wheel of the year
does (`MusicFits`, the wheel of the year among its neighbours); `InMusicZone` leaves the plants of the glade unbuilt and
the wild animals hidden, and `Tests/Worlds/seed-N.music.txt` holds the place and the plan (written by
`YardFingerprints`, which keeps the files of the yards from the traffic park on).

`MusicSite` is the frame (X across, Y inward from the road, +X is the left of a car driving in). `MusicPlans` (in
`Buildings`) holds the plan and every tuning of the glade: the singing road round it inside the fence with a groove
for each note of its song (`Grooves`), the tone stairs in the middle (eight coloured bars from the deepest c by the
gate to the high c, the bear's platform below them and the bird's above), the stage with the forest band on the left
(woodpecker with the drum, mouse with the triangle, nightingale with the flute, drake with the trumpet, frog with the
bass), the nest at its near end and the big drum at its far end, the instrument shed on the right and beyond it the
woodpecker's stump and three cards of rhythm, the singing animals, the tortoise and the hare by the gate and six bushes
that may hide the music box. `MusicGlade` builds it, `ToneStairs` the stairs (a deck the car drives up, its own
collision shape, `World.DeckTop` asks it), `MusicModels` the instruments and animals and `WoodpeckerChickModel` (in
`Characters`) the pet.

Every tone is a generated wave: `MusicSounds` makes the samples of each timbre for its own instance (never `static`,
`docs/LESSONS.md`), `MusicSongs` writes the six songs in letters (`"e1 e1 g4"`) and `MusicPlayer`, a node of the glade
with a few players of its own, plays a tone, a tune, a rhythm, a song, a solo or the whole band at a time from now.
What is said, the voices of the animals included, stays the game's voice (`Game.SpeakSound`).

`MusicTheory` (in `Tasks`) is the one place that judges what a child does by ear: a rhythm tapped is right when it has
as many taps as the rhythm, its *ti* are clearly shorter than its *ta* and its *ta* are even, at any tempo; it also says
which way three tones go. `MusicRules` makes the tasks of a lesson from a seed and `MusicLesson` judges a lesson
without a scene: it is fed the car's place and answers with events (`MusicEvent`); a stop is a speed held low for a
moment on a pad or a bar, the singing road counts how many of its notes the car played in the speed band wanted, and
the talk key taps the rhythm on the stump or plays a bar again for a tone that comes twice (`Tap`, from
`Game.Interact`). The lessons are `MusicLessonKind`: High, Steps, Loud, Tempo, Rhythm, Band, Echo and Concert (at most
`ConcertMistakes` mistakes for the note). `Game.Music` and `Game.MusicEvents` hold the game's side (the trailer for
every lesson, `MusicStatus` and its panel, the corner panel `GameUi.Music` with `MusicPicture`, the sounds of free play
on the stairs, the road and the stage, a sound played only after the words that ask for it, `MusicLesson.SoundDelayed`
telling the lesson when the woodpecker has drummed). Eight notes bring the woodpecker chick Ťukálek and the flag, let
the child choose the song of the singing road (`UiIntent.MusicRoadSong`) and make the forest band play at Rozárka's
ball and free dance (`Game.BandPlaysAtBall`).

Saved as `SaveData.Music` (`Stamps`, `Earned`, `RoadSong`; rule `HasInvalidMusic`: notes in order, another song of
the road only after a full card; a lesson under way is never saved), checked by `music-checks` and `MusicUnitChecks`
in `unit-checks`, placed on every seed by `content-checks`, and staged by `MusicCaptures` (views `music` to
`music-tune`).

### `IceCreamShift`, `IceCreamRules`, `IceCreamParlour`, `World.IceCream` and `Game.IceCream`: the ice-cream cart

The mobile ice-cream parlour of the penguin Kornel (`docs/ICECREAM_PLAN.md`): not a lesson but work for the whole land
beyond the old valley, which asks the game's ordinary questions as it goes. `World.PlanIceCream` runs after the music
glade with random numbers of its own, so nothing planned before it moves; it takes the place by a road nearest to the
homestead by the sea where it fits (`IceCreamFits`, the music glade among its neighbours, steeper ground and nearer
sights only in later passes). `PlanIceCreamSpots` then picks the places where customers wait: on both verges of every
road of the land beyond the old valley, off the bridges, rivers, sand, trees, yards and things by the roads, at most a
little above or below the road and 70 m apart (closer only where too few fit). `RegisterIceCreamMan`, the last of the
registrations, drops the places within `IceCreamPlans.SpotFromCharacters` of a character one can talk to, so that a
car stopped by a customer stops by no one else. Each place knows the border it lies towards (`World.SideOf`).
`InIceCreamZone` leaves the plants of the apron unbuilt and the wild animals away, and
`Tests/Worlds/seed-N.icecream.txt` holds the place, Kornel and every place of a customer (`YardFingerprints`).

`IceCreamSite` is the frame (X across, Y inward from the road). `IceCreamPlans` (in `Buildings`) holds the plan and
every tuning: the apron, the kiosk with its striped awning and the turning cone on its roof, the cones of a shift, how
far customers wait, the reach at which a stopped car serves them, the coins and the colours. `IceCreamParlour` builds
it, `IceCreamModels` the cones, the mug, the cart on the trailer and the wish over a customer's head,
`Character.Penguin` dresses Kornel and `PenguinChickModel` (in `Characters`) is the pet.

`IceCreamRules` and `IceCreamShift` (in `Tasks`) hold the rules without a scene. A shift has eight cones and at most
three customers waiting at once; the next customer waits 250 to 900 m from the car, far from the others, by a border
the shift has not been to while there is one (`NextSpot`, with looser rules after). The second customer and every
fourth after it is a guest from the map at home (the shepherd, the ferrywoman, the owl, the balloonist, the engine
driver, the postman; one never served first), and the fifth customer of the second shift and of every third after it
is the dragon, who wants five scoops, each a question. A rush (`Fever`) has no limit of cones and three minutes. The
stamps of the card are not kept: `IceCreamRules.Stamps` derives the eight of them from the tally
(`IceCreamTally`), so the card has no order and no reset.

`Game.IceCream` is the game's side: the trailer and the cart for the shift, the customers (animals made for the shift,
or the guests and the dragon where they stand) with their wishes, `IceCreamTrip` (a `RouteGuide` whose target moves)
leading to the nearest customer or to the one the talk key chose (`NextIceCreamTarget`, from `Game.Interact`, only away
from every character), the corner panel `GameUi.IceCream` with `IceCreamPicture`, and the question
(`Departure.IceCream`) asked when the car stands still by a customer: a wrong answer brings another question
(`MissAnswer`), a right one a scoop and coins (more for a customer far from the parlour); a question shut without an
answer is asked again once the car has driven off and come back. Hot chocolate replaces ice cream in the winter and in
the rain. An empty cart back on the apron, or at Kornel, ends the shift and pays for it; Kornel's red cross ends it
early, and any other task that wants the trailer ends it too (`IceCreamFree`, `IceCreamUsesTrailer` in the other
tasks' lists, `LeadBusy`). Texts are in `IceCreamTexts`.

Saved as `SaveData.IceCream` (the tally: `Served`, `Shifts`, `Guests`, `AllBorders`, `BestFever`, `Dragons`; rule
`HasInvalidIceCream`). A shift is never saved: `CaptureProgress` strips a customer's question
(`WithoutIceCreamQuestion`) and saves the game as driving. Checked by `icecream-checks` and `IceCreamUnitChecks` in
`unit-checks`, placed on every seed by `content-checks` and staged by `IceCreamCaptures` (views `icecream` to
`icecream-cocoa`).

### `StampCard`, `Game.CardReset` and `GameUi.CardReset`: a card of stamps begun again

The ten tasks of lessons keep their stamps in a `StampCard` (scene-free, in `Tasks`): the stork's licence, the cat's
card, the St. Bernard's and the giraffe's cards, the hamster's book, the centipede's card, the dormouse's calendar,
the blackbird's card of music and the cards for two of the ants and of the goat. A lesson opens after the one before
it (`Open`), and `Stamp` says whether the stamp is new on the card (it is celebrated) and whether it was ever earned
before (its stamp coins are paid only the first time). A child who wants to drive the lessons for their stamps
once more taps the round arrow at the foot of the character's panel (`GameUi.CardResetButton`, the icon `again`
of `DeliveryPicture`, `LessonCard`), and the green check mark of the question after it (`GameUi.ConfirmCardReset`,
read aloud; the red X has the focus and goes back). `Game.CardReset` then clears the card (`Clear`) and shows the
panel again. The arrow shows only with a stamp on the card and no lesson of it under way.

What the card earned stays: the stamps ever earned (`EarnedCount`) hold the pet (the building's `Stamps`, which the
pet counts), and what a full card opens asks `EverFull`: the free lessons, the beacon, the setting of the time,
the free building, the garden and wallet of the market, the free dances, the season of the valley, the songs of
the road and the band at the ball, the second ant and the free garden of the maze. A lesson whose stamp was ever
earned pays its tasks only as a lesson driven again (`WasEarned`). The flag of a full card and the character's mark
follow the card as it is now. The cat's stopped clocks stop by the roads again, for their stamp is all four going
(rule `HasInvalidClockTower`).

Each of the ten sections of the save has `Earned` beside `Stamps`. A save from before has none, and its stamps count
as earned (`StampCard.Restore`); the rules turn down earned marks of another length or out of order (`StampCard.Valid`)
and allow what a full card opened when the card was full once (`StampCard.WasFull`). Checked by `StampCardUnitChecks`
in `unit-checks` and by `traffic-park-checks`, which begins the licence again, drives the first lesson for its stamp
once more and sees that the snail stays and no stamp coins come.

### `MayorRole`, `TownDecorations` and `Village.Mayor`

The mayor (`ActorIds.Mayor` 68, `MayorRole`, `GameState.MayorShop` 23) stands on the village square and sells eight
decorations for coins. Both she and the decorations are made in `Village.GenerateMayor`, right after the square, with no
random draws; a decoration has one `TownSlot` per copy, each in the frame of a `TownPlace` (the square, a house, the
garage or a shop; z towards the road) and inside the ground that place already reserves, which `mayor-checks` tests with
`Village.IsReserved`, so nothing else in a valley moves and the world fingerprints hold (they leave out actor IDs from
64 on). She is registered last in `World.Generate`, after every search that keeps clear of the actors, and she is left
out of the actors that the postcard stops and the driving courses keep clear of, so those do not move either; she also
stands more than `InteractionRange` from the album stop, or she would be the `nearby` character there.
`TownDecorations.All` lists the decorations (ids are saved and never renamed; slots in the square's frame; one `Build`
method that draws a copy, with solid parts only when asked, and only boxes and cylinders, never the capsules of trunks,
which `collision-checks` takes its test shapes from); each is built hidden with its collision shapes disabled and shown
by `Village.AddDecoration`/`RestoreDecorations`. The shop panel (`GameUi.Mayor.cs`, `DecorationPreview` for the
pictures) sends `UiIntent.BuyDecoration`; `Game.Mayor.cs` spends the coins (`Economy.Spend`). The state is
`SaveData.Decorations.Owned` (rule `HasInvalidDecorations`, `LegacySaves.AddedAfterVersion5`). Checked by `mayor-checks`
(and `content-checks`, `contract-checks`); `run.ps1 -Capture -View mayor` or `mayor-shop` shows it.

### `GlassmakerRole`, `GlassLamps`, `LampField` and `Village.Glassmaker`

The glass lamp maker (`ActorIds.Glassmaker` 69, `GlassmakerRole`, `GameState.GlassmakerShop` 24) stands on the square
opposite the mayor, in the square's frame and without random draws (`Village.GenerateGlassmaker`, right after the mayor;
registered after her in `World.Generate`, which also hands `LampField.Surface` the world's `DriveSurface`), and is left
out of the actors that the postcard stops and the driving courses keep clear of. `GlassLamps.All` lists the two lamps
(`candle`, `lamp`; ids are saved and never renamed): one `Build` method each draws a lamp of boxes, cylinders and balls
with a see-through glass material and returns its `Glow` node (the flame or bulb, a billboard `Halo` and an
`OmniLight3D` that is off), so the same drawing serves the shop picture (`LampPreview`), the lamps on the maker's table
and the lamps on the ground. A lamp has no solid body. `LampField` (a child of the village, which stands at the origin,
so lamps keep world coordinates; `Village.CreateLamps` makes it in `World.Generate`, not in `Village.Generate`, because
a node of this class in the village that the road audit generates made that process crash now and then when it quit)
holds the bag (`MaxCarried` 8, the first kind in it is put down first) and the standing lamps (`MaxPlaced` 30):
`PutDown` needs dry ground inside `ValleyBounds` and 0.9 m of free space, `NearestIndex` and `PickUp` take one up again.
`Weather.TickNight` calls `Village.SetLampGlow(Darkness, car)`: above a darkness of 0.3 every lamp shows its glow, but
only the five nearest to the car get a real light (the project uses the compatibility renderer, which can light few
things at once). `Game.Lamps.cs` handles the shop (`UiIntent.TakeLamp`), the talk button (`Game.Interact`) taking a
standing lamp up when the car is within `LampReach` of it and, as the last thing it does, putting the next lamp of the
bag down (`PutDownLamp`), both only where no character is near and no load waits (`LampPickupAvailable`; there is no key
of its own for lamps), and the corner panel of the bag (`GameUi.Glassmaker.cs`). The state is `SaveData.Lamps`
(`Carried` kinds and `Placed` spots with kind, x, z and yaw; the height is taken from the ground again; rule
`HasInvalidLamps`; `LegacySaves.AddedAfterVersion5`). Checked by `glass-checks` (and `content-checks`,
`contract-checks`); `run.ps1 -Capture -View glass`, `glass-night`, `glass-shop` or `glass-close` shows it.

### `CollectorPet`, `WorldPetCatalog`, `HaulTally` and `World.Pets.cs`

A pet is a `CollectorPet` of one `CollectorPetKind`. The four collectors' pets count a village collection; the others
belong to the world (`World.WorldPets`, the duck first): one for each raw material (ten loads of it tipped out, at a
works or a building), each works (ten loads taken in, twenty pieces made) and the bridge, the mill and the tower (their
completion; the jetty's is the duck). `HaulTally` (scene-free, saved as `SaveData.Hauls`) counts the loads;
`Game.FinishSupplyDump` and `Game.FinishBuildDump` add to it and `Game.EarnPets` announces a pet that has just been
earned. A pet waits beside its worker or builder (`World.CreateWorldPets`, called last in `World.Generate`), trails the
car in a place of its own (`WorldPetCatalog.Trail`) and is switched off in the garage like the others. A kind is saved
by name, so names are never changed.

### `Glassworks`, `World.PlanGlassworks`

The fourth works (`WorksCatalog.GlassIndex`, `Product.Glass`, `HaulLoad.Glass`, actor ID `ActorIds.Glassworks` = 64)
turns sand into glasses. The sand pit's worker sends the sand there (`SourceRole`, `OpenSource`). Every valley with a
ford has one: `World.PlanGlassworks` plans it last in `PlanFord`, like the others (the village edge where there is room,
else the bank; a field path and yard in `Tracks`), with its own seeded search and without reserving ground in
`haulClearings`, so older sites, actors and the plants are generated exactly as before. The plants that stand on its
footprint or way are planted all the same and then taken out (`Vegetation.ClearArea`, `World.InGlassworksZone`):
`TreePositions` still lists the trees as generated, which keeps the world fingerprints valid, and `NearTrunk` ignores
the cleared ones. `World.WorksFor` and `World.AllWorks` reach it, `World.Industry` is still the three original works.
Its glasses go to the residents of finished houses: the tenth improvement is followed once by an order for glasses
(`Game.HouseMaterial` returns `HaulLoad.Glass`, `Village.IsGlazed`, saved as `VillageSave.Glazed`), paid like a task.
They also go, again and again, to the lamp maker on the square (`Game.Glassmaker.cs`): his shop starts a trip of its own
kind (`GlassmakerTripTarget`, `TripKinds.Glassmaker`, index 0, after a quiz with `Departure.Glassmaker`) that ends on
`Village.GlassmakerDrop` and pays `Game.GlassmakerCoins`, and with no glasses he sends the player for sand
(`BeginMissingSupply` from `GameState.GlassmakerShop`). The trip needs no saved field: the save holds the trip like any
other, and a valley without the glassworks drops it.

### `WheatFarm`, `Bakery`, `FlourMill` and `World.Farm`

The fifth chain: wheat from a farm, flour from the mill, bread from a bakery, the baker's orders. `HaulLoad.Wheat` (11,
a raw load) and `HaulLoad.Bread` (12, goods) were appended, `Product.Bread` is the fifth works
(`WorksCatalog.BreadIndex`, `Total` 5; the actor IDs are `ActorIds.Bakery` 65 and `ActorIds.FieldFarmer` 66, after the
glassworks). `World.PlanFarm` runs last in `PlanFord`, after the glassworks, with its own seeded search, plans the farm
first (`FarmBand`: beyond the works and the landmarks, then a wider band, then anywhere) and then the bakery at the
village edge, and returns nothing unless both fit. Like the glassworks they reserve no ground in `haulClearings`; the
plants on `InFarmZone` and `InBakeryZone` are cleared after generation (`Plants.Generate`), so no older tree moves.
`WheatFarm` is scene-only: four `MultiMesh` fields (`Wheat.gdshader`, stalks that sway with the weather), a barn, sacks
and a scarecrow; `World.BuildFarm` places the farmer through `PlaceSourceWorker` with `SourceCatalog.Field` (not in
`SourceCatalog.All`, whose length gives the other IDs), so `SourceRole(Wheat)` works like the other sources and
`Game.OpenSource` finds the bakery through `WorksCatalog.ForInput`. `FlourMill` (scene-free, `World.FlourMill`, built by
`World.BuildFlourMill` where the valley has the bakery and the mill) joins the finished mill to the chain: the farmer's
wheat is a trip of its own kind (`TripKinds.Mill`, index 0, only once the mill is complete and has room) that ends in
`Game.FinishMillDump`, and its flour (`HaulLoad.Flour` 13, sacks drawn by `Mill.ShowFlour`, saved as
`BuildingsSave.FlourStock`, rule `HasInvalidFlour`) is the bakery's input: the miller (`BuilderRole`,
`GameState.BuildStatus` once the mill is complete, `Game.OpenMiller`) starts the supply trip of the bakery
(`TripKinds.Supply`, index 4) and asks its loading question, and `Game.CompleteHaulLoading` takes the sack.
`Works.Input` is the spec's input except at the bakery of a valley without the mill, which takes the wheat itself. A
supply trip of the bakery from a save made before the mill may hold the farmer's question about wheat:
`TripRules.ActiveTripAsker` accepts it and the farmer still loads the trailer. Once the mill grinds, the baker of the
village shop (`TraderRole` 0, `Game.BakesFromBakery`) takes `Expedition.OrderAmount` loaves from the bakery when his
order sets off (`Game.StartTrade`); without enough bread `GameState.TradeStatus` shows `GameUi.BakerNeedsBread` and
`Departure.Missing` from that state sends the player for what `Game.BreadSupply` names (flour, else wheat). The bakery
stock is `BuildingsSave.BreadStock`. A glazed finished house then asks for bread (`Game.HouseMaterial`, `Village.Bake`,
`VillageSave.Baked`, `SaveRules.IsBreadOrder`), as it asked for glasses, and with no bread sends the player along the
chain through `Game.BreadSupply`. The tally keeps wheat and baked loads apart from the arrays whose length old saves
have (`HaulsSave.Wheat`, `Baked`); the new fields (`FlourStock` too) are listed in `LegacySaves.AddedAfterVersion5`.
Pets: `WorldPetCatalog.Wheat` and `Bakery`.

### `CarBody`, `VehicleToys` and the models

The garage's "Modely": four cars (`classic`, `buggy`, `pickup`, `wagon`, drawn in `VehicleModel`) and five toys,
`plane`, `tank`, `train`, `rocket` and `ufo` (`VehicleToys`, one method each, sharing a small `Kit` of helpers). Every
model is a `Coachwork_<id>` node and `VehicleAppearance.ApplyModel` shows one of them. A toy takes the garage paints
through `RegisterBody`, `RegisterRoof` and `RegisterTrim`, has racing stripes of its own (`RegisterStripe`, shown only
while its model is on; the stripes of the cars are shared by the four cars), and brings its own wheels where it needs
them: `CarBody.OwnWheels` hides the four tyres, the wheels are added to the vehicle's wheel list so they turn with the
car, and `RegisterWheel` lets the garage's bigger wheels enlarge them. `CarBody.TrackX/TrackZ` say where the tyre marks
and stamps begin (`VehicleAppearance.RearWheel`). Every model but the steam engine has a part that moves as it drives, a
`Gadget` node fed with the car's speed, engine effort and `Vehicle.Turn`: the wind-up key of the retro car, the buggy's
pumping engine, the dog in the pickup and the pinwheel out of the wagon (`CarGadgets`), the tank's turret that runs
ahead into a turn, the plane's propeller and rudder, the rocket's flame and the saucer's ring of lights (in
`VehicleToys`); the steam engine has its smoke. Accessories are drawn once for the car; `CarAccessory.Offset(model,
accessory)` moves the ones that would float on a toy and `PlaceValleyMap` puts the sticker on a surface of it. A model
id is saved (`VehicleSave.Model`), so ids are never renamed; a new model is a `CarBody` entry and a build method, and
`run.ps1 -Capture -View <id>`, `<id>-decorated` or `<id>-rear` shows it. Checked by `CheckModels` in `garage-checks`.

### `CarTrail`, `TrailShapes`, `TrailStamps`

What the rear wheels leave: the plain `WheelTracks` ribbons (`CarTrail.Plain`, id `tyres`, free) or a row of flowers,
hearts or stars (`CarReward.IsTrail`, bought for `CarReward.TrailPrice`). The chosen id is
`VehicleAppearance.CurrentTrailId` and is saved as `VehicleSave.Trail` (the rule `HasInvalidTrail` wants a known id that
was bought; `LegacySaves.AddedAfterVersion5` lists the field). `IsTrail` is left out of a save while it is false, so
older saves of bought items are unchanged. `TrailShapes` holds the outlines once, the garage draws them
(`DeliveryPicture` `trail-*`) and `TrailStamps` lays them on the ground as one `MultiMesh`; `WheelTracks.Update` hands
over to it while a stamp trail is chosen.

### Ducklings of the jetty

`CollectorPetKind.Duckling1` to `Duckling3` are world pets of the fisherman that count the jetty's stage
(`WorldPetCatalog.DucklingDeliveries`: 3, 6 and 9 deliveries; the duck itself needs ten), made by `World.CreateDuck`
with their own trail offsets behind the duck. They need no saved state of their own.

### `Trampling` and `Petals`

What the car does to the plants it drives over (scenery only, nothing saved). `Vegetation` (the small flowers, the
meadow flowers, the bushes and the ferns) and `Wayside` (dandelions and clocks, whose heads are now a `MultiMesh` of
their own with the same instances) register each plant while they generate it: its foot, its reach and the batch
instances it is made of, the petals marked as heads; no random draw is taken, so the world fingerprints hold, and the
plants of a cleared site are forgotten (`Trampling.Forget`). The system `trampling` (`Game.Trampling.cs`) hands it the
moving car's and the trailer's footprints: a flower is knocked flat in the car's direction, its heads hidden and thrown
as petals (seeds float), it lies 4.5–7.5 s after the last wheel left it, then stands up past upright and its blossom
grows back; a bush or fern is pressed down and springs back with a wobble, throwing leaves. Only moving plants keep
their rest transforms (read back from the batch), and only the near batches are moved. `Petals` is one `MultiMesh` whose
buffer goes to the engine in one call a frame. Nothing grows while the game is paused. Checked by `trampling-checks`;
`run.ps1 -Capture -View trampling` (or `trampling-down`) shows it.

### `HiddenFriends`, `HiddenFriend` and `World.Hidden.cs`

The small friends who hide beside the roads: `HiddenFriends.PerKind` (8) of each `HiddenKind` (ladybug, hedgehog, frog;
appended-only numbering). `World.CreateHiddenFriends` places them last, after the plants, with a random generator of its
own (`Settings.Seed + 5151`), so nothing placed earlier moves; the kinds take turns, the spacing shrinks only if a
valley is short of room. `Game.Hidden.cs` finds a friend when the car is within `FindRadius`, says the count of that
kind and earns the pet of a kind at eight (`CollectorPetKind.Ladybug/Hedgehog/Frog`, owned by the witch).
`HiddenSave.Found` holds the numbers found; the rule `HasInvalidHidden` checks them and `LegacySaves.AddedAfterVersion5`
lists the field. Checked by `hidden-checks`.

### `Atmosphere`, `Weather`, `Village.Nightfall` and `Constellation`

The sky belongs to `Atmosphere`: `ApplyWeather(cover, flash, evening, night)` blends the day towards a low orange sun
(the light turns and weakens, so shadows grow long) or a moonlit night, and shows the stars and the moon, which are
painted on a sphere that follows the camera, from a random generator of their own so nothing else generated from the
seed moves. `Weather` owns two things that go on side by side: the weather of the sky (`Current`: clear, rain, wind or a
storm, not saved) and the clock of the day (`Clock`, saved as `SaveData.Day`), which goes round by itself every
`DayLength` (20 minutes): day, evening, night and a short dawn (`TimeOfDay`). The witch's `WeatherKind.Evening` and
`Night` (appended so the numbers are unchanged) move the clock on to them and clear the sky. The parents' panel can
hold the day (`DayCycle`, `ParentOptions`): `Weather.Advance` then keeps the clock still in the day and lets an evening
or a night that comes anyway run on to the morning only, and `MorningIfDayHeld` begins a game loaded at night in the
morning. With `Storms` off, `Year.Roll(season, roll, storms)` gives rain where it would give a storm; a storm that is
asked for (the witch, a lesson) still comes. It eases `evening` and
`nightfall` in over a few seconds (`Begin(kind, instant: true)` and `SetClock(seconds, instant: true)` skip that, for
captures and a loaded game), and every tick `TickNight` puts the fireflies (`Firefly.gdshader`, a wrapping box of
blinking specks around the car, in a `Night` node so the rain stays the only direct `MultiMeshInstance3D`), the car's
`Headlights` spot light and `Village.SetNightLights` in step with `Darkness`. Every window pane of the valley is
`Art.Window` glass (`Art.WindowMat`), which looks like plain glass by day; `Art.SetWindowLight` turns all of them warm
yellow at night at once. A glazed house and a finished plot also get brighter `Art.Lamp` nodes in their windows
(`HousePlot.ShowNightLight`); the houses themselves are not touched. `Constellation.All` lists the star pictures; on a
starry night `Game.BeginLookout` lifts the panorama (`FollowCamera.ShowPanorama(..., pitch)`) and
`Atmosphere.ShowConstellation` draws the next one halfway round the turn.

### `Year`, `YearLook`, `GroundDepth`, `SnowDrifts`, `CarMud`, `TreeSeasons` and `YearScenery`: the year of the valley

`Year` (in `Valley`, scene-free) holds the season of the whole valley in the order spring, summer, autumn, winter
(`ValleySeason`, whose numbers stay those of the wheel of the year) and the rules of what a season does to the weather:
`Roll` picks the next weather (the summer keeps the old odds exactly), `Spell` how long it lasts (the autumn rains often
and long), `Welcome` the weather a season begins with, `Snows`, `Mud`, `Damp` and `Drying` how wet the ground is and
`SnowRate` how fast the snow lies. `Weather` owns it: each morning (when `Clock` wraps past `DayLength`) `TurnSeason`
moves to the next season and raises `SeasonTurned`, which `Game.SayNewSeason` says, unless the parents' panel keeps
the season (`SeasonCycle`). The witch's panel has a row of four
season pictures (`UiIntent.WitchSeason`, `Game.SelectSeason`), and a full calendar of the dormouse chooses as before;
both call `Weather.SetSeason`, which begins the season's weather, while `SetSeason(season, instant: true)` lays the
ground at once for a loaded game. Left of the coins a badge shows the year (`YearBar`: the four seasons in
their order, filled up to a marker that walks through the season over its day) and the hour of the valley
(`ClockPictureKind.Now`: a dial with only the hour hand and a sun or a moon), set each frame by `Game.TickYear`
through `GameUi.ValleyTime`.

The seasons grow into each other through the day rather than turn at once. `YearLook` (scene-free) works out the look
of the valley from the season, how far its day has gone (the stage, `Weather.Clock / DayLength`, which the year bar
shows) and the snow: the blossom and fresh green, the autumn colours, the frost and how bare the crowns are, which
`ValleySeasonLook` gives the shaders as `valley_season` (x, y, z, w), and how far the spring's flowers have come up, how
big the heaps of leaves are and how many leaves fall. The end of each season looks as the start of the next, so a
morning turns the year with no jump. In the spring the snow of the winter melts first (`Year.SnowRate`: three minutes
of sunshine, less in the rain; a spring game loaded in the morning still has the snow of that morning), and while it
lies the grass stays white and the crowns bare; after the thaw the grass greens, the trees leaf out and blossom and the
flowers come up, and late in the spring the blossom falls and the flowers wither into the summer. In the autumn the
leaves turn, then fall, thin the crowns and heap up under the trees; in the winter the frost whitens the grass, the
snow lies down within half a minute of a snowfall and the heaps sleep under it until the thaw. Each tree turns,
blossoms and goes bare in its own time (`tree_pick` in `Foliage.gdshader`), and each flower and heap grows in its own
(`grown` in `SpringFlower.gdshader` and `LeafHeap.gdshader`). The flowers come up only in the spring and the heaps
grow only in the autumn (`YearLook.Toward`). A season the witch or the dormouse calls comes at its middle
(`YearLook.Called`, `ValleySeasonLook.Call`) over twelve seconds (`ValleySeasonLook.Blend`), and the snow lies down or
melts after it as the weather lets it; a loaded game looks at once as it should.

The river of the valley and the ponds of the zoo freeze over in the winter (`YearLook.Ice`, the global uniform
`valley_ice`): from early in the winter the ice grows from the banks and the shallows to the deep middle
(`ice_cover` in `Season.gdshaderinc`), the waves still and the glints go, and the ice is blue with clear and milky
patches, white cracks and drifts of snow on it (`ice_color`), in `RiverWater.gdshader` and in `PondWater.gdshader` (the
zoo's ponds, `ZooPens.Water`); early in the spring it thaws once the deep snow is gone, and under a deep snow it stays
frozen in any season. The sea and the border river (`BorderWater`, `freezes` off) stay open, so the punt and the ship
go on. The ice is only drawn: the car still cannot cross the river but by a bridge or the ford.

In the winter rain falls as snow (`Rain.gdshader`'s `snow`), there is no lightning, and `Weather.Snow` rises to a cover
that the global uniform `valley_snow` lays on the grass (shorter), the meadow ground, the roads, paths and walkways
(packed, greyer in the wheel lines), the roofs (`RoofTiles`), the upward faces of buildings (`Facade`) and the tops of
the trees; rain melts it, and its water makes mud. `Weather.Mud` (`valley_mud`) darkens the roads, paths and meadow
ground and makes them shine; the autumn stays damp between its rains (`Damp`), so its puddles stay. `SnowDrifts` builds
banks of snow beside both road networks, from a random generator of its own and only once snow first lies, so no
fingerprint changes. `CarMud` (in `Vehicles`) gives each car a mud overlay (`CarMud.gdshader`, the
`NextPass` of the car's outline overlay, set only while the car is dirty): driving fast on muddy ground dirties the car,
rain and wading wash it slowly, and the garage washes it at once (`Texts.GarageWashed`).

`GroundDepth` (scene-free) says how deep the snow and the mud lie at a point: `SnowField` puts thin snow in some places
and deep drifts in others, `MudField` gathers the mud in holes some ten metres across, and `Under` (or `At` for a point
of the `World`) gives the `Footing` under a wheel, packed thin and shallow on a road and swept on a bridge, a deck or a
paved yard. The same fields are worked out in `Season.gdshaderinc` (`snow_field`, `mud_field`) with the same integer
hash, so the car sinks where a drift or a hole is drawn: the grass is buried in a drift and sinks brown into a hole,
the meadow ground and the field paths are whiter and shaded in a drift (`snow_drift`) and dark and glossy with muddy
water in a hole (`mud_hole`), and a road has shallower holes of its own. `Vehicle.Ground` (given by `Game.TickYear`)
reads the `Footing` each physics frame into `Vehicle.Underfoot`: its `Drag` lowers the top speed (to a half in the
deepest drift), the acceleration and the grip, `Sink` lowers the model a little, `WheelSpray` throws up snow or clods
of mud behind the rear wheels, and `CarMud` splashes as deep as the mud under the car. `WheelTracks` cuts ruts in the
snow and in the mud instead of the trail of the garage (`Ruts`), wider and darker the deeper they are; each segment
carries its kind and depth in `UV2.y`, so plain marks fade after 25 seconds, ruts in the mud after two and a half
minutes and ruts in the snow after four, and the ruts stay when the car drives on with a trail of hearts.

`YearScenery` holds what a season puts in the meadows, each made the first time it is needed, from a random generator
of its own, so no world fingerprint changes, growing and going with `YearLook`, and played with by both cars:
`SpringFlowers` sows clumps of tulips, daffodils, crocuses, daisies and forget-me-nots a block of 40 m at a time round
the car (`SpringFlower.gdshader`), and a car lays them flat for twenty seconds; `LeafHeaps` lays heaps of leaves under
the broadleaf trees (`Vegetation.Broadleaves`, `LeafHeap.gdshader`) that a car scatters in a burst of leaves and that
heap up again; and `Snowmen` stands a few snowmen in the meadows beside the roads, which a car knocks to a puff of snow
(`Texts.SnehulakRozbity`), which stand again a while later, and which grow and melt with the snow. Nothing of it is
solid or saved.

`TreeSeasons` says what the year does to a part of a plant (`Foliage.gdshader`'s `seasonal`): most crowns of the
broadleaf trees blossom white or pink in the spring (`tree_pick`, from the root of the tree) and a few bushes golden;
the crowns turn orange and thin out in the autumn and are a lattice of bare twigs in the winter (`discard`, so no mesh
changes), their small leaves, fruit and blossom fall, and the bark, the conifers (`cone` or a needle green) and the
bushes stay. `FoliageOutline`'s `seasonal` shrinks the outline of a bare crown. `Blooms` hides the flowers, ferns and
other small plants of `Vegetation` under a deep snow. Saved as `SaveData.Day.Season` (`-1` in a save from before the
year turned, which keeps the dormouse's season or the summer; rule `HasInvalidYear`), checked by `year-checks` and
`YearUnitChecks` in `unit-checks`, and staged by `YearCaptures` (views `year-spring`, `year-autumn`, `year-winter`,
`year-village-winter`, `year-mud`, and over the game's own frames `year-drift`, `year-ruts-mud`, `year-snowman`,
`year-leaves` and `year-flowers`, and the changes of season `year-thaw`, `year-late-spring`, `year-turning`,
`year-leaf-fall` and `year-first-snow`, and the ice `year-ice`, `year-freezing` and `year-ice-zoo`).

### `IChallenge` and generators in `Mathematics` and `Letters`

Provide question data, seeded generation and answer validation.

### `ClapChallenge`, `ClapPicture` and `GameUi.Claps`

Clapping a word is the one kind of question that needs neither letters nor digits to be read: a picture of the syllable
quiz is shown, the voice says its word and the child picks how many times it is clapped, one clap for each syllable
(`ClapChallenge.Claps`), from four buttons that draw one to four pairs of clapping hands under their number
(`ClapPicture`). The word must be heard, because a picture may have more names than one (a duck is "kachna" and
"kačena"), so it is said by the character that asks (`Texts.NejprveVytleskalaSlovo`), by the voice after a bandit's
question (`Game.BeginQuiz`) and after a wrong answer (`Texts.AjajZkusSlovo`), and again whenever the picture, a button
with a small loudspeaker (`SpeakerMark`), is pressed or pointed at. `ClapChallengeGenerator` leaves out the apple, whose
claps are disputed ("ja-bl-ko" or "jab-ko"), and draws one, two and three claps equally often and four once in ten,
because most words of the list have two syllables and only the chocolate has four. A question is saved as `claps` with
its picture and its syllables, so a later change of the word list cannot change an open question. It joins the rotation
last, so the saved position of the rotation keeps its meaning, the garage (*Tleskání*) and the handover; the rally's
gates skip it as they skip syllables, because a gate has three answers, and the postcards keep their own kinds of
question.

### `SideChallenge`, `SidePicture`, `SideTexts` and `GameUi.Sides`

Telling left from right is the second kind of question that needs nothing to be read. The voice asks for a side
(`SideTexts.Question`) and the child taps a picture; the side asked is shown as on the dance meadow, the red heart for
the left and the yellow pencil, the hand that writes, for the right (`DancePicture` draws both, and the shoes and
gloves). `SideChallenge` has four tasks (`SideTask`): a row of three to five pictures of the syllable quiz, where the
first or second one from a side is asked and the middle one never, the pencil being left out of the row; a left and a
right shoe or glove lying in either order; three round blue signs that order a turn to the left, straight on or to the
right (`SidePicture`); and a girl seen from the front or from the back with a balloon in one hand, whose answers are
the heart and the pencil. Seen from the front her left hand is on the right of the picture, as Rozárka's is in the
lesson face to face; a heart on her left sleeve and the school bag on her back say which way she looks.
`SideChallenge.Left` is always the side of the answer and `Items` the pictures from the left of the screen.

`SideChallengeGenerator` asks each task once for the left and once for the right in a round of eight in an order of
chance. The question is a button with a loudspeaker that says it again; the buttons of the pictures say what they show
(`SideTexts.Choice`) but never their side, or pointing at them in turn would give the answer. A character's wish is
followed by the question itself (`SideTexts.Asked`), the bandits' voice says it, and a wrong answer says the heart and
the pencil once more before the new question (`SideTexts.Missed`). A question is saved as `sides`;
`SideChallenge.IsValid` refuses a middle picture, an unknown picture, a pair that is not a left and a right of one
thing and signs that are not the three. The kind joins the rotation last, the parents' page of questions (*Vlevo a
vpravo*) and the
handover; the rally's gates skip it and the postcards keep their own kinds. `SideUnitChecks` in `unit-checks` checks
the generator, the texts and the saves, and the capture views `sides`, `sides-row`, `sides-pair`, `sides-glove`,
`sides-turn`, `sides-front` and `sides-back` show each task.

### `SaveData`, `SaveStore`, `SaveRules`, `SaveMigrations` and `Game.Persistence.cs`

`SaveData` is the save of version 5: the seed, the state and the character met, and one section for each part of the
game (`Vehicle`, `Economy`, `Quiz`, `Task`, `Roadside`, `Village`, `Buildings`, `Companions`, `Postcards`, `Events`,
`Bandits`), each plain data with defaults, so a file that leaves a section out still loads. `SaveStore` reads and writes
the file of the slot being played (`SaveSlots` below), falls back to the backup and sets aside copies of what the game
could lose (`progress.vN.bak`, `progress.nenacteno-HASH.json`). `SaveRules.All` lists what a save must satisfy, one rule
for each part, and `Validate` runs them and names the rule that refused a save in its message, which the log shows. The
rules of the trailer trip under way, the character asking about it, the works and the hauls are in `TripRules`, those of
what lies beyond the old valley in `OutlandRules`; `SaveRules.All` names them all. `SaveMigrations` moves an older file
forward: a file of versions 1 to 4 is read into the flat `SaveDataV4`, which is never changed, goes through the steps to
version 4 (one question field, coins instead of car rewards, ten deliveries for each building, one `Trip`) and
`ToCurrent` moves it into the sections; `Repair` and `AfterValidation` mend what any version left behind (a damaged
ghost record, a house whose task changed, the album that grew, the ten roadside friends). `Game.Persistence.cs` captures
and restores the sections. Saved state that is new is a new section, its rule in `SaveRules.All` and its capture and
restore; `SaveStore` does not change. Existing numeric `GameState` values and actor IDs are part of the JSON format.

### `SaveSlots`, `ParentOptions`, `Game.Slots.cs` and `GameUi.Slots`

The player's games are kept in `user://saves`: three slots `hra-1` to `hra-3`, each with its `progress.json` and
`.bak`, a folder `historie` of up to `SaveSlots.HistoryLimit` (10) older versions, and `archiv` for deleted games and
for the copies set aside. `posledni-hra.txt` names the slot played last, which the title screen opens with. A child
once started a new game over the only save, so a new game now goes only into an empty slot: the title screen has a
card for each game (its number, its car drawn by `CarLookPreview`, its coins and when it was played), an empty card
starts a new game there, and the pause menu has "Zpět na výběr hry" instead of a new game. A slot whose file does not
load is shown as broken, never as empty, so a new game cannot go over it. Before a game goes on, `SaveSlots.Snapshot`
keeps its save in the history.

`SaveSlots` is scene-free and works on any folder; `SaveStore.Slots` opens the player's (only when
`LaunchOptions.UsesPlayerSave`, so a check never sees them) and `SaveStore.UseSlots` gives a check or a capture a
folder of its own. On every start `AdoptSingleSave` moves the single `user://progress.json` of the game before the slots
into the first slot, and copies set aside beside it into the archive; a single save that turns up later (an older game
was started again) goes to the archive and never replaces a slot. `SaveStore.ActiveSlot` and `Initial` (the save of
that slot as it was chosen) outlive a reload of the scene; `SelectSlot` switches them and `Forget` reads the slot again.

A card of another game, a new game and the way back from the pause menu all rebuild the valley by reloading the scene
(`Game.ReloadWorld`); `Settings.PendingContinue` or `PendingNewGameQuizzes` tell the new scene what to do first. The
parents' panel opens only after its small button is held for three seconds and the product of two numbers from 12 to
19 is typed in; it lists the games, brings back an older version (what it replaces goes to the history first) or a
copy from the archive into an empty slot, and deletes a game by moving its whole folder to the archive. Without slots
(a check, `--no-save`) the title screen and the pause menu keep the old play and new game buttons.

The kinds of questions and the level of the sums of each game are chosen on its page of the parents' panel
(**Úkoly**, `GameUi.ParentQuizzes`, `Game.ShowSlotQuizzes`), no longer in the garage, where a child switched them off.
A press writes the save of that game at once (`SaveSlots.SetQuizzes`): it refuses to leave no kind on, keeps a save of
an older version aside first (`SaveStore.Preserve`), keeps the time the card shows, and `SaveStore.Forget` makes the
game shown behind the title read it again. In a running game the kinds cannot be changed; the checks set them with
`Game.UseQuizzes`. Below the games, three choices hold for all of them (`ParentOptions`, kept by
`SaveSlots.Options` in `rodice.json` beside the slots and never in a save, so no save format changes): the day turns
by itself, the seasons turn each morning, and storms come by themselves. Everything is on until a parent switches it
off, a file that is missing or does not read gives these defaults, and without slots (a check, a capture,
`--no-save`) the game plays with the defaults. `Game.ApplyParentOptions` gives them to `Weather` when the valley is
built and when a choice is switched. `save-slot-checks` covers the files and the screens, `ParentUnitChecks` in
`unit-checks` the file of the choices, `SetQuizzes`, the held day and the weather without storms; the capture views
are `slots`, `slots-parents`, `slots-history` and `slots-quizzes`.

### `Scripts/Diagnostics`

Launch headless checks, prepare screenshot views and exercise game entry points. `Game` reaches them only through
`partial` hooks, and release exports (`ExportRelease`) leave the folder out of the build. A captured view is staged by
`Game.PrepareCapture` (`Game.Diagnostics.cs`), which leaves the buildings of the valley to `SiteCaptures`, and framed by
`VisualCapture`, which leaves what lies beyond the old valley to `OutlandFraming`; `CaptureViews` reads the views whose
name carries a number or a model (`mill-5`, `plot-2-3`, `plane-rear`).

### `RepoChecks`

`--repo-checks` checks the files of the checkout, not the game, before any valley is generated: the rules of `CLAUDE.md`
that nothing else would notice being broken. It runs `dotnet csharpier check Scripts`, reads every Markdown file that
git lists (committed or new, not ignored) for lines longer than `RepoChecks.Columns` (120; a line that is one word, such
as a long link, may be longer), counts the lines of every C# file of `Scripts` (at most `RepoChecks.MaxLines`, 1000),
wants a `**Stav:**` line in each `docs/*_PLAN.md` and its link in `docs/PLANS.md`, and asks git whether any commit, the
index or the working tree changed, deleted or renamed a file of `Tests/Saves` or `Tests/Worlds` (only added files are
allowed). Every failure says how to put it right. It needs `git` and `dotnet` on the path and a git checkout. The hooks
in `.claude/hooks` stop the same mistakes earlier, while Claude Code is editing; the check also catches what a person or
a tool did.

## Start and game state

`Game._Ready` generates the world, creates the vehicle and camera, initializes the world systems and binds UI events.
The diagnostic partial handles command-line modes. Road audit builds the terrain, roads and village. Road-driving checks
build the world and vehicle. The other suites and capture views use the initialized game.

`Game` owns the current state and activates the vehicle during exploration. The UI sends intents such as submitting an
answer or choosing an expedition. Pause records the previous state. Resume restores its panel, question and selections.
Loading a save reuses the same panel restoration.

### Startup speed

Everything the player sees is generated in `_Ready`, so startup time is the time the C# planning takes. Outside an
exported game (`run.ps1` and every check) Godot loads its `GodotSharp.dll` from `GodotSharp/Api/Debug`, which is built
without optimisation: each `Vector2`, `Vector3`, `Basis` or `Mathf` method is a call that the JIT cannot inline, about
twenty times slower than the same arithmetic in our own code. The loops that run hundreds of thousands of times while a
valley is planned (`Village.IsReserved`, the haul and site searches, `Roads.SampleField` and `SurfaceHeight`,
`Grass.CanGrow`, `Tracks.Contains`, the site zones) are therefore written in plain floats with `FlatMath`, and the
rotations of the tree drawing with `FlatBasis`; both repeat each Godot operation in the same order, so the valley stays
the same, bit for bit. `unit-checks` compares every such form with Godot's on random input and the world fingerprints
pin the result. Keep new hot loops in floats, and read an engine property such as `Position` once outside a loop: each
read is a call into the engine. For the same reason a mesh that is rebuilt often goes to the engine as arrays in one
call (`WheelTracks`), not vertex by vertex. The project is built with `Optimize` even in the Debug configuration for the
same reason. Random numbers drawn while the game runs come from `FlatRandom`, Godot's generator in plain C# (the grass
tiles built as the car drives draw thousands each).

What the GPU and the processor spend per frame is measured with `./benchmark.ps1`. The valley is bound by geometry and
draw calls, not by pixels, so the distance limits matter most: the far blocks of `Vegetation` are drawn with simpler
shapes (`FarDistance`), small single meshes get a visibility range from their size and none under half a metre casts a
shadow (`DistantDetails`), the sun's shadow has two splits, the village's plain parts are merged into one mesh per
parent and look once the valley stands (`StaticMeshes`; characters and animals keep theirs), and new grass tiles are
built within a time slice of each frame so that driving does not stutter. The tyre tracks are a ring of segments of
which only the new one goes to the engine; far wild animals sleep until the car could reach them; far characters stop
waving and bobbing.

## Questions and activities

- Add question data and generation alongside the existing quiz types. `Game.Quizzes.cs` selects an enabled type, rotates
  through language activities and opens the question. `Game.SubmitAnswer` handles answers and forwards successful
  interactions to the appropriate activity. `GameUi` renders the choices. Keep a new quiz's pending question and partial
  selections restorable from disk.
- Roadside friends have one opening quiz per world. Solving it unlocks a delivery or apple collection whose choice can
  be postponed. Cargo handover opens a counting task or, with arithmetic disabled, another enabled task (language,
  clapping a word, left and right, comparing numbers or a row of numbers). Completing that task grants cosmetic
  choices.
- Village houses draw from seeded schedules of ten tasks (two each of math, letters, fruit, planks and bricks;
  `VillageTaskKind`). A planks or bricks task is a `HaulTrip` for a `HouseTripTarget` that fetches one unit from the
  works' stock and tips it in front of the house (`Village.HouseDrop`), in state `HouseMaterialOffer`; it is saved as a
  `Trip` of kind `house`, validated against the saved schedule, and `SaveStore.MigrateHouseTasks` returns a save that
  waits at a house whose task changed to driving. Shops, collectors and the sorcerer have their own departure and
  handover rules. Their active trips use the same `Expedition` slot as roadside trips. Keep checks for opening an
  activity, completing it and restoring it aligned when adding a new flow.
- Expedition routes follow a graph of existing road samples. Guidance arrows use fixed anchors supplied by `Roads`.
  Changing position, pickup or destination updates the visible arrows while retaining their road placement.

## Seeded worlds and saves

- `WorldLayout` owns the seeded route and plot plan. `World` generates the village twice on purpose
  (`World.GenerateVillage`): once to discover the settlement footprint, then, after that area is levelled, again on the
  levelled ground, before spawning roadside animals; the world fingerprints pin the result. The distances that place
  benches, signs and roadside friends are named in `WorldTuning`. Use the shared terrain and road measurements when
  placing new scenery.
- Every actor ID is a number in `ActorIds`, which is the only place that holds them (`World.FarmerId` and the like are
  aliases), and `World.Register` refuses an ID that is already taken; `contract-checks` holds the numbers and the role
  of each ID. Register persistent actors in `World.RegisterActors`. The roadside animals use their array indices.
  Resident IDs start at 30 because older saves reserved 0–29 for roadside animals. The bandit representative has a
  separate ID (43) and is restored with its encounter in `Game`. The beaver uses 44 and is registered by
  `World.PlanFord`; the three works' workers use 45–47 and are registered by `World.BuildIndustry`; the builders of the
  mill, tower and jetty use 48–50 and the workers of the quarry, clay pit and log yard 51–53 and those of their second
  sites 54–57; the newcomers of the six building plots use 58–63. `PlanFord` searches in passes that start with the
  original strict rules, so valleys that already had a ford keep it exactly where it was; later passes only add a ford
  to valleys that had none.
- `World.PlanFord` runs after every older actor and pickup has its place, with its own seeded searches, so existing
  valleys keep their roads, characters and pickups. The new clearings still remove some trees, and because rejected
  candidates skip random draws, later tree positions shift. Drivable heights over the bridge and the finished ford come
  from `World.DriveSurface` and `World.CrossingSurface`.
- `SaveData` contains data only. `Game.Persistence.cs` snapshots the current state, recreates active expeditions and
  restores cosmetics, progress and panels. When adding persisted fields, supply defaults for older saves and validate
  the new state in `SaveStore`. Existing numeric `GameState` values and actor IDs are part of the JSON format.
- `SaveStore` validates each candidate before migration, uses the previous backup if the main file is damaged and writes
  updates through a temporary file. Diagnostic modes, captures and explicit seeds bypass the player save.

## Verifying changes

Run `./build.ps1 -Test` for the headless suite, or `./test.ps1` to run chosen suites and seeds in parallel without
rebuilding (`./test.ps1 -List`, `-Suite`, `-Seeds`, `-Build`); both use the same parallel runner in
`scripts-common.ps1`, and `CLAUDE.md` asks that it is always used. Add a new diagnostic to `Scripts/Diagnostics` and
list it in `Scripts/Diagnostics/DiagnosticSuites.cs` (flag, how to create it, seeds); the game starts it from that list
and `build.ps1` reads the list back with `--list-checks`, so nothing else needs to change. `contract-checks` fails when
a suite file is missing from the list. Tests that protect saved games are described in `Tests/README.md`. Use
`DiagnosticArtifacts.PathFor` for diagnostic files so each parallel run gets its own directory. For persistence changes,
exercise a round trip and relevant older save data. For visible changes, run `./run.ps1 -Capture -View <view>` and
inspect the image in `artifacts`.
