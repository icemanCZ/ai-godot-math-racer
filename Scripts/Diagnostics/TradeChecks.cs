using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Godot;
using MathRacer.App;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Saves;
using MathRacer.Settlement;
using MathRacer.Valley;
using MathRacer.Vehicles;

namespace MathRacer.Diagnostics;

public partial class TradeChecks : Node
{
    private readonly Game game;
    private readonly World world;
    private readonly Vehicle car;

    public TradeChecks(Game game, World world, Vehicle car)
    {
        this.game = game;
        this.world = world;
        this.car = car;
    }

    private static void Check(bool ok, string message)
    {
        if (!ok)
            throw new InvalidOperationException(message);
        GD.Print("PASS: " + message);
    }

    public override async void _Ready()
    {
        try
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            string path = DiagnosticArtifacts.PathFor("trade-checks/progress.json");
            void RoundTrip()
            {
                var saved = game.CaptureProgress();
                Check(SaveStore.Write(saved, path), "trade progress written");
                var loaded = SaveStore.Read(path);
                Check(loaded != null, "trade save accepted");
                game.RestoreProgress(loaded!);
                Check(
                    JsonSerializer.Serialize(saved) == JsonSerializer.Serialize(game.CaptureProgress()),
                    "trade state restores exactly"
                );
            }
            int animals = game.RemainingAnimals,
                deliveries = game.RemainingDeliveries;
            Check(
                world.Village.Traders.Count == 3 && world.Village.Shops.Count == 3,
                "three distinct village trades generated"
            );
            foreach (var shop in world.Village.Shops)
                for (float x = -4.5f; x <= 4.5f; x += 1.5f)
                for (float z = -3.5f; z <= 6; z += 1.5f)
                    Check(!world.Routes.Contains(shop.ToGlobal(new(x, 0, z))), "shop and entrance stay off roads");
            for (int trip = 0; trip < 6; trip++)
            {
                var owner = world.Village.Traders[trip % 3];
                car.SetPose(owner.Position + Vector3.Right * 2, 0);
                game.OpenChallenge(owner);
                Check(
                    game.CurrentChallenge != null && game.State == GameState.Challenge,
                    "every trade trip requires a quiz"
                );
                game.SubmitAnswer(
                    game.CurrentChallenge!.Choices.First(choice => !game.CurrentChallenge.Accepts(choice))
                );
                Check(game.Delivery == null, "wrong answer cannot load cargo");
                game.TogglePause();
                RoundTrip();
                game.FinishInteraction();
                game.OpenChallenge(owner);
                Check(
                    game.CurrentChallenge != null && game.Delivery == null,
                    "abandoned question cannot unlock departure"
                );
                ChallengeChecks.Solve(game);
                Check(
                    game.Delivery is { Collection: false, CargoVisible: true }
                        && game.State == GameState.Exploring
                        && game.Delivery.Cargo == Village.TradeCargo[((TraderRole)owner.Role).Index],
                    "correct answer immediately loads the trade cargo"
                );
                var target = game.Delivery!.Recipient;
                int amount = game.Delivery.Amount,
                    owned = game.OwnedRewards.Count;
                RoundTrip();
                Check(
                    game.Delivery!.Recipient == target && game.Delivery.Amount == amount,
                    "restored delivery keeps its destination and amount"
                );
                foreach (var trader in world.Village.Traders)
                {
                    game.OpenChallenge(trader);
                    Check(
                        (
                            trader == owner
                                ? game.State == GameState.TradeStatus && game.CurrentChallenge == null
                                : game.State == GameState.Challenge && game.CurrentChallenge != null
                        )
                            && game.Delivery!.Sender == owner,
                        "another trader's quiz keeps the active trip until its order is accepted"
                    );
                    RoundTrip();
                    game.FinishInteraction();
                }
                car.SetPose(owner.Position, 0);
                int coins = game.Coins;
                game.BeginDeliveryQuestion();
                Check(game.State == GameState.Exploring && game.Coins == coins, "no reward before reaching customer");
                car.SetPose(target.Position + Vector3.Right * 2, 0);
                game.BeginDeliveryQuestion();
                Check(
                    game.State == GameState.Reward
                        && game.OwnedRewards.Count == owned
                        && game.Coins == coins + Game.TradeCoins,
                    "arrival pays the trade coins instead of car items"
                );
                game.TogglePause();
                RoundTrip();
                game.BeginDeliveryQuestion();
                Check(
                    game.State == GameState.Reward && game.Coins == coins + Game.TradeCoins,
                    "a reloaded reward panel keeps the coins without paying twice"
                );
                game.FinishInteraction();
                Check(
                    game.Delivery == null && game.State == GameState.Exploring && game.OwnedRewards.Count == owned,
                    "taking the coins unloads the cargo"
                );
                Check(
                    world.Village.TradeCounts[((TraderRole)owner.Role).Index] == trip / 3 + 1,
                    "completion counted once and trader offers repeat trips"
                );
                RoundTrip();
            }
            Check(
                game.RemainingAnimals == animals && game.RemainingDeliveries == deliveries,
                "trade jobs preserve roadside progression"
            );
            var legacy = LegacySaves.FromCurrent(game.CaptureProgress(), 3);
            legacy.Remove("TradeCounts");
            Check(
                LegacySaves.Read(legacy)?.Village.TradeCounts.SequenceEqual(new int[3]) == true,
                "older saves default to zero trade trips"
            );
            GD.Print("TRADE_CHECKS_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
