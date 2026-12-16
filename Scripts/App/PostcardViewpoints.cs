using System.Collections.Generic;
using System.Linq;
using Godot;
using MathRacer.Characters;
using MathRacer.Foundation;
using MathRacer.Graphics;
using MathRacer.Ui;
using MathRacer.Valley;

namespace MathRacer.App;

/// <summary>
/// Where the album of postcards stands and where each postcard is taken: a stop on a road that looks at the card's
/// subject from about the card's own distance, away from the characters, the garage, the album and the gates of the
/// driving courses. The lighthouse is seen from a road beyond the old valley. Placing them changes nothing of the valley
/// itself, but moving a stop moves where saved games take their pictures, so the numbers stay as they are.
/// </summary>
internal static class PostcardViewpoints
{
    /// <summary>The album's stop on the square, its marker and its sign.</summary>
    internal static Vector3 PlaceAlbum(World world)
    {
        var square = world.Village.Square;
        Marker(square, new Vector3(0, 3.3f, 4.4f));
        Art.Sign(square, new Vector3(0, 2.35f, 4.4f), Texts.AlbumPohlednic, 38);
        return square.ToGlobal(new Vector3(0, 0, 4.4f));
    }

    /// <summary>The stop, the subject and the sign of every postcard, in the order of <see cref="PostcardCatalog"/>.</summary>
    internal static (Vector3 Stop, Vector3 Subject, Label3D Sign)[] Place(
        World world,
        Vector3 albumStop,
        IEnumerable<Vector3> gates
    )
    {
        var bridge = new Vector3(River.CenterX(River.BridgeZ), River.BridgeHeight, River.BridgeZ);
        var subjects = new[]
        {
            bridge,
            world.Village.Square.GlobalPosition,
            world.Village.FarmBuilding.GlobalPosition,
            world.Village.GarageBuilding.GlobalPosition,
            world.Village.GardenBuilding.GlobalPosition,
            world.Plants.MeadowPreview,
            world.Lighthouse?.Focus ?? world.LighthousePlace?.Foot ?? bridge,
        };
        // The characters who came later are left out, so that the stops of the cards stay where they were.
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
                        or MarketRole
                        or DanceRole
                        or SeasonsRole
                        or MusicRole
                        or IceCreamRole
                        or DuoRole
                        or FootballRole
                        or MazeRole
                    )
            )
            .ToArray();
        var gatePoints = gates.ToArray();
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
                && gatePoints.All(gate => gate.DistanceTo(point) > 10)
            )
            .ToArray();
        // The lighthouse is seen from a road beyond the old valley, away from every character there (its keeper too).
        var everyone = world.InteractionActors.ToArray();
        var outland = world
            .OutlandRoutes.Samples.Select(point =>
            {
                point.Y = world.OutlandRoutes.SurfaceHeight(point, world.Ground.Height(point.X, point.Z));
                return point;
            })
            .Where(point =>
                everyone.All(actor => actor.Position.DistanceTo(point) > Settings.InteractionRange + 5)
                && WorldLayout.Plan.Outland.BridgeAt(point.X, point.Z, 1) == null
            )
            .ToArray();
        var cards = PostcardCatalog.Cards;
        var viewpoints = new (Vector3 Stop, Vector3 Subject, Label3D Sign)[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            var subject = subjects[i];
            float preferredDistance =
                i == 1 ? 44
                : i == 5 ? 16
                : i == PostcardCatalog.Lighthouse ? 40
                : 27;
            var stop = (i == PostcardCatalog.Lighthouse && outland.Length > 0 ? outland : candidates)
                .Where(point => viewpoints.Take(i).All(view => view.Stop.DistanceTo(point) > 15))
                .MinBy(point =>
                    Mathf.Abs(point.DistanceTo(subject) - preferredDistance)
                    + (i == 1 ? 2 * Mathf.Max(0, subject.Y + 4 - point.Y) : 0)
                );
            var sign = Marker(world, stop + Vector3.Up * 4);
            Art.Sign(sign, Vector3.Down * .85f, cards[i].Name, 34);
            viewpoints[i] = (stop, subject, sign);
        }
        return viewpoints;
    }

    private static TaskMarker Marker(Node3D parent, Vector3 position)
    {
        var marker = Art.TaskMarker(parent, position, "");
        Art.RoleTaskIcon(marker, "envelope");
        return marker;
    }
}
