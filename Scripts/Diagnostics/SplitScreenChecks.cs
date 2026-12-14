using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using MathRacer.App;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// The game for two (the split screen): it starts off; the button in the corner divides the screen into two views of
/// the one valley and brings the second car beside the first; each car answers only its own controls in each of the
/// three layouts the other button goes through (W A S D and the arrows, the keyboard and the controller, the controller
/// and the keyboard); the second car picks up coins for both; its reset puts it beside the first; the save keeps it
/// without changing anything else; the button takes it away again and gives the screen back; it comes back where it
/// was left; a loaded game is for one; and a save without the second car, or with a broken one, loads with the rest of
/// it as it was.
/// </summary>
public partial class SplitScreenChecks : Node
{
    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;
    private int files;

    public SplitScreenChecks(Game game, World world, Vehicle car)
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

    public override async void _Ready()
    {
        try
        {
            await Frames(2);
            await Run();
            GD.Print("SPLIT_SCREEN_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++)
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private Button CornerButton(string name) =>
        game.FindChildren(name, "Button", true, false).OfType<Button>().Single(node => !node.IsQueuedForDeletion());

    private async Task Click(string name)
    {
        var button = CornerButton(name);
        Check(button.Visible && button.FocusMode == Control.FocusModeEnum.None, $"{name} is shown and takes no focus");
        button.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(3);
    }

    private static void Key(Key key, bool pressed, KeyLocation location = KeyLocation.Unspecified)
    {
        Input.ParseInputEvent(
            new InputEventKey
            {
                Keycode = key,
                PhysicalKeycode = key,
                Location = location,
                Pressed = pressed,
            }
        );
        Input.FlushBufferedEvents();
    }

    private async Task Tap(Key key)
    {
        Key(key, true);
        await Frames(2);
        Key(key, false);
        await Frames(2);
    }

    /// <summary>A click of the left mouse button at the left edge of the window, where nothing is.</summary>
    private async Task MouseClick()
    {
        foreach (bool pressed in new[] { true, false })
        {
            Input.ParseInputEvent(
                new InputEventMouseButton
                {
                    ButtonIndex = MouseButton.Left,
                    Pressed = pressed,
                    Position = new Vector2(4, 360),
                    GlobalPosition = new Vector2(4, 360),
                }
            );
            Input.FlushBufferedEvents();
            await Frames(2);
        }
    }

    private static void Trigger(float value)
    {
        Input.ParseInputEvent(
            new InputEventJoypadMotion
            {
                Device = 0,
                Axis = JoyAxis.TriggerRight,
                AxisValue = value,
            }
        );
        Input.FlushBufferedEvents();
    }

    /// <summary>
    /// Holds a control for a second from a standstill and tells how far each car went: the first and the second.
    /// </summary>
    private async Task<(float First, float Second)> Drive(Action press, Action release)
    {
        var second = game.SecondCar!;
        car.SetPose(car.Position, car.Heading);
        second.SetPose(second.Position, second.Heading);
        await Frames(10);
        var (firstFrom, secondFrom) = (car.Position, second.Position);
        press();
        await Frames(60);
        release();
        float first = Flat(car.Position - firstFrom),
            other = Flat(second.Position - secondFrom);
        await Frames(30);
        return (first, other);
    }

    private static float Flat(Vector3 v) => new Vector2(v.X, v.Z).Length();

    /// <summary>
    /// Puts each car on a straight and level piece of road of its own, far apart, so that neither is in the other's way
    /// and each can drive on ahead.
    /// </summary>
    private void PlaceOnRoad()
    {
        var samples = world.Routes.Samples;
        bool Open(int i)
        {
            if (i + 12 >= samples.Count)
                return false;
            for (int k = i; k < i + 12; k++)
            {
                float step = Flat(samples[k + 1] - samples[k]);
                if (step < .5f || step > 6 || Math.Abs(samples[k + 1].Y - samples[k].Y) > step * .12f)
                    return false;
            }
            var a = samples[i + 1] - samples[i];
            var b = samples[i + 12] - samples[i + 11];
            // The bandits stop a car that drives past their place, which would open their quiz in the middle.
            bool quiet = Enumerable
                .Range(0, game.BanditSiteCount)
                .All(site => Flat(game.BanditApproach(site).Road - samples[i]) > 80);
            // A car that stops by a character takes the lead (Game.Lead), and the checks below expect the first car's.
            bool alone = world.InteractionActors.All(actor =>
                Flat(actor.GlobalPosition - samples[i]) > Settings.InteractionRange + 20
            );
            return new Vector2(a.X, a.Z).Normalized().Dot(new Vector2(b.X, b.Z).Normalized()) > .95f
                && !River.OnBridge(samples[i].X, samples[i].Z)
                && quiet
                && alone;
        }
        void Put(Vehicle target, int from)
        {
            int index = Enumerable.Range(from, samples.Count - from).First(Open);
            var at = samples[index];
            var ahead = samples[index + 1] - at;
            target.SetPose(world.Ground.At(at.X, at.Z, .15f), Mathf.Atan2(-ahead.X, -ahead.Z));
        }
        Put(car, samples.Count / 3);
        Put(game.SecondCar!, samples.Count * 2 / 3);
    }

    private string Scratch() => DiagnosticArtifacts.PathFor($"split-screen-checks/{files++}.json");

    /// <summary>The save without its second car: everything the first car and the game keep.</summary>
    private static string WithoutSecondCar(SaveData data)
    {
        var json = JsonNode.Parse(JsonSerializer.Serialize(data))!.AsObject();
        json.Remove("SecondCar");
        return json.ToJsonString();
    }

    private async Task Run()
    {
        var window = GetViewport();
        Check(game.State == GameState.Exploring, "the game drives");
        Check(!game.SplitActive && game.SecondCar == null, "the game starts for one");
        Check(car.Device == DriveDevice.Any, "the first car answers every device while one plays");
        Check(!window.Disable3D && !game.SplitView.IsOpen, "the whole window draws the valley");
        Check(CornerButton("SplitButton").Visible, "the button of the game for two is shown while driving");
        Check(!CornerButton("SplitControlsButton").Visible, "the button of the controls waits for the second player");
        var before = game.CaptureProgress();
        Check(!before.SecondCar.Placed, "a new game has no second car in its save");

        // Without a controller two play at one keyboard. The first car stands away from the characters, or the second
        // car coming beside it could take the lead at once (seed 33), and the checks below expect the first car's.
        PlaceAlone(car);
        await Frames(2);
        await Click("SplitButton");
        var second = game.SecondCar;
        Check(game.SplitActive && second != null && second.IsInsideTree(), "the button brings the second car");
        Check(game.SplitView.IsOpen && game.SplitView.Views.Count() == 2, "the screen is divided into two views");
        Check(window.Disable3D, "the window itself draws no valley under the two views");
        Check(
            game.SplitView.Views.All(view => view.World3D == window.FindWorld3D()),
            "both views draw the one valley of the game"
        );
        Check(
            game.SplitView.Eyes.First().GlobalPosition.IsEqualApprox(game.GetViewport().GetCamera3D()!.GlobalPosition),
            "the left view looks through the first car's camera"
        );
        Check(
            game.SplitView.Eyes.Last().GlobalPosition.IsEqualApprox(game.SecondCamera!.GlobalPosition),
            "the right view looks through the second car's camera"
        );
        Check(Flat(second!.Position - car.Position) < 12, "the second car comes beside the first");
        Check(
            second.Appearance.CurrentLookId != car.Appearance.CurrentLookId,
            "the second car has a paint other than the first's"
        );
        Check(
            (car.Device, second.Device) == (DriveDevice.Arrows, DriveDevice.Wasd),
            "without a controller the first car drives with the arrows and the second with W A S D"
        );
        Check(CornerButton("SplitControlsButton").Visible, "the button of the controls is shown");
        Check(world.Grass.SecondFocus != null, "the grass grows round the second car too");

        PlaceOnRoad();
        var (first, other) = await Drive(() => Key(Godot.Key.Up, true), () => Key(Godot.Key.Up, false));
        Check(first > 3 && other < .2f, $"the arrow drives only the first car ({first:F2} m, {other:F2} m)");
        (first, other) = await Drive(() => Key(Godot.Key.W, true), () => Key(Godot.Key.W, false));
        Check(
            other > 3 && first < .2f,
            $"W drives only the second car ({first:F2} m, {other:F2} m; {game.State}, {car.Active}, {car.Position})"
        );

        await Click("SplitControlsButton");
        Check(
            (car.Device, second.Device) == (DriveDevice.Keyboard, DriveDevice.Pad),
            "the next layout: the keyboard for the first car, the controller for the second"
        );
        PlaceOnRoad();
        (first, other) = await Drive(() => Trigger(1), () => Trigger(0));
        Check(other > 3 && first < .2f, $"the trigger drives only the second car ({first:F2} m, {other:F2} m)");
        (first, other) = await Drive(() => Key(Godot.Key.Up, true), () => Key(Godot.Key.Up, false));
        Check(first > 3 && other < .2f, $"the arrow drives only the first car now ({first:F2} m, {other:F2} m)");

        await Click("SplitControlsButton");
        Check(
            (car.Device, second.Device) == (DriveDevice.Pad, DriveDevice.Keyboard),
            "the next layout: the controller for the first car, the keyboard for the second"
        );
        PlaceOnRoad();
        (first, other) = await Drive(() => Trigger(1), () => Trigger(0));
        Check(first > 3 && other < .2f, $"the trigger drives only the first car now ({first:F2} m, {other:F2} m)");
        await Click("SplitControlsButton");
        Check(car.Device == DriveDevice.Arrows, "the button goes round to the first layout");

        // The second car picks a coin up for both. The coin has no other within reach of the car standing on it (on
        // seed 7421 two lay 3 m apart and both were taken) and no character near it, who would give the second car the
        // lead (seed 8), and then the panel below would be the second player's.
        Check(!game.SecondLeads, $"the first car leads after the drives ({second.Position}, {car.Position})");
        game.WorldCoins.PickupEnabled = true;
        var active = game.WorldCoins.ActivePositions.ToArray();
        var actors = world.InteractionActors.Select(actor => actor.GlobalPosition).ToArray();
        var coin = active.First(p =>
            Flat(p - car.Position) > 30
            && active.All(other => other == p || Flat(other - p) > 2 * WorldCoins.PickupRadius + 1)
            && actors.All(actor => Flat(actor - p) > 25)
        );
        int coins = game.Coins;
        second.SetPose(world.Ground.At(coin.X, coin.Z, .15f), 0);
        await Frames(5);
        game.WorldCoins.PickupEnabled = false;
        // The first car may take a coin in these frames too (one under it, or one it rolls onto under load, as seen
        // on seed 7421): every coin gone counts once, and the second car's is one of them.
        var gone = active.Except(game.WorldCoins.ActivePositions).ToArray();
        Check(
            gone.Contains(coin) && game.Coins == coins + Game.WorldCoinValue * gone.Length,
            $"a coin found by the second car counts for both ({coins} → {game.Coins}, at {coin}, gone: "
                + string.Join(" ", gone.Select(p => $"{p} {Flat(p - car.Position):F1} m from the first car"))
                + ")"
        );
        Check(!game.WorldCoins.ActivePositions.Contains(coin), "the coin the second car found is gone");
        Check(!game.SecondLeads, $"the second car at the coin does not take the lead ({game.NearbyActor?.Name})");

        // The reset of the second car's controls puts it back beside the first, and the first stays.
        var firstPlace = car.Position;
        Key(Godot.Key.R, true);
        await Frames(2);
        Key(Godot.Key.R, false);
        await Frames(2);
        Check(Flat(second.Position - car.Position) < 12, "the second car's reset puts it beside the first");
        Check(Flat(car.Position - firstPlace) < .3f, "the second car's reset leaves the first car where it is");

        // The second car stops with the first while a panel is open.
        Check(
            !game.SecondLeads,
            $"the first car still leads before the panel is opened ({game.NearbyActor?.Name}, {second.Position})"
        );
        game.TogglePause();
        await Frames(2);
        Check(!second.Active && !car.Active, "both cars wait while the game is paused");
        Check(!CornerButton("SplitButton").Visible, "the buttons hide under a panel");
        // The panel is the first player's: the space bar that brakes the second car does not press its button.
        await Tap(Godot.Key.Space);
        Check(!car.Active, "the second player's space bar does not press the button of the panel");
        await Tap(Godot.Key.Enter);
        Check(car.Active, "Enter of the first player presses the button of the panel");
        if (!car.Active)
            game.TogglePause();
        await Frames(2);
        Check(second.Active && car.Active, "both cars drive again");

        // The save keeps the second car and nothing else changes for it.
        second.SetPose(second.Position, 40);
        await Frames(2);
        var shared = game.CaptureProgress();
        Check(shared.SecondCar.Placed, "the save keeps the second car");
        Check(
            new Vector3(
                shared.SecondCar.Position[0],
                shared.SecondCar.Position[1],
                shared.SecondCar.Position[2]
            ).DistanceTo(second.Position) < .01f,
            "the save keeps where the second car stands"
        );
        Check(Math.Abs(shared.SecondCar.Heading) <= Mathf.Pi + .001f, "the save keeps the heading within one turn");
        Check(SaveRules.All.All(rule => !rule.Invalid(shared)), "the save of the game for two is accepted");
        string secondPlace = JsonSerializer.Serialize(shared.SecondCar);
        var (secondLook, secondAt) = (second.Appearance.CurrentLookId, second.Position);

        // The button changes nothing but the second car: the save just before and just after it is pressed.
        var withSecond = game.CaptureProgress();
        CornerButton("SplitButton").EmitSignal(BaseButton.SignalName.Pressed);
        var single = game.CaptureProgress();
        Check(
            WithoutSecondCar(single) == WithoutSecondCar(withSecond),
            "the save of the game is the same with the second car and without it"
        );
        await Frames(3);
        Check(!game.SplitActive && game.SecondCar == null, "the button takes the second car away");
        Check(!window.Disable3D && !game.SplitView.IsOpen, "the window draws the whole valley again");
        Check(car.Device == DriveDevice.Any, "the first car answers every device again");
        Check(world.Grass.SecondFocus == null, "the grass grows round the first car only");
        Check(
            !game.FindChildren("SecondCar", "", true, false).Any(node => !node.IsQueuedForDeletion()),
            "no second car is left in the valley"
        );
        Check(!CornerButton("SplitControlsButton").Visible, "the button of the controls hides again");
        Check(
            JsonSerializer.Serialize(single.SecondCar) == secondPlace,
            "the save keeps the second car while it is away"
        );

        await Click("SplitButton");
        Check(
            game.SecondCar != null
                && Flat(game.SecondCar.Position - secondAt) < .5f
                && game.SecondCar.Appearance.CurrentLookId == secondLook,
            "the second car comes back where it was left, in its paint"
        );

        // The first car keeps the controls it was driven with just before the screen was divided; the click of the
        // mouse on the button does not count.
        await Click("SplitButton");
        await Frames(2);
        Trigger(.6f);
        await Frames(10);
        Trigger(0);
        await MouseClick();
        await Click("SplitButton");
        Check(
            (car.Device, game.SecondCar!.Device) == (DriveDevice.Pad, DriveDevice.Keyboard),
            "driven with the controller just before, the first car keeps the controller"
        );
        await Click("SplitButton");
        Key(Godot.Key.W, true);
        await Frames(10);
        Key(Godot.Key.W, false);
        await MouseClick();
        await Click("SplitButton");
        Check(
            (car.Device, game.SecondCar!.Device) == (DriveDevice.Arrows, DriveDevice.Wasd),
            "driven with the keyboard just before and no controller connected, the first car keeps the arrows"
        );

        await TogetherChecks();
        await LeadChecks();

        // A loaded game is for one, and the second car waits in the save.
        string path = Scratch();
        Check(SaveStore.Write(shared, path), "the save is written");
        var loaded = SaveStore.Read(path);
        Check(loaded != null && JsonSerializer.Serialize(loaded.SecondCar) == secondPlace, "the save is read back");
        game.RestoreProgress(loaded!);
        await Frames(2);
        Check(!game.SplitActive && !window.Disable3D, "a loaded game is for one");
        Check(JsonSerializer.Serialize(game.CaptureProgress().SecondCar) == secondPlace, "the loaded second car waits");

        await OldAndBrokenSaves(shared);
    }

    /// <summary>
    /// A save from before the second car, and saves whose second car is broken in every way the rule knows, all load
    /// with a second car of the defaults and the rest of the save as it was written.
    /// </summary>
    private async Task OldAndBrokenSaves(SaveData shared)
    {
        await Frames(1);
        string expected = WithoutSecondCar(shared);
        string empty = JsonSerializer.Serialize(new SecondCarSave());
        void Loads(string what, Action<JsonObject> change)
        {
            var json = JsonNode.Parse(JsonSerializer.Serialize(shared))!.AsObject();
            change(json);
            string path = Scratch();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json.ToJsonString());
            var read = SaveStore.Read(path);
            Check(read != null, $"{what}: the save loads");
            Check(WithoutSecondCar(read!) == expected, $"{what}: the rest of the save is as it was written");
            Check(JsonSerializer.Serialize(read!.SecondCar) == empty, $"{what}: the second car is new");
        }
        Loads("a save from before the game for two", json => json.Remove("SecondCar"));
        Loads("a second car of null", json => json["SecondCar"] = null);
        Loads("a position of two numbers", json => json["SecondCar"]!["Position"] = new JsonArray(1f, 2f));
        Loads("no position", json => json["SecondCar"]!["Position"] = null);
        Loads("a position far away", json => json["SecondCar"]!["Position"] = new JsonArray(1e9f, 0f, 0f));
        Loads("a heading of many turns", json => json["SecondCar"]!["Heading"] = 1e6f);
        Loads("a model of null", json => json["SecondCar"]!["Model"] = null);
        Loads("accessories of null", json => json["SecondCar"]!["Accessories"] = null);
        Loads("an accessory of null", json => json["SecondCar"]!["Accessories"] = new JsonArray((JsonNode?)null));
        Loads("an unknown paint", json => json["SecondCar"]!["Look"] = "nonsense");
        Loads("no paint", json => json["SecondCar"]!["Look"] = null);
        Loads("a second car of the wrong kind", json => json["SecondCar"] = "car");

        // A second car saved before the garage could dress it keeps its place and its paint.
        var older = JsonNode.Parse(JsonSerializer.Serialize(shared))!.AsObject();
        foreach (string key in new[] { "Model", "Trail", "Accessories" })
            older["SecondCar"]!.AsObject().Remove(key);
        string olderPath = Scratch();
        File.WriteAllText(olderPath, older.ToJsonString());
        var olderRead = SaveStore.Read(olderPath);
        Check(
            olderRead != null
                && WithoutSecondCar(olderRead) == expected
                && olderRead.SecondCar.Placed == shared.SecondCar.Placed
                && olderRead.SecondCar.Position.SequenceEqual(shared.SecondCar.Position)
                && olderRead.SecondCar.Look == shared.SecondCar.Look
                && olderRead.SecondCar.Model == ""
                && olderRead.SecondCar.Accessories.Length == 0,
            "a second car saved before its model and accessories keeps its place and its paint"
        );
    }
}
