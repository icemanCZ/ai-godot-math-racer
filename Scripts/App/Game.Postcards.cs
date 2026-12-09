using System;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Garage;
using MathRacer.Graphics;
using MathRacer.Quizzes;
using MathRacer.Saves;
using MathRacer.Ui;
using MathRacer.Valley;

namespace MathRacer.App;

public partial class Game
{
    private sealed record Postcard(string Name, string Clue, string Segmented, string[] Pictures, int Correct)
    {
        internal string Icon => Pictures[Correct];
        internal string Word => Segmented.Replace("-", "");
    }

    private static readonly Postcard[] Postcards =
    {
        new(
            Texts.MostALekniny,
            Texts.UPrijezduKMostu,
            "most",
            new[] { "postcard-village", "postcard-bridge", "postcard-farm" },
            1
        ),
        new(
            Texts.DomeckyPodKopcem,
            Texts.NaSilniciNadVesnici,
            "do-meč-ky",
            new[] { "postcard-bridge", "postcard-farm", "postcard-village" },
            2
        ),
        new(
            Texts.FarmaMeziLoukami,
            Texts.NaSilniciUFarmy,
            "far-ma",
            new[] { "postcard-farm", "postcard-village", "postcard-bridge" },
            0
        ),
        new(
            Texts.GarazUCesty,
            Texts.PoblizGaraze,
            "ga-ráž",
            new[] { "postcard-garden", "postcard-garage", "postcard-meadow" },
            1
        ),
        new(
            Texts.ZahradaPlnaKvetin,
            Texts.UZahradnictvi,
            "za-hra-da",
            new[] { "postcard-meadow", "postcard-garage", "postcard-garden" },
            2
        ),
        new(
            Texts.LoukaULesniCesty,
            Texts.ULucnichKvetin,
            "lou-ka",
            new[] { "postcard-meadow", "postcard-garden", "postcard-garage" },
            0
        ),
    };
    internal static int PostcardCount => Postcards.Length;
    internal const int PostcardRewardStamps = 3;
    internal const int OriginalPostcardCount = 3;
    private static readonly CarReward PostcardReward = new(CarAccessory.ValleyMap.Id, true);
    private static readonly QuizType[] PostcardQuizTypes = { QuizType.Syllables, QuizType.Letters, QuizType.Reading };
    private readonly PostcardProgress?[] postcards = new PostcardProgress?[PostcardCount];
    private readonly (Vector3 Stop, Vector3 Subject, Label3D Sign)[] viewpoints = new (Vector3, Vector3, Label3D)[
        PostcardCount
    ];
    private Vector3 albumStop;
    private int postcardPage = -1;
    private int pendingPhoto = -1;
    private double photoTime;

    /// <summary>The wrong answers given on the open page; each one brings another question, where the card has one.</summary>
    private int postcardAttempt;
    private string postcardFeedback = "";
    private Camera3D? photoCamera;
    private SubViewport? photoViewport;

    private void SetupPostcards()
    {
        var square = world.Village.Square;
        albumStop = square.ToGlobal(new Vector3(0, 0, 4.4f));
        PostcardMarker(square, new Vector3(0, 3.3f, 4.4f));
        Art.Sign(square, new Vector3(0, 2.35f, 4.4f), Texts.AlbumPohlednic, 38);

        var bridge = new Vector3(River.CenterX(River.BridgeZ), River.BridgeHeight, River.BridgeZ);
        var village = square.GlobalPosition;
        var farm = world.Village.FarmBuilding.GlobalPosition;
        var subjects = new[]
        {
            bridge,
            village,
            farm,
            world.Village.GarageBuilding.GlobalPosition,
            world.Village.GardenBuilding.GlobalPosition,
            world.Plants.MeadowPreview,
        };
        var actors = world
            .InteractionActors.Where(actor =>
                actor.Role
                    is not (
                        SorcererRole
                        or MayorRole
                        or GlassmakerRole
                        or StationRole
                        or ZooRole
                        or TreasureRole
                        or HunterRole
                        or BorderKeeperRole
                        or PostmanRole
                        or DragonRole
                        or BalloonistRole
                        or TrackingAnimalRole
                        or CartographerRole
                        or BirdwatcherRole
                        or CastleRole
                        or EngineerRole
                        or CaptainRole
                        or TrafficWardenRole
                        or RecyclerRole
                        or ClockmakerRole
                        or RescuerRole
                        or CraneRole
                        or DuoRole
                        or FootballRole
                    )
            )
            .ToArray();
        var candidates = world
            .Routes.Samples.Select(point =>
            {
                point.Y = world.Routes.SurfaceHeight(point, world.Ground.Height(point.X, point.Z));
                return point;
            })
            .Where(point =>
                !River.OnBridge(point.X, point.Z)
                && actors.All(actor => actor.Position.DistanceTo(point) > Settings.InteractionRange + 5)
                && point.DistanceTo(world.Village.GarageEntrance) > Settings.InteractionRange + 5
                && point.DistanceTo(albumStop) > 13
                && Events.Points.Cast<Vector3>().All(gate => gate.DistanceTo(point) > 10)
            )
            .ToArray();
        for (int i = 0; i < Postcards.Length; i++)
        {
            var subject = subjects[i];
            float preferredDistance =
                i == 1 ? 44
                : i == 5 ? 16
                : 27;
            var stop = candidates
                .Where(point => viewpoints.Take(i).All(view => view.Stop.DistanceTo(point) > 15))
                .MinBy(point =>
                    Mathf.Abs(point.DistanceTo(subject) - preferredDistance)
                    + (i == 1 ? 2 * Mathf.Max(0, subject.Y + 4 - point.Y) : 0)
                );
            var sign = PostcardMarker(world, stop + Vector3.Up * 4);
            Art.Sign(sign, Vector3.Down * .85f, Postcards[i].Name, 34);
            viewpoints[i] = (stop, subject, sign);
        }
    }

    private static TaskMarker PostcardMarker(Node3D parent, Vector3 position)
    {
        var marker = Art.TaskMarker(parent, position, "");
        Art.RoleTaskIcon(marker, "envelope");
        return marker;
    }

    private static int PostcardIndex(string icon) => Array.FindIndex(Postcards, card => card.Icon == icon);

    private static SyllableChallenge PostcardSyllables(int index, int seed)
    {
        var card = Postcards[index];
        return SyllableChallengeGenerator.Create(card.Icon, card.Segmented, new Random(seed + 260 + index));
    }

    internal static bool ValidPostcardSelection(int index, int seed, PostcardProgress card)
    {
        if (card.Selection == default)
            return true;
        var question = PostcardSyllables(index, seed);
        return card.Selection.IsValid(question);
    }

    /// <summary>
    /// The question of a postcard. After a wrong answer on the open page a numbers or reading card asks the next
    /// question of its own stream, and a letters card moves its pictures; the syllables stay with the card's word.
    /// </summary>
    internal IChallenge PostcardQuestion(int index)
    {
        var card = Postcards[index];
        int attempt = index == postcardPage ? postcardAttempt : 0;
        var math = new ChallengeGenerator(Settings.Seed + 280 + index);
        var type = Enumerable
            .Range(0, PostcardQuizTypes.Length)
            .Select(offset => PostcardQuizTypes[(index + offset) % PostcardQuizTypes.Length])
            .FirstOrDefault(
                candidate => quiz.Enabled.HasFlag(candidate),
                quiz.Enabled.HasFlag(QuizType.Math) ? QuizType.Math
                    : quiz.Enabled.HasFlag(QuizType.Compare) ? QuizType.Compare
                    : QuizType.Sequence
            );
        return type switch
        {
            QuizType.Letters => new LetterChallenge(
                card.Word[..1].ToUpperInvariant(),
                Enumerable
                    .Range(0, card.Pictures.Length)
                    .Select(i => card.Pictures[(i + attempt) % card.Pictures.Length])
                    .Select(icon => new PictureWord(icon, Postcards[PostcardIndex(icon)].Word))
                    .ToArray()
            ),
            QuizType.Syllables => PostcardSyllables(index, Settings.Seed),
            QuizType.Reading => Nth(new ReadingChallengeGenerator(Settings.Seed + 300 + index).Next, attempt),
            QuizType.Compare => Nth(new CompareChallengeGenerator(Settings.Seed + 320 + index).Next, attempt),
            QuizType.Sequence => Nth(new SequenceChallengeGenerator(Settings.Seed + 340 + index).Next, attempt),
            QuizType.Math => Nth(() => math.Next(quiz.ThreeTermMath), attempt),
            _ => throw new InvalidOperationException("At least one quiz type must be enabled."),
        };

        static IChallenge Nth(Func<IChallenge> next, int skipped)
        {
            var question = next();
            for (int i = 0; i < skipped; i++)
                question = next();
            return question;
        }
    }

    internal Vector3 PostcardStop(int index) => viewpoints[index].Stop;

    private int NearbyPostcard() =>
        Array.FindIndex(viewpoints, view => view.Sign.Visible && vehicle.Position.DistanceTo(view.Stop) < 4.5f);

    private bool InteractWithPostcards()
    {
        if (vehicle.Position.DistanceTo(albumStop) < 4.5f)
        {
            vehicle.Active = false;
            nearby = null;
            State = GameState.PostcardAlbum;
            OpenPostcardPage(-1);
            return true;
        }

        int index = NearbyPostcard();
        if (index < 0)
            return false;
        nearby = null;
        vehicle.Active = false;
        State = GameState.PostcardAlbum;
        postcardPage = -1;
        pendingPhoto = index;
        photoTime = 1.5;
        ui.HideModal();
        ui.DeliveryHint(false);
        Speak(Texts.VyfotimePohlednici);

        var subject = viewpoints[index].Subject;
        var car = vehicle.GlobalPosition;
        var toward = subject - car;
        toward.Y = 0;
        toward = toward.Normalized();
        var position = car - toward * 12 + toward.Cross(Vector3.Up) * 5 + Vector3.Up * 7;
        position.Y = Mathf.Max(position.Y, world.Ground.Height(position.X, position.Z) + 5);
        var target = car.Lerp(subject, .42f) + Vector3.Up * 1.7f;
        photoCamera = new Camera3D
        {
            Fov = 57,
            Far = 3000,
            CullMask = followCamera.CullMask & ~Art.SignLayer,
        };
        AddChild(photoCamera);
        photoCamera.LookAtFromPosition(position, target);
        photoCamera.MakeCurrent();

        if (DisplayServer.GetName() == "headless")
            return true;
        photoViewport = new SubViewport
        {
            World3D = GetViewport().World3D,
            Size = new Vector2I(640, 360),
            RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
        };
        AddChild(photoViewport);
        var snapshot = new Camera3D
        {
            Fov = photoCamera.Fov,
            Far = photoCamera.Far,
            CullMask = photoCamera.CullMask,
            Current = true,
        };
        photoViewport.AddChild(snapshot);
        snapshot.GlobalTransform = photoCamera.GlobalTransform;
        return true;
    }

    private void TickPostcards(double delta)
    {
        if (State == GameState.PostcardAlbum && pendingPhoto >= 0)
        {
            photoTime -= delta;
            if (photoTime > 0)
                return;
            using var image = photoViewport?.GetTexture().GetImage();
            byte[] jpeg = image != null && !image.IsEmpty() ? image.SaveJpgToBuffer(.82f) : Array.Empty<byte>();
            int index = pendingPhoto;
            CancelPostcardPhoto();
            postcards[index] = new PostcardProgress(jpeg, false);
            viewpoints[index].Sign.Hide();
            OpenPostcardPage(index);
            SaveProgress();
        }
        if (State != GameState.Exploring || AtGarage || nearby != null)
            return;
        if (vehicle.Position.DistanceTo(albumStop) < 4.5f)
            ui.EventHint("Album");
        else if (NearbyPostcard() >= 0)
            ui.EventHint("Vyfotit", space: true);
    }

    private void CancelPostcardPhoto()
    {
        if (pendingPhoto < 0)
            return;
        pendingPhoto = -1;
        followCamera.MakeCurrent();
        photoCamera?.QueueFree();
        photoViewport?.QueueFree();
        photoCamera = null;
        photoViewport = null;
    }

    private void OpenPostcardPage(int index)
    {
        postcardPage = index;
        postcardAttempt = 0;
        postcardFeedback = "";
        ShowPostcards();
        if (index < 0)
            Speak(Texts.AlbumVyberObrazekAOdpovez);
        else if (postcards[index] is { Stamped: false })
            Speak(PostcardInstruction(PostcardQuestion(index)));
    }

    private void ShowPostcards()
    {
        int count = postcards.Count(card => card?.Stamped == true);
        if (postcardPage < 0)
        {
            ui.PostcardAlbum(
                count,
                Postcards
                    .Select(
                        (card, i) =>
                            (card.Name, card.Clue, card.Icon, postcards[i] != null, postcards[i]?.Stamped == true)
                    )
                    .ToArray(),
                OpenPostcardPage
            );
            return;
        }
        var card = Postcards[postcardPage];
        var progress = postcards[postcardPage]!;
        ui.PostcardDetail(
            card.Name,
            progress.Stamped ? null : PostcardQuestion(postcardPage),
            progress,
            postcardFeedback,
            AnswerPostcard,
            () => OpenPostcardPage(-1)
        );
    }

    private void AnswerPostcard(int answer)
    {
        if (
            State != GameState.PostcardAlbum
            || postcardPage < 0
            || postcards[postcardPage] is not { Stamped: false } card
        )
            return;
        var question = PostcardQuestion(postcardPage);
        if (!question.Choices.Contains(answer))
            return;
        if (!question.Accepts(answer))
        {
            MissPostcard(card, question);
            return;
        }
        if (question is SyllableChallenge syllables)
        {
            var selection = card.Selection.Pick(syllables, answer);
            if (selection == card.Selection)
                return;
            postcards[postcardPage] = card with { Selection = selection };
            SaveProgress();
        }
        else if (question.Accepts(answer))
        {
            StampPostcard(card);
            SaveProgress();
        }
        ShowPostcards();
    }

    /// <summary>A wrong answer in the album: a sad face, and the card starts again with another question if it has one.</summary>
    private void MissPostcard(PostcardProgress card, IChallenge question)
    {
        postcardAttempt++;
        if (question is SyllableChallenge)
        {
            postcards[postcardPage] = card with { Selection = default };
            SaveProgress();
        }
        ShowPostcards();
        ui.Miss();
        Speak(
            question is SyllableChallenge or LetterChallenge
                ? Texts.AjajToNeniSpravneZkusToZnovu
                : Texts.AjajToNeniSpravneZkusTenhle
        );
    }

    private void ConfirmPostcardSyllables()
    {
        if (
            postcardPage < 0
            || postcards[postcardPage] is not { Stamped: false } card
            || PostcardQuestion(postcardPage) is not SyllableChallenge syllables
            || !card.Selection.IsComplete(syllables)
        )
            return;
        StampPostcard(card);
        SaveProgress();
        ShowPostcards();
    }

    private void StampPostcard(PostcardProgress card)
    {
        postcards[postcardPage] = card with { Stamped = true };
        postcardFeedback = Texts.PohledniceMaRazitko;
        AddCoins(PostcardCoins);
        if (
            postcards.Count(progress => progress?.Stamped == true) >= PostcardRewardStamps
            && OwnedRewards.Add(PostcardReward)
        )
        {
            vehicle.Appearance.ToggleAccessory(PostcardReward.Id);
            postcardFeedback = Texts.VGaraziMasSamolepkuMapkaUdoli;
        }
        Speak(postcardFeedback);
    }
}
