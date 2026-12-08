using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MathRacer.Buildings;

/// <summary>The three services of the rescue station, in the order of their garages (saved nowhere, never renumbered).</summary>
internal enum RescueService
{
    /// <summary>The firefighters, the red garage and 150.</summary>
    Fire,

    /// <summary>The ambulance, the yellow and green garage and 155.</summary>
    Ambulance,

    /// <summary>The police, the blue and white garage and 158.</summary>
    Police,
}

/// <summary>The seven lessons of the rescue station, in the order of the stamps of the rescue card (saved by number).</summary>
internal enum RescueLessonKind
{
    /// <summary>The three garages: who helps, with which car, and the number of each.</summary>
    Garages,

    /// <summary>The phone: dial the number of what happened and drive to the garage that lights up.</summary>
    Phone,

    /// <summary>A haystack burns: water from the hydrant, and the fire is put out.</summary>
    Fire,

    /// <summary>Someone is hurt: the ambulance brings the little animal gently to the infirmary.</summary>
    Ambulance,

    /// <summary>A young one is lost: found by its crying and brought home to its mother.</summary>
    Police,

    /// <summary>Where are you: the caller says only what wonder of the valley is near.</summary>
    Where,

    /// <summary>The big alarm: three calls in a row without help.</summary>
    BigAlarm,
}

/// <summary>The little animals who call for help, and the young who get lost.</summary>
internal enum RescueAnimal
{
    Hedgehog,
    Bunny,
    Fox,
    Duck,
}

/// <summary>
/// One call of a lesson: the service that helps, where it happened (a place by the roads or, when
/// <paramref name="AtLandmark"/>, a wonder of the valley), who called, how big a fire is (tanks of water), where a lost
/// young one lives (a wonder) and whether only 112 is taken, as the call of the phone lesson that teaches it.
/// </summary>
internal readonly record struct RescueCall(
    RescueService Service,
    int Place,
    bool AtLandmark,
    RescueAnimal Animal,
    int Strength = 1,
    int Home = -1,
    bool Only112 = false
);

/// <summary>
/// The plan of the rescue station of the St. Bernard rescuer (<c>docs/RESCUE_PLAN.md</c>) in its own frame, X across and
/// Y along from the road (<see cref="Valley.RescueSite"/>): a fenced yard with a gate towards the road, the building at
/// the far side with the three garages (the fire brigade on +X, the ambulance in the middle and the police on -X, so
/// that seen from the gate they read 150, 155, 158 from left to right, as the frame is mirrored seen from above), the
/// tower of 112 on its roof, the infirmary on the -X side of the yard and the hydrant on the +X side; the lessons, their
/// calls, the places by the roads, the coins and how a gentle drive is told from a rough one.
/// </summary>
internal static class RescuePlans
{
    // ---- The services ----

    public static readonly string[] Numbers = { "150", "155", "158" };

    /// <summary>The number that helps whatever happened.</summary>
    public const string Everyone = "112";

    public static string NumberOf(RescueService service) => Numbers[(int)service];

    /// <summary>The colours of the services: the doors, the stripes of the car and the pictures.</summary>
    public static readonly string[] Colors = { "d8352a", "e8d33a", "2f62c9" };

    /// <summary>The second colour of each service: the fire brigade's white, the ambulance's green, the police's white.</summary>
    public static readonly string[] Trims = { "f4f2ec", "3fa34d", "f4f2ec" };

    /// <summary>Whether a number dialled reaches <paramref name="service"/>; 112 reaches everyone unless asked otherwise.</summary>
    public static bool Reaches(string dialled, RescueService service, bool only112) =>
        only112 ? dialled == Everyone : dialled == NumberOf(service) || dialled == Everyone;

    /// <summary>The service a number reaches, or null for a number that is none of them.</summary>
    public static RescueService? ServiceOf(string dialled)
    {
        int at = Array.IndexOf(Numbers, dialled);
        return at < 0 ? null : (RescueService)at;
    }

    /// <summary>Numbers longer than this are not dialled on: the display is full.</summary>
    public const int MaxDigits = 3;

    // ---- The yard ----

    /// <summary>Half the width of the yard inside its fence, and its near (gate) and far sides.</summary>
    public const float FenceAcross = 22,
        FenceNear = 8,
        FenceFar = 50;

    /// <summary>Half the width of the gate.</summary>
    public const float GateHalf = 8;

    /// <summary>The front of the building, where the garage doors are, and its back.</summary>
    public const float BuildingFront = 40,
        BuildingBack = FenceFar;

    /// <summary>Where the middle of each garage is across, by service.</summary>
    public static readonly float[] GarageAcross = { 11, 0, -11 };

    /// <summary>The width and the height of a garage door.</summary>
    public const float DoorWidth = 7,
        DoorHeight = 4.6f;

    /// <summary>Half the size of a pad, across and along; a car is 1.85 × 3.1 m.</summary>
    public static readonly Vector2 PadHalf = new(3, 3.4f);

    /// <summary>The pad in front of a garage door.</summary>
    public static Vector2 GaragePad(RescueService service) => new(GarageAcross[(int)service], BuildingFront - 4.5f);

    /// <summary>The infirmary with the red cross, on the -X side of the yard, its door towards +X.</summary>
    public static readonly Rect2 Infirmary = new(-FenceAcross, 17, 6.5f, 11);

    /// <summary>The pad in front of the infirmary's door.</summary>
    public static readonly Vector2 InfirmaryPad = new(-FenceAcross + 6.5f + 4, 22.5f);

    /// <summary>The red hydrant on the +X side of the yard, and the pad beside it.</summary>
    public static readonly Vector2 Hydrant = new(16.5f, 21),
        HydrantPad = new(12, 21);

    /// <summary>Where a lesson puts the car: inside the gate, facing the garages.</summary>
    public static readonly Vector2 Start = new(0, 15);

    public static readonly Vector2 StartDirection = new(0, 1);

    /// <summary>Where the St. Bernard stands, outside the fence beside the gate, by the road.</summary>
    public static readonly Vector2 RescuerSpot = new(-12.5f, 4.8f);

    /// <summary>The big phone on its post beside him.</summary>
    public static readonly Vector2 PhoneSpot = new(-16.5f, 5.4f);

    /// <summary>Where the dalmatian puppy waits, by the St. Bernard.</summary>
    public static readonly Vector2 PuppySpot = new(-9.8f, 5.6f);

    /// <summary>The tower of 112 on the roof, over the ambulance's garage.</summary>
    public static readonly Vector2 Tower = new(0, (BuildingFront + BuildingBack) / 2);

    /// <summary>The ground the yard, its gate, the St. Bernard and his phone take, in the frame.</summary>
    public const float ZoneAlongMin = 3,
        ZoneAlongMax = FenceFar + 3,
        ZoneAcross = FenceAcross + 2.5f;

    /// <summary>Whether a point of the frame is inside the fence.</summary>
    public static bool InYard(Vector2 p, float margin = 0) =>
        Mathf.Abs(p.X) <= FenceAcross + margin && p.Y >= FenceNear - margin && p.Y <= FenceFar + margin;

    /// <summary>Whether a point of the frame is on the pad round <paramref name="pad"/>.</summary>
    public static bool OnPad(Vector2 pad, Vector2 p)
    {
        var d = p - pad;
        return Mathf.Abs(d.X) <= PadHalf.X && Mathf.Abs(d.Y) <= PadHalf.Y;
    }

    // ---- Driving ----

    /// <summary>Below this the car stands (m/s); it must stand for <see cref="StopHold"/> seconds.</summary>
    public const float StopSpeed = .6f,
        StopHold = .5f;

    /// <summary>A car this far beyond the yard for a second has left it, in the lessons that stay in the yard.</summary>
    public const float LeaveMargin = 6;

    /// <summary>A car that moved faster than this between two steps was put there by the game, not driven (m/s).</summary>
    public const float Jump = 40;

    /// <summary>The car reaches a fire, a little animal, a young one or its mother this near (m).</summary>
    public const float Reach = 9;

    /// <summary>The car fills its tank this near a hydrant by a road (m).</summary>
    public const float HydrantReach = 6;

    /// <summary>The hose puts out this much of a fire a second, and the tank empties as fast.</summary>
    public const float SprayRate = .34f;

    /// <summary>The tank fills this fast at a hydrant, a full tank a second.</summary>
    public const float FillRate = .5f;

    /// <summary>
    /// A drive with a little animal on the stretcher is rough when the car brakes harder than this (m/s²; the brake
    /// stops it at 25, letting go of the pedal at 4) or turns so fast that it is pushed sideways harder than this.
    /// </summary>
    public const float RoughBraking = 11,
        RoughTurning = 8.5f;

    /// <summary>After a cry of pain, the next comes no sooner than this (s).</summary>
    public const float OuchRest = 2;

    /// <summary>The arrows show only after this long without them (s): in the lessons of finding places and the big alarm.</summary>
    public const float ArrowsAfter = 60,
        ArrowsAfterCrying = 120;

    /// <summary>How loud the crying of a lost young one is at a distance: 1 beside it, about a tenth 150 m away.</summary>
    public static float CryLoudness(float distance) => 1 / (1 + Mathf.Max(0, distance - 4) / 16);

    // ---- The lessons ----

    /// <summary>The number of lessons and of stamps of the card.</summary>
    public const int Lessons = 7;

    /// <summary>The big alarm gives its stamp with at most this many mistakes.</summary>
    public const int BigAlarmMistakes = 2;

    /// <summary>The phone lights the keys of the number for the first calls of the phone lesson only.</summary>
    public static bool LitKeys(RescueLessonKind kind, int call) => kind == RescueLessonKind.Phone && call < 2;

    /// <summary>The door of the garage wanted glows gold in every lesson but the big alarm.</summary>
    public static bool GoldDoor(RescueLessonKind kind) => kind != RescueLessonKind.BigAlarm;

    /// <summary>How many calls a lesson has (the garages: the garages shown).</summary>
    public static int Goal(RescueLessonKind kind) =>
        kind switch
        {
            RescueLessonKind.Garages => 3,
            RescueLessonKind.Phone => 5,
            RescueLessonKind.Police or RescueLessonKind.BigAlarm => 3,
            _ => 2,
        };

    /// <summary>Whether a lesson takes the trailer and drives out into the valley.</summary>
    public static bool GoesOut(RescueLessonKind kind) => kind >= RescueLessonKind.Fire;

    /// <summary>The places by the roads where something happens in the lessons.</summary>
    public const int Spots = 8;

    /// <summary>The wonders of the valley, which callers name and young ones live by.</summary>
    public const int Landmarks = 8;

    /// <summary>
    /// The calls of a lesson, drawn by <paramref name="seed"/>: the phone lesson asks for each service and ends with a
    /// call for 112; the fire, the ambulance and the police two, two and three calls to places by the roads (the second
    /// fire needs two tanks); the lesson of places two calls from wonders; the big alarm the three services in a drawn
    /// order, each at a place by the roads or a wonder. Places and wonders of one lesson are all different.
    /// </summary>
    public static RescueCall[] Calls(RescueLessonKind kind, int seed)
    {
        var random = new Random(seed);
        var spots = Enumerable.Range(0, Spots).OrderBy(_ => random.Next()).ToList();
        var wonders = Enumerable.Range(0, Landmarks).OrderBy(_ => random.Next()).ToList();
        int Spot()
        {
            int s = spots[0];
            spots.RemoveAt(0);
            return s;
        }
        int Wonder()
        {
            int w = wonders[0];
            wonders.RemoveAt(0);
            return w;
        }
        RescueAnimal Patient() => random.Next(2) == 0 ? RescueAnimal.Hedgehog : RescueAnimal.Duck;
        RescueAnimal Young() => (RescueAnimal)(1 + random.Next(3));
        RescueCall Of(RescueService service, bool landmark)
        {
            int place = landmark ? Wonder() : Spot();
            return service switch
            {
                RescueService.Fire => new(service, place, landmark, RescueAnimal.Bunny),
                RescueService.Ambulance => new(service, place, landmark, Patient()),
                _ => new(service, place, false, Young(), Home: Wonder()),
            };
        }
        var services = new[] { RescueService.Fire, RescueService.Ambulance, RescueService.Police }
            .OrderBy(_ => random.Next())
            .ToArray();
        switch (kind)
        {
            case RescueLessonKind.Phone:
            {
                var calls = services.Select(service => Of(service, false)).ToList();
                calls.Add(Of((RescueService)random.Next(3), false));
                calls.Add(Of((RescueService)random.Next(3), false) with { Only112 = true });
                return calls.ToArray();
            }
            case RescueLessonKind.Fire:
                return new[] { Of(RescueService.Fire, false), Of(RescueService.Fire, false) with { Strength = 2 } };
            case RescueLessonKind.Ambulance:
                return new[] { Of(RescueService.Ambulance, false), Of(RescueService.Ambulance, false) };
            case RescueLessonKind.Police:
                return Enumerable.Range(0, 3).Select(_ => Of(RescueService.Police, false)).ToArray();
            case RescueLessonKind.Where:
            {
                var two = new[] { Of(RescueService.Fire, true), Of(RescueService.Ambulance, true) };
                return random.Next(2) == 0 ? two : two.Reverse().ToArray();
            }
            case RescueLessonKind.BigAlarm:
                return services
                    .Select((service, i) => Of(service, service != RescueService.Police && i % 2 == 0))
                    .ToArray();
            default:
                return Array.Empty<RescueCall>();
        }
    }

    // ---- Coins ----

    /// <summary>A lesson's first stamp pays its coins, the big alarm's most; a number dialled at the first try and help given pay their own.</summary>
    public const int StampCoins = 10,
        BigAlarmCoins = 15,
        DialCoins = 3,
        HelpCoins = 5,
        ReplayCoins = 1;

    public static int CoinsOfStamp(RescueLessonKind kind) =>
        kind == RescueLessonKind.BigAlarm ? BigAlarmCoins : StampCoins;

    /// <summary>The coins of a little animal brought to the infirmary: five, one fewer for each cry of pain, at least two.</summary>
    public static int PatientCoins(int ouches) => Math.Max(2, HelpCoins - ouches);

    // ---- The places by the roads ----

    /// <summary>The places lie this far from the station at least and at most, this far apart and this far off the road.</summary>
    public const float SpotNearest = 100,
        SpotFarthest = 700,
        SpotSpacing = 80,
        SpotVerge = 6.5f;

    /// <summary>The hydrant of a place stands this far along the road from it, and this far off the road.</summary>
    public const float HydrantAlong = 12,
        HydrantVerge = 4.6f;

    /// <summary>How far from the road towards a wonder its caller waits, and a young one's mother.</summary>
    public const float LandmarkVerge = 6;
}
