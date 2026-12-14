using System.Linq;
using Godot;
using MathRacer.Foundation;
using MathRacer.Garage;
using MathRacer.Saves;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.App;

/// <summary>
/// The game for two: a button in the top right corner divides the screen, the first car (the one of the save) on the
/// left and a second car on the right, each driven by its own controls; another button there changes who drives with
/// what (<see cref="SplitLayouts"/>). The second car shares the valley, the progress and the coins of the first: it
/// picks up coins for both, and it talks to the characters and leads tasks as the first car does (the leading car,
/// <c>Game.Lead</c>). It always starts off, the button takes it away again, and the first car never changes for it.
/// Where it stood and its look are saved as <c>SaveData.SecondCar</c>, which can never stop a save from loading.
/// </summary>
public partial class Game
{
    /// <summary>The controls of the first and of the second car, in the order the button goes through them.</summary>
    internal static readonly (DriveDevice First, DriveDevice Second)[] SplitLayouts =
    {
        (DriveDevice.Keyboard, DriveDevice.Pad),
        (DriveDevice.Pad, DriveDevice.Keyboard),
        (DriveDevice.Arrows, DriveDevice.Wasd),
    };

    /// <summary>The layouts of <see cref="SplitLayouts"/>: the keyboard for the first car and the controller for the second.</summary>
    private const int KeyboardPadSplit = 0;

    /// <summary>The controller for the first car and the keyboard for the second.</summary>
    private const int PadSplit = 1;

    /// <summary>Two players at one keyboard.</summary>
    private const int KeyboardSplit = 2;

    private readonly SplitScreen splitScreen = new();
    private Vehicle? secondCar;
    private FollowCamera? secondCamera;
    private int splitLayout;

    /// <summary>The second car as the save had it, kept for the next save while the game is for one.</summary>
    private SecondCarSave secondCarSaved = new();

    internal bool SplitActive => secondCar != null;
    internal Vehicle? SecondCar => secondCar;
    internal FollowCamera? SecondCamera => secondCamera;
    internal SplitScreen SplitView => splitScreen;
    internal (DriveDevice First, DriveDevice Second) SplitControls => SplitLayouts[splitLayout];

    private void SetupSplitScreen() => AddChild(splitScreen);

    /// <summary>The button of the game for two: divides the screen, or gives it back to the first car.</summary>
    internal void ToggleSplitScreen()
    {
        if (State == GameState.Title || reloading)
            return;
        if (SplitActive)
        {
            // A ride of the second car is not handed over: the first car is not aboard.
            if (SecondLeads && LeadRiding)
            {
                Speak(Texts.NejdrivDojedVylet);
                return;
            }
            EndSplitScreen();
        }
        else
            BeginSplitScreen();
    }

    /// <summary>The button of the controls: the next layout of <see cref="SplitLayouts"/>.</summary>
    internal void NextSplitControls()
    {
        if (!SplitActive)
            return;
        splitLayout = (splitLayout + 1) % SplitLayouts.Length;
        ApplySplitControls();
        SaveProgress();
    }

    private void BeginSplitScreen()
    {
        // The first car keeps the controls it was driven with just before: a controller, or the keyboard, which two
        // share (the arrows for the first car, W A S D for the second) when no controller is connected.
        splitLayout =
            ui.DrivenWithController == true ? PadSplit
            : Input.GetConnectedJoypads().Count > 0 ? KeyboardPadSplit
            : KeyboardSplit;
        var car = new Vehicle { Name = "SecondCar" };
        AddChild(car);
        car.Setup(world.Ground, world.Routes, world.Ford);
        car.SeaDepth = world.SeaDepth;
        car.Deck = world.DeckTop;
        car.ResetPlace = BesideFirstCar;
        car.Appearance.Apply(SecondLook(secondCarSaved.Look));
        car.Appearance.ApplyModel(secondCarSaved.Model);
        car.Appearance.ApplyTrail(secondCarSaved.Trail);
        foreach (var accessory in CarAccessory.Catalogue)
            if (car.Appearance.HasAccessory(accessory.Id) != secondCarSaved.Accessories.Contains(accessory.Id))
                car.Appearance.ToggleAccessory(accessory.Id);
        var (position, heading) = SavedSecondPose() ?? BesideFirstCar();
        car.SetPose(position, heading);
        secondCar = car;
        secondLeads = false;
        var camera = new FollowCamera
        {
            Name = "SecondCamera",
            Target = car,
            Ground = world.Ground,
            Fov = followCamera.Fov,
            Far = followCamera.Far,
            Current = false,
        };
        AddChild(camera);
        camera.Snap();
        secondCamera = camera;
        world.Plants.BuildOutlandAround(position);
        // The valley answers the second car as it does the first: the grass bends under it, the animals wake and run
        // from it, and it has its own headlights, rain and fireflies.
        world.Grass.SecondCar = car;
        world.Wildlife.SecondCar = car;
        Weather.FollowSecond(car, camera);
        ApplySplitControls();
        splitScreen.Open(firstCamera, camera);
        TickSplitScreen();
        // The tasks for two show their red markers now (docs/DUO_PLAN.md).
        UpdatePostGuides();
        Speak(Texts.HrajemeVeDvou);
        SaveProgress();
    }

    /// <summary>Takes the second car away; <paramref name="save"/> is off while a save is being restored.</summary>
    private void EndSplitScreen(bool save = true)
    {
        if (secondCar == null)
            return;
        secondCarSaved = CaptureSecondCar();
        // A lesson for two cannot go on with one car.
        if (duoLesson != null)
            EndDuoLesson(DuoTexts.Parted);
        if (FootballOn)
            EndFootballMatch(FootballTexts.Parted);
        if (mazeRun != null)
            EndMazeGarden(MazeTexts.Parted);
        // What rides on the second car goes over to the first, which stays where it is.
        HandLeadTo(firstCar);
        splitScreen.Close();
        RemoveChild(secondCamera);
        secondCamera!.QueueFree();
        secondCamera = null;
        RemoveChild(secondCar);
        secondCar.QueueFree();
        secondCar = null;
        secondLeads = false;
        firstCar.Device = DriveDevice.Any;
        firstCamera.Current = true;
        world.Grass.SecondFocus = null;
        world.Grass.SecondCar = null;
        world.Wildlife.SecondCar = null;
        Weather.FollowSecond(null, null);
        Viewpoints.Other = null;
        ui.SplitScreen(null);
        UpdatePostGuides();
        if (save)
            SaveProgress();
    }

    private void ApplySplitControls()
    {
        var (first, second) = SplitControls;
        firstCar.Device = first;
        if (secondCar != null)
            secondCar.Device = second;
        ui.SplitScreen((first, second));
        ApplySplitLead();
    }

    /// <summary>
    /// The car that does not lead drives while the leading one could, and comes to lead at a character; the ground, the
    /// plants and the grass grow round the second car too.
    /// </summary>
    private void TickSplitScreen()
    {
        if (secondCar == null || secondCamera == null)
            return;
        OtherCar!.Active = State == GameState.Exploring;
        if (State == GameState.Exploring)
            PassLeadToCharacter();
        // The window's camera is the leading car's; the other car's view grows its own.
        var otherView = (secondLeads ? firstCamera : secondCamera).GlobalPosition;
        world.Grass.SecondFocus = otherView;
        Viewpoints.Other = otherView;
        world.Plants.StreamOutland(otherView, second: true);
    }

    /// <summary>The reset key of the second car's controls puts it back beside the first.</summary>
    private bool ResetSecondCar(InputEvent e)
    {
        if (secondCar == null || !DriveControls.IsPressed(e, secondCar.Device, "reset"))
            return false;
        secondCar.Reset();
        return true;
    }

    /// <summary>
    /// A place beside the first car, facing as it does: on its right, its left or behind it (never in its way), wherever
    /// the ground is about as high as under it, so that the second car comes to the same road.
    /// </summary>
    private (Vector3 Position, float Heading) BesideFirstCar()
    {
        var basis = firstCar.Transform.Basis;
        var origin = firstCar.Position;
        var side = new Vector3(basis.X.X, 0, basis.X.Z).Normalized();
        var back = new Vector3(basis.Z.X, 0, basis.Z.Z).Normalized();
        var spots = new[] { side * 3.6f, -side * 3.6f, back * 9 };
        var spot = spots
            .Select(offset => origin + offset)
            .Where(p => ValleyBounds.Contains(p.X, p.Z, -2) && River.Distance(p.X, p.Z) > River.HalfWidth(p.Z) + 1.5f)
            .FirstOrDefault(p => Mathf.Abs(world.Ground.Height(p.X, p.Z) - origin.Y) < 1.2f, origin + spots[0]);
        spot.Y = Mathf.Max(world.Ground.Height(spot.X, spot.Z) + .15f, origin.Y + .2f);
        return (spot, firstCar.Heading);
    }

    /// <summary>Where the save left the second car, if it ever drove and it is still in the valley.</summary>
    private (Vector3 Position, float Heading)? SavedSecondPose()
    {
        if (!secondCarSaved.Placed)
            return null;
        var p = secondCarSaved.Position;
        var position = new Vector3(p[0], p[1], p[2]);
        if (!ValleyBounds.Contains(position.X, position.Z, -2))
            return null;
        position.Y = Mathf.Max(position.Y, world.Ground.Height(position.X, position.Z) + .15f);
        return (position, secondCarSaved.Heading);
    }

    /// <summary>The paint of the second car: the saved one, or one that is not the first car's.</summary>
    private CarLook SecondLook(string saved) =>
        CarLook.Catalogue.FirstOrDefault(look => look.Id == saved && saved.Length > 0)
        ?? CarLook.All.First(look => look.Id != firstCar.Appearance.CurrentLookId && look.Id != CarLook.All[0].Id);

    /// <summary>The second car as it is now, or as the save had it while the game is for one.</summary>
    private SecondCarSave CaptureSecondCar()
    {
        if (secondCar == null)
            return secondCarSaved.Copy();
        // While it leads, a ride is saved as the place the ride set out from, as for the first car.
        var (position, heading) = SecondLeads ? CarPoseToSave() : (secondCar.Position, secondCar.Heading);
        var look = secondCar.Appearance;
        return new SecondCarSave
        {
            Placed = true,
            Position = new[] { position.X, position.Y, position.Z },
            // The heading grows with every turn; the save keeps it within one (docs/LESSONS.md, a lamp's turn).
            Heading = Mathf.Wrap(heading, -Mathf.Pi, Mathf.Pi),
            Look = look.CurrentLookId,
            Model = look.CurrentModelId,
            Trail = look.CurrentTrailId,
            Accessories = CarAccessory.Catalogue.Where(a => look.HasAccessory(a.Id)).Select(a => a.Id).ToArray(),
        };
    }

    /// <summary>A loaded game is for one; the second car waits in the save until the button brings it.</summary>
    private void RestoreSecondCar(SaveData data)
    {
        if (SplitActive)
            EndSplitScreen(save: false);
        secondCarSaved = (data.SecondCar ?? new SecondCarSave()).Copy();
    }
}
