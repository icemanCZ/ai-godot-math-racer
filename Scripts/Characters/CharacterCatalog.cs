using System.Collections.Generic;
using MathRacer.Valley;

namespace MathRacer.Characters;

/// <summary>How a character looks and greets the player. Kind: 0 rabbit, 1 fox, 2 bear.</summary>
internal readonly record struct CharacterSpec(string Name, string Greeting, int Kind, string? Fur = null);

/// <summary>
/// Names, greetings and fur colours of the recurring characters. The list order is part of the save
/// format: roadside friends and house residents receive their actor IDs in this order.
/// </summary>
internal static class CharacterCatalog
{
    // Static fields initialize in file order, so the name and colour tables stay above the lists built from them.
    private const string ResidentGreeting = "Pomůžeš mi zkrášlit domeček?";
    private const string PlotGreeting = "Chtěl bych tady bydlet! Přivezeš mi materiál na domeček?";
    private const string TraderGreeting =
        "Vyřeš příklad a rozvez mou objednávku.\nZa doručení dostaneš penízky na vylepšení auta!";

    private static readonly string[] SpeciesNames = { "Králíček", "Liška", "Medvěd" };

    private static readonly string[][] GivenNames =
    {
        new[] { "Toník", "Pepík", "Kubík", "Vašík", "Honzík", "Vítek", "Jeník", "Štěpánek", "Filípek" },
        new[] { "Anička", "Bětka", "Klárka", "Terezka", "Barunka", "Maruška", "Zuzanka", "Kačenka", "Rozárka" },
        new[] { "Míša", "Bručoun", "Medoušek", "Bohouš", "Břéťa", "Dobromil", "Vojta", "Olda", "Radouš" },
    };

    private static readonly string[][] FurColors =
    {
        new[] { "f3e8d5", "c5b4e3", "a9d8e8" },
        new[] { "e9a16a", "e8bf73", "df92ac" },
        new[] { "b98d71", "c5a9db", "97c9b0" },
    };

    public static IReadOnlyList<CharacterSpec> RoadsideFriends { get; } = CreateRoadsideFriends();

    public static IReadOnlyList<CharacterSpec> HouseResidents { get; } =
        new CharacterSpec[]
        {
            new("Králíček stavitel Vojtík", ResidentGreeting, 0, "a9d8e8"),
            new("Liška zahradnice Róza", ResidentGreeting, 1, "df92ac"),
            new("Medvídek kutil Hugo", ResidentGreeting, 2, "97c9b0"),
            new("Králíček malíř Fialka", ResidentGreeting, 0, "c5b4e3"),
        };

    /// <summary>
    /// The newcomers who wait on the village's building plots and move into the house that is built for them.
    /// The list order gives their actor IDs (<see cref="World.FirstPlotResidentId"/> onwards).
    /// </summary>
    public static IReadOnlyList<CharacterSpec> PlotResidents { get; } =
        new CharacterSpec[]
        {
            new("Králíček Ondra", PlotGreeting, 0, "f3e8d5"),
            new("Liška Alenka", PlotGreeting, 1, "e8bf73"),
            new("Medvěd Bořek", PlotGreeting, 2, "b98d71"),
            new("Králíček Standa", PlotGreeting, 0, "d9c7f0"),
            new("Liška Dana", PlotGreeting, 1, "f0b58a"),
            new("Medvídek Jarda", PlotGreeting, 2, "a8c9a0"),
        };

    /// <summary>The keeper of the playground at the edge of the village (<see cref="World.PlaygroundId"/>).</summary>
    public static CharacterSpec PlaygroundKeeper { get; } =
        new("Medvědice Madla", "Děti chtějí hřiště! Přivezeš nám štěrk, prkna a cihly?", 2, "c98f6a");

    /// <summary>The mayor on the village square, who sells decorations for the town (<see cref="World.MayorId"/>).</summary>
    public static CharacterSpec Mayor { get; } =
        new(
            "Liška starostka Božena",
            "Dobrý den! Za pár penízků ti ráda prodám nové ozdoby do našeho města.",
            1,
            "d9825b"
        );

    /// <summary>The glass lamp maker on the village square, who hands out candles and lamps (<see cref="World.GlassmakerId"/>).</summary>
    public static CharacterSpec Glassmaker { get; } =
        new(
            "Medvěd světlař Ignác",
            "Dobrý den! Foukám sklo do svíček a lamp. Vyber si, postav je, kam chceš, a večer se samy rozsvítí.",
            2,
            "a8856b"
        );

    /// <summary>The stationmaster of the little railway round the playground (<see cref="World.StationId"/>).</summary>
    public static CharacterSpec Stationmaster { get; } =
        new(
            "Králíček výpravčí Špendlík",
            "Pííp! Děti by se chtěly svézt vláčkem! Postavíme kolem hřiště nádraží? Přivez mi štěrk, prkna a cihly.",
            0,
            "e8d9c4"
        );

    /// <summary>The keeper of the zoo at the edge of the village (<see cref="World.ZooKeeperId"/>).</summary>
    public static CharacterSpec ZooKeeper { get; } =
        new(
            "Medvěd ošetřovatel Bruno",
            "Brumm! Ve městě ještě nemáme zoo a děti by chtěly vidět zvířátka! Postavíme jim výběhy? Přivez mi štěrk, prkna a cihly.",
            2,
            "b98b5f"
        );

    /// <summary>The hunter at his pen at the edge of the village (<see cref="World.HunterId"/>).</summary>
    public static CharacterSpec Hunter { get; } =
        new(
            "Jezevec lovec Hubert",
            "Dobrý den, lovče! Mám velkou ohradu, ale je skoro prázdná. Zvířátka běhají daleko v přírodě. Dám ti síť: zastav kousek od zvířátka a mezerníkem ji hoď. Chycené zvířátko nalož a přivez mi ho!",
            2,
            "8f8a84"
        );

    /// <summary>
    /// The keepers of the four borders, in the order of <c>Border</c> (<see cref="ActorIds.FirstBorderKeeper"/>): the
    /// lighthouse keeper by the sea, the shepherd under the mountains, the ferrywoman at the border river and the forester.
    /// </summary>
    public static CharacterSpec[] BorderKeepers { get; } =
        {
            new(
                "Medvěd majákář Kryštof",
                "Ahoj, námořníku! Tady končí silnice a začíná moře. Odsud vidím každou loď, co pluje kolem.",
                2,
                "8b6d55"
            ),
            new(
                "Zajíc pastýř Bohouš",
                "Dobrý den pod horami! Pasu tu ovečky. Nahoru do hor se autem nedá, ale výhled je odsud krásný.",
                0,
                "efe4d2"
            ),
            new(
                "Liška převoznice Vendula",
                "Ahoj! Za řekou už je cizí kraj. Převážím přes ni lidi na pramici, auto by se do ní nevešlo.",
                1,
                "d9733f"
            ),
            new(
                "Medvědice hajná Božena",
                "Pšt, ať nevyplašíme srnky! Hlídám tenhle velký les a v zimě nosím zvířátkům seno do krmelce.",
                2,
                "7a5a3c"
            ),
        };

    /// <summary>The postman on the village square, who sends letters out to the keepers of the borders (<see cref="ActorIds.Postman"/>).</summary>
    public static CharacterSpec Postman { get; } =
        new(
            "Zajíc pošťák Pepa",
            "Dobrý den! Mám plnou brašnu dopisů pro strážce na kraji údolí: u moře, pod horami, u hraniční řeky a v lese. Odvezeš jim je?",
            0,
            "c9b49a"
        );

    /// <summary>The dragon on his ledge under the mountains, who has caught a cold and whose egg is getting cold (<see cref="ActorIds.Dragon"/>).</summary>
    public static CharacterSpec Dragon { get; } =
        new(
            "Drak Kvído",
            "Ahoj! Já jsem drak Kvído. Hap… hap… hapčí! Nastydl jsem a místo ohně kýchám jen kroužky kouře. A moje vejce v hnízdě stydne. Pomůžeš mi udělat teplé hnízdo?",
            2,
            "5fae5a"
        );

    /// <summary>The balloonist of the balloon station far beyond the village (<see cref="ActorIds.Balloonist"/>).</summary>
    public static CharacterSpec Balloonist { get; } =
        new(
            "Liška balonářka Amálka",
            "Ahoj! Já jsem Amálka a tohle je můj horkovzdušný balón. Vidíš ho z celého údolí, viď? Poletíme spolu nad údolím a pochytáme hvězdičky!",
            1,
            "e6a35a"
        );

    /// <summary>
    /// The animal at the end of a trail of the forest keeper (<see cref="ActorIds.TrackingAnimal"/>); its name is the
    /// animal's own once a trail is followed.
    /// </summary>
    public static CharacterSpec TrackingAnimal { get; } =
        new("Schované zvířátko", "Pšt, někdo se tu schovává!", 2, "a5815a");

    /// <summary>
    /// The owl at her stand where the road leaves the old valley (<see cref="ActorIds.Cartographer"/>), who keeps the map
    /// of the valley (<c>docs/EXPLORER_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Cartographer { get; } =
        new(
            "Sova kartografka Mapka",
            "Hú hú! Já jsem Mapka a kreslím mapu celého údolí. Za starým údolím je osm divů krajiny. Najdeš je?",
            2,
            "9a7652"
        );

    /// <summary>
    /// The heron at the landing of the ferry beside the homestead of the river border (<see cref="ActorIds.Birdwatcher"/>),
    /// who wants to go to the bird island (<c>docs/FERRY_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Birdwatcher { get; } =
        new(
            "Volavka pozorovatelka Klárka",
            "Ahoj! Já jsem Klárka a pozoruju ptáky. Na ostrůvku v deltě jich je spousta, jen se tam nedá dojet. Postavíme pramici?",
            2,
            "9aa6b2"
        );

    /// <summary>
    /// The lioness princess at the gate of the castle on the hill (<see cref="ActorIds.Castellan"/>), who wants her castle
    /// built and a feast held in it (<c>docs/CASTLE_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Castellan { get; } =
        new(
            "Lvice kněžna Libuše",
            "Vítej! Já jsem kněžna Libuše. Tady na kopci bude stát hrad, nejkrásnější v celém údolí. Pomůžeš mi ho postavit?",
            2,
            "e0a95a"
        );

    /// <summary>
    /// The badger engine driver at the hub of the great line (<see cref="ActorIds.Engineer"/>), who wants a railway across
    /// the whole valley (<c>docs/MAINLINE_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Engineer { get; } =
        new(
            "Jezevec strojvůdce Kuba",
            "Píííp! Já jsem strojvůdce Kuba. Chci postavit velkou trať přes celé údolí, k horám, k moři i k řece. Pomůžeš mi s ní?",
            2,
            "8f969b"
        );

    /// <summary>
    /// The walrus captain at the shipyard on the coast (<see cref="ActorIds.Captain"/>), who wants a big ship and sails it
    /// to the turtle island (<c>docs/SHIP_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Captain { get; } =
        new(
            "Mrož kapitán Vojta",
            "Ahoj, námořníku! Já jsem kapitán Vojta. Tady na pláži postavíme velkou loď Albatros a poplujeme na Želví ostrov. Pomůžeš mi?",
            2,
            "8c6a55"
        );

    /// <summary>
    /// The stork warden at the gate of the traffic park (<see cref="ActorIds.TrafficWarden"/>), who teaches the rules of
    /// the road and gives out a driving licence (<c>docs/TRAFFIC_PARK_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec TrafficWarden { get; } =
        new(
            "Čáp strážník Kamil",
            "Ahoj! Já jsem strážník Kamil. Tady na dopravním hřišti se naučíš jezdit podle pravidel. Až zvládneš všechno, dostaneš řidičský průkaz!",
            2,
            "f4f2ec"
        );

    /// <summary>
    /// The raccoon dustman at the gate of the collection yard (<see cref="ActorIds.Recycler"/>), who teaches which
    /// container each waste goes in and gives out an eco card (<c>docs/RECYCLING_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Recycler { get; } =
        new(
            "Mýval popelář Metoděj",
            "Ahoj! Já jsem popelář Metoděj. U cest se válí nepořádek. Pomůžeš mi ho uklidit a roztřídit do barevných kontejnerů?",
            1,
            "8f9196"
        );

    /// <summary>
    /// The cat clockmaker beside the way in of the clock plaza (<see cref="ActorIds.Clockmaker"/>), who teaches the hours
    /// of the clock and gives out a clockmaker's card (<c>docs/CLOCK_TOWER_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Clockmaker { get; } =
        new(
            "Kocour hodinář Tobiáš",
            "Ahoj! Já jsem hodinář Tobiáš. Hodiny na mé věži stojí a kukačka se bojí vykouknout. Naučíš se se mnou hodiny, aby zase šly?",
            1,
            "e0a05a"
        );

    /// <summary>
    /// The St. Bernard rescuer beside the gate of the rescue station (<see cref="ActorIds.Rescuer"/>), who teaches the
    /// numbers to call for help and gives out a rescue card (<c>docs/RESCUE_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Rescuer { get; } =
        new(
            "Bernardýn záchranář Barry",
            "Ahoj! Já jsem záchranář Barry. Když se někomu něco stane, my pomůžeme. Naučíš se se mnou zavolat pomoc a vyjet s hasiči, sanitkou i policií?",
            2,
            "b8743a"
        );

    /// <summary>
    /// The giraffe crane driver behind the board of the shape yard (<see cref="ActorIds.Crane"/>), who teaches the solids,
    /// the places and the patterns and gives out a little builder's card (<c>docs/SHAPES_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Crane { get; } =
        new(
            "Žirafa jeřábnice Žofie",
            "Ahoj! Já jsem Žofie a jsem tady jeřáb. Mám dlouhý krk, a tak zvednu každou kostku. Budeš se mnou stavět? Naučím tě koule, krychle, válce a kužele!",
            0,
            "f2c14e"
        );

    /// <summary>
    /// The two ant carriers before the anthill of the meadow for two (<see cref="ActorIds.Ants"/>), who play only with two
    /// cars and give out a card for two (<c>docs/DUO_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Ants { get; } =
        new(
            "Mravenci nosiči Tik a Tak",
            "Ahoj! Já jsem Tik a tohle je Tak. My mravenci všechno nosíme ve dvou. Pomůžete nám? Jedno autíčko je Tik a druhé Tak!",
            0,
            "3a2a22"
        );

    /// <summary>
    /// The rooster referee by the football pitch for two (<see cref="ActorIds.Referee"/>), who whistles a match only for two
    /// cars, where a goal counts once its scorer answers a question (<c>docs/FOOTBALL_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Referee { get; } =
        new(
            "Kohout rozhodčí Kryštof",
            "Kykyryký! Já jsem rozhodčí Kryštof. Zahrajete si fotbal? Každé autíčko má svoji branku. Ale pozor: gól platí, jen když ten, kdo ho dal, vyřeší úkol!",
            2,
            "f4f2ec"
        );

    /// <summary>
    /// The goat gardener before the garden maze for two (<see cref="ActorIds.MazeGardener"/>), whose gates open only when
    /// one car finds the plate that opens the other's way (<c>docs/MAZE_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec MazeGardener { get; } =
        new(
            "Kozel zahradník Bertík",
            "Mééé! Já jsem zahradník Bertík. Plot v bludišti stříhám tak, že ho okusuju. Projedete ho? Každé autíčko má svoji cestu a branky si otevíráte navzájem!",
            2,
            "ebe5d8"
        );

    /// <summary>
    /// The hamster stallholder of the garden and market (<see cref="ActorIds.Grocer"/>), who teaches what a plant needs
    /// and the Czech coins and gives out a market book (<c>docs/MARKET_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Grocer { get; } =
        new(
            "Křečice trhovkyně Madla",
            "Ahoj! Já jsem trhovkyně Madla. Mám zahrádku a stánek na trhu. Do tváří schovám, co sklidím! Budeš se mnou pěstovat, nakupovat a platit korunami?",
            2,
            "e3a75c"
        );

    /// <summary>
    /// The centipede dancer of the dance meadow (<see cref="ActorIds.Dancer"/>), who teaches left and right and gives out
    /// a dance card (<c>docs/DANCE_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Dancer { get; } =
        new(
            "Stonožka tanečnice Rozárka",
            "Ahoj! Já jsem tanečnice Rozárka. Mám dvacet nožiček a chystám velký bál. Srdíčko mám vlevo a tužku nosím v pravé ruce. Naučíš se se mnou, kde je vlevo a kde vpravo?",
            2,
            "7cc24a"
        );

    /// <summary>
    /// The dormouse of the wheel of the year (<see cref="ActorIds.Dormouse"/>), who teaches the seasons, the weather and
    /// the days of the week and gives out a calendar (<c>docs/SEASONS_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Dormouse { get; } =
        new(
            "Plšice Matylda",
            "Ahoj! Já jsem plšice Matylda. Celou zimu prospím v dutém stromě, a proto musím vědět, kdy přijde jaro. Pojedeš se mnou kolem roku?",
            2,
            "a39b92"
        );

    /// <summary>
    /// The blackbird bandmaster of the music glade (<see cref="ActorIds.Bandmaster"/>), who teaches high and low tones,
    /// loud and quiet, tempo, rhythm, the instruments and tunes and gives out a card of music (<c>docs/MUSIC_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec Bandmaster { get; } =
        new(
            "Kos kapelník Bedřich",
            "Ahoj! Já jsem kos Bedřich, kapelník lesní kapely. Muzikanti mi poztráceli nástroje a kosíčata neumí usnout. Pomůžeš mi? Zahrajeme si autem!",
            2,
            "2a2a2e"
        );

    /// <summary>
    /// The penguin of the ice-cream parlour (<see cref="ActorIds.IceCreamMan"/>), who sends the cart out on its shifts
    /// round the whole land and gives out the ice-cream card (<c>docs/ICECREAM_PLAN.md</c>).
    /// </summary>
    public static CharacterSpec IceCreamMan { get; } =
        new(
            "Tučňák zmrzlinář Kornel",
            "Ahoj! Já jsem tučňák Kornel a dělám tu nejstudenější zmrzlinu v kraji. Celý kraj na ni čeká. Rozvezeš ji se mnou?",
            2,
            "2f3540"
        );

    /// <summary>The pirate captain on the village square, who hides treasures for the player to dig up (<see cref="World.TreasurerId"/>).</summary>
    public static CharacterSpec Treasurer { get; } =
        new(
            "Liška kapitánka Zlatuška",
            "Ahoj, pirátko! Zakopala jsem poklad a zapomněla kam! Vezmi si můj zlatý detektor a jeď hledat. Čím blíž, tím rychleji pípá!",
            1,
            "e0884a"
        );

    /// <summary>Baker, shopkeeper and confectioner, matching <see cref="Village.TradeCargo"/>.</summary>
    public static IReadOnlyList<CharacterSpec> Traders { get; } =
        new CharacterSpec[]
        {
            new("Pekař František", TraderGreeting, 0, "f4c57c"),
            new("Obchodník Kamil", TraderGreeting, 1, "83cbb7"),
            new("Cukrář Oliver", TraderGreeting, 2, "eab0ca"),
        };

    private static CharacterSpec[] CreateRoadsideFriends()
    {
        var friends = new List<CharacterSpec>
        {
            new("Králíček Matěj", "Ahoj! Vítej v našem údolí.\nProjeď se a najdi moje kamarády!", 0),
            new("Liška Eliška", "Jé, ty máš krásné autíčko!\nU řeky je dnes moc hezky.", 1),
            new("Medvěd Brumla", "Ahoj, kamaráde! Tady to voní květinami.\nMám pro tebe malý početní úkol!", 2),
        };
        // The remaining friends cycle through the species with their own names and colours.
        for (int i = 0; friends.Count < World.QuestAnimalCount; i++)
        {
            int kind = i % 3;
            friends.Add(
                new(
                    $"{SpeciesNames[kind]} {GivenNames[kind][i / 3]}",
                    "Ahoj! Vyřeš příklad a vyděláš si penízky.",
                    kind,
                    FurColors[kind][(i / 3 + 1) % 3]
                )
            );
        }
        return friends.ToArray();
    }
}
