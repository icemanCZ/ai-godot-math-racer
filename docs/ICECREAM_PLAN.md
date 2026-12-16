# Návrh: pojízdná zmrzlinárna tučňáka Kornela

**Stav:** hotovo (2026-12-16; uživatel „Postav ji“: všechna doporučení)

Další obsah pro velkou mapu, po rallye (`RALLY_PLAN.md`), ovečkách (`SHEEP_PLAN.md`) a mapě sovy
(`EXPLORER_PLAN.md`). Tentokrát to **není lekce** a nic se neučí. Je to práce na celou mapu, ke které se dá kdykoli
vrátit: dítě rozváží zmrzlinu po celém kraji a **každé zastavení u zákazníka je jedna běžná otázka hry**. Kvízy tak
přicházejí samy, průběžně, asi jednou za půl minuty až minutu jízdy, a mezi nimi se jen jezdí.

## Nápad v jedné větě

Za starým údolím, u silnice k moři, má **tučňák zmrzlinář Kornel** zmrzlinárnu s pruhovanou markýzou. Dítě si k autu
zapřáhne **zmrzlinový vozík** s velkým kornoutem na střeše a vyrazí na **směnu**: po celém kraji se u silnic objevují
**zákazníci**, kteří mávají a nad hlavou mají bublinu se zmrzlinou. Dítě k nim dojede, zastaví, **odpoví na otázku**,
zákazník dostane kornout a zaplatí. Kdo naplní zmrzlinovou kartu, tomu začne jezdit za autem **tučňáček Kopeček**.

Proč právě takhle:

- **Projede se celá velká mapa.** Zákazníci se neobjevují u jednoho místa, ale po celém kraji, v osmi směrech kolem
  údolí, i u hranic: u moře, pod horami, v lese a u řeky. Čím dál od zmrzlinárny, tím větší spropitné, takže se vyplatí
  jet daleko.
- **Kvízy průběžně a bez panelu na každém rohu.** Mezi dvěma zákazníky je 250 až 600 m silnice, tedy 20 až 50 vteřin
  jízdy s vozíkem (12,75 m/s). Otázka se vybere jako všude jinde (`QuizSession.Next`), takže chodí všechny zapnuté
  druhy: počítání, písmena, slabiky, tleskání, vlevo a vpravo. Rodič nic nenastavuje.
- **Nic se nedá zkazit.** Zákazník počká, i když dítě odpoví špatně: dostane novou otázku. Zmrzlina neroztaje a nikdo
  neodejde naštvaný. Dítě, které chce víc, si může zkusit **zmrzlinovou horečku** na čas (níže).
- **Dá se hrát pořád dokola.** Zákazníci se pokaždé losují jinde, takže směna nikdy není stejná. Je to práce, kterou
  dítě může dělat, i když má všechno ostatní hotové.
- **Staví na tom, co ve hře funguje.** Vozík je `Trailer`, šipky k zákazníkovi jsou `RouteGuide`, otázka je
  `QuizSession`, zvonkohra je vygenerovaný tón jako na hudební pasece (`MusicSounds`) a odměna je mazlíček.

## Postavy

- **Tučňák zmrzlinář Kornel** (nová role `IceCreamRole`, nové ID v `ActorIds`): bílá zástěra, papírová lodička na hlavě
  a naběračka na zmrzlinu. Stojí za pultem zmrzlinárny. Žlutou značku má, dokud dítě nejelo první směnu, a pak vždy,
  když je na kartě nové razítko. Jméno je slovní hříčka na kornout.
- **Zákazníci**: zvířátka, která už ve hře jsou (stejné modely jako sousedé u silnic), a k tomu **známé postavy
  z velké mapy** jako vzácní hosté: pastýř Bohouš u salaše, převoznice Vendula u přívozu, sova Mapka u stánku,
  balonářka Amálka u balonu, strojvůdce Kuba na nádraží, pošťák Pepa. Hosté chtějí zmrzlinu jen občas a dají větší
  spropitné.
- **Drak Kvído** je **velký zákazník**: chce obří kornout s pěti kopečky (aby ho chladil, když mu bylo horko od ohně).
  Každý kopeček je jedna otázka, takže je to pět otázek za sebou a velká odměna. Přijde na řadu nejvýš jednou za den
  hry.
- **Tučňáček Kopeček** (nový `CollectorPetKind`): čeká u zmrzlinárny s malým kornoutem v ploutvičce a po plné kartě
  jezdí za autem.

## Zmrzlinárna

- Stojí u silnice pásu za starým údolím na straně moře, na rovném místě nejméně 30 m od křižovatek a mostů, daleko od
  ostatních staveb pásu. Má pult, pruhovanou markýzu, obří kornout na střeše (vidět zdaleka), lavičky a stojan, kde
  čeká vozík. V noci svítí řetěz žárovek pod markýzou.
- Místo se plánuje jako ostatní stavby pásu (`World.PlanIceCream`, po `PlanMusic`), s vlastním náhodným generátorem.
  Nic, co v údolí už bylo, se nepohne: drží to vlastní otisk `Tests/Worlds/seed-N.icecream.txt` (zmrzlinárna a
  všechna stání zákazníků). Žádný dosavadní otisk se nemění.
- `content-checks` hlídá, že zmrzlinárna i dost stání jsou na každém semínku 1 až 300.

## Hra

1. **Začátek směny.** Dítě dojede ke Kornelovi a v jeho panelu (`GameState` nový stav, panel `IceCreamPanel`) zmáčkne
   zelenou fajfku. Panel se dá pochopit bez čtení: osm kornoutů, které vozík veze, karta s razítky, nejlepší horečka a
   tučňáček. K autu se zapřáhne zmrzlinový vozík s osmi kornouty. Start nic nestojí a otázku nemá.
2. **Zákazníci.** Najednou čekají **tři zákazníci**, každý na jiném stání. Stání jsou předem spočítaná místa u obou
   sítí silnic, starého údolí i pásu, každých asi 80 m, mimo křižovatky a mosty (`IceCreamSpots`). Nový zákazník se
   vylosuje tak, aby byl 250 až 900 m od auta, v jiném z osmi směrů než ostatní dva a aspoň jednou za směnu u každé
   hranice. Nad zákazníkem visí z dálky viditelná bublina se zmrzlinou v barvě jeho příchuti.
3. **Cesta.** Rohový panel (`GameUi.IceCreamHud`) ukazuje kornouty, které ve vozíku zbývají, obrázky tří čekajících
   zákazníků a u každého šipku a vzdálenost v čárkách. Šipky na silnici (`RouteGuide`) vedou k nejbližšímu; klávesou
   mluvení u vozíku se zahraje **zvonkohra** a šipky přeskočí na dalšího zákazníka.
4. **Zastavení.** Když auto zastaví do 12 m od zákazníka, otevře se běžná otázka. Za správnou odpověď Kornelova
   naběračka nabere kopeček, zákazník si vezme kornout, olízne ho a zaplatí. Špatná odpověď ukáže, co bylo správně, a
   zákazník se zeptá znovu jinou otázkou. Pak se hned vylosuje nový zákazník jinde.
5. **Konec směny.** Když jsou všechny kornouty pryč, šipky vedou zpátky ke Kornelovi. Ten vozík odepne, spočítá
   obsloužené zákazníky, dá bonus za směnu a případně razítko. Směnu jde kdykoli ukončit dřív u Kornela; nic se
   neztratí.
6. **Zmrzlinová horečka** (volitelná, druhá fajfka v panelu): tři minuty, neomezeně kornoutů, kolik zákazníků dítě
   stihne. Nejlepší výsledek zůstává v panelu jako nejlepší čas v rallye. Špatná odpověď nic nestojí kromě času.

## Roční období a den

- **Léto:** zmrzlina, víc zákazníků u moře a na pláži.
- **Zima:** vozík dostane konvici a místo kornoutů se rozváží **horká čokoláda** v hrnečcích; zákazníci mají šály a
  stojí u sněhuláků. Hra je stejná, jen obrázky a věty se mění podle `Year`.
- **Jaro a podzim:** zmrzlina, ale v dešti chtějí zákazníci horkou čokoládu.
- **Noc:** vozík má lucernu a zákazníci stojí u rozsvícených oken a lamp; bubliny svítí.

## Odměny

Čísla jsou návrh a ladí se při stavbě:

- obsloužený zákazník: 2 mince a k tomu 1 minci spropitného za každých 200 m od zmrzlinárny;
- vzácný host: 5 mincí navíc;
- drak Kvído: 20 mincí;
- dojetá směna: 5 mincí bonus;
- **zmrzlinová karta** s osmi razítky: první zákazník, 10 zákazníků, 25 zákazníků, 50 zákazníků, zákazník u každé ze
  čtyř hranic, všech šest vzácných hostů, drak Kvído, horečka s aspoň osmi zákazníky;
- plná karta: **tučňáček Kopeček**. Kartu jde začít znovu tlačítkem jako ostatní karty s razítky (`StampCard`).

## Hra pro dva

Na rozdělené obrazovce vede směnu auto, které ji začalo, a jen to má vozík (`Game.Lead`). Druhé auto může podle
dřívějšího rozhodnutí o spolupráci pomáhat hledat: zákazník, ke kterému dojede druhé auto, zamává a šipky vedoucího auta
přeskočí k němu. Obsluhuje ale jen vozík.

## Kód (podle `CLAUDE.md` a skillu `outland-feature`)

- **Plán a stavba** (`Valley`/`Buildings`): `World.IceCream.cs` (místo zmrzlinárny a stání), `IceCreamParlour.cs`
  (model), `IceCreamSpots.cs` (stání po obou sítích silnic), `IceCreamCart.cs` (vozík, kornouty, konvice v zimě),
  `IceCreamCustomer.cs` (zákazník s bublinou a olizováním).
- **Pravidla bez scény:** `IceCreamRules` (losování zákazníků ze semínka a pořadí směny, spropitné, razítka) a
  `IceCreamShift` (průběh směny a horečky), aby je šlo kontrolovat v `unit-checks` bez údolí.
- **Hra:** `Game.IceCream.cs` (směna, zastavení, otázka, výplata), registrace za snímek v `Game.Systems.cs`, panel
  v `Game.Panels.cs`, tlačítka jako záznamy v `UiIntent.cs`, texty v `OutlandTexts.cs` nebo vlastní `IceCreamTexts`.
- **Uložení:** nová sekce `SaveData.IceCream` (obsloužení zákazníci, razítka, nejlepší horečka, den draka), pravidlo
  `HasInvalidIceCream` v `OutlandRules` a záznam v `LegacySaves.AddedAfterVersion5`. Rozjetá směna se neukládá: po
  načtení stojí vozík u zmrzlinárny a vydělané mince už jsou na účtu. Žádná migrace, žádný starý otisk se nemění.
- **Kontroly:** nová sada `icecream-checks` (jedno semínko): směna se začne, auto dojede ke třem zákazníkům, odpoví
  dobře i špatně, dojede zpátky, výplata a razítka sedí, uložení a načtení uprostřed směny. Dál `IceCreamUnitChecks`
  v `unit-checks` a místo na všech semínkách v `content-checks`.
- **Obrázky** (`capture`): `icecream`, `icecream-panel`, `icecream-cart`, `icecream-customer`, `icecream-winter`,
  `icecream-dragon`, `icecream-hud`.

## Co rozhodnout

1. **Časový tlak.** Návrh: bez tlaku, zmrzlina neroztaje a zákazník neodejde; tlak je jen ve volitelné horečce. Nebo
   má zmrzlina ve vozíku pomalu tát, aby se nevyplatilo jezdit oklikou?
2. **Zima s horkou čokoládou.** Ano, nebo celoročně jen zmrzlina?
3. **Vzácní hosté a drak Kvído.** Mají být mezi zákazníky známé postavy z mapy, nebo jen anonymní zvířátka?
4. **Výběr příchuti.** Návrh: příchuť je jen obrázek a otázka je běžný kvíz. Nebo má dítě po správné odpovědi ještě
   samo nabrat kopeček správné barvy podle bubliny (malá hra na barvy navíc)?
5. **Jméno a místo.** Tučňák Kornel u moře a tučňáček Kopeček, nebo jiné zvíře či jiné místo?

## Jak to dopadlo

Postaveno podle doporučení všech pěti bodů: bez časového tlaku kromě volitelné horečky, horká čokoláda v zimě a v dešti,
vzácní hosté a drak Kvído mezi zákazníky, příchuť jen jako obrázek s běžnou otázkou, tučňák Kornel u moře a tučňáček
Kopeček. Hra se od návrhu liší takto:

- **Stání zákazníků** jsou jen u silnic za starým údolím, po obou krajnicích, 70 m od sebe a nejméně 20 m od každé
  postavy, se kterou se dá mluvit (jinak by klávesa mluvení i zastavení patřily jí). Na semínkách 1, 42 a 7421 jich je
  96, 87 a 87 a leží u všech čtyř hranic. Směr se počítá ke čtyřem hranicím (moře, hory, les, řeka), ne k osmi stranám.
- **Další zákazník** čeká 250 až 900 m od auta (ne do 600 m), daleko od ostatních a u hranice, kde v této směně ještě
  nikdo nebyl, dokud taková je. Kde žádné stání pravidla nesplní, pravidla se postupně uvolní.
- **Vzácný host** přijde jako druhý zákazník a pak každý čtvrtý, nejdřív ten, kdo ještě zmrzlinu neměl. Čeká doma,
  kde stojí, a obsluhuje se z o něco větší dálky (14 m místo 12). **Drak** přijde jako pátý zákazník druhé směny a pak
  každé třetí; chce pět kopečků, za každý jednu otázku, a dá 20 mincí.
- **Špatná odpověď** přinese jako všude jinde novou otázku (`MissAnswer`) a zákazník dál čeká. Otázka zavřená bez
  odpovědi se znovu položí, až auto odjede a vrátí se.
- **Výplata:** 2 mince a 1 navíc za každých 200 m od zmrzlinárny, host 5 navíc, drak 20, celá směna 5 a nové razítko
  10.
- **Zmrzlinová karta** má jiných osm razítek než návrh: první zákazník, celá směna, vzácný host, zákazníci u všech čtyř
  hranic, horečka s osmi zákazníky, obří kornout pro draka, 50 zákazníků a všichni vzácní hosté. Razítka se neukládají,
  plynou z uloženého součtu (`IceCreamTally`), a nemají pořadí. Proto karta **nemá tlačítko „začít znovu“**: počty
  zákazníků se vrátit nedají a karta, která by se hned znovu vyplnila, by nic nedala.
- **Hra pro dva:** vede auto, které směnu začalo. Druhé auto pomáhá hledat: zákazník, ke kterému dojede, zamává a šipky
  vedoucího auta přeskočí k němu. Obsluhuje jen vozík.
- **Zvonkohra vozíku** a olizování zmrzliny se nedělaly. Obsloužený zákazník chvíli drží kornout (nebo hrnek) a mává,
  pak odejde; host kornout zase odloží.
- **Uložení:** `SaveData.IceCream` je jen součet (obsloužení, směny, hosté, všechny hranice, nejlepší horečka, draci).
  Rozjetá směna ani otázka zákazníka se neukládají; hra se uloží jako jízda tam, kde auto stojí.
- **Obrázky** jsou `icecream`, `icecream-close`, `icecream-night`, `icecream-panel`, `icecream-panel-full`,
  `icecream-shift`, `icecream-customer`, `icecream-question`, `icecream-dragon` a `icecream-cocoa`.
