using System;
using System.IO;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Settlement;
using MathRacer.Ui;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

/// <summary>
/// <c>--save-slot-checks --seed=42</c>: the games kept in slots, in a folder of the test run and never the player's.
/// The single save of the game before the slots becomes game 1 and the copies beside it go to the archive; a file
/// that does not load is broken, never empty; the history keeps <see cref="SaveSlots.HistoryLimit"/> copies; a
/// deleted game goes to the archive and comes back. Then the screens: a new game from an empty card goes into that
/// slot and leaves game 1 as it was, the pause menu leads back to the cards and has no new game, and a card of
/// another game builds its valley and continues it, keeping its save in the history first. Also the lamp turn that
/// once stopped a player's game from loading.
/// </summary>
public partial class SaveSlotChecks : Node
{
    private readonly Game game;
    private static int stage;
    private static string root = "";
    private static byte[] firstGame = Array.Empty<byte>();

    public SaveSlotChecks(Game game, World world, Vehicle car) => this.game = game;

    private static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var ui = game.GetChildren().OfType<GameUi>().Single();
            Node? Find(string name) => ui.FindChild(name, true, false);
            void Press(string name) => ((BaseButton)Find(name)!).EmitSignal(BaseButton.SignalName.Pressed);
            switch (stage)
            {
                case 0:
                    CheckLampTurn();
                    var slots = CheckFiles();
                    slots.LastPlayed = 1;
                    SaveStore.UseSlots(slots);
                    game.ShowTitle();
                    Check(
                        Find("Slot1") != null
                            && Find("Slot2") != null
                            && Find("Slot3") != null
                            && Find("Parents") != null,
                        "the title screen shows a card for each game and the parents' button"
                    );
                    Check(Find("NewGame") == null, "the title screen has no button that replaces a game");
                    firstGame = File.ReadAllBytes(slots.SavePath(1));
                    stage = 1;
                    Press("Slot3");
                    return;
                case 1:
                    slots = SaveStore.Slots!;
                    Check(game.State == GameState.Exploring, "an empty card starts a new game");
                    Check(
                        SaveStore.ActiveSlot == 3 && File.Exists(slots.SavePath(3)) && Settings.Seed != 42,
                        "the new game has a valley of its own and is saved in its slot"
                    );
                    Check(
                        File.ReadAllBytes(slots.SavePath(1)).SequenceEqual(firstGame),
                        "starting a new game leaves the other games as they were"
                    );
                    game.TogglePause();
                    Check(
                        Find("BackToTitle") != null && Find("NewGame") == null,
                        "the pause menu leads back to the cards and cannot start a game over this one"
                    );
                    stage = 2;
                    Press("BackToTitle");
                    return;
                case 2:
                    slots = SaveStore.Slots!;
                    Check(
                        game.State == GameState.Title && Find("Slot3") != null,
                        "the way back from the pause menu ends at the cards"
                    );
                    Check(slots.Describe(3).State == SlotState.Ready, "the new game was saved on the way back");
                    firstGame = File.ReadAllBytes(slots.SavePath(1));
                    stage = 3;
                    Press("Slot1");
                    return;
                default:
                    slots = SaveStore.Slots!;
                    Check(
                        game.State != GameState.Title && SaveStore.ActiveSlot == 1 && Settings.Seed == 42,
                        "the card of another game builds its valley and continues it"
                    );
                    Check(
                        File.ReadAllBytes(slots.History(1)[0].Path).SequenceEqual(firstGame),
                        "the save of a game is kept in its history before the game goes on"
                    );
                    GD.Print("SAVE_SLOT_CHECKS_PASSED");
                    GetTree().Quit();
                    return;
            }
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }

    /// <summary>The files of the slots, without the game: the earlier single save, history, archive, delete, restore.</summary>
    private static SaveSlots CheckFiles()
    {
        root = DiagnosticArtifacts.PathFor("save-slot-checks/saves");
        string legacy = DiagnosticArtifacts.PathFor("save-slot-checks/earlier-game");
        foreach (string folder in new[] { root, legacy })
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        Directory.CreateDirectory(legacy);
        string fixtures = ProjectSettings.GlobalizePath("res://Tests/Saves");
        string single = Path.Combine(legacy, "progress.json");
        File.Copy(Path.Combine(fixtures, "v5", "exploring.json"), single);
        File.Copy(Path.Combine(fixtures, "v3", "exploring.json"), Path.Combine(legacy, "progress.v3.bak"));
        File.WriteAllText(Path.Combine(legacy, "progress.nenacteno-0000ABCD.json"), "{ not a save");
        var slots = new SaveSlots(root);

        slots.AdoptSingleSave(legacy);
        Check(
            File.Exists(slots.SavePath(1)) && !File.Exists(single) && Directory.GetFiles(legacy).Length == 0,
            "the single save of the earlier game becomes game 1"
        );
        Check(
            slots.Archive().Count == 2 && slots.Archive().Count(copy => copy.Data != null) == 1,
            "the copies set aside beside it go to the archive, the unloadable one included"
        );
        Check(
            slots.Describe(1).State == SlotState.Ready
                && slots.Describe(2).State == SlotState.Empty
                && slots.Describe(1).Data!.Seed == 42,
            "game 1 loads and the other slots are empty"
        );
        byte[] first = File.ReadAllBytes(slots.SavePath(1));
        File.Copy(Path.Combine(fixtures, "v5", "quiz-math.json"), single);
        slots.AdoptSingleSave(legacy);
        Check(
            !File.Exists(single)
                && slots.Archive().Count == 3
                && File.ReadAllBytes(slots.SavePath(1)).SequenceEqual(first),
            "a single save that turns up later goes to the archive and never replaces game 1"
        );

        Directory.CreateDirectory(slots.Folder(2));
        File.WriteAllText(slots.SavePath(2), "{ broken");
        Check(
            slots.Describe(2).State == SlotState.Broken && slots.FirstEmpty() == 3,
            "a save that does not load is broken, never an empty slot for a new game"
        );

        slots.Snapshot(1);
        slots.Snapshot(1);
        Check(slots.History(1).Count == 1, "the same moment is kept in the history once");
        for (int minutes = 1; minutes <= SaveSlots.HistoryLimit + 3; minutes++)
        {
            File.SetLastWriteTime(slots.SavePath(1), DateTime.Now.AddMinutes(-minutes));
            slots.Snapshot(1);
        }
        Check(slots.History(1).Count == SaveSlots.HistoryLimit, "the history keeps the newest copies only");

        int archived = slots.Archive().Count;
        Check(
            slots.Delete(2) && slots.IsEmpty(2) && slots.Archive().Count == archived + 1,
            "a deleted game goes to the archive"
        );
        var older = slots.Archive().First(copy => copy.Path.EndsWith("progress.v3.bak"));
        Check(
            slots.Restore(2, older.Path) && slots.Describe(2).State == SlotState.Ready,
            "a copy from the archive comes back into an empty slot"
        );
        Check(
            !slots.Restore(3, slots.Archive().First(copy => copy.Data == null).Path) && slots.IsEmpty(3),
            "a copy that does not load is not put into a slot"
        );
        var restoredFrom = slots.History(1)[4].Path;
        Check(
            slots.Restore(1, restoredFrom)
                && slots.History(1).Count == SaveSlots.HistoryLimit
                && slots.Describe(1).State == SlotState.Ready,
            "an older version comes back, and what it replaced is kept in the history"
        );
        return slots;
    }

    /// <summary>
    /// A lamp used to be saved with the car's heading, which grows with every turn, and a save with a lamp put down
    /// after a long drive could not be loaded. Such a save loads, the lamp facing the same way.
    /// </summary>
    private static void CheckLampTurn()
    {
        Check(LampField.WrapYaw(1.5f) == 1.5f && LampField.WrapYaw(-3f) == -3f, "a lamp's turn within one turn stays");
        string fixture = Path.Combine(ProjectSettings.GlobalizePath("res://Tests/Saves"), "v5", "exploring.json");
        var data = SaveStore.Read(fixture)!;
        const float turn = 388.3318f;
        data.Lamps.Placed = data
            .Lamps.Placed.Append(
                new PlacedLampSave
                {
                    Kind = "lamp",
                    X = data.Vehicle.Position[0],
                    Z = data.Vehicle.Position[2],
                    Yaw = turn,
                }
            )
            .ToArray();
        string path = DiagnosticArtifacts.PathFor("save-slot-checks/lamp-turn.json");
        Check(SaveStore.Write(data, path), "a save with a lamp turned many times over is written");
        var loaded = SaveStore.Read(path);
        float yaw = loaded?.Lamps.Placed.Last().Yaw ?? float.NaN;
        Check(
            loaded != null
                && Math.Abs(yaw) <= Mathf.Pi
                && Math.Abs(Math.Cos(yaw) - Math.Cos(turn)) < 1e-3
                && Math.Abs(Math.Sin(yaw) - Math.Sin(turn)) < 1e-3,
            "it loads, and the lamp faces the same way"
        );
    }
}
