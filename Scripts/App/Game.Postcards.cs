using System;
using System.Linq;
using Godot;
using MathRacer.Foundation;
using MathRacer.Graphics;
using MathRacer.Quizzes;
using MathRacer.Saves;

namespace MathRacer.App;

public partial class Game
{
    private readonly PostcardProgress?[] postcards = new PostcardProgress?[PostcardCatalog.Count];
    private (Vector3 Stop, Vector3 Subject, Label3D Sign)[] viewpoints = Array.Empty<(Vector3, Vector3, Label3D)>();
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
        albumStop = PostcardViewpoints.PlaceAlbum(world);
        viewpoints = PostcardViewpoints.Place(world, albumStop, Events.Points.Cast<Vector3>());
    }

    /// <summary>The question of a postcard, the next one of its stream after each wrong answer on the open page.</summary>
    internal IChallenge PostcardQuestion(int index) =>
        PostcardCatalog.Question(index, index == postcardPage ? postcardAttempt : 0, quiz.Enabled, quiz.ThreeTermMath);

    internal Vector3 PostcardStop(int index) => viewpoints[index].Stop;

    /// <summary>Whether the sign of a viewpoint stands, for the checks.</summary>
    internal bool PostcardSignShown(int index) => viewpoints[index].Sign.Visible;

    /// <summary>Whether a postcard can be taken: the lighthouse's only once the lighthouse stands.</summary>
    private bool PostcardOpen(int index) =>
        index != PostcardCatalog.Lighthouse || world.Lighthouse is { Complete: true };

    /// <summary>The sign of each viewpoint stands while its postcard can be taken and is not taken yet.</summary>
    private void ShowPostcardSigns()
    {
        for (int i = 0; i < postcards.Length; i++)
            viewpoints[i].Sign.Visible = postcards[i] == null && PostcardOpen(i);
    }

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
        // The lighthouse's sign comes up when it is finished, whichever way that happened (built, loaded, given).
        var lighthouseSign = viewpoints[PostcardCatalog.Lighthouse].Sign;
        if (
            lighthouseSign.Visible
            != (postcards[PostcardCatalog.Lighthouse] == null && PostcardOpen(PostcardCatalog.Lighthouse))
        )
            ShowPostcardSigns();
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
                PostcardCatalog
                    .Cards.Select(
                        (card, i) =>
                            (card.Name, card.Clue, card.Icon, postcards[i] != null, postcards[i]?.Stamped == true)
                    )
                    .ToArray(),
                OpenPostcardPage
            );
            return;
        }
        var card = PostcardCatalog.Cards[postcardPage];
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
            postcards.Count(progress => progress?.Stamped == true) >= PostcardCatalog.RewardStamps
            && OwnedRewards.Add(PostcardCatalog.Reward)
        )
        {
            vehicle.Appearance.ToggleAccessory(PostcardCatalog.Reward.Id);
            postcardFeedback = Texts.VGaraziMasSamolepkuMapkaUdoli;
        }
        Speak(postcardFeedback);
    }
}
