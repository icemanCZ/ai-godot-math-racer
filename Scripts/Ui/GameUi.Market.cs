using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.App;
using MathRacer.Buildings;
using MathRacer.Characters;

namespace MathRacer.Ui;

/// <summary>
/// What the dish of a payment or of change shows: whether it is change, what is bought or sold and how many, the price,
/// the coin paid with, what the dish must hold, the coins of the purse (how many of each of <see cref="MarketPlans.Coins"/>)
/// and the coins on the dish.
/// </summary>
internal sealed record MarketDishView(
    bool Change,
    MarketItem Item,
    int Count,
    int Price,
    int PaidWith,
    int Wanted,
    int[] Purse,
    int[] Dish
);

/// <summary>
/// The hamster's garden and market (<c>docs/MARKET_PLAN.md</c>): her panel, the market book with a picture and a stamp
/// for each of the eight lessons and a green check mark under each lesson that is open, and with a full book the wallet,
/// the decorations of the child's stall and the free garden; the dish of a payment or of change, with the coins to tap;
/// and the corner panel of a lesson. Nothing of it needs reading but numbers.
/// </summary>
public partial class GameUi
{
    private PanelContainer marketHud = null!;
    private MarketPicture marketHudLesson = null!;
    private MarketPicture marketHudWanted = null!;
    private TrafficDots marketDots = null!;
    private Label marketNote = null!;

    internal void GrocerHint()
    {
        talkButton.Visible = !modal.Visible;
        talkButton.Text = (controller ? "A · " : "E · ") + MarketTexts.GrocerHint;
    }

    private void SetupMarket()
    {
        marketHud = new PanelContainer
        {
            Name = "MarketHud",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        var style = CoinPanelStyle();
        style.BgColor = new Color("3d7a2e", .9f);
        marketHud.AddThemeStyleboxOverride("panel", style);
        root.AddChild(marketHud);
        marketHud.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopLeft);
        marketHud.OffsetLeft = 32;
        marketHud.OffsetRight = 32 + 420;
        marketHud.OffsetTop = 80;
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 8);
        marketHud.AddChild(column);
        var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
        marketHudLesson = new MarketPicture
        {
            Name = "MarketHudLesson",
            CustomMinimumSize = new(84, 84),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(marketHudLesson);
        marketHudWanted = new MarketPicture
        {
            Name = "MarketHudWanted",
            CustomMinimumSize = new(240, 120),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        row.AddChild(marketHudWanted);
        marketDots = new TrafficDots { Name = "MarketDots", MouseFilter = Control.MouseFilterEnum.Ignore };
        column.AddChild(marketDots);
        marketNote = HudLabel("MarketNote", 19);
        marketNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        marketNote.CustomMinimumSize = new(340, 0);
        column.AddChild(marketNote);
    }

    /// <summary>
    /// The corner panel of a lesson (a note alone when <paramref name="lesson"/> is null): the lesson's picture, what is
    /// wanted now, a ring for each of the <paramref name="goal"/> tasks with <paramref name="done"/> filled, and a note.
    /// </summary>
    internal void MarketHud(
        bool visible,
        MarketPictureKind? lesson,
        MarketSketch? wanted,
        int done,
        int goal,
        string note
    )
    {
        marketHud.Visible = visible && !modal.Visible;
        if (!marketHud.Visible)
            return;
        float top = 80;
        if (treasureHud.Visible)
            top = treasureHud.OffsetTop + treasureHud.Size.Y + 10;
        if (huntHud.Visible)
            top = Mathf.Max(top, huntHud.OffsetTop + huntHud.Size.Y + 10);
        marketHud.OffsetTop = top;
        marketHudLesson.Visible = lesson != null;
        if (lesson is { } shown)
            marketHudLesson.Kind = shown;
        marketHudWanted.Visible = wanted != null;
        if (wanted != null)
            marketHudWanted.Sketch = wanted;
        marketDots.Visible = lesson != null && goal > 0;
        marketDots.Show(done, goal);
        marketNote.Text = note;
        marketNote.Visible = note != "";
        marketHud.AccessibilityName = note;
    }

    /// <summary>Whether the corner panel of the lesson shows, and its note and what it wants, for the checks.</summary>
    internal bool MarketHudShown => marketHud.Visible;

    internal string MarketHudNote => marketHud.Visible ? marketNote.Text : "";

    internal MarketPictureKind? MarketHudWanted =>
        marketHud.Visible && marketHudWanted.Visible ? marketHudWanted.Kind : null;

    /// <summary>
    /// The hamster's panel: the book of eight lessons, each with its picture, its stamp once done and a green check mark
    /// that begins it while it is open (read aloud with its name); a lesson not open yet is pale and has none, and none
    /// has one while the trailer is busy elsewhere. With a full book, a big button begins the free garden, and below are
    /// the wallet with its coins and the three decorations of the child's stall with their prices. Below, the stamps that
    /// bring the pup.
    /// </summary>
    internal void MarketPanel(
        Character hamster,
        bool[] stamps,
        bool[] open,
        bool free,
        bool full,
        int[] wallet,
        bool[] decor,
        CollectorPet? pup,
        bool resettable
    )
    {
        Clear();
        Text(hamster.DisplayName, 30);
        var book = new PanelContainer { Name = "MarketBook" };
        var frame = Style("fbf6ea", 18);
        frame.BorderColor = new Color("4f9a3c");
        frame.BorderWidthLeft = frame.BorderWidthRight = frame.BorderWidthTop = frame.BorderWidthBottom = 4;
        frame.ContentMarginTop = frame.ContentMarginBottom = 14;
        book.AddThemeStyleboxOverride("panel", frame);
        var middle = new CenterContainer();
        content.AddChild(middle);
        middle.AddChild(book);
        var grid = new GridContainer { Columns = 4, Name = "MarketLessons" };
        grid.AddThemeConstantOverride("h_separation", 22);
        grid.AddThemeConstantOverride("v_separation", 10);
        book.AddChild(grid);
        Button? first = null;
        for (int i = 0; i < stamps.Length; i++)
        {
            var cell = new VBoxContainer { Name = $"MarketLesson{i}", Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddThemeConstantOverride("separation", 6);
            grid.AddChild(cell);
            cell.AddChild(
                new MarketPicture
                {
                    Name = $"MarketStamp{i}",
                    Kind = MarketPicture.OfLesson(i),
                    Faded = !open[i] && !stamps[i],
                    Stamped = stamps[i],
                    CustomMinimumSize = new(92, 92),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            if (!open[i] || !free)
            {
                cell.AddChild(new Control { CustomMinimumSize = new(110, 58) });
                continue;
            }
            int lesson = i;
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            cell.AddChild(row);
            var go = AcceptButton(
                () => Send(new UiIntent.MarketLesson(lesson)),
                $"MarketStart{i}",
                MarketTexts.LessonSpoken(i, stamps[i]),
                row
            );
            go.CustomMinimumSize = new(110, 58);
            // The first lesson without its stamp is offered first.
            if (first == null && !stamps[i])
                first = go;
        }
        int freeLesson = (int)MarketLessonKind.Free;
        if (full)
        {
            var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Name = "MarketFreeRow" };
            row.AddThemeConstantOverride("separation", 18);
            content.AddChild(row);
            if (open.Length > freeLesson && open[freeLesson] && free)
            {
                var button = PictureButton(
                    new MarketSketch(MarketPictureKind.Free),
                    "MarketFree",
                    MarketTexts.FreeSpoken,
                    () => Send(new UiIntent.MarketLesson(freeLesson)),
                    row
                );
                button.CustomMinimumSize = new(140, 100);
                first ??= button;
            }
            int total = wallet.Zip(MarketPlans.Coins).Sum(pair => pair.First * pair.Second);
            row.AddChild(
                new MarketPicture
                {
                    Name = "MarketWallet",
                    Sketch = new MarketSketch(MarketPictureKind.Wallet) { Price = total },
                    CustomMinimumSize = new(140, 100),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                    TooltipText = MarketTexts.WalletSpoken(total),
                }
            );
            for (int d = 0; d < MarketPlans.Decors; d++)
            {
                int which = d;
                var cell = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
                row.AddChild(cell);
                var button = PictureButton(
                    new MarketSketch(MarketPictureKind.Decor) { Count = d },
                    $"MarketDecor{d}",
                    MarketTexts.DecorSpoken(d, decor[d]),
                    () => Send(new UiIntent.MarketDecor(which)),
                    cell
                );
                button.CustomMinimumSize = new(100, 80);
                button.Disabled = decor[d];
                cell.AddChild(
                    new MarketPicture
                    {
                        Name = $"MarketDecorPrice{d}",
                        Sketch = decor[d]
                            ? new MarketSketch(MarketPictureKind.Book)
                            : new MarketSketch(MarketPictureKind.Coin) { Coin = MarketPlans.DecorPrices[d] },
                        Stamped = decor[d],
                        CustomMinimumSize = new(100, 48),
                        MouseFilter = Control.MouseFilterEnum.Ignore,
                    }
                );
            }
        }
        PetGoal(pup, new MarketPicture { Kind = MarketPictureKind.Book });
        CardResetButton(LessonCard.Market, resettable);
        var back = BackButton();
        (first ?? back).GrabFocus();
    }

    /// <summary>
    /// The dish: at the top what is bought or sold with its price (and for change the coin paid with and the frame of
    /// dots), in the middle the dish with its coins, each tapped to take it back, and at the bottom the coins of the
    /// wallet or of the till with how many of each are left, each tapped to put it on the dish.
    /// </summary>
    internal void MarketDish(MarketDishView view)
    {
        Clear();
        var column = new VBoxContainer { Name = "MarketDish", Alignment = BoxContainer.AlignmentMode.Center };
        column.AddThemeConstantOverride("separation", 10);
        content.AddChild(column);
        var top = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        top.AddThemeConstantOverride("separation", 24);
        column.AddChild(top);
        if (view.Count > 0)
            top.AddChild(
                new MarketPicture
                {
                    Name = "MarketDishItem",
                    Sketch = new MarketSketch(MarketPictureKind.Item) { Item = view.Item, Count = view.Count },
                    CustomMinimumSize = new(200, 130),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
        top.AddChild(
            new MarketPicture
            {
                Name = "MarketDishPrice",
                Sketch = new MarketSketch(MarketPictureKind.Price) { Price = view.Price },
                CustomMinimumSize = new(150, 130),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            }
        );
        int onDish = view.Dish.Sum();
        if (view.Change)
        {
            top.AddChild(
                new MarketPicture
                {
                    Name = "MarketDishPaidWith",
                    Sketch = new MarketSketch(MarketPictureKind.Coin) { Coin = view.PaidWith },
                    CustomMinimumSize = new(110, 110),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
            top.AddChild(
                new MarketPicture
                {
                    Name = "MarketDishFrame",
                    Sketch = new MarketSketch(MarketPictureKind.Frame)
                    {
                        Price = view.Price,
                        Given = onDish,
                        Paid = view.PaidWith,
                    },
                    CustomMinimumSize = new(200, view.PaidWith > 10 ? 160 : 90),
                    MouseFilter = Control.MouseFilterEnum.Ignore,
                }
            );
        }
        // The dish, a pale round plate, with its coins and the sum on it.
        var plate = new PanelContainer { Name = "MarketPlate" };
        var plateStyle = Style("e3e6ea", 60);
        plateStyle.BorderColor = new Color("8a8f96");
        plateStyle.SetBorderWidthAll(4);
        plateStyle.ContentMarginLeft = plateStyle.ContentMarginRight = 30;
        plateStyle.ContentMarginTop = plateStyle.ContentMarginBottom = 8;
        plate.AddThemeStyleboxOverride("panel", plateStyle);
        var plateMiddle = new CenterContainer();
        column.AddChild(plateMiddle);
        plateMiddle.AddChild(plate);
        var dishRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        dishRow.CustomMinimumSize = new(360, 84);
        dishRow.AddThemeConstantOverride("separation", 6);
        plate.AddChild(dishRow);
        for (int i = 0; i < view.Dish.Length; i++)
        {
            int value = view.Dish[i];
            var coin = PictureButton(
                new MarketSketch(MarketPictureKind.Coin) { Coin = value },
                $"MarketDishCoin{i}",
                MarketTexts.CoinName(value),
                () => Send(new UiIntent.MarketCoinBack(value)),
                dishRow
            );
            coin.CustomMinimumSize = new(76, 76);
            coin.Flat = true;
        }
        var sum = new Label
        {
            Name = "MarketDishSum",
            Text = onDish > 0 ? $"= {onDish}" : "",
            VerticalAlignment = VerticalAlignment.Center,
        };
        sum.AddThemeFontSizeOverride("font_size", 40);
        sum.AddThemeColorOverride("font_color", new Color("2a2c30"));
        dishRow.AddChild(sum);
        // The purse: each coin with how many are left; one that is used up is pale and cannot be tapped.
        var purse = new HBoxContainer { Name = "MarketPurse", Alignment = BoxContainer.AlignmentMode.Center };
        purse.AddThemeConstantOverride("separation", 14);
        column.AddChild(purse);
        Button? focus = null;
        for (int i = 0; i < MarketPlans.Coins.Length; i++)
        {
            int left = i < view.Purse.Length ? view.Purse[i] : 0;
            if (left <= 0 && !view.Change)
                continue;
            int value = MarketPlans.Coins[i];
            var cell = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
            purse.AddChild(cell);
            var coin = PictureButton(
                new MarketSketch(MarketPictureKind.Coin) { Coin = value },
                $"MarketCoin{value}",
                MarketTexts.CoinName(value),
                () => Send(new UiIntent.MarketCoin(value)),
                cell
            );
            coin.CustomMinimumSize = new(104, 104);
            coin.Disabled = left <= 0;
            var count = new Label
            {
                Text = view.Change ? "" : $"× {left}",
                HorizontalAlignment = HorizontalAlignment.Center,
            };
            count.AddThemeFontSizeOverride("font_size", 28);
            cell.AddChild(count);
            if (focus == null && left > 0 && value <= view.Wanted - onDish)
                focus = coin;
        }
        var back = BackButton();
        (focus ?? back).GrabFocus();
    }

    /// <summary>A button that is a picture of the market, read aloud with <paramref name="spoken"/>.</summary>
    private Button PictureButton(
        MarketSketch sketch,
        string name,
        string spoken,
        System.Action action,
        Container parent
    )
    {
        var button = Button("", action, parent, narrate: false);
        button.Name = name;
        button.AccessibilityName = spoken;
        button.TooltipText = spoken;
        NarrateHighlight(button, () => spoken);
        var picture = new MarketPicture { Sketch = sketch, MouseFilter = Control.MouseFilterEnum.Ignore };
        button.AddChild(picture);
        picture.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        return button;
    }
}
