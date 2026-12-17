using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// The giraffe's shape yard (<c>docs/SHAPES_PLAN.md</c>), a task without a question: Žirafa jeřábnice Žofie's panel
/// (state <see cref="GameState.ShapesStatus"/>) shows the little builder's card, a stamp for each of eight lessons, and
/// with a full card the free building. A green check mark puts the car at the gate with the trailer and begins a lesson
/// (<see cref="ShapeLesson"/>); here its events become the giraffe's words, the pieces on the trailer, the board, the
/// posts, the ramp, the prints and the holes, the golden pads, the corner panel, the stamps, the coins, the hedgehogs'
/// house and the calf Kostička. Only the card and the free building are saved (<c>SaveData.Shapes</c>).
/// </summary>
public partial class Game
{
    private readonly StampCard shapeCard = new(ShapePlans.Lessons);
    private ShapeBoard freeBoard = new();
    private ShapeLesson? shapeLesson;
    private RecyclingTrip? shapeTrip;
    private ShapePiece shapeAnchor;
    private int shapeSeed;
    private string shapeCargoKey = "";

    /// <summary>How many lessons were begun since the game started, which draws each one's tasks.</summary>
    private int shapeLessonsBegun;

    private string shapeFlash = "";
    private double shapeFlashTime;

    private bool ShapesWanted => world.ShapeYard != null && world.Crane != null && world.ShapePlace != null;

    private int ShapeStampCount => shapeCard.Count;

    private bool ShapeCardFull => shapeCard.Full;

    /// <summary>Every lesson and the free building hitch the trailer: no other task may use it meanwhile.</summary>
    private bool ShapesUseTrailer => shapeLesson != null;

    /// <summary>The giraffe's lessons are free: no trailer trip, delivery, run or other lesson is on.</summary>
    private bool ShapesFree =>
        Haul == null
        && Delivery == null
        && recyclingRun == null
        && trafficLesson == null
        && clockLesson == null
        && rescueLesson == null
        && marketLesson == null
        && danceLesson == null
        && seasonsLesson == null
        && musicLesson == null
        && iceShift == null;

    /// <summary>The giraffe shows her mark while the card is not full and no lesson is under way.</summary>
    private bool CraneAwaits => ShapesWanted && shapeLesson == null && ShapesFree && !ShapeCardFull;

    /// <summary>A lesson is open once the one before it has its stamp; the free building once the card is full.</summary>
    private bool ShapeLessonOpen(int lesson) =>
        lesson == (int)ShapeLessonKind.Free ? shapeCard.EverFull : shapeCard.Open(lesson);

    /// <summary>The card, the free building and the lesson under way, for the checks.</summary>
    internal bool[] ShapeStamps => shapeCard.Stamps;

    internal ShapeBoard FreeBoard => freeBoard;

    internal ShapeLesson? ShapeLessonNow => shapeLesson;

    internal Vector3? ShapeArrowsTo => shapeTrip?.Target;

    /// <summary>The giraffe's panel: the card.</summary>
    internal void OpenCrane(Character giraffe)
    {
        if (giraffe.Role is not CraneRole || !ShapesWanted)
            return;
        ClearChallenge();
        EnterInteraction(GameState.ShapesStatus, giraffe);
        ShowShapes();
        Speak(
            !ShapesFree ? ShapeTexts.Busy
                : shapeLesson != null ? ShapeTexts.UnderWay
                : ShapeStampCount == 0 ? giraffe.Greeting + "\n" + ShapeTexts.Wanted
                : ShapeCardFull ? ShapeTexts.AllStamps
                : ShapeTexts.Again,
            giraffe
        );
    }

    private void ShowShapes()
    {
        if (nearby is not { Role: CraneRole } giraffe)
            return;
        ui.ShapesPanel(
            giraffe,
            shapeCard.Stamps,
            Enumerable.Range(0, ShapePlans.Lessons + 1).Select(ShapeLessonOpen).ToArray(),
            ShapesFree && shapeLesson == null,
            world.AllPets.FirstOrDefault(pet => pet.Kind == CollectorPetKind.GiraffeCalf),
            CardResettable(LessonCard.Shapes)
        );
    }

    /// <summary>A green check mark of the card: the car goes to the gate with the trailer, and the lesson begins.</summary>
    internal void BeginShapeLesson(int lesson)
    {
        if (
            State != GameState.ShapesStatus
            || nearby is not { Role: CraneRole } giraffe
            || world.ShapePlace is not { } site
            || !ShapesWanted
            || lesson < 0
            || lesson > ShapePlans.Lessons
            || !ShapeLessonOpen(lesson)
            || !ShapesFree
            || shapeLesson != null
        )
            return;
        var kind = (ShapeLessonKind)lesson;
        shapeSeed = Settings.Seed * 7919 + 151 * ++shapeLessonsBegun + lesson;
        shapeAnchor = ShapePlans.Anchor(shapeSeed);
        var board = kind == ShapeLessonKind.Free ? freeBoard : new ShapeBoard();
        if (kind is ShapeLessonKind.Places or ShapeLessonKind.LeftRight)
            board.Put(ShapePlans.Middle, shapeAnchor);
        var house = site.House;
        shapeLesson = new ShapeLesson(
            kind,
            ShapePlans.Tasks(kind, shapeSeed),
            board,
            new Vector2(house.X, house.Z),
            shapeSeed
        );
        shapeFlashTime = 0;
        giraffe.Celebrate();
        if (!trailer.Attached)
            trailer.Attach(true);
        trailer.SetLoad(null);
        trailer.SetCargo(null);
        shapeCargoKey = "";
        PutShapeCar(ShapePlans.Start, ShapePlans.StartDirection);
        UpdatePostGuides();
        CloseInteraction();
        var words = new List<string> { ShapeTexts.Intro(lesson) };
        if (shapeLesson.Task is { } task)
            words.Add(ShapeAsk(task));
        Speak(string.Join(" ", words), giraffe);
    }

    private string ShapeAsk(ShapeTask task) =>
        ShapeTexts.Ask(
            task,
            shapeAnchor,
            task.Kind == ShapeTaskKind.Pattern ? ShapePlans.Rows(shapeSeed)[task.Row] : []
        );

    /// <summary>Puts the car at a point of the yard facing a way of it, and tells the lesson.</summary>
    private void PutShapeCar(Vector2 point, Vector2 direction)
    {
        if (world.ShapeYard is not { } yard)
            return;
        vehicle.SetPose(yard.WorldAt(point, .15f), yard.Site.Heading(direction));
        shapeLesson?.Teleported(OnFlat(vehicle.Position), yard.Site.ToLocal(vehicle.Position));
    }

    /// <summary>
    /// The yard moves on: the ramp and the wall; while the car is driven, the lesson under way is told where it is and
    /// what it did is said and paid; the pads, the board, the posts, the trailer, the arrows and the corner panel.
    /// </summary>
    private void TickShapes(double delta)
    {
        if (State is GameState.Title || world.ShapeYard is not { } yard)
            return;
        yard.Sounded ??= SayShapeSound;
        float dt = State == GameState.Paused ? 0 : (float)delta;
        bool exploring = State == GameState.Exploring;
        yard.Tick(dt);
        if (exploring && shapeFlashTime > 0)
            shapeFlashTime -= delta;
        if (shapeLesson != null && !ShapesFree)
            EndShapeLesson(ShapeTexts.Stopped);
        var local = yard.Site.ToLocal(vehicle.Position);
        if (exploring && dt > 0 && shapeLesson is { } lesson)
        {
            var events = lesson.Tick(local, OnFlat(vehicle.Position), dt);
            if (events.Count > 0)
                HandleShapeEvents(lesson, events.ToArray());
        }
        ShowShapeYard(yard);
        ShowShapesHud(exploring, delta);
    }

    /// <summary>The pads that glow, the board, the posts, the prints, the little hedgehog at the wall and the trailer.</summary>
    private void ShowShapeYard(ShapeYard yard)
    {
        var lesson = shapeLesson;
        yard.ShowBoard(lesson?.Board.Stacks ?? (shapeCard.EverFull && !freeBoard.Empty ? freeBoard.Stacks : null));
        yard.ShowPosts(lesson?.Posts() ?? new ShapePiece?[ShapePlans.Posts]);
        yard.ShowPrints(lesson?.Prints ?? []);
        yard.Wall.Wait(lesson?.Task is { Kind: ShapeTaskKind.Hole } waiting ? waiting.Hole : null);
        yard.Glow(
            lesson == null ? [] : GlowOf(lesson),
            lesson?.Task is { Kind: ShapeTaskKind.Turn } turn ? turn.Circle : null
        );
        if (lesson == null)
            return;
        string key = string.Join(",", lesson.Cargo.Select(piece => piece.Code));
        if (key == shapeCargoKey || trailer.Dumping)
            return;
        shapeCargoKey = key;
        if (lesson.Cargo.Count == 0)
            trailer.SetCargo(null);
        else
        {
            var stack = ShapeSolids.Stack(lesson.Cargo, .42f);
            Graphics.Art.Outline(stack, .015f);
            trailer.SetCargo(stack);
        }
    }

    /// <summary>The pads that glow gold for the task under way: its shelf until the trailer has its solid, then where it goes.</summary>
    private static IEnumerable<ShapeSpot> GlowOf(ShapeLesson lesson)
    {
        if (lesson.Task is not { } task || lesson.Visiting)
            yield break;
        var top = lesson.Cargo.Count > 0 ? lesson.Cargo[^1] : (ShapePiece?)null;
        bool hasSolid = top?.Solid == task.Solid;
        var shelf = new ShapeSpot(ShapeSpotKind.Shelf, ShapePlans.ShelfOf(task.Solid));
        switch (task.Kind)
        {
            case ShapeTaskKind.Shelf when task.Gold:
                yield return shelf;
                break;
            case ShapeTaskKind.Try:
            case ShapeTaskKind.Print:
                yield return hasSolid
                    ? new ShapeSpot(task.Kind == ShapeTaskKind.Try ? ShapeSpotKind.Ramp : ShapeSpotKind.Print)
                    : shelf;
                break;
            case ShapeTaskKind.Knock when top != null:
                yield return new ShapeSpot(ShapeSpotKind.Ramp);
                break;
            case ShapeTaskKind.Hole:
                yield return new ShapeSpot(ShapeSpotKind.Hole, (int)task.Hole);
                break;
            case ShapeTaskKind.Place when task.Gold:
                if (!hasSolid)
                    yield return shelf;
                else
                    foreach (int cell in ShapePlans.CellsOf(task.Relation))
                        yield return new ShapeSpot(ShapeSpotKind.Cell, cell);
                break;
            case ShapeTaskKind.Pattern:
                yield return new ShapeSpot(ShapeSpotKind.Post, task.Post);
                break;
            case ShapeTaskKind.Plan when top == null:
                for (int i = ShapePlans.FirstBin; i < ShapePlans.Shelves; i++)
                    yield return new ShapeSpot(ShapeSpotKind.Shelf, i);
                break;
        }
    }

    /// <summary>A sound of the yard said by the game's voice: a knock low, a roll and a crash high and quick.</summary>
    private void SayShapeSound(ShapeSound sound)
    {
        var (pitch, rate) = sound switch
        {
            ShapeSound.Knock => (.7f, 1f),
            ShapeSound.Roll => (1.5f, 1.2f),
            ShapeSound.Crash => (1.2f, .9f),
            ShapeSound.Drop => (1.8f, 1.1f),
            _ => (1.6f, 1.1f),
        };
        bool ambient = sound is ShapeSound.Roll or ShapeSound.Drop;
        SpeakSound(ShapeTexts.Sound(sound), pitch, rate, 1, ambient);
    }

    /// <summary>The corner panel: the lesson's picture, what it wants now, a ring for each task and a note; and the arrows.</summary>
    private void ShowShapesHud(bool exploring, double delta)
    {
        string flash = shapeFlashTime > 0 ? shapeFlash : "";
        if (shapeLesson is not { } lesson)
        {
            ui.ShapesHud(exploring && flash != "", null, null, 0, 0, flash);
            return;
        }
        var sketch = new ShapeSketch(ShapePictureKind.Card);
        string note = ShapeTexts.NoteFree;
        var task = lesson.Task;
        var top = lesson.Cargo.Count > 0 ? lesson.Cargo[^1] : (ShapePiece?)null;
        if (lesson.Visiting)
        {
            sketch = new ShapeSketch(ShapePictureKind.Hedgehogs);
            note = ShapeTexts.NoteVisit;
        }
        else if (task != null)
            (sketch, note) = task.Kind switch
            {
                ShapeTaskKind.Shelf => (
                    new ShapeSketch(ShapePictureKind.Solid)
                    {
                        Piece = task.Piece with { Color = ShapePlans.ShelfColor(task.Solid) },
                    },
                    ShapeTexts.NoteShelf
                ),
                ShapeTaskKind.Try => (
                    new ShapeSketch(ShapePictureKind.Solid) { Piece = ShapePlans.ShelfPiece(task.Solid) },
                    top?.Solid == task.Solid ? ShapeTexts.NoteRamp : ShapeTexts.NoteLoad
                ),
                ShapeTaskKind.Knock => (new ShapeSketch(ShapePictureKind.Skittles), ShapeTexts.NoteRamp),
                ShapeTaskKind.Print => (
                    new ShapeSketch(ShapePictureKind.Solid) { Piece = ShapePlans.ShelfPiece(task.Solid) },
                    top?.Solid == task.Solid ? ShapeTexts.NotePrint : ShapeTexts.NoteLoad
                ),
                ShapeTaskKind.Hole => (
                    new ShapeSketch(ShapePictureKind.Hole) { Hole = task.Hole },
                    ShapeTexts.NoteHole
                ),
                ShapeTaskKind.Place => (
                    new ShapeSketch(ShapePictureKind.Board)
                    {
                        Board = lesson.Board.Stacks,
                        Piece = task.Piece,
                        Cells = ShapePlans.CellsOf(task.Relation),
                        Under = task.Relation == ShapeRelation.Under,
                    },
                    ShapeTexts.NotePlace
                ),
                ShapeTaskKind.Turn => (
                    new ShapeSketch(ShapePictureKind.Hands) { Left = task.Left },
                    ShapeTexts.NoteTurn
                ),
                ShapeTaskKind.Pattern => (
                    new ShapeSketch(ShapePictureKind.Row) { Row = lesson.Row, Shown = task.Post },
                    ShapeTexts.NotePattern
                ),
                ShapeTaskKind.Plan => (
                    new ShapeSketch(task.Model ? ShapePictureKind.Model : ShapePictureKind.Plan)
                    {
                        Heights = task.Heights,
                    },
                    ShapeTexts.NotePlan
                ),
                _ => (new ShapeSketch(ShapePictureKind.House) { Board = lesson.Board.Stacks }, ShapeTexts.NoteBuild),
            };
        if (shapeTrip != null)
        {
            if (world.ShapePlace is { } site)
                shapeTrip.Lead(site.House);
            shapeTrip.Tick(delta, exploring && lesson.Visiting);
        }
        ui.ShapesHud(
            exploring,
            ShapePicture.OfLesson((int)lesson.Kind),
            sketch,
            lesson.Done,
            lesson.Kind == ShapeLessonKind.Free ? 0 : lesson.Goal,
            flash != "" ? flash : note
        );
    }

    /// <summary>What a step of the lesson did: the giraffe's words, the yard, the trailer and the coins.</summary>
    private void HandleShapeEvents(ShapeLesson lesson, ShapeEvent[] events)
    {
        var yard = world.ShapeYard!;
        var giraffe = world.Crane;
        bool stamped = lesson.Kind != ShapeLessonKind.Free && shapeCard.WasEarned((int)lesson.Kind);
        var words = new List<string>();
        var task = lesson.Task;
        // The task the events speak of: the one under way before a task was done.
        ShapeTask? Doing(ShapeEvent happened) =>
            happened.Kind == ShapeEventKind.TaskDone ? lesson.Tasks[happened.Number] : task;
        ShapeTask? before = events.FirstOrDefault(e => e.Kind == ShapeEventKind.TaskDone)
            is { Kind: ShapeEventKind.TaskDone } done
            ? lesson.Tasks[done.Number]
            : task;
        foreach (var happened in events)
            switch (happened.Kind)
            {
                case ShapeEventKind.ShelfRight:
                    giraffe?.Celebrate();
                    words.Add(ShapeTexts.ShelfRight(happened.Solid));
                    break;
                case ShapeEventKind.ShelfWrong:
                    yard.Knock();
                    if (before is { } wantedShelf)
                    {
                        yard.Blink(new ShapeSpot(ShapeSpotKind.Shelf, ShapePlans.ShelfOf(wantedShelf.Solid)));
                        words.Add(
                            ShapeTexts.ShelfWrong(
                                happened.Solid,
                                happened.Number >= ShapePlans.FirstBin,
                                wantedShelf.Solid
                            )
                        );
                    }
                    break;
                case ShapeEventKind.Loaded:
                    giraffe?.Lift();
                    words.Clear();
                    words.Add(
                        happened.Piece.Solid == ShapeSolid.Cube
                        && happened.Number > 0
                        && lesson.Kind != ShapeLessonKind.Places
                            ? ShapeTexts.Count(happened.Number)
                            : ShapeTexts.Loaded(happened.Piece)
                    );
                    break;
                case ShapeEventKind.TrailerFull:
                    words.Add(ShapeTexts.TrailerFull);
                    break;
                case ShapeEventKind.Rolled:
                    giraffe?.Lift();
                    yard.Ramp.Roll(happened.Piece, happened.Number);
                    words.Add(ShapeTexts.Rolled(happened.Solid, happened.Number));
                    if (before is { Kind: ShapeTaskKind.Knock } && !ShapePlans.RollsStraight(happened.Solid))
                        words.Add(ShapeTexts.KnockMore);
                    break;
                case ShapeEventKind.Printed:
                    giraffe?.Lift();
                    words.Add(ShapeTexts.Printed(happened.Solid));
                    break;
                case ShapeEventKind.HoleRight:
                    yard.Wall.Push(happened.Hole, happened.Piece, true);
                    SayShapeSound(ShapeSound.Through);
                    words.Add(ShapeTexts.HoleRight(happened.Solid, happened.Hole));
                    break;
                case ShapeEventKind.HoleWrong:
                    yard.Wall.Push(happened.Hole, happened.Piece, false);
                    yard.Knock();
                    words.Add(ShapeTexts.HoleWrong(happened.Solid, happened.Hole));
                    break;
                case ShapeEventKind.HoleElsewhere:
                    yard.Blink(new ShapeSpot(ShapeSpotKind.Hole, (int)happened.Hole));
                    words.Add(ShapeTexts.HoleElsewhere);
                    break;
                case ShapeEventKind.Placed:
                    giraffe?.Lift();
                    PlacedWords(lesson, before, happened, words);
                    break;
                case ShapeEventKind.Removed:
                    words.Clear();
                    words.Add(ShapeTexts.Removed);
                    break;
                case ShapeEventKind.Taken:
                    giraffe?.Lift();
                    break;
                case ShapeEventKind.Turned:
                    words.Add(ShapeTexts.Turned(happened.Left));
                    break;
                case ShapeEventKind.TurnWrong:
                    yard.Knock();
                    words.Add(ShapeTexts.TurnWrong(happened.Left));
                    break;
                case ShapeEventKind.Straight:
                    words.Add(ShapeTexts.Straight(happened.Left));
                    break;
                case ShapeEventKind.WrongPiece:
                    yard.Knock();
                    words.Add(WrongPieceWords(lesson, before, happened));
                    break;
                case ShapeEventKind.WrongPlace:
                    yard.Knock();
                    words.Add(WrongPlaceWords(lesson, before, happened));
                    break;
                case ShapeEventKind.NoCargo:
                    words.Add(ShapeTexts.NoCargo);
                    break;
                case ShapeEventKind.NotHere:
                    yard.Knock();
                    words.Add(ShapeTexts.NotHere);
                    break;
                case ShapeEventKind.CellFull:
                    words.Add(ShapeTexts.CellFull);
                    break;
                case ShapeEventKind.TaskDone:
                    TaskDoneWords(lesson, Doing(happened)!, happened.FirstTry, stamped, words);
                    break;
                case ShapeEventKind.Cleared:
                    if (lesson.Task is { } next)
                    {
                        words.Clear();
                        words.Add(ShapeAsk(next));
                    }
                    break;
                case ShapeEventKind.Built:
                    giraffe?.Celebrate();
                    if (lesson.Visiting)
                    {
                        yard.SetHouse(true);
                        StartShapeTrip();
                        words.Clear();
                        words.Add(ShapeTexts.Built);
                    }
                    break;
                case ShapeEventKind.Visited:
                    words.Clear();
                    words.Add(ShapeTexts.Visited);
                    break;
                case ShapeEventKind.Finished:
                    FinishShapeLesson(lesson, words);
                    return;
                case ShapeEventKind.Abandoned:
                    if (lesson.Kind == ShapeLessonKind.Free)
                    {
                        EndShapeLesson(null);
                        Speak(ShapeTexts.Describe(freeBoard.Stacks.SelectMany(stack => stack)), giraffe);
                        SaveProgress();
                    }
                    else
                        EndShapeLesson(ShapeTexts.Abandoned);
                    return;
            }
        if (words.Count > 0)
            Speak(string.Join(" ", words), giraffe);
    }

    private void PlacedWords(ShapeLesson lesson, ShapeTask? task, ShapeEvent happened, List<string> words)
    {
        switch (task?.Kind)
        {
            case ShapeTaskKind.Plan:
                words.Clear();
                words.Add(ShapeTexts.Count(happened.Number));
                break;
            case ShapeTaskKind.Place:
                words.Add(ShapeTexts.Placed(task, shapeAnchor));
                break;
            case ShapeTaskKind.Pattern:
                words.Add(ShapeTexts.PatternRight);
                break;
            case ShapeTaskKind.Build:
                words.Add(ShapeTexts.BuildRight);
                break;
        }
    }

    private string WrongPieceWords(ShapeLesson lesson, ShapeTask? task, ShapeEvent happened) =>
        task?.Kind switch
        {
            ShapeTaskKind.Try or ShapeTaskKind.Print => ShapeTexts.TryWrong(happened.Solid),
            ShapeTaskKind.Plan => ShapeTexts.TowersOfCubes,
            ShapeTaskKind.Pattern => ShapeTexts.PatternWrong(ShapePlans.Rows(shapeSeed)[task.Row], task),
            ShapeTaskKind.Build => ShapeTexts.BuildWrong,
            _ => ShapeTexts.WrongPiece(happened.Solid),
        };

    private string WrongPlaceWords(ShapeLesson lesson, ShapeTask? task, ShapeEvent happened)
    {
        switch (task?.Kind)
        {
            case ShapeTaskKind.Place:
                foreach (int cell in ShapePlans.CellsOf(task.Relation))
                    world.ShapeYard!.Blink(new ShapeSpot(ShapeSpotKind.Cell, cell));
                return ShapeTexts.WrongPlace(task, shapeAnchor);
            case ShapeTaskKind.Pattern:
                world.ShapeYard!.Blink(new ShapeSpot(ShapeSpotKind.Post, task.Post));
                return ShapeTexts.PatternPost;
            default:
                return ShapeTexts.BuildWrong;
        }
    }

    /// <summary>A task is done: its coins, and the next one asked, unless the board is cleared first or the lesson is over.</summary>
    private void TaskDoneWords(ShapeLesson lesson, ShapeTask done, bool firstTry, bool stamped, List<string> words)
    {
        int coins =
            !firstTry ? 0
            : stamped ? ShapePlans.ReplayCoins
            : ShapePlans.TaskCoins;
        if (coins > 0)
            AddCoins(coins);
        if (done.Kind == ShapeTaskKind.Plan)
        {
            words.Clear();
            words.Add(done.Model ? ShapeTexts.ModelDone : ShapeTexts.PlanDone);
            if (!lesson.Over)
                words.Add(ShapeTexts.NextPlan);
            FlashShapes(ShapeTexts.Coins(done.Model ? ShapeTexts.ModelDone : ShapeTexts.PlanDone, coins));
            return;
        }
        if (done.Kind == ShapeTaskKind.Knock && lesson.Task?.Kind != ShapeTaskKind.Knock)
            words.Add(ShapeTexts.Rule);
        FlashShapes(ShapeTexts.Coins(words.Count > 0 ? words[^1] : ShapeTexts.PatternRight, coins));
        if (lesson.Task is { } next && !lesson.Over)
            words.Add(ShapeAsk(next));
    }

    /// <summary>The golden arrows to the hedgehogs' plot, once the house stands.</summary>
    private void StartShapeTrip()
    {
        if (world.ShapePlace is not { } site || shapeTrip != null)
            return;
        shapeTrip = new RecyclingTrip(world, vehicle, site.House) { Name = "ShapeTrip" };
        world.AddChild(shapeTrip);
    }

    /// <summary>
    /// The lesson's tasks are done: its stamp (the house only with at most two mistakes), the coins, the flag of a full
    /// card, the hedgehogs' house and the calf, who comes with the eighth stamp. A lesson driven again earns no stamp coins.
    /// </summary>
    private void FinishShapeLesson(ShapeLesson lesson, List<string> words)
    {
        var yard = world.ShapeYard!;
        var kind = lesson.Kind;
        int index = (int)kind;
        EndShapeLesson(null);
        if (kind == ShapeLessonKind.Free)
            return;
        if (!lesson.Earned)
        {
            FlashShapes(ShapeTexts.HouseAgain);
            words.Clear();
            words.Add(ShapeTexts.HouseAgain);
            Speak(string.Join(" ", words), world.Crane);
            return;
        }
        var (first, paid) = shapeCard.Stamp(index);
        int coins = paid ? ShapePlans.CoinsOfStamp(kind) : 0;
        bool card = first && ShapeCardFull;
        if (coins > 0)
            AddCoins(coins);
        RefreshShapeWorld();
        string message =
            card ? ShapeTexts.Card(coins)
            : first ? ShapeTexts.Stamp(index, coins)
            : ShapeTexts.Repeated;
        var at = kind == ShapeLessonKind.House ? yard.Site.House + Vector3.Up * 5 : yard.Site.Middle + Vector3.Up * 9;
        CelebrateAt(at, WithPets(message, EarnPets()));
        words.Add(
            card ? ShapeTexts.CardSpoken
            : first ? ShapeTexts.StampSpoken(index)
            : ShapeTexts.RepeatedSpoken
        );
        Speak(string.Join(" ", words), world.Crane);
        UpdatePostGuides();
        SaveProgress();
    }

    /// <summary>
    /// The lesson ends: done, or with a note. What the trailer carried for the yard goes, the arrows go, the pads stop
    /// glowing, and the board shows the free building again (or is empty).
    /// </summary>
    private void EndShapeLesson(string? note)
    {
        bool trailerUsed = ShapesUseTrailer;
        shapeLesson = null;
        shapeCargoKey = "";
        if (shapeTrip != null)
        {
            shapeTrip.GetParent()?.RemoveChild(shapeTrip);
            shapeTrip.QueueFree();
            shapeTrip = null;
        }
        if (trailerUsed && trailer.Cargo != null && !trailer.Dumping)
            trailer.SetCargo(null);
        RefreshShapeWorld();
        UpdatePostGuides();
        if (note == null)
            return;
        FlashShapes(note);
        Speak(note, world.Crane);
    }

    private void FlashShapes(string note)
    {
        shapeFlash = note;
        shapeFlashTime = 5;
    }

    /// <summary>The yard shows the card: the stamps, the flag and the hedgehogs' house.</summary>
    private void RefreshShapeWorld()
    {
        if (world.ShapeYard is not { } yard)
            return;
        yard.Stamps = shapeCard.EarnedCount;
        yard.SetComplete(ShapeCardFull);
        yard.SetHouse(shapeCard.WasEarned((int)ShapeLessonKind.House));
    }

    /// <summary>
    /// The card is begun again (<see cref="ResetCard"/>): the calf, the house and the free building stay.
    /// </summary>
    private void ResetShapeCard()
    {
        shapeCard.Clear();
        RefreshShapeWorld();
    }

    /// <summary>Puts the card and the free building back from a save, before the pets are, so that the calf knows whether she is owned.</summary>
    private void RestoreShapes(ShapesSave save)
    {
        shapeCard.Restore(save.Stamps, save.Earned);
        freeBoard = ShapeBoard.FromCodes(save.Board);
        shapeFlashTime = 0;
        EndShapeLesson(null);
    }

    private ShapesSave CaptureShapes() =>
        new()
        {
            Stamps = shapeCard.Stamps,
            Earned = shapeCard.Earned,
            Board = freeBoard.ToCodes(),
        };

    /// <summary>Whether the corner panel of the lesson shows, its note and what it wants, for the checks.</summary>
    internal bool ShapesHudShown => ui.ShapesHudShown;

    internal string ShapesHudNote => ui.ShapesHudNote;

    internal ShapePictureKind? ShapesHudWanted => ui.ShapesHudWanted;
}
