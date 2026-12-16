using System;
using System.Linq;
using MathRacer.Foundation;
using MathRacer.Tasks;
using MathRacer.Ui;

namespace MathRacer.App;

/// <summary>
/// A card of stamps begun again from the character's panel: the stork's licence, the cat's card, the St. Bernard's and
/// the giraffe's cards, the hamster's book, the centipede's card, the dormouse's calendar and the cards for two of the
/// ants and of the goat. A child who wants to drive the lessons for their stamps once more taps the round arrow under
/// the card and the green check mark of the question after it. The stamps are gone and the lessons open again one after
/// another from the first; what the card earned stays (<see cref="StampCard"/>): the pet, what a full card opens and
/// the stamp coins, which each lesson pays only once. The cat's stopped clocks stop by the roads again, for they are the
/// stamp of a lesson. A lesson under way is never begun again: the arrow shows only without one.
/// </summary>
public partial class Game
{
    /// <summary>The card, the state of its panel and whether a lesson of it is under way.</summary>
    private (StampCard Card, GameState Panel, bool Busy) CardOf(LessonCard card) =>
        card switch
        {
            LessonCard.TrafficPark => (trafficCard, GameState.TrafficParkStatus, trafficLesson != null),
            LessonCard.Clock => (clockCard, GameState.ClockStatus, clockLesson != null),
            LessonCard.Rescue => (rescueCard, GameState.RescueStatus, rescueLesson != null),
            LessonCard.Shapes => (shapeCard, GameState.ShapesStatus, shapeLesson != null),
            LessonCard.Market => (marketCard, GameState.MarketStatus, marketLesson != null),
            LessonCard.Dance => (danceCard, GameState.DanceStatus, danceLesson != null),
            LessonCard.Seasons => (seasonsCard, GameState.SeasonsStatus, seasonsLesson != null),
            LessonCard.Duo => (duoCard, GameState.DuoStatus, duoLesson != null),
            LessonCard.Maze => (mazeCard, GameState.MazeStatus, mazeRun != null),
            LessonCard.Music => (musicCard, GameState.MusicStatus, musicLesson != null),
            _ => throw new ArgumentOutOfRangeException(nameof(card), card, null),
        };

    /// <summary>Whether the round arrow shows under the card: a stamp on it and none of its lessons under way.</summary>
    private bool CardResettable(LessonCard card)
    {
        var (stamps, _, busy) = CardOf(card);
        return stamps.Count > 0 && !busy;
    }

    /// <summary>Whether the card can be begun again now: its panel is open beside its character.</summary>
    private bool CanResetCard(LessonCard card) =>
        nearby != null && State == CardOf(card).Panel && CardResettable(card);

    /// <summary>The round arrow: the question, read aloud, whether the card is begun again.</summary>
    private void AskResetCard(LessonCard card)
    {
        if (!CanResetCard(card))
            return;
        string extra =
            card == LessonCard.Clock && clocksFixed.Any(going => going) ? OutlandTexts.ClockResetStops : "";
        ui.ConfirmCardReset(card, nearby!.DisplayName, Texts.ZacitZnovuOtazka(extra));
    }

    /// <summary>The green check mark of the question: the card is begun again and its panel shows it empty.</summary>
    internal void ResetCard(LessonCard card)
    {
        if (!CanResetCard(card))
            return;
        switch (card)
        {
            case LessonCard.TrafficPark:
                ResetTrafficCard();
                break;
            case LessonCard.Clock:
                ResetClockCard();
                break;
            case LessonCard.Rescue:
                ResetRescueCard();
                break;
            case LessonCard.Shapes:
                ResetShapeCard();
                break;
            case LessonCard.Market:
                ResetMarketCard();
                break;
            case LessonCard.Dance:
                ResetDanceCard();
                break;
            case LessonCard.Seasons:
                ResetSeasonsCard();
                break;
            case LessonCard.Duo:
                ResetDuoCard();
                break;
            case LessonCard.Music:
                ResetMusicCard();
                break;
            case LessonCard.Maze:
                ResetMazeCard();
                break;
        }
        UpdatePostGuides();
        SaveProgress();
        ShowCardPanel(card);
        Speak(Texts.ZacitZnovuHotovo, nearby);
    }

    /// <summary>The red X of the question: back to the panel, the card as it was.</summary>
    private void KeepCard(LessonCard card)
    {
        if (nearby != null && State == CardOf(card).Panel)
            ShowCardPanel(card);
    }

    private void ShowCardPanel(LessonCard card)
    {
        switch (card)
        {
            case LessonCard.TrafficPark:
                ShowTrafficPark();
                break;
            case LessonCard.Clock:
                ShowClock();
                break;
            case LessonCard.Rescue:
                ShowRescue();
                break;
            case LessonCard.Shapes:
                ShowShapes();
                break;
            case LessonCard.Market:
                ShowMarket();
                break;
            case LessonCard.Dance:
                ShowDance();
                break;
            case LessonCard.Seasons:
                ShowSeasons();
                break;
            case LessonCard.Duo:
                ShowDuo();
                break;
            case LessonCard.Music:
                ShowMusic();
                break;
            case LessonCard.Maze:
                ShowMaze();
                break;
        }
    }
}
