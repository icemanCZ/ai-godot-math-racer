# Návrh: Hudební paseka kosa kapelníka Bedřicha

**Stav:** hotovo (2026-12-16; uživatel „Postav ji“: všechna doporučení)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti, sběrném dvoře, hodinovém náměstí,
záchranné stanici, kostkovém staveništi, zahrádce s trhem, taneční louce a Kole roku. Zase to **není kvíz**: dítě nic
nevybírá ze tří odpovědí, ale **poslouchá, jezdí nahoru a dolů, ťuká, vozí nástroje a hraje autem**.

Celá činnost je o **hudbě**, předmětu první třídy, který ve hře zatím úplně chybí (hra nemá jediný tón ani písničku):

- **výška tónu**: vysoko a hluboko, melodie stoupá, klesá, nebo stojí;
- **síla tónu**: nahlas a potichu;
- **tempo**: rychle a pomalu, a že rychle neznamená nahlas;
- **rytmus a délka tónu**: rytmické slabiky *ta* a *ti-ti*, jak se rytmus učí ve škole, a jeho opakování;
- **nástroje** podle zvuku;
- **melodie zpaměti**: kousky lidových písniček.

Mimo hudbu cvičí **sluch a pozornost**, které prvňáček potřebuje ke čtení: rozlišit, co slyší, zapamatovat si pořadí
zvuků a číst značky zleva doprava (rytmus na kartičce se čte jako slovo).

Proč to dřív nešlo: návrh zahrádky s trhem hudební altán odložil, protože hra zvuky jen říkala hlasem. Od hodinového
náměstí si ale hra tóny sama vyrábí (kukačka, tikání a klepání v `ClockModels.Wave`, píšťalka dopravního hřiště,
zvonce oveček), každý zvuk pro svou instanci. Tón dané výšky je jen jiná vlna. Hlasy zvířat a všechno, co se říká,
zůstávají hlasu hry (`Game.SpeakSound`), jak uživatel rozhodl u záchranné stanice; generované jsou jen tóny a nástroje
(rozhodne uživatel, bod 3).

## Nápad v jedné větě

Na lesní pasece za starým údolím má **kos kapelník Bedřich** lesní kapelu, jenže muzikanti poztráceli nástroje,
kosíčata ještě neumí zpívat a za týden má být koncert pro celé údolí. Na pasece jsou **Tónové schody** (obří xylofon do
kopce: dole dlouhé lišty s hlubokými tóny, nahoře krátké s vysokými), **Zpívající silnice** (okruh s rýhami, který
hraje písničku, když se po něm jede, tím rychleji, čím rychleji auto jede), **Datlův strom** s pařezem jako bubnem,
**nástrojárna** a **hudební mušle** s pódiem. Dítě v **osmi lekcích** pozná vysoké a hluboké tóny, melodii nahoru a
dolů, nahlas a potichu, rychle a pomalu, zopakuje datlův rytmus, pozná nástroje podle zvuku a zahraje kosovi melodii
zpaměti. Na **velkém koncertě** dostane poslední notu do **notového průkazu** a na střechu auta mu usedne **datlík
Ťukálek**, který ťuká do rytmu.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Hudební výchova v prvním období: rozlišit výšku, sílu a délku tónu a tempo,
  zopakovat rytmus, poznat nástroje sluchem, zahrát a zazpívat jednoduchou melodii. Rytmické slabiky *ta* a *ti-ti*
  a barevné zvonkohry jsou ve školách běžné.
- **Hudba se dá projet.** Výška je výška: čím výš auto vyjede po Tónových schodech, tím vyšší tón. Tempo je rychlost:
  Zpívající silnice hraje tak rychle, jak rychle auto jede (opravdové „zpívající silnice“ jsou v Maďarsku, Japonsku i
  v Americe). Dítě si nemusí pamatovat slova „vysoko“ a „pomalu“, cítí je pod koly.
- **Rychle neznamená nahlas.** Prvňáčci si tempo a sílu pletou. Na pasece je síla věc vzdálenosti a velikosti bubnu a
  tempo věc rychlosti auta; Zpívající silnice hraje stejně nahlas při každé rychlosti.
- **Nic se nečte.** Tóny mají barvy lišt, vysoko je ptáček a hluboko medvěd, rychle zajíc a pomalu želva, nahlas velký
  buben a potichu prst na puse, rytmus jsou tečky, nástroje a písničky jsou obrázky (kočka, déšť, pes, pec).
  Bedřich všechno říká nahlas.
- **Každý zvuk je i vidět.** Lišta, která zní, se rozsvítí, ptáček v panelu poskočí nahoru nebo dolů, rytmus se po
  zaznění ukáže tečkami a každé ťuknutí dítěte jednu tečku rozsvítí.
- **Chyba je slyšet, ne trestaná.** Špatný nástroj na pódiu zahraje svým zvukem a Bedřich řekne „to zní jinak,
  poslechni si to ještě jednou“; špatný tón melodie zazní vedle správného, aby byl slyšet rozdíl. Mince se nikdy
  neberou.
- **Výsledek zůstane.** Schody a silnice hrají pořád, kapela hraje, kdykoli auto zastaví před mušlí, a datlík jezdí s
  autem.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako Kolo roku, lekce běží jako `SeasonsLesson` a `DanceLesson`,
  razítka jsou jako v kalendáři roku, stání na plošce a nakládání stáním jsou ze staveniště a trhu, náklad na přívěsu
  se neukládá (`Trailer.SetCargo`), zvuky se dělají jako v `ClockModels` a hrají z místa jako zvonce oveček
  (`AudioStreamPlayer3D`).

## Postavy

- **Kos kapelník Bedřich** (`MusicRole`, `ActorIds.Bandmaster` hned po `Dormouse`, `Last` se posune): černý kos se
  žlutým zobákem a žlutým kroužkem kolem oka. Frak má od přírody, k němu bílý motýlek a taktovku. Stojí u notového
  pultu u brány a žlutou značku má, dokud průkaz nemá všech osm not. Když k němu auto zastaví, zapíská kousek melodie.
- **Kosíčata**, tři v hnízdě v keři vedle pódia. Ještě neumí zpívat, jen pípají; v lekci 3 usínají, v lekci 7 se učí
  melodii spolu s dítětem a na koncertě zazpívají poprvé.
- **Lesní kapela**, pět muzikantů na pódiu z jednoduchých tvarů jako zvířata záchranné stanice (`RescueModels`):
  **datel** s bubnem, **myška** s trianglem, **slavík** s flétnou, **kačer** s trubkou a **žabák** s basou. Na
  začátku sedí s prázdnýma rukama a smutně koukají.
- **Datlík Ťukálek** (`CollectorPetKind.WoodpeckerChick`): malý strakatý datel s červenou čepičkou. Za celý průkaz
  sedí na střeše auta a když auto stojí, ťuká zobákem do rytmu (ta, ta, ti-ti, ta). Na střeše už jezdí šnek
  Pomalík; mají-li se tam potkat, sedne si datlík na anténu.

Jiná jména: kos Vojtěch nebo Ludvík; mazlíček datlík Klepáček nebo Bubínek. Kos ve hře ještě není a „zpívá jako kos“
zná každé dítě.

## Místo

`World.PlanMusic` běží po Kole roku (`PlanSeasons`) s náhodnými čísly vlastními, takže se nic, co v údolí už bylo,
nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.music.txt`.

- **Hudební paseka** je jeden dvůr asi **60 × 60 m** u silnice za starým údolím, lemovaný stromy jako lesní paseka.
  Hledá se jako Kolo roku (nejblíž středu vesnice, mimo silnice, řeky, písek a místa jiných plánů, s postupně
  volnějším povoleným převýšením a s volnějšími průchody jen tehdy, když přísné pravidlo nic nenašlo; paseka musí
  být na všech semínkách 1 až 300). Leží na zemi (`GroundCover`, `GroundTilt`) a rostliny ji vynechají přes
  `InMusicZone`.
- **Tónové schody** uprostřed: rovná dřevěná rampa asi **32 m dlouhá a 7 m široká**, která stoupá o 3 m, s osmi
  příčnými lištami **stupnice C dur** (c, d, e, f, g, a, h, c). Lišty mají barvy dětských zvonkoher: c červená,
  d oranžová, e žlutá, f světle zelená, g tmavě zelená, a modrá, h fialová a horní c zase červená, ale s bílým
  pruhem. Dolní lišta je nejdelší přes celou šíři rampy, každá další je kratší a nahoře je nejkratší, jako na
  opravdovém xylofonu: **dlouhá je hluboko, krátká vysoko**. Lišta zazní potichu, když přes ni auto přejede, a
  nahlas, když na ní auto stojí; pak se i rozsvítí. Dole i nahoře je plošina na otočení; u dolní sedí na kameni
  dřevěný **medvěd** a na zábradlí horní **ptáček**.
- **Zpívající silnice**: okruh kolem paseky asi **160 m dlouhý a 5 m široký** s příčnými rýhami. Každá rýha zahraje
  další tón písničky, takže tempo písničky dělá rychlost auta. U začátku okruhu stojí cedule jen s obrázky: **želva**
  (pomalu), **zajíc** (rychle) a mezi nimi **srdíčko** (tak akorát).
- **Datlův strom**: starý buk s dutinou, na kmeni sedí datel bubeník, když nehraje v kapele. Pod ním **pařez-buben**
  s ploškou pro auto a na plotě vedle tři **kartičky rytmu** (tečky).
- **Nástrojárna**: dřevěná kůlna s pěti ploškami, na každé leží nástroj (buben, triangl, flétna, trubka, basa) a nad
  ní visí jeho obrázek.
- **Hudební mušle**: polokruhové pódium s pěti židlemi muzikantů, oponou a lavičkami pro posluchače; před ním plocha
  pro auto.
- **Hnízdo kosíčat** v keři vedle pódia s ploškou **„pšt“** (prst na puse) a na druhé straně pódia **velký buben** s
  ploškou **„nahlas“**.
- **Skrýše hrací skříňky**: šest keřů a pařezů po pasece, do kterých se dá schovat hrací skříňka (lekce 3).
- U brány **notový pult** Bedřicha.

## Jak se posuzuje tón, tempo a rytmus

Všechno jsou čisté funkce bez scény v `MusicTheory`, takže se dají vyzkoušet v `unit-checks`:

- **Tón podle místa.** Lišta schodů se počítá z polohy auta podél rampy ve světě, nikdy v rámu dvora: rám dvora je
  při pohledu shora zrcadlený (`LESSONS.md`, The frame of a site is mirrored as seen from above). Auto „stojí na
  liště“, když jede pomaleji než 1 m/s aspoň 0,6 s, jako na ploškách jinde.
- **Tempo.** Rýhy silnice mají rozestupy podle délky not písničky (čtvrťová nota je jedna rozteč, osminová půl).
  Pomalé, střední a rychlé pásmo jsou široké a nepřekrývají se (asi do 15 km/h, 18 až 30 km/h, nad 35 km/h), aby se do
  nich dítě trefilo bez tachometru. Panel ukazuje želvu, srdíčko a zajíce a ručičku mezi nimi.
- **Rytmus.** Datlův rytmus je řada dob *ta* (jedna doba) a *ti-ti* (dvě poloviny). Dítě ťuká klávesou mluvení
  (rozhodne uživatel, bod 4). Ťukání se porovná bez ohledu na tempo, protože šestiletému dítěti se netrefí do
  setiny: musí sedět **počet úderů** a **pořadí krátkých a dlouhých mezer** (krátká mezera je nejvýš dvě třetiny
  dlouhé). Pomalé i rychlé zopakování správného rytmu projde, prohozené *ta* a *ti-ti* ne.
- **Síla.** Hlasitost hrací skříňky dělá vzdálenost, jako u zvonců oveček (`AudioStreamPlayer3D`); hledání končí, když
  auto stojí do 4 m od skrýše.

## Lekce

Notový průkaz (`GameState.MusicStatus` 54, `GameUi.MusicPanel`) je pět linek notové osnovy s **osmi notami**, které po
lekcích přibývají a stoupají jako schody; celý průkaz je stupnice v barvách Tónových schodů a ťuknutím na něj ji
Bedřich zahraje. Lekce se otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou
fajfkou (`UiIntent.MusicLesson`) a skončí, když auto vyjede z paseky bez úkolu nebo se nahraje hra. V rohovém panelu
je vždy obrázek toho, co se má udělat.

1. **Vysoko a hluboko.** Bedřich: „Ptáček zpívá vysoko, medvěd bručí hluboko.“ Auto vyjede Tónové schody nahoru (tóny
   stoupají a ptáček v panelu vyletí) a sjede dolů (tóny klesají). Úkoly: „Najdi nejhlubší tón“ a „Najdi nejvyšší
   tón“ (stát na dolní nebo horní liště). Potom Bedřich zahraje jeden tón a dítě jede nahoru k ptáčkovi, je-li
   vysoký, nebo dolů k medvědovi, je-li hluboký (jen tóny ze spodní a horní třetiny, nikdy prostřední). Nakonec
   **zvířátka zpívají**: na přívěs se naloží zvířátko (myška, kuřátko, ptáček; kráva, medvěd, žabák) a hlas hry řekne
   jeho zvuk vysoko, nebo hluboko (`SpeakSound` s výškou hlasu). Dítě ho odveze nahoru, nebo dolů. Na špatném konci
   zvířátko zazpívá znovu vedle tónu té lišty a Bedřich řekne: „Poslechni, myška píská vysoko jako ptáček.“
2. **Nahoru a dolů.** Auto stojí uprostřed schodů na zelené liště. Bedřich zapíská tři tóny, které **stoupají**,
   **klesají**, nebo jsou **stejné**, a dítě vyjede o kus nahoru, sjede dolů, nebo zůstane stát (tři vteřiny, panel
   odpočítá tečkami). Potom **najdi stejný tón**: Bedřich zahraje jednu lištu, dítě jede po schodech a poslouchá, až
   zazní stejný tón, a tam zastaví. Je-li vedle, zazní oba tóny po sobě a Bedřich řekne „tvůj je vyšší, jeď dolů“
   (nebo naopak) a ptáček v panelu ukáže směr.
3. **Nahlas a potichu.** Nejdřív Bedřich zabubnuje nahlas, nebo potichu, a dítě dojede k velkému bubnu, nebo k hnízdu
   „pšt“. Potom **hrací skříňka**: kosíčata nemohou usnout bez své hrací skříňky a Bedřich ji schoval do jednoho ze
   šesti keřů. Skříňka hraje ukolébavku, čím blíž, tím hlasitěji, a panel ukazuje jen ucho. Dítě zastaví u keře, kde
   hraje nejhlasitěji, skříňka se naloží na přívěs a odveze k hnízdu. Třikrát, pokaždé jinde. Nakonec kapela potichu
   zahraje ukolébavku a kosíčata usnou (z hnízda je slyšet tiché pípání, pak nic).
4. **Rychle a pomalu.** Zpívající silnice. Nejdřív jen jízda: „Jeď a poslouchej.“ Písnička zrychlí a zpomalí s autem,
   ale hraje pořád stejně nahlas, a Bedřich to řekne. Úkoly: „Kosíčata spí, zahraj jim ukolébavku pomalu jako želva“
   (kolo, ve kterém aspoň čtyři pětiny not zazní v pomalém pásmu), „Zajíci tančí, zahraj polku rychle“ a „Hraj se
   mnou“: Bedřich tleská do taktu a dítě jede tak, aby písnička šla s ním (střední pásmo). Potom obráceně: kapela
   zahraje písničku rychle, nebo pomalu, a dítě zastaví u zajíce, nebo u želvy na ceduli.
5. **Ťuky ťuk** (rytmus). Datel bubnuje na strom rytmus a dítě stojí na pařezu-bubnu a ťuká po něm. Nejdřív čtyři
   stejné ťuky (ta, ta, ta, ta), pak s *ti-ti* (ta, ta, ti-ti, ta), nakonec čtyři až šest dob. Po prvním zaznění panel
   ukáže rytmus tečkami (velká tečka je *ta*, dvě malé spojené jsou *ti-ti*) a každé ťuknutí rozsvítí jednu tečku.
   Potom **kartičky rytmu**: na plotě vedle stromu visí tři kartičky s tečkami, datel zabubnuje jednu z nich a dítě
   zastaví u té, kterou slyšelo. Tečky se čtou zleva doprava jako slovo.
6. **Kdo to hraje?** (nástroje). Za oponou mušle zahraje nástroj. Dítě jede do nástrojárny; každá ploška zahraje svůj
   nástroj, když na ni auto najede, takže se dá porovnávat. Na plošce se stejným zvukem dítě zastaví, nástroj se
   naloží a odveze na pódium muzikantovi, který ho ztratil, a ten se rozehraje. Špatný nástroj zahraje sám a Bedřich
   řekne, že to zní jinak; nástroj zůstane na přívěsu a dá se vrátit. Pět nástrojů, každý jednou. Nakonec kapela
   hraje celá a Bedřich se ptá „Kdo hraje nejhlouběji?“ a „Kdo nejvýš?“; dítě zastaví před tím muzikantem (basa,
   triangl).
7. **Ozvěna melodie.** Bedřich zapíská dva tóny a dítě je zahraje na Tónových schodech: dojede ke každé liště a
   zastaví, lišta se rozsvítí a zazní. Pak tři, čtyři a nakonec **začátky písniček**: Kočka leze dírou, Prší, prší,
   Skákal pes a Pec nám spadla (lidové písničky, melodie jsou volné), každá s obrázkem. Opakovaný tón zahraje znovu
   klávesa mluvení, když auto na liště stojí. Napoprvé lišty jemně bliknou v pořadí, podruhé už ne. Kosíčata zpívají
   s dítětem a s každou zahranou melodií pípají čistěji.
8. **Velký koncert** (všechno dohromady). Na lavičky před mušlí přijdou posluchači, zvířátka z jednoduchých tvarů.
   Pořad: dva nástroje, které se znovu ztratily, přivézt podle zvuku; **ladění**, stupnice po schodech nahoru;
   **ukolébavka** pomalu po Zpívající silnici; **polka** rychle; **datlovo sólo** k zopakování; a nakonec písnička
   zpaměti na Tónových schodech, kterou s dítětem hraje celá kapela. Bez blikajících lišt a bez nápovědy. S nejvýš
   dvěma chybami dostane dítě poslední notu, kosíčata poprvé opravdu zazpívají, posluchači tleskají a **datlík
   Ťukálek** přiletí na střechu auta.

Které tóny, zvířátka, rytmy, nástroje, skrýše a písničky lekce dávají, losuje semínko hry a číslo pokusu
(`MusicRules`), takže se lekce při opakování liší a stejný úkol nikdy nedá dvakrát za sebou.

## Odměny

- 2 mince hry za každý úkol hotový napoprvé a 10 za notu lekce (15 za koncert, jen s nejvýš dvěma chybami);
  opakovaná lekce dává jen mince za úkoly napoprvé, jako na taneční louce a v Kole roku;
- **volné hraní**: Tónové schody a Zpívající silnice hrají vždy, i mimo lekci; za celý průkaz se u notového pultu dá
  obrázkem vybrat, co Zpívající silnice hraje (kočka, déšť, pes, pec, ukolébavka, polka);
- za celý průkaz **datlík Ťukálek** na střeše auta a kapela, která hraje, kdykoli auto zastaví před mušlí;
- **muzika v údolí** (rozhodne uživatel, bod 5): kapela přijde hrát na Rozárčin bál na taneční louce, který zatím hraje
  bez hudby, a hraje i při volném tanci na parketu.

## Otázky

Žádné. Hudební paseka nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `MusicLesson` (jako
`SeasonsLesson`), který si přívěs drží v lekcích 1, 3, 6 a 8 (`MusicUsesTrailer`) a skončí, když začne jiný úkol s
přívěsem. Ve hře pro dva lekci vede auto, které ji začalo, a je v `LeadBusy`; ťuká klávesa mluvení vedoucího auta.
Volné hraní na schodech je pro obě auta: každé hraje svou lištu, takže si dva můžou zahrát spolu.

## Zvuky

- **Tóny a nástroje** jsou vlny vyrobené hrou, každá pro svou instanci, nikdy ve `static` poli (`LESSONS.md`, sdílený
  zvuk shodil hru při ukončení). Lišty schodů znějí jako dřevěný xylofon (základní tón s vyššími harmonickými a
  rychlým dozníváním) od c1 do c2. Nástroje: **buben** (tlumený úder s hlubokým tónem), **triangl** (vysoké kovové
  cinknutí s dlouhým dozvukem), **flétna** (čistý tón s dechem a chvěním), **trubka** (ostrý tón s mnoha
  harmonickými) a **basa** (hluboké brnknutí struny).
- **Písničky** jsou řady not v `MusicTheory` a hraje je malý přehrávač paseky (`MusicPlayer`), nejvýš pět hlasů
  najednou. Hraje jen tehdy, když je auto na pasece nebo kousek od ní.
- **Hlasy** (Bedřich, zvířátka, „pšt“, potlesk jako „tlesk tlesk“) říká hlas hry jako dosud.

## Uložení

`SaveData.Music`: `Stamps` (osm pravdivostních hodnot) a `RoadSong` (co hraje Zpívající silnice; 0 je první písnička a
jiná jde jen s celým průkazem). Rozjetá lekce se neukládá: po nahrání začne znovu. Pravidlo `HasInvalidMusic` v
`OutlandRules`: osm hodnot, nota lekce jen s notami lekcí před ní, jiná písnička než první jen s celým průkazem a jen
známá písnička. Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5` a stará
hra se nahraje s prázdným průkazem. `SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `MusicSite.cs` (hledání paseky) a `World.Music.cs` (plánování, `InMusicZone`, stavba).
- `Buildings`: `MusicGlade.cs` (paseka, mušle, nástrojárna, Datlův strom, hnízdo, skrýše), `ToneStairs.cs` (Tónové
  schody a jejich kolize), `SingingRoad.cs` (okruh s rýhami), `MusicModels.cs` (nástroje, muzikanti, kosíčata,
  hrací skříňka, posluchači), `MusicSounds.cs` (vlny tónů a nástrojů) a `MusicPlans.cs` (rozměry, mince, seznamy).
- `Tasks`: `MusicLesson.cs` (běh bez uzlů scény: úkol, chyby, nota), `MusicRules.cs` (losování) a `MusicTheory.cs`
  (čisté funkce popsané výše a písničky), takže se dá vyzkoušet bez scény.
- `Characters`: `MusicRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, kos v `CharacterCatalog.cs` (model ve vlastním
  `BlackbirdModel.cs`), datlík v `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.Music.cs` (tenký: panel, začátek a konec lekce, odměny), systém `music` v `Game.Systems.cs`, panel v
  `Game.Panels.cs`, tlačítka (lekce, kartičky, písnička silnice) v `UiIntent.cs` a `Game.Intents.cs`, texty ve
  vlastním `MusicTexts.cs`.
- `Ui`: `GameUi.Music.cs` (notový průkaz, rohový panel, tečky rytmu, ptáček nahoru a dolů, želva a zajíc) a
  `MusicPicture.cs` (noty, lišty, nástroje, písničky, ucho a prst na puse jako vektorové obrázky).

## Kontroly

`music-checks` (na semínku `Seed7421`, které má nejméně sad) projde paseku vstupy samotné hry: rozhovor s Bedřichem,
průkaz, každou lekci se správným i špatným krokem (myška dole u medvěda, stát místo jet nahoru, zastavit u tichého
keře, polka pomalu, prohozený rytmus, špatný nástroj, špatný tón melodie: nic se nebere, žádné mince hry dolů),
koncert se dvěma a se třemi chybami, uložení a nahrání během lekce i po ní, písničku silnice, datlíka a poškozená
uložení. Auto jede po Tónových schodech vlastní fyzikou nahoru i dolů a od obou stran paseky, aby zrcadlený rám
nemohl obrátit stupnici; ťukání se zkouší podvrženými stisky klávesy v daných časech. `unit-checks` vyzkouší
`MusicTheory` a `MusicRules` bez scény: každá písnička se vejde na osm lišt, pásma tempa se nepřekrývají, rytmus
projde pomalý i rychlý a prohozený ne, kartičky rytmu jedné úlohy se od sebe liší. `ContentChecks` potřebuje
paseku, Bedřicha a datlíka na každém semínku a projde se přes `./test.ps1 -Suite content -Seeds (1..300)`.
`world-fingerprint-checks` hlídá nový otisk `seed-N.music.txt` a to, že se žádný starší nezměnil.

## Výkon

Paseka je pár set uzlů jako Kolo roku. Lišty, rýhy a plošky jsou barva a tenké desky, žádná nová textura. Zvuky hrají
jen blízko auta a přehrávač má nejvýš pět hlasů. Na dálku vše schová `DistantDetails`. Po pasece se změří
`./benchmark.ps1`.

## Snímky

`music` (paseka shora), `music-close` (Bedřich u notového pultu), `music-panel` (prázdný a plný průkaz),
`music-stairs` (Tónové schody s rozsvícenou lištou), `music-road` (Zpívající silnice a cedule), `music-tree` (Datlův
strom a kartičky rytmu), `music-shed` (nástrojárna), `music-stage` (kapela v mušli) a `music-concert` (koncert s
posluchači a datlíkem na autě).

## Postup

1. **Místo a model.** `PlanMusic`, `InMusicZone`, paseka, schody, silnice, mušle, nástrojárna, strom, nový otisk,
   první `music-checks` a `ContentChecks` na semínkách 1 až 300. Hned se vyzkouší jízda po rampě.
2. **Zvuky.** `MusicSounds`, `MusicPlayer`, lišty a silnice hrají; poslechnout a rozhodnout, jestli se nástroje
   nepletou.
3. **Bedřich, průkaz a výška.** Postava, panel, noty, uložení, `MusicTheory`, lekce 1 a 2.
4. **Síla a tempo.** Lekce 3 a 4, hrací skříňka, Zpívající silnice.
5. **Rytmus a nástroje.** Lekce 5 a 6, ťukání, kapela.
6. **Melodie, koncert a datlík.** Lekce 7 a 8, posluchači, mazlíček, volné hraní, případně kapela na bále.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Rampa.** Auto po rampě s lištami musí jet hladce a na liště zastavit bez couvání. Kdyby to nešlo, lišty se položí
  do mírného svahu paseky (paseka se pak hledá na svahu) a výšku dělá jen zem.
- **Nástroje z vlny.** Generovaný nástroj nemusí znít jako opravdový. Rozhodující je, aby se od sebe lišily; kdyby se
  dva pletly (flétna a trubka), lekce 6 vezme jen buben, triangl, flétnu a basu.
- **Rytmus šestiletého dítěte.** Ťuknutí se posuzuje jen podle počtu a pořadí krátkých a dlouhých mezer, ne podle
  přesného času, a první rytmy jsou čtyři stejné ťuky. Kdyby to bylo i tak těžké, rytmus se jen pozná z kartiček.
- **Zvuk vypnutý.** Bez zvuku se na pasece hrát nedá; tóny jsou vidět, ale poznávat je sluchem je smysl lekcí. Když
  je zvuk hry vypnutý, Bedřich v panelu ukáže přeškrtnutý reproduktor.
- **Hluk pro rodiče.** Paseka hraje jen tehdy, když je na ní auto, a hraje tišeji než hlas hry.

## Jiné nápady, které se zvažovaly

- **Rýmovačky a první hlásky** (příprava na čtení): co se rýmuje (myš, plyš, …), „začíná stejně jako…“ a délka slova.
  Hlas říká vždy celá slova, takže nemusí umět samotnou hlásku, kvůli které se hlásková ulice odkládala. Dobrý další
  kandidát.
- **Moje tělo a zdraví** (zdravý talíř, mytí rukou, zuby, spánek, pohyb). Hodí se, ale hodně by se jen třídilo jako ve
  sběrném dvoře a v koši roku.
- **Kamarádi a pocity** (radost, smutek, strach a zlost z obličejů, jak pomoct). Důležité, ale autem se to dělá hůř
  než hudba.
- **Statek s mláďaty** se dál opakuje se zoo, ovečkami a stopami.

## Co rozhodne uživatel

1. Jestli stavět hudební paseku, nebo jiný nápad (doporučuju paseku: hudební výchova je předmět první třídy, ve hře
   chybí úplně a dá se projet autem).
2. Jméno a zvíře (kos kapelník Bedřich) a mazlíček (datlík Ťukálek).
3. **Generované tóny.** U záchranné stanice uživatel rozhodl, že zvuky říká hlas hry. Tóny a nástroje se hlasem
   zahrát nedají; doporučuju je generovat jako kukačku hodinového náměstí a všechno ostatní (hlasy zvířat, „pšt“,
   potlesk) nechat hlasu hry.
4. **Ťukání klávesou mluvení** (E, mezerník, Enter) pro rytmus a opakovaný tón (doporučuju), nebo jen jízdou; pak se
   rytmus jen poznává z kartiček a neopakuje.
5. **Muzika v údolí** za celý průkaz: kapela hraje na Rozárčině bále a při volném tanci na taneční louce
   (doporučuju), nebo hudba jen na pasece.

## Jak to dopadlo

Postaveno podle doporučení všech pěti bodů: hudební paseka, kos kapelník Bedřich a datlík Ťukálek, tóny a nástroje
generované hrou (hlasy dál říká hlas hry), ťukání klávesou mluvení a kapela na Rozárčině bále. Hra se od návrhu liší
takto:

- **Paseka** je 60 × 64 m. Zpívající silnice obíhá uvnitř plotu, Tónové schody stoupají uprostřed od brány dozadu:
  osm lišt po 3,5 m na rampě 9 m široké, která stoupá o 2,4 m, s plošinou medvěda dole a ptáčka nahoře. Mušle s kapelou
  je vlevo od brány (hnízdo na jejím bližším konci, velký buben na vzdálenějším), nástrojárna vpravo a za ní Datlův
  strom s pařezem a třemi kartičkami rytmu. Bedřich, zpívající zvířátka a cedule želvy a zajíce čekají u brány.
  Ve zkoušce na semínkách 1 až 300 se paseka postaví všude.
- **Písničky** nejsou lidové písničky z návrhu, ale písničky, jejichž noty jsou jisté: ukolébavka (Brahms), Bedřichova
  vlastní polka, Bratře Kubo, Hvězdička (Twinkle), Óda na radost a Kukačka. Jejich začátky se hrají v lekci 7 a
  vybírají se pro Zpívající silnici.
- **Notový průkaz** je mřížka osmi obrázků lekcí se zelenou fajfkou pod každou otevřenou, jako ostatní průkazy, ne
  osnova s notami; zahrát stupnici ťuknutím na průkaz nejde. Pod ním je šipka „začít znovu“ jako u ostatních průkazů.
- **Tempo** počítá, kolik not kola zazní v pásmu, které úkol chce: stačí tři čtvrtiny (návrh říkal čtyři pětiny),
  protože auto se rozjíždí a brzdí. Pásma: pomalu do 4,2 m/s, tak akorát 5 až 8,5 m/s, rychle nad 9,7 m/s.
- **Rytmus** se ťuká, až datel dobubnuje: hra pouští bubnování až po Bedřichově větě a lekce počítá ťuknutí až potom.
  Správně je stejný počet ťuknutí, *ti* zřetelně kratší než *ta* (nejvýš sedm desetin) a *ta* stejně dlouhá; pomalé
  i rychlé zopakování projde. Zvuk, který dítě mohlo přeslechnout, se opakuje dvanáct vteřin poté, co opravdu
  zazněl, ne poté, co Bedřich začal mluvit; jinak by datel bubnoval znovu právě ve chvíli, kdy má dítě ťukat.
- **Přívěs** drží každá lekce, ne jen lekce 1, 3, 6 a 8: všechny vozí nebo ukazují něco na přívěsu a lekce má jedno
  pravidlo.
- **Volné hraní:** lišta zazní, když na ni auto najede, silnice hraje svou písničku, ploška nástrojárny zahraje svůj
  nástroj a ploška před muzikantem, který má nástroj, zahraje jeho sólo. Slyší to jen první auto; ve hře pro dva
  druhé auto na pasece nehraje.
- **Datlík Ťukálek** jezdí za autem jako ostatní mazlíčci, ne na střeše. Posluchači na lavičkách při koncertu nejsou;
  kosíčata usnou po poslední hrací skříňce, po každé notě zatroubí trubka a po koncertu hraje celá kapela.
- **Vypnutý zvuk:** přeškrtnutý reproduktor v Bedřichově panelu není.
- `ToneStairs` má vlastní kolizi a `World.DeckTop` se ptá i paseky, takže auto po schodech jede po desce. Otisky
  dvorů od dopravního hřiště dál drží nová třída `YardFingerprints`; obsah žádného staršího otisku se nezměnil.
- Výkon se `./benchmark.ps1` neměřil.
