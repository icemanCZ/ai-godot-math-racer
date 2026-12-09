using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Tasks;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The football pitch for two (<c>docs/FOOTBALL_PLAN.md</c>): the pitch stands beside a road with no tree, no other
/// character and nothing solid on it; in the game for one the referee has no marker and begins no match, only a word and
/// the blinking button of the game for two, while the ball still rolls where the car pushes it and comes back out of a
/// goal; with the screen divided his marker is red; a match is played with both cars as two children would: goals in
/// both goals and an own goal, each asked of its scorer and answered with its controls, right (the goal counts) and wrong
/// (it does not), a ball stuck in a corner thrown in again, the wider goal of a car two goals ahead, and five goals that
/// win, pay and bring the chick; a save in the middle of a goal's question keeps no question and no match; making the
/// screen whole and driving away end a match; the matches are saved, a save from before the pitch loads with none and
/// the damaged saves are turned down.
/// </summary>
public partial class FootballChecks : Node
{
    /// <summary>The checks step the game this often (s): short, so that a driven car never jumps over the ball.</summary>
    private const float Step = .05f;

    private static readonly Color Yellow = new("ffeb3b");
    private static readonly Color Red = new(FootballPlans.Red);

    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public FootballChecks(Game game, World world, Vehicle car)
    {
        this.game = game;
        this.world = world;
        this.car = car;
    }

    private static void Check(bool value, string message)
    {
        if (!value)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    private bool Has(string name) => game.FindChildren(name, "", true, false).Any(node => !node.IsQueuedForDeletion());

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await DriveOnto();
            Run();
            GD.Print("FOOTBALL_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    /// <summary>
    /// The car drives with its own physics from the road through a way in, up the apron and onto the level deck, and on
    /// across the pitch, with the deck under its wheels all the way.
    /// </summary>
    private async Task DriveOnto()
    {
        var pitch = world.FootballPitch!;
        var site = pitch.Site;
        float lane = (FootballPlans.EntryInner + FootballPlans.EntryOuter) / 2;
        var start = site.Local(lane, 0);
        car.SetPose(world.Ground.At(start.X, start.Z, .3f), site.Heading(new Vector2(0, 1)));
        float lowest = float.MaxValue;
        var goal = new Vector2(lane, FootballPlans.Far - 8);
        for (int frame = 0; frame < 900 && site.ToLocal(car.Position).Y < goal.Y; frame++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            var here = site.ToLocal(car.Position);
            var target = site.Local(goal) - car.Position;
            float error = Mathf.AngleDifference(car.Heading, Mathf.Atan2(-target.X, -target.Z));
            float steer = Mathf.Clamp(-error * 2.5f, -1, 1);
            Input.ActionRelease("left");
            Input.ActionRelease("right");
            Input.ActionPress(steer < 0 ? "left" : "right", Mathf.Abs(steer));
            Input.ActionPress("accelerate", .6f);
            if (here.Y > FootballPlans.Near + 1)
                lowest = Mathf.Min(lowest, car.Position.Y - pitch.WorldAt(here).Y);
        }
        Input.ActionRelease("accelerate");
        Input.ActionRelease("left");
        Input.ActionRelease("right");
        var end = site.ToLocal(car.Position);
        Check(
            end.Y >= goal.Y - 1 && end.Y <= FootballPlans.Far && Mathf.Abs(end.X - lane) < 6,
            $"a car drives from the road up the apron onto the pitch ({end.X:0.0}, {end.Y:0.0})"
        );
        Check(lowest > -.3f, $"and stays on the level deck, never sinking into it ({lowest:0.00} m)");
    }

    private void Run()
    {
        string path = DiagnosticArtifacts.PathFor("football-checks/progress.json");
        void RoundTrip(string what)
        {
            var saved = game.CaptureProgress();
            Check(SaveStore.Write(saved, path), "save written");
            foreach (var rule in SaveRules.All.Where(rule => rule.Invalid(saved)))
                GD.Print($"BROKEN RULE: {rule.Name}");
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), $"save accepted: {what}");
            var loaded = SaveStore.Read(path);
            Check(loaded != null, $"save read back: {what}");
            game.RestoreProgress(loaded!);
            Check(
                JsonSerializer.Serialize(saved) == JsonSerializer.Serialize(game.CaptureProgress()),
                $"the matches restore: {what}"
            );
        }
        void Rejected(Action<SaveData> damage, string what)
        {
            var data = game.CaptureProgress();
            damage(data);
            string file = DiagnosticArtifacts.PathFor($"football-checks/invalid-{files++}.json");
            Check(SaveStore.Write(data, file) && SaveStore.Read(file) == null, $"rejected: {what}");
        }

        // ---- The pitch, the referee and the chick ----
        var pitch = world.FootballPitch;
        var site = world.FootballPlace;
        var referee = world.Referee;
        Check(pitch != null && site != null && referee != null, "the valley has the football pitch");
        Check(world.ActorId(referee!) == World.RefereeId, $"the referee has the ID {World.RefereeId}");
        Check(referee!.Role is FootballRole, "the referee has the role for two");
        Check(world.OutlandRoutes.Distance(site!.Road) < 6, "the pitch lies beside a road");
        Check(
            world.InteractionActors.All(actor => actor == referee || !world.InFootballZone(actor.Position)),
            "no other character stands on the pitch"
        );
        int trees = 0;
        for (float x = -FootballPlans.HalfLength; x <= FootballPlans.HalfLength; x += 2)
        for (float y = FootballPlans.Near - 6; y <= FootballPlans.Far; y += 2)
            trees += Trunk(site, new(x, y)) ? 1 : 0;
        Check(trees == 0, "no tree stands on the pitch or between it and the road");
        var blocking = pitch!
            .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
            .OfType<StaticBody3D>()
            .Select(body => site.ToLocal(body.GlobalPosition))
            .Where(p => FootballPlans.OnPitch(p, -1.5f))
            .ToList();
        Check(blocking.Count == 0, $"nothing solid stands on the pitch ({blocking.Count})");
        float highest = float.MinValue,
            lowest = float.MaxValue;
        string uncovered = "";
        for (float x = -FootballPlans.DeckHalf + .25f; x < FootballPlans.DeckHalf; x += 1)
        for (float y = FootballPlans.DeckNear + .25f; y < FootballPlans.DeckFar; y += 1)
        {
            var top = pitch.WorldAt(new Vector2(x, y));
            highest = Mathf.Max(highest, top.Y);
            lowest = Mathf.Min(lowest, top.Y);
            if (
                world.Ground.Height(top.X, top.Z) >= top.Y
                || world.DeckTop(top.X, top.Z) is not { } deck
                || Mathf.Abs(deck - top.Y) > .001f
            )
                uncovered = $" at {x:0.0} {y:0.0}";
        }
        Check(highest - lowest < .001f, $"the pitch is level, with no hills ({highest - lowest:0.000} m)");
        Check(uncovered == "", $"the ground never shows through the deck, and the cars are told its top{uncovered}");
        foreach (int side in new[] { -1, 1 })
        {
            var way = new Vector2(side * (FootballPlans.EntryInner + FootballPlans.EntryOuter) / 2, FootballPlans.Near);
            Check(
                !pitch
                    .Solid.FindChildren("*", nameof(StaticBody3D), true, false)
                    .OfType<StaticBody3D>()
                    .Any(body => site.ToLocal(body.GlobalPosition).DistanceTo(way) < 2),
                $"the way in on the {(side > 0 ? "left" : "right")} is open"
            );
        }
        var chick = world.WorldPets.SingleOrDefault(pet => pet.Kind == CollectorPetKind.Chick);
        Check(chick != null && !chick.IsOwned && chick.Collector == referee, "the chick Míček waits by the referee");
        Check(game.FootballRecord == (0, 0, 0), "no match has been played yet");

        // ---- How the checks drive ----
        var match = game.FootballMatchNow;
        Vector2 Here(Vehicle driven) => site.ToLocal(driven.Position);
        void Pose(Vehicle driven, Vector2 p, Vector2 direction) =>
            driven.SetPose(pitch.WorldAt(p, .15f), site.Heading(direction));
        void Stand(float seconds)
        {
            for (float t = 0; t < seconds; t += Step)
                game._Process(Step);
        }
        // Drives a car in a line from one point of the pitch to another, until the game leaves the driving.
        void Drive(Vehicle driven, Vector2 from, Vector2 to, float speed = 10)
        {
            var d = to - from;
            float length = d.Length();
            var direction = d / length;
            Pose(driven, from, direction);
            game._Process(Step);
            for (float t = 0; t < length && game.State == GameState.Exploring; )
            {
                t = Mathf.Min(length, t + speed * Step);
                Pose(driven, from + direction * t, direction);
                game._Process(Step);
            }
        }
        // The other car out of the way, by the far board.
        void Aside(Vehicle driven, float x) => Pose(driven, new Vector2(x, FootballPlans.Far - 3), new Vector2(0, -1));
        // Pushes the ball from the centre spot into the goal at <paramref name="end"/>, with the car given.
        void Shoot(Vehicle driven, Vehicle other, int end)
        {
            Stand(FootballPlans.KickoffHold + .3f);
            Check(match.Hold == 0, "the ball is free after the kick-off");
            Aside(other, -end * 12);
            var ball = match.Ball.Position;
            var behind = ball - new Vector2(end, 0) * (FootballPlans.CarHalfLength + FootballPlans.BallRadius + 1);
            Drive(driven, behind, new Vector2(end * (FootballPlans.HalfLength - 5), ball.Y), 12);
            Stand(4);
        }
        void Kickoff(string what)
        {
            Check(
                Here(car).DistanceTo(FootballPlans.FirstStart) < 1
                    && Here(game.SecondCar!).DistanceTo(FootballPlans.SecondStart) < 1,
                $"{what}: both cars stand in their halves for the kick-off"
            );
            Check(
                match.Ball.Position == FootballPlans.Centre && match.Hold > 0,
                $"{what}: the ball waits on the centre spot"
            );
        }
        // Answers the goal's question right; the scoreboard and the goals show it in the next frame.
        void Answer()
        {
            ChallengeChecks.Solve(game);
            game._Process(Step);
        }
        void AtReferee()
        {
            var p = site.Talk - site.Inward * 3;
            car.SetPose(world.Ground.At(p.X, p.Z, .15f), 0);
            game._Process(.1f);
        }

        // ---- The game for one ----
        AtReferee();
        Check(!referee.Guided, "in the game for one the referee has no marker");
        Stand(.5f);
        int onPitch = world.Wildlife.Animals.Count(animal => animal.Visible && world.InFootballZone(animal.Position));
        Check(onPitch == 0, $"no wild animal stands on the pitch or under its deck ({onPitch})");
        int blinks = game.SplitButtonBlinks;
        game.OpenReferee(referee);
        Check(
            game.State == GameState.Exploring && !Has("FootballStart"),
            "in the game for one the referee opens no panel and begins no match"
        );
        Check(game.SplitButtonBlinks == blinks + 1, "and the button of the game for two blinks");
        Drive(car, new Vector2(4, FootballPlans.Mid), new Vector2(-6, FootballPlans.Mid), 8);
        Check(
            match.Ball.Position.X < -3 && match.Ball.LastTouch == 0,
            $"the car pushes the ball in the game for one ({match.Ball.Position.X:0.0})"
        );
        Stand(8);
        Check(
            !match.Playing && match.Ball.InGoal == 0 && game.State == GameState.Exploring,
            "a ball in a goal outside a match asks nothing and rolls back out"
        );

        // ---- Two cars ----
        game.ToggleSplitScreen();
        Check(game.SplitActive && game.SecondCar != null, "the screen is divided");
        var second = game.SecondCar!;
        AtReferee();
        Check(referee.Guided && !referee.GuidedThere, "in the game for two the referee shows his marker");
        Check(referee.MarkerColor == Red, "and it is red");
        var others = world
            .InteractionActors.Where(actor => actor != referee && actor.Guided && !actor.GuidedThere)
            .ToList();
        Check(
            others.All(actor => actor.MarkerColor == Yellow || actor.Role.ForTwo),
            $"the other markers keep their colours ({others.Count})"
        );
        void Begin()
        {
            AtReferee();
            game.OpenReferee(referee);
            Check(game.State == GameState.FootballStatus && Has("FootballStart"), "the referee offers a match");
            game.BeginFootballMatch();
            Check(match.Playing && match.First == 0 && match.Second == 0, "a match begins at nought to nought");
            Check(game.State == GameState.Exploring, "and both cars drive");
            Check(!referee.Guided, "the red marker goes while a match is on");
            Kickoff("the first kick-off");
        }

        // ---- A goal answered right ----
        Begin();
        Stand(.2f);
        Check(
            game.FootballHudShown && game.FootballHudNote == FootballTexts.NoteKickoff,
            "the panel at the top shows it"
        );
        int coins = game.Coins;
        Shoot(car, second, -1);
        Check(game.FootballGoalAsked, "the first car's goal in the orange goal asks a question");
        Check(match.Waiting == -1 && match.First == 0, "the point waits for the answer");
        Check(!game.SecondLeads, "the first car answers it with its own controls");
        Answer();
        Check(match.First == 1 && match.Second == 0, "the right answer counts the goal");
        Check(game.Coins == coins + FootballPlans.GoalCoins, $"a goal that counts pays ({game.Coins - coins})");
        Check(
            game.State == GameState.Exploring && pitch.ScoreText == "1:0",
            "play goes on, and the scoreboard says 1:0"
        );
        Kickoff("after a goal");

        // ---- A goal answered wrong, by the second car ----
        Shoot(second, car, 1);
        Check(game.FootballGoalAsked && match.Waiting == 1, "the second car's goal in the blue goal asks a question");
        Check(game.SecondLeads, "the second car answers it with its own controls");
        var question = game.CurrentChallenge!;
        game.SubmitAnswer(question.Choices.First(choice => !question.Accepts(choice)));
        Check(match.First == 1 && match.Second == 0, "a wrong answer does not count the goal");
        Check(!game.FootballGoalAsked && game.State == GameState.Exploring, "and the question is not asked again");
        Kickoff("after a goal that does not count");

        // ---- An own goal ----
        Shoot(car, second, 1);
        Check(match.Waiting == 1 && game.SecondLeads, "the first car's own goal is the second car's to answer");
        Answer();
        Check(match.First == 1 && match.Second == 1, "and counts for the second car");

        // ---- A ball stuck in a corner ----
        Stand(FootballPlans.KickoffHold + .3f);
        Aside(car, 10);
        Aside(second, -10);
        match.Ball.Place(new Vector2(FootballPlans.HalfLength - 1, FootballPlans.Near + 1));
        Stand(FootballPlans.StuckTime + 1);
        Check(
            match.Ball.Position == FootballPlans.Centre,
            "a ball stuck in a corner is thrown back onto the centre spot"
        );

        // ---- The wider goal ----
        Shoot(car, second, -1);
        Answer();
        Check(!pitch.PlusWide && !pitch.MinusWide, "one goal ahead, both goals keep their width");
        Shoot(car, second, -1);
        Answer();
        Check(match.First == 3 && match.Second == 1, "three goals to one");
        Check(pitch.PlusWide && !pitch.MinusWide, "two goals ahead, the first car's goal is wider");

        // ---- A save in the middle of a goal's question ----
        Shoot(car, second, -1);
        Check(game.FootballGoalAsked, "a goal waits for its question");
        {
            var saved = game.CaptureProgress();
            Check(
                saved.State == GameState.Exploring && saved.Quiz.Challenge == null && saved.Quiz.Departure == 0,
                "a save keeps no goal's question"
            );
            Check(SaveRules.All.All(rule => !rule.Invalid(saved)), "and is accepted");
        }
        RoundTrip("in the middle of a goal's question");
        Check(
            !match.Playing && !game.SplitActive && game.State == GameState.Exploring,
            "it loads with no match, for one"
        );

        // ---- The screen made whole in the middle of a match ----
        game.ToggleSplitScreen();
        second = game.SecondCar!;
        Begin();
        game.ToggleSplitScreen();
        game._Process(.1f);
        Check(!game.SplitActive && !match.Playing, "making the screen whole ends the match");
        Check(!referee.Guided, "and the red marker goes");
        game.ToggleSplitScreen();
        second = game.SecondCar!;
        AtReferee();
        Check(referee.Guided && referee.MarkerColor == Red, "dividing the screen again brings the red marker back");

        // ---- Both cars drive away ----
        Begin();
        Pose(car, new Vector2(FootballPlans.HalfLength + 12, FootballPlans.Mid), new Vector2(1, 0));
        Pose(second, new Vector2(-FootballPlans.HalfLength - 12, FootballPlans.Mid), new Vector2(-1, 0));
        Stand(.5f);
        Check(!match.Playing, "two cars that drive away from the pitch end the match");
        Check(
            game.FootballHudNote == FootballTexts.Abandoned,
            $"and the panel at the top says so ({game.FootballHudNote})"
        );

        // ---- A match to five ----
        Begin();
        coins = game.Coins;
        for (int goal = 0; goal < FootballPlans.WinGoals; goal++)
        {
            Shoot(second, car, 1);
            Check(game.FootballGoalAsked, $"goal {goal + 1} of the second car asks");
            Answer();
        }
        Check(!match.Playing, "five goals end the match");
        Check(game.FootballRecord == (1, 0, 5), $"the match is recorded as 0:5 ({game.FootballRecord})");
        Check(
            game.Coins >= coins + FootballPlans.WinGoals * FootballPlans.GoalCoins + FootballPlans.MatchCoins,
            $"the goals and the match pay ({game.Coins - coins})"
        );
        Check(chick!.IsOwned && pitch.Matches == 1, "the first match played brings the chick Míček");
        Check(pitch.ScoreText == "0:5", "the scoreboard keeps the last result");
        Check(referee.Guided && referee.MarkerColor == Red, "the red marker is back after the match");

        // ---- Saves ----
        game.ToggleSplitScreen();
        Check(!game.SplitActive, "the screen is whole again");
        RoundTrip("a match played");
        Check(game.FootballRecord == (1, 0, 5) && chick.IsOwned, "the matches played load, with the chick");
        Rejected(data => data.Football = null!, "no section of the football pitch");
        Rejected(data => data.Football.Matches = -1, "fewer than no matches");
        Rejected(data => data.Football.LastFirst = 6, "six goals in the last match");
        Rejected(data => data.Football.LastFirst = 5, "both cars with five goals");
        Rejected(
            data =>
            {
                data.Football.Matches = 0;
                data.Football.LastFirst = 0;
            },
            "a last result with no match played"
        );
        Rejected(
            data =>
            {
                data.State = GameState.FootballStatus;
                data.Nearby = World.ShepherdId;
            },
            "the referee's panel at the shepherd"
        );
        Rejected(
            data =>
            {
                data.State = GameState.DuoStatus;
                data.Nearby = World.RefereeId;
            },
            "the ants' card at the referee"
        );
        Rejected(
            data =>
            {
                data.State = GameState.Challenge;
                data.Nearby = World.RefereeId;
                data.Quiz.Challenge = new MathChallenge(2, 3, MathOperation.Addition, new[] { 4, 5, 6 });
                data.Quiz.Departure = (int)Game.Departure.FootballGoal;
                data.Quiz.DepartureState = GameState.Exploring;
            },
            "a goal's question in a save"
        );
        // A save from before the pitch: the section is not in the file, and no match was played.
        {
            var old = JsonNode.Parse(JsonSerializer.Serialize(game.CaptureProgress()))!.AsObject();
            old.Remove("Football");
            string file = DiagnosticArtifacts.PathFor("football-checks/before-the-pitch.json");
            File.WriteAllText(file, old.ToJsonString());
            var read = SaveStore.Read(file);
            Check(read is { Football.Matches: 0 }, "a save from before the pitch loads");
            game.RestoreProgress(read!);
            Check(game.FootballRecord == (0, 0, 0) && pitch.Matches == 0, "and no match was played");
        }
    }

    private bool Trunk(FootballSite site, Vector2 p)
    {
        var q = site.Local(p);
        return world.Plants.OutlandTreePositions.Any(tree =>
            new Vector2(tree.X - q.X, tree.Z - q.Z).Length() < 1.5f && !world.InBorderfolkZone(tree)
        );
    }
}
