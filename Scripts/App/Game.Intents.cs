using Godot;
using MathRacer.Foundation;
using MathRacer.Ui;

namespace MathRacer.App;

public partial class Game
{
    /// <summary>
    /// The one place where what the player asked for in a panel (<see cref="UiIntent"/>) becomes something the game does.
    /// </summary>
    private void HandleIntent(UiIntent intent)
    {
        switch (intent)
        {
            case UiIntent.Play:
                ContinueGame();
                break;
            case UiIntent.NewGame:
                NewGame();
                break;
            case UiIntent.Resume:
                Resume();
                break;
            case UiIntent.ChooseSlot choice:
                ChooseSlot(choice.Slot);
                break;
            case UiIntent.BackToTitle:
                BackToTitle();
                break;
            case UiIntent.ShowTitle:
                if (State == GameState.Title)
                    ShowTitle();
                break;
            case UiIntent.AskParents:
                AskParents();
                break;
            case UiIntent.AnswerParents answer:
                AnswerParents(answer.Text);
                break;
            case UiIntent.ShowParents:
                ShowParents();
                break;
            case UiIntent.SlotHistory history:
                ShowSlotHistory(history.Slot);
                break;
            case UiIntent.SlotArchive:
                ShowArchive();
                break;
            case UiIntent.RestoreCopy restore:
                RestoreCopy(restore.Slot, restore.Path);
                break;
            case UiIntent.DeleteSlot delete:
                DeleteSlot(delete.Slot);
                break;
            case UiIntent.ConfirmDeleteSlot delete:
                ConfirmDeleteSlot(delete.Slot);
                break;
            case UiIntent.ToggleParentOption toggle:
                ToggleParentOption(toggle.Choice);
                break;
            case UiIntent.SlotQuizzes quizzes:
                ShowSlotQuizzes(quizzes.Slot);
                break;
            case UiIntent.ToggleQuizType quiz:
                ToggleSlotQuiz(quiz.Slot, quiz.Type);
                break;
            case UiIntent.MathLevel level:
                SetSlotMathLevel(level.Slot, level.Advanced);
                break;
            case UiIntent.CloseInteraction:
                CloseInteraction();
                break;
            case UiIntent.ToggleSplitScreen:
                ToggleSplitScreen();
                break;
            case UiIntent.NextSplitControls:
                NextSplitControls();
                break;
            case UiIntent.Talk:
                Interact();
                break;
            case UiIntent.Speak speak:
                Speak(speak.Text);
                break;
            case UiIntent.Answer answer:
                SubmitAnswer(answer.Choice);
                break;
            case UiIntent.ConfirmSyllables:
                ConfirmSyllables();
                break;
            case UiIntent.GarageReward garage:
                ConfigureCar(garage.Reward);
                break;
            case UiIntent.ToggleGolem:
                ToggleGolem();
                break;
            case UiIntent.ToggleCollectorPet pet:
                ToggleCollectorPet(pet.Kind);
                break;
            case UiIntent.VillageFruit:
                BeginVillageCollection();
                break;
            case UiIntent.Expedition expedition:
                SelectExpedition(expedition.Collection);
                break;
            case UiIntent.GolemQuest:
                BeginGolemQuest();
                break;
            case UiIntent.BuildQuest:
                BeginBuildTrip();
                break;
            case UiIntent.SupplyQuest:
                BeginSupplyTrip();
                break;
            case UiIntent.MissingSupply:
                BeginMissingSupply();
                break;
            case UiIntent.HouseTrip:
                BeginHouseTrip();
                break;
            case UiIntent.PlotTrip:
                BeginPlotTrip();
                break;
            case UiIntent.PlaygroundTrip:
                BeginPlaygroundTrip();
                break;
            case UiIntent.RailwayTrip:
                BeginRailwayTrip();
                break;
            case UiIntent.ZooTrip:
                BeginZooTrip();
                break;
            case UiIntent.GlassmakerTrip:
                BeginGlassmakerTrip();
                break;
            case UiIntent.StartTreasureHunt:
                BeginTreasureHunt();
                break;
            case UiIntent.StartHunt:
                BeginHunt();
                break;
            case UiIntent.HutTrip:
                BeginHutTrip();
                break;
            case UiIntent.TakeLetter:
                TakeLetter();
                break;
            case UiIntent.LighthouseTrip:
                BeginLighthouseTrip();
                break;
            case UiIntent.DragonTrip:
                BeginDragonTrip();
                break;
            case UiIntent.DragonRiddle:
                BeginDragonRiddle();
                break;
            case UiIntent.DragonFlight:
                BeginDragonFlight();
                break;
            case UiIntent.BalloonFlight:
                BeginBalloonFlight();
                break;
            case UiIntent.TrackingStart:
                BeginTracking();
                break;
            case UiIntent.SheepStart:
                BeginSheepHunt();
                break;
            case UiIntent.SheepPen:
                BeginSheepPen();
                break;
            case UiIntent.ExplorerRecord:
                BeginExplorerRecord();
                break;
            case UiIntent.ExplorerGuide:
                BeginExplorerGuide();
                break;
            case UiIntent.FerryStart:
                BeginFerryStart();
                break;
            case UiIntent.FerryTelescope:
                BeginTelescope();
                break;
            case UiIntent.FerryHome:
                BeginFerryHome();
                break;
            case UiIntent.CastleStart:
                BeginCastleStart();
                break;
            case UiIntent.MainLineStart:
                BeginMainLineStart();
                break;
            case UiIntent.MainLineRide ride:
                BeginMainLineRide(ride.Arm);
                break;
            case UiIntent.MainLineHome:
                BeginMainLineHome();
                break;
            case UiIntent.ShipStart:
                BeginShipStart();
                break;
            case UiIntent.ShipSail:
                BeginShipSail();
                break;
            case UiIntent.ShipHome:
                BeginShipHome();
                break;
            case UiIntent.ResetCard reset:
                AskResetCard(reset.Card);
                break;
            case UiIntent.ConfirmResetCard reset:
                ResetCard(reset.Card);
                break;
            case UiIntent.KeepCard keep:
                KeepCard(keep.Card);
                break;
            case UiIntent.TrafficLesson lesson:
                BeginTrafficLesson(lesson.Lesson);
                break;
            case UiIntent.RecyclingStart:
                BeginRecycling();
                break;
            case UiIntent.RecyclingCleanup:
                BeginRecyclingCleanup();
                break;
            case UiIntent.ClockLesson lesson:
                BeginClockLesson(lesson.Lesson);
                break;
            case UiIntent.ClockSetTime setTime:
                BeginClockSetTime(setTime.Night);
                break;
            case UiIntent.ShapesLesson lesson:
                BeginShapeLesson(lesson.Lesson);
                break;
            case UiIntent.MarketLesson lesson:
                BeginMarketLesson(lesson.Lesson);
                break;
            case UiIntent.MarketCoin coin:
                PutMarketCoin(coin.Value);
                break;
            case UiIntent.MarketCoinBack coin:
                TakeMarketCoin(coin.Value);
                break;
            case UiIntent.MarketDecor decor:
                BuyMarketDecor(decor.Decor);
                break;
            case UiIntent.DanceLesson lesson:
                BeginDanceLesson(lesson.Lesson);
                break;
            case UiIntent.DanceCard card:
                AddDanceCard(card.Card);
                break;
            case UiIntent.DanceCardBack:
                RemoveDanceCard();
                break;
            case UiIntent.DanceGo:
                GoDance();
                break;
            case UiIntent.SeasonsLesson lesson:
                BeginSeasonsLesson(lesson.Lesson);
                break;
            case UiIntent.SeasonsLook look:
                TapSeasonsLook(look.Season);
                break;
            case UiIntent.SeasonsClothes clothes:
                ToggleSeasonsClothes(clothes.Clothes);
                break;
            case UiIntent.SeasonsLoad:
                LoadSeasonsClothes();
                break;
            case UiIntent.WitchSeason witchSeason:
                SelectSeason(witchSeason.Season);
                break;
            case UiIntent.MusicLesson lesson:
                BeginMusicLesson(lesson.Lesson);
                break;
            case UiIntent.MusicRoadSong song:
                SetRoadSong(song.Song);
                break;
            case UiIntent.IceCreamShift shift:
                BeginIceCreamShift(shift.Fever);
                break;
            case UiIntent.IceCreamEnd:
                StopIceCreamShift();
                break;
            case UiIntent.SeasonsValley valley:
                SetValleySeason(valley.Season);
                break;
            case UiIntent.DuoLesson lesson:
                BeginDuoLesson(lesson.Lesson);
                break;
            case UiIntent.FootballStart:
                BeginFootballMatch();
                break;
            case UiIntent.MazeGarden garden:
                BeginMazeGarden(garden.Garden);
                break;
            case UiIntent.RescueLesson lesson:
                BeginRescueLesson(lesson.Lesson);
                break;
            case UiIntent.RescueKey key:
                RescueKey(key.Digit);
                break;
            case UiIntent.RescueDial:
                RescueDial();
                break;
            case UiIntent.RescueClear:
                RescueClear();
                break;
            case UiIntent.RescueBeacon:
                ToggleRescueBeacon();
                break;
            case UiIntent.RallyStart start:
                BeginRallyStage(start.Stage);
                break;
            case UiIntent.StartFireflyHunt:
                BeginFireflyHunt();
                break;
            case UiIntent.ChangeWeather:
                BeginWeatherQuiz();
                break;
            case UiIntent.BuyDecoration buy:
                BuyDecoration(buy.Id);
                break;
            case UiIntent.TakeLamp take:
                TakeLamp(take.Id);
                break;
            case UiIntent.Lookout:
                BeginLookout();
                break;
            case UiIntent.ToggleTrailer:
                ToggleTrailer();
                break;
            case UiIntent.TrailerPaint paint:
                SelectTrailerPaint(paint.Id);
                break;
            default:
                GD.PushError($"Nothing handles {intent}.");
                break;
        }
    }
}
