using System;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Settlement;
using MathRacer.Tasks;
using MathRacer.Vehicles;

namespace MathRacer.App;

public partial class Game
{
    private bool persistenceReady;
    private double saveTimer;
    private string lastSave = "";
    private GameState lastSavedState = GameState.Title;

    private int ActorId(Character? actor) =>
        actor == null ? -1
        : actor == bandits[0] ? BanditActorId
        : world.ActorId(actor);

    private Character? ActorAt(int id) => id == BanditActorId ? bandits[0] : world.ActorAt(id);

    /// <summary>
    /// A new game in place of the one shown. Only without slots (a check, <c>--no-save</c>): with them a new game goes
    /// into an empty slot (<see cref="ChooseSlot"/>), so that the button cannot replace a game.
    /// </summary>
    internal void NewGame()
    {
        if (reloading || State is not (GameState.Title or GameState.Paused))
            return;
        BeginNewGame(NewGameQuizzes());
    }

    /// <summary>The quiz settings a new game takes over: those of the game shown, or of the saved one on the title.</summary>
    private (QuizType Types, bool ThreeTerms) NewGameQuizzes() =>
        State == GameState.Title && SaveStore.Initial is { } saved
            ? (saved.Quiz.EnabledTypes(), saved.Quiz.ThreeTermMath)
            : (quiz.Enabled, quiz.ThreeTermMath);

    /// <summary>Builds a new valley with a fresh seed and starts driving in it with these quiz settings.</summary>
    private void BeginNewGame((QuizType Types, bool ThreeTerms) quizzes, int? previousSlot = null)
    {
        int seed;
        do
        {
            seed = Settings.NewSeed();
        } while (seed == Settings.Seed);
        GameSession.PendingNewGameQuizzes = quizzes;
        ReloadWorld(seed, previousSlot);
    }

    private bool reloading;

    /// <summary>
    /// Builds the valley of <paramref name="seed"/> by reloading the scene; what the new scene does first is in the
    /// pending values of <see cref="Settings"/>. When the reload fails, everything is put back as it was.
    /// </summary>
    private void ReloadWorld(int seed, int? previousSlot = null)
    {
        reloading = true;
        int oldSeed = Settings.Seed;
        // Stop the old scene's exit save before switching the shared generators.
        persistenceReady = false;
        vehicle.Active = false;
        ui.LoadingWorld();
        Callable
            .From(() =>
            {
                Settings.SetSeed(seed);
                var error = GetTree().ReloadCurrentScene();
                if (error == Error.Ok)
                    return;
                Settings.SetSeed(oldSeed);
                GameSession.PendingNewGameQuizzes = null;
                GameSession.PendingContinue = false;
                if (previousSlot is { } slot)
                    SaveStore.SelectSlot(slot);
                persistenceReady = true;
                reloading = false;
                if (State == GameState.Title)
                    ShowTitle();
                else
                    ui.Pause(SaveStore.Enabled);
                GD.PushError($"Cannot build the valley: {error}");
            })
            .CallDeferred();
    }

    internal SaveData CaptureProgress() => WithoutIceCreamQuestion(WithoutFootballGoal(CaptureAll()));

    private SaveData CaptureAll() =>
        new()
        {
            Seed = Settings.Seed,
            State = interaction.Resting,
            Nearby = ActorId(nearby),
            Vehicle = new VehicleSave
            {
                Position = new[] { FirstCarPose().Position.X, FirstCarPose().Position.Y, FirstCarPose().Position.Z },
                Heading = FirstCarPose().Heading,
                Look = firstCar.Appearance.CurrentLookId,
                Model = firstCar.Appearance.CurrentModelId,
                Trail = firstCar.Appearance.CurrentTrailId,
                Accessories = CarAccessory
                    .Catalogue.Where(a => firstCar.Appearance.HasAccessory(a.Id))
                    .Select(a => a.Id)
                    .ToArray(),
            },
            Economy = new EconomySave
            {
                Coins = Coins,
                RewardCoins = interaction.Resting == GameState.Reward ? economy.RewardCoins : 0,
                Owned = economy.Owned.ToArray(),
            },
            Quiz = new QuizSave
            {
                Types = quiz.Enabled,
                Offered = QuizType.All,
                ThreeTermMath = quiz.ThreeTermMath,
                Next = quiz.NextQuiz,
                Handover = quiz.Handover,
                Challenge = CurrentChallenge,
                Selection = CurrentChallenge is SyllableChallenge ? quiz.Selection : default,
                Rejected = quiz.Rejected.ToArray(),
                Departure = (int)quiz.Departure,
                DepartureState = quiz.Departure
                    is Departure.Build
                        or Departure.Plot
                        or Departure.Playground
                        or Departure.Railway
                        or Departure.Zoo
                        or Departure.House
                        or Departure.Missing
                        or Departure.Glassmaker
                        or Departure.Hunter
                        or Departure.Lighthouse
                        or Departure.Dragon
                        or Departure.Sheep
                        or Departure.Explorer
                        or Departure.Ferry
                        or Departure.FerrySail
                        or Departure.Castle
                        or Departure.MainLine
                        or Departure.MainLineRide
                        or Departure.Ship
                        or Departure.ShipSail
                        or Departure.ShipTurtle
                    ? quiz.DepartureState
                    : GameState.Title,
            },
            Task = new TaskSave
            {
                Sender = ActorId(Delivery?.Sender),
                Collection = Delivery?.Collection ?? false,
                Picked = Delivery?.Picked ?? Array.Empty<bool>(),
                Arrived = Delivery?.Arrived ?? false,
                DeliveryReward = deliveryReward,
                Trip = Haul is { } haul
                    ? new SavedTrip
                    {
                        Kind = haul.Target.Kind,
                        Index = haul.Target.Index,
                        Loaded = haul.Loaded,
                    }
                    : null,
            },
            Roadside = new RoadsideSave
            {
                Animals = world.Animals.Select(a => a.RewardAvailable).ToArray(),
                Unlocked = roadside.UnlockedIndices(world.Animals),
                Completed = roadside.CompletedIndices(world.Animals),
            },
            Village = new VillageSave
            {
                HouseLevels = world.Village.Levels,
                FarmCount = world.Village.FarmCount,
                GardenCount = world.Village.GardenCount,
                GemCount = world.Village.GemCount,
                ToyCount = world.Village.ToyCount,
                TradeCounts = (int[])world.Village.TradeCounts.Clone(),
                Glazed = world.Village.GlazedFlags,
                Baked = world.Village.BakedFlags,
            },
            Buildings = new BuildingsSave
            {
                Stages = BuildStages(),
                PlotStages = PlotStages(),
                WorksStock = world.WorksStock(),
                GlassStock = world.Glassworks?.Stock ?? 0,
                BreadStock = world.Bakery?.Stock ?? 0,
                FlourStock = world.FlourMill?.Stock ?? 0,
                TrailerOwned = TrailerOwned,
                TrailerAttached = trailerParade,
                TrailerPaint = trailer.PaintId,
            },
            Companions = new CompanionsSave
            {
                GolemOwned = GolemOwned,
                GolemActive = GolemActive,
                DisabledPets = world
                    .AllPets.Where(p => p.IsOwned && p.Disabled)
                    .Select(p => p.Kind.ToString())
                    .ToArray(),
            },
            Playground = new PlaygroundSave { Stage = world.Playground?.Stage ?? 0 },
            Railway = new RailwaySave { Stage = world.Railway?.Stage ?? 0 },
            Zoo = new ZooSave { Stage = world.Zoo?.Stage ?? 0 },
            Treasure = new TreasureSave { Found = treasure.Found, Active = treasure.Active },
            Post = new PostSave
            {
                Delivered = Post.Delivered,
                Carrying = Post.Carrying,
                Reply = Post.Reply,
            },
            // A lighthouse that stands from the start, in a valley without the works for it, has had no deliveries.
            Lighthouse = new LighthouseSave { Stage = world.LighthouseBuildable ? Lighthouse?.Stage ?? 0 : 0 },
            Dragon = new DragonSave
            {
                Stage = DragonLair?.Stage ?? 0,
                Riddle = DragonLair?.Riddle ?? 0,
                Flown = dragonFlown,
            },
            Balloon = new BalloonSave { Flights = balloonFlights, Stars = balloonStars },
            Tracking = new TrackingSave { Started = Tracking.Started, Found = Tracking.Found },
            Sheep = new SheepSave
            {
                Started = Sheep.Started,
                Home = Sheep.Home,
                Following = Sheep.Found,
            },
            Rally = new RallySave { Best = rallyBest.ToArray() },
            Explorer = new ExplorerSave
            {
                Started = Explorer.Started,
                Spotted = Explorer.Spotted,
                Recorded = Explorer.Recorded,
                Guided = Explorer.Guided,
            },
            Shells = new ShellsSave
            {
                Tide = Shells.Tide,
                Picked = Shells.Picked,
                Kinds = Shells.Kinds,
            },
            Ferry = new FerrySave
            {
                Stage = world.FerryLanding?.Stage ?? 0,
                Visit = Ferry.Visit,
                Spotted = Ferry.Spotted,
                Kinds = Ferry.Kinds,
            },
            Castle = CaptureCastle(),
            MainLine = CaptureMainLine(),
            Ship = CaptureShip(),
            TrafficPark = new TrafficParkSave { Stamps = TrafficStamps, Earned = trafficCard.Earned },
            Recycling = CaptureRecycling(),
            ClockTower = CaptureClockTower(),
            Rescue = CaptureRescue(),
            Shapes = CaptureShapes(),
            Market = CaptureMarket(),
            Dance = CaptureDance(),
            Seasons = CaptureSeasons(),
            Music = CaptureMusic(),
            IceCream = CaptureIceCream(),
            Duo = CaptureDuo(),
            Football = CaptureFootball(),
            Maze = CaptureMaze(),
            Fireflies = new FirefliesSave { Caught = fireflies.Caught },
            Hunt = new HuntSave
            {
                Penned = Hunt.PennedNames(),
                Active = Hunt.Active,
                Carrying = Hunt.CarryingName,
                Hut = world.Pen?.Stage ?? 0,
            },
            Day = new DaySave { Clock = Weather.Clock, Season = (int)Weather.Year.Season },
            Decorations = new DecorationsSave { Owned = world.Village.OwnedDecorationIds },
            Lamps = new LampsSave
            {
                Carried = Lamps.Carried.ToArray(),
                Placed = Lamps
                    .Spots.Select(spot => new PlacedLampSave
                    {
                        Kind = spot.Kind,
                        X = spot.X,
                        Z = spot.Z,
                        Yaw = spot.Yaw,
                    })
                    .ToArray(),
            },
            Postcards = new PostcardsSave { Cards = (PostcardProgress?[])postcards.Clone(), Page = postcardPage },
            Events = new EventsSave
            {
                Active = Events.Active,
                Next = Events.Next,
                Wins = (int[])Events.Wins.Clone(),
                Best = Events.BestSplits.Select(b => (float[])b.Clone()).ToArray(),
                Time = (float)Events.Elapsed,
                Splits = Events.RunSplits.ToArray(),
            },
            Bandits = new BanditsSave
            {
                Site = banditSite,
                Solved = banditSolved,
                Cooldown = banditCooldown,
            },
            Hauls = new HaulsSave
            {
                Raw = world.Tally.RawCounts(),
                Works = world.Tally.WorksCounts(),
                Wheat = world.Tally.Wheat,
                Baked = world.Tally.Baked,
            },
            Hidden = new HiddenSave { Found = world.Hidden.FoundIndices() },
            SecondCar = CaptureSecondCar(),
        };

    internal void RestoreProgress(SaveData data)
    {
        EndExpedition(refreshUi: false);
        CancelPostcardPhoto();
        quiz.Enabled = data.Quiz.EnabledTypes();
        quiz.NextQuiz = data.Quiz.Next;
        quiz.ThreeTermMath = data.Quiz.ThreeTermMath;
        quiz.Handover = data.Quiz.Handover;
        companionStopTime = 0;
        Array.Clear(companionWanders);
        quiz.Selection = data.Quiz.Selection;
        RestorePostcards(data);
        ResetCelebration();
        Events.Restore(
            data.Events.Active,
            data.Events.Next,
            data.Events.Wins,
            data.Events.Best,
            data.Events.Time,
            data.Events.Splits
        );
        RestoreCarPose(data);
        RestoreSecondCar(data);
        RestoreGolem(data.Companions.GolemOwned, data.Companions.GolemActive);
        RestoreCarLook(data);
        RestoreVillage(data);
        RestoreTreasure(data.Treasure.Found, data.Treasure.Active);
        RestorePost(data.Post.Delivered, data.Post.Carrying, data.Post.Reply);
        RestoreFireflies(data.Fireflies.Caught);
        Weather.SetClock(data.Day.Clock, instant: true);
        Weather.MorningIfDayHeld();
        roadside.Restore(world.Animals, data.Roadside.Unlocked, data.Roadside.Completed);
        economy.Restore(data.Economy.Owned, data.Economy.Coins, data.Economy.RewardCoins);
        ui.CoinCount(Coins, 0);
        bool validEncounter = RestoreBandits(data);
        nearby = validEncounter ? ActorAt(data.Nearby) : null;
        CurrentChallenge = data.Quiz.Challenge;
        if (!validEncounter)
        {
            CurrentChallenge = null;
            banditSolved = 0;
        }
        quiz.Rejected.Clear();
        quiz.Rejected.UnionWith(data.Quiz.Rejected);
        // The trip that waits for the open quiz to be solved; without a question there is none.
        quiz.Departure = CurrentChallenge != null ? (Departure)data.Quiz.Departure : Departure.None;
        quiz.DepartureState = data.Quiz.DepartureState;
        deliveryReward = data.Task.DeliveryReward;
        if (data.Task.Sender >= 0)
        {
            var sender = ActorAt(data.Task.Sender)!;
            var expedition = new Expedition(world, vehicle, sender, data.Task.Collection, data.Task.Picked)
            {
                Arrived = data.Task.Arrived,
            };
            tasks.Begin(expedition);
            if (deliveryReward)
                expedition.ReleaseCargo();
        }
        lastCollected = Delivery?.Collected ?? -1;
        ui.DeliveryHud(Delivery);
        // The pen is counted before the pets are, so the hunter's fawn knows whether it is owned.
        RestoreHunt(data.Hunt.Penned, data.Hunt.Active, data.Hunt.Carrying, data.Hunt.Hut);
        // The lighthouse is raised before the trips and the pets are restored, so its trip and the gull know its stage.
        RestoreLighthouse(data.Lighthouse.Stage);
        // So is the dragon's nest, so that its trip and the little dragon know how far it is.
        RestoreDragon(data.Dragon.Stage, data.Dragon.Riddle, data.Dragon.Flown);
        // And the balloon's stars, so that the rooster knows how many were caught.
        RestoreBalloon(data.Balloon.Flights, data.Balloon.Stars);
        // And the animals found on the forest keeper's trails, so that the squirrel knows whether she is owned.
        RestoreTracking(data.Tracking.Started, data.Tracking.Found);
        // And the shepherd's sheep, so that the sheepdog puppy knows whether he is owned.
        RestoreSheep(data.Sheep.Started, data.Sheep.Home, data.Sheep.Following);
        // And the best times of the rally, so that the otter knows whether she is owned.
        RestoreRally(data.Rally.Best);
        // And the owl's map and the shells, so that the little owl and the crab know whether they are owned.
        RestoreExplorer(data.Explorer.Started, data.Explorer.Spotted, data.Explorer.Recorded, data.Explorer.Guided);
        RestoreShells(data.Shells.Tide, data.Shells.Picked, data.Shells.Kinds);
        // And the heron's landing and atlas, so that the kingfisher knows whether he is owned.
        RestoreFerry(data.Ferry.Stage, data.Ferry.Visit, data.Ferry.Spotted, data.Ferry.Kinds);
        // And the castle with its beacons and its table, so that the ghost knows whether he is owned.
        RestoreCastle(data.Castle);
        // And the great line with its forge and its driver, who wait at the hub.
        RestoreMainLine(data.MainLine);
        // And the ship with its anchor and its cabin, which waits at the shipyard.
        RestoreShip(data.Ship);
        // And the stamps of the licence, so that the snail knows whether he is owned.
        RestoreTrafficPark(data.TrafficPark);
        // And the eco card of the collection yard, so that the raccoon cub knows whether he is owned.
        RestoreRecycling(data.Recycling);
        // And the clockmaker's card, so that the cuckoo knows whether she is owned.
        RestoreClockTower(data.ClockTower);
        // And the little rescuer's card, so that the puppy knows whether he is owned, and the beacon.
        RestoreRescue(data.Rescue);
        // And the little builder's card, so that the calf knows whether she is owned, and the free building.
        RestoreShapes(data.Shapes);
        RestoreMarket(data.Market);
        RestoreDance(data.Dance);
        RestoreSeasons(data.Seasons, data.Day.Season);
        RestoreMusic(data.Music);
        RestoreIceCream(data.IceCream);
        // And the card for two, so that the little ant knows whether he is owned.
        RestoreDuo(data.Duo);
        // And the matches played, so that the chick knows whether he is owned.
        RestoreFootball(data.Football);
        // And the card of gardens, so that the goat kid knows whether she is owned.
        RestoreMaze(data.Maze);
        RestoreBuilds(data);
        UpdateDeliveryGuides();
        interaction.BeforePause = validEncounter ? data.State : GameState.Exploring;
        Resume();
        foreach (var camera in GetChildren().OfType<FollowCamera>())
            camera.Snap();
    }

    private void RestorePostcards(SaveData data)
    {
        Array.Copy(data.Postcards.Cards, postcards, postcards.Length);
        postcardPage = data.Postcards.Page;
        postcardAttempt = 0;
        postcardFeedback = "";
        ShowPostcardSigns();
    }

    private void ResetCelebration()
    {
        ClearHighlight();
        celebrationFx?.QueueFree();
        celebrationFx = null;
        celebrationTime = 0;
        celebrationPanel = null;
        ui.CelebrationMessage("");
    }

    private void RestoreCarPose(SaveData data)
    {
        var position = new Vector3(data.Vehicle.Position[0], data.Vehicle.Position[1], data.Vehicle.Position[2]);
        // The village terrain is levelled after generation; lift a car saved below the new surface.
        float surface = world.Ground.Height(position.X, position.Z);
        if (world.Village.TerrainArea.HasPoint(new(position.X, position.Z)) && position.Y < surface - .2f)
            position.Y = surface + .15f;
        firstCar.SetPose(position, data.Vehicle.Heading);
    }

    private void RestoreCarLook(SaveData data)
    {
        firstCar.Appearance.ApplyModel(data.Vehicle.Model);
        firstCar.Appearance.ApplyTrail(data.Vehicle.Trail);
        firstCar.Appearance.Apply(CarLook.Catalogue.FirstOrDefault(l => l.Id == data.Vehicle.Look) ?? CarLook.All[0]);
        foreach (var accessory in CarAccessory.Catalogue)
            if (firstCar.Appearance.HasAccessory(accessory.Id) != data.Vehicle.Accessories.Contains(accessory.Id))
                firstCar.Appearance.ToggleAccessory(accessory.Id);
    }

    private void RestoreVillage(SaveData data)
    {
        for (int i = 0; i < world.Animals.Length; i++)
            world.Animals[i].SetRewardAvailable(data.Roadside.Animals[i]);
        world.Village.RestoreLevels(data.Village.HouseLevels);
        world.Village.RestoreGlazed(data.Village.Glazed);
        world.Village.RestoreBaked(data.Village.Baked);
        world.Village.RestoreTrades(data.Village.TradeCounts);
        world.Village.RestoreDecorations(data.Decorations.Owned);
        Lamps.Restore(
            data.Lamps.Carried,
            data.Lamps.Placed.Select(lamp => new LampSpot(lamp.Kind, lamp.X, lamp.Z, lamp.Yaw))
        );
        RefreshLampHud();
        world.Village.RestoreFarm(data.Village.FarmCount);
        world.Village.RestoreGarden(data.Village.GardenCount);
        world.Village.RestoreCollection(false, data.Village.GemCount);
        world.Village.RestoreCollection(true, data.Village.ToyCount);
        foreach (var pet in world.AllPets)
        {
            pet.Disabled = pet.IsOwned && (data.Companions.DisabledPets?.Contains(pet.Kind.ToString()) ?? false);
            PlaceCollectorPet(pet);
        }
    }

    private void ContinueGame()
    {
        if (State == GameState.Title && SaveStore.Initial is { } data)
            RestoreProgress(data);
        else
            Start();
    }

    private void SaveProgress()
    {
        if (!persistenceReady || !SaveStore.Enabled || State == GameState.Title)
            return;
        var data = CaptureProgress();
        string json = System.Text.Json.JsonSerializer.Serialize(data);
        if (json != lastSave && SaveStore.Write(data, SaveStore.SavePath))
            lastSave = json;
        lastSavedState = State;
        saveTimer = 0;
    }

    public override void _Notification(int what)
    {
        if (
            what == NotificationWMCloseRequest
            || what == NotificationApplicationFocusOut
            || what == NotificationApplicationPaused
        )
            SaveProgress();
    }

    public override void _ExitTree()
    {
        SaveProgress();
        // The eye of a divided screen belongs to this game; another game loaded in the same window starts whole.
        Viewpoints.Other = null;
        // Collects the garbage while the engine still stands: a collection that comes later, while Godot tears its
        // objects down, crashed the game at quit (-1073741795, -1073741819) once the valley had enough of them
        // (docs/LESSONS.md, A crash at quit after the check passed).
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
