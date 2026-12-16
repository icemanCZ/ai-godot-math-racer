using System.Collections.Generic;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;
using MathRacer.Vehicles;

namespace MathRacer.Ui;

/// <summary>What the corner panel of a shift shows of a waiting customer.</summary>
/// <param name="Cocoa">It wants hot chocolate.</param>
/// <param name="Flavour">The flavour of its cone.</param>
/// <param name="Scoops">The scoops it still wants (five for the dragon).</param>
/// <param name="At">Where it waits.</param>
/// <param name="Target">The arrows on the road lead to it.</param>
internal readonly record struct IceCreamWaiting(bool Cocoa, Flavour Flavour, int Scoops, Vector3 At, bool Target);

/// <summary>
/// The ice-cream parlour of the penguin Kornel (<c>docs/ICECREAM_PLAN.md</c>): his panel, the card of eight stamps with
/// a green check mark that sends the cart out and a clock that starts the rush (a red stop button while a shift is on),
/// and the corner panel of a shift, the cones left or the time of the rush and a row for each waiting customer with
/// what it wants, an arrow that points to it and how far it is. Nothing of it needs reading.
/// </summary>
public partial class GameUi
{
    private PanelContainer iceCreamHud = null!;
    private IceCreamPicture iceCreamHudCart = null!;
    private Label iceCreamHudCount = null!;
    private Label iceCreamNote = null!;
    private readonly List<(HBoxContainer Row, IceCreamPicture Wish, DeliveryPicture Arrow, Label Distance)> iceRows =
        new();

    internal void IceCreamManHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + IceCreamTexts.ManHint;
    }

    private void SetupIceCream()
    {
        iceCreamHud = new PanelContainer
        {
            Name = "IceCreamHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("6b3f52", .9f);
        iceCreamHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(iceCreamHud);
        iceCreamHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        iceCreamHud.OffsetLeft = 32;
        iceCreamHud.OffsetRight = 32 + 360;
        iceCreamHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 6);
        iceCreamHud.AddChild(column);
        var top = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        top.AddThemeConstantOverride("separation", 12);
        column.AddChild(top);
        iceCreamHudCart = new IceCreamPicture
        {
            Name = "IceCreamHudCart",
            Kind = IceCreamPictureKind.Cart,
            CustomMinimumSize = new(76, 76),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        top.AddChild(iceCreamHudCart);
        iceCreamHudCount = HudLabel("IceCreamHudCount", 34);
        iceCreamHudCount.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(iceCreamHudCount);
        for (int i = 0; i < IceCreamPlans.Waiting; i++)
        {
            var row = new HBoxContainer { Name = $"IceCreamCustomer{i}", MouseFilter = Control.MouseFilterEnum.Ignore };
            row.AddThemeConstantOverride("separation", 10);
            column.AddChild(row);
            var wish = new IceCreamPicture
            {
                Name = $"IceCreamWish{i}",
                CustomMinimumSize = new(64, 64),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            row.AddChild(wish);
            var arrow = new DeliveryPicture
            {
                Name = $"IceCreamArrow{i}",
                Icon = "arrow",
                CustomMinimumSize = new(56, 56),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            row.AddChild(arrow);
            var distance = HudLabel($"IceCreamDistance{i}", 24);
            distance.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(distance);
            iceRows.Add((row, wish, arrow, distance));
        }
        iceCreamNote = HudLabel("IceCreamNote", 19);
        iceCreamNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        iceCreamNote.CustomMinimumSize = new(300, 0);
        column.AddChild(iceCreamNote);
    }

    /// <summary>
    /// The corner panel of a shift: the cart and the cones left (the seconds left in a rush), a row for each waiting
    /// customer (the one the arrows lead to brighter) and a note. Hidden without a shift.
    /// </summary>
    internal void IceCreamHud(
        bool visible,
        bool fever,
        int cones,
        float timeLeft,
        IReadOnlyList<IceCreamWaiting> waiting,
        Vehicle car,
        string note
    )
    {
        iceCreamHud.Visible = visible && !modal.Visible;
        if (!iceCreamHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        iceCreamHud.OffsetTop = top;
        iceCreamHudCart.Kind = fever ? IceCreamPictureKind.Clock : IceCreamPictureKind.Cart;
        int seconds = Mathf.CeilToInt(timeLeft);
        iceCreamHudCount.Text = fever ? $"{seconds / 60}:{seconds % 60:00}" : $"× {cones}";
        var camera = GetViewport().GetCamera3D();
        for (int i = 0; i < iceRows.Count; i++)
        {
            var (row, wish, arrow, distance) = iceRows[i];
            row.Visible = i < waiting.Count;
            if (!row.Visible)
                continue;
            var customer = waiting[i];
            wish.Kind = customer.Cocoa ? IceCreamPictureKind.Mug : IceCreamPictureKind.Cone;
            wish.Flavour = customer.Flavour;
            wish.Scoops = customer.Scoops;
            row.Modulate = customer.Target ? Colors.White : new Color(1, 1, 1, .55f);
            var delta = customer.At - car.Position;
            distance.Text = $"{Mathf.RoundToInt(new Vector2(delta.X, delta.Z).Length() / 10) * 10} m";
            if (camera == null)
                continue;
            var forward = -camera.GlobalBasis.Z;
            forward.Y = 0;
            forward = forward.Normalized();
            var right = camera.GlobalBasis.X;
            right.Y = 0;
            right = right.Normalized();
            arrow.Direction = Mathf.Atan2(delta.Dot(right), delta.Dot(forward));
            arrow.QueueRedraw();
        }
        iceCreamNote.Text = note;
        iceCreamNote.Visible = note != "";
        iceCreamHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of a shift shows, its count and how many customers it lists, for the checks.</summary>
    internal bool IceCreamHudShown => iceCreamHud.Visible;

    internal string IceCreamHudCount => iceCreamHud.Visible ? iceCreamHudCount.Text : "";

    internal int IceCreamHudRows
    {
        get
        {
            int rows = 0;
            foreach (var (row, _, _, _) in iceRows)
                if (iceCreamHud.Visible && row.Visible)
                    rows++;
            return rows;
        }
    }

    /// <summary>
    /// Kornel's panel: the ice-cream card of eight stamps, each with its picture, faded until earned; under it a green
    /// check mark that sends the cart out with eight cones and a clock that starts the rush, or, while a shift is on, a
    /// red stop that ends it. None is offered while the trailer is busy elsewhere. Below, the stamps that bring Kopeček.
    /// </summary>
    internal void IceCreamPanel(
        Character kornel,
        bool[] stamps,
        bool free,
        bool shiftOn,
        int served,
        int bestFever,
        CollectorPet? chick
    )
    {
        Clear();
        Text(kornel.DisplayName, 30);
        var card = new PanelContainer { Name = "IceCreamCard" };
        var frame = Style("fff6ec", 18);
        frame.BorderColor = new Color(IceCreamPlans.AwningPink);
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        card.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(card);
        var grid = new GridContainer { Columns = 4, Name = "IceCreamStamps" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        card.AddChild(grid);
        for (int i = 0; i < stamps.Length; i++)
        {
            var picture = new IceCreamPicture
            {
                Name = $"IceCreamStamp{i}",
                Kind = IceCreamPictureKind.Stamp,
                Stamp = (IceCreamStamp)i,
                Faded = !stamps[i],
                Stamped = stamps[i],
                CustomMinimumSize = new(92, 92),
                TooltipText = IceCreamTexts.StampName((IceCreamStamp)i),
            };
            grid.AddChild(picture);
        }
        var scores = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "IceCreamScores" };
        scores.AddThemeConstantOverride("separation", 16);
        content.AddChild(scores);
        scores.AddChild(
            new IceCreamPicture
            {
                Kind = IceCreamPictureKind.Cone,
                Flavour = Flavour.Strawberry,
                CustomMinimumSize = new(56, 56),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var servedLabel = new Label
        {
            Name = "IceCreamServed",
            Text = $"{served}",
            VerticalAlignment = VerticalAlignment.Center,
        };
        servedLabel.AddThemeFontSizeOverride("font_size", 28);
        scores.AddChild(servedLabel);
        scores.AddChild(
            new IceCreamPicture
            {
                Kind = IceCreamPictureKind.Clock,
                CustomMinimumSize = new(56, 56),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        var best = new Label
        {
            Name = "IceCreamBest",
            Text = $"{bestFever}",
            VerticalAlignment = VerticalAlignment.Center,
        };
        best.AddThemeFontSizeOverride("font_size", 28);
        scores.AddChild(best);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "IceCreamButtons" };
        buttons.AddThemeConstantOverride("separation", 18);
        content.AddChild(buttons);
        Button? first = null;
        if (shiftOn)
        {
            var stop = IconButton("cross", () => Send(new UiIntent.IceCreamEnd()), "IceCreamEnd", buttons);
            stop.AccessibilityName = IceCreamTexts.EndSpoken;
            first = stop;
        }
        else if (free)
        {
            first = AcceptButton(
                () => Send(new UiIntent.IceCreamShift(false)),
                "IceCreamStart",
                IceCreamTexts.ShiftSpoken,
                buttons
            );
            var fever = Button("", () => Send(new UiIntent.IceCreamShift(true)), buttons, narrate: false);
            fever.Name = "IceCreamFever";
            fever.CustomMinimumSize = new(150, 76);
            fever.AccessibilityName = IceCreamTexts.FeverSpoken;
            NarrateHighlight(fever, () => IceCreamTexts.FeverSpoken);
            var clock = new IceCreamPicture
            {
                Kind = IceCreamPictureKind.Clock,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            fever.AddChild(clock);
            clock.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        }
        PetGoal(chick, new IceCreamPicture { Kind = IceCreamPictureKind.Stamp, Stamp = IceCreamStamp.FirstCustomer });
        var back = BackButton();
        (first ?? back).GrabFocus();
    }
}
