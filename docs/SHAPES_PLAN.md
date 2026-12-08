# Návrh: kostkové staveniště žirafy jeřábnice Žofie

**Stav:** hotovo (2026-12-08)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti (`TRAFFIC_PARK_PLAN.md`), sběrném
dvoře (`RECYCLING_PLAN.md`), hodinovém náměstí (`CLOCK_TOWER_PLAN.md`) a záchranné stanici (`RESCUE_PLAN.md`). Zase to
**není kvíz**: dítě nic nevybírá z nabídky odpovědí, ale **vozí na přívěsu tělesa, staví z nich a zkouší, co dělají**.
Předchozí činnosti učily hlavně prvouku a hodiny; tahle učí **geometrii a orientaci v prostoru** z matematiky první
třídy, kterou ve hře zatím nic neučí: tělesa a rovinné tvary, slova *na, pod, vedle, před, za*, **vlevo a vpravo**,
opakující se vzory a stavby z kostek podle plánku s čísly (jak je znají děti z Hejného matematiky).

## Nápad v jedné větě

Za starým údolím je **staveniště** se skladem barevných těles, velkou stavební deskou, rampou s kuželkami a plotem s
otvory. Dítě v **osmi lekcích** pozná krychli, kvádr, kouli, válec, kužel a „střechu“ (trojboký hranol), zjistí, co se
kutálí, prostrčí tělesa otvory podle tvaru, staví podle toho, co **žirafa jeřábnice Žofie** řekne a ukáže, jezdí
doleva a doprava, dokončuje vzory a staví věže podle plánku; nakonec **postaví domeček pro rodinu ježků**, který zůstane
stát v údolí, za autem začne běhat **žirafátko Kostička** a deska je od té doby jeho na **volné stavění**.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Tělesa a jejich jména, že krychle nechá otisk čtverce a válec kruhu, předložky
  a strany (*na, pod, vedle, před, za, vlevo, vpravo*), opakování vzoru a počítání kostek ve stavbě. Vlevo a vpravo je
  pro šestileté dítě opravdu těžké a v autě, kde kamera jede za ním, je jeho levá ruka i levá strana auta.
- **Ruka a oko, ne výběr z nabídky.** Těleso se veze, staví, kutálí a strká otvorem. Že se koule kutálí a krychle ne,
  dítě nevybírá, ale **vidí na rampě**. Že válec projde kulatou dírou, zjistí, když jím do ní dojede.
- **Nic se nečte.** Tělesa se poznají podle tvaru a barvy, úkol ukazuje rohový panel obrázkem (deska viděná od brány,
  plánek s tečkami a číslicemi, které prvňáček zná) a Žofie ho říká nahlas. Každé těleso má k tomu věc z domova:
  koule je míč, válec plechovka, kužel kornout zmrzliny, krychle hrací kostka, kvádr krabice a střecha stan.
- **Chyba se netrestá.** Špatné těleso u otvoru ťukne a zůstane na přívěsu, špatné místo na desce Žofie nepostaví a
  zakroutí hlavou, ale zlaté místo blikne. Mince se nikdy neberou. Co dítě postaví špatně, Žofie zase odebere.
- **Výsledek zůstane.** Domeček ježků stojí v údolí a na desce může dítě po celém průkazu stavět, co chce; stavba se
  uloží. Pro dítě, které nečte, je stavění z kostek ta nejpřirozenější tvořivá hra.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako záchranná stanice, lekce běží jako `RescueLesson`, razítka
  jsou jako na průkazu malého záchranáře, přívěs nese náklad, který se neukládá (`Trailer.SetCargo`), zvuky říká hlas
  hry (`Game.SpeakSound`, rozhodnutí uživatele u záchranné stanice) a „zastav na zlatém místě“ funguje jako pady
  sběrného dvora.

## Postavy

- **Žirafa jeřábnice Žofie** (`CraneRole`, `ActorIds.Crane` hned po `Rescuer`, `Last` se posune): žirafa v oranžové
  helmě a reflexní vestě, která je sama jeřábem: dlouhým krkem zvedá tělesa z přívěsu a pokládá je, kam má. Stojí za
  stavební deskou, čelem k bráně. Žlutou značku má, dokud průkaz malého stavitele nemá všech osm razítek.
- **Žirafátko Kostička** (`CollectorPetKind.GiraffeCalf`): malá žirafa s kostičkou na krku. Za celý průkaz **běhá za
  autem** jako ostatní mazlíčci.
- **Rodina ježků** (táta, máma a dvě ježčátka) čeká v poslední lekci na domeček a pak v něm bydlí.

Jiná jména: slon stavitel Bořek (zvedá chobotem), žirafa Žanetka. Mazlíček žirafátko Špunt nebo Žirafka.

## Místo

`World.PlanShapeYard` běží po záchranné stanici (`PlanRescueStation`) s náhodnými čísly vlastními, takže se nic, co v
údolí už bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.shapes.txt`.

- **Staveniště** je oplocený dvůr asi **50 × 40 m** na rovném místě u silnice za starým údolím, s bránou k silnici.
  Hledá se jako záchranná stanice: nejblíž středu vesnice podél silnic za starým údolím, mimo silnice, řeky, písek,
  mosty a místa jiných plánů (hřiště, sběrný dvůr, náměstí a stanice včetně), s postupně větším povoleným rozdílem
  výšek a na konci s volnějšími průchody, které běží jen tehdy, když přísné pravidlo nic nenašlo (`LESSONS.md`, obsah na
  všech semínkách). Rostliny a věci u cesty dvůr vynechají přes `InShapeYardZone`, na kterou se ptá `InBorderfolkZone`.
- **Sklad tvarů** u brány: šest polic pod stříškou, na každé jedno těleso ve velkém (krychle červená, kvádr modrý,
  koule žlutá, válec zelený, kužel oranžový, střecha fialová), a vedle nich hromada malých krychlí čtyř barev. Když auto
  zastaví u police, Žofie mu těleso naloží na přívěs.
- **Stavební deska** uprostřed: **3 × 3 velká pole** (každé asi 4 m), po kterých se dá jezdit. Pole, kam se má
  stavět, má zlatý okraj. Když na něm auto zastaví, Žofie zvedne těleso z přívěsu a položí ho na to, co na poli už
  stojí. Když auto zastaví na poli s prázdným přívěsem, Žofie vrchní těleso odebere zpátky na přívěs.
- **Rampa s kuželkami** v rohu: šikmá dráha, na jejímž konci stojí deset kuželek.
- **Plot s otvory** v druhém rohu: zeď jako vkládačka pro batolata, jen obří, s otvorem kulatým, čtvercovým,
  trojúhelníkovým a obdélníkovým. Za zdí je skluzavka, po které těleso sjede do bedny.
- **Vzorový plot**: řada deseti sloupků podél plotu dvora, na které se kladou tělesa do řady.
- **Uličky**: kolem desky vede malé bludiště z obrubníků s pěti křižovatkami pro lekci vlevo a vpravo.
- **Místo pro domeček ježků** je u silnice kousek za bránou (100 až 300 m), hledá se jako místa pomoci záchranné
  stanice. Do poslední lekce je tam jen vyznačený základ a ježci pod stříškou z listí.

## Jak se staví

Těleso se veze vždy jedno (v sedmé lekci až pět malých krychlí naráz), na přívěse jako náklad, který se neukládá.
Rohový panel ukazuje **desku tak, jak ji dítě vidí od brány**, s tím, co na ní stojí, a těleso, které má přivézt.
*Před* je strana u brány, *za* je strana u Žofie, *vlevo* a *vpravo* jak je vidí dítě od brány. Kamera jede za autem;
pokud auto stojí k bráně zády, Žofie řekne „Otoč se ke mně“ a vpravo a vlevo se v šesté lekci neříká, dokud auto
nejede od brány.

## Lekce

Průkaz malého stavitele (`GameState.ShapesStatus` 47, `GameUi.ShapesPanel`) má **osm razítek**: sedm lekcí a velkou
stavbu. Lekce se otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou fajfkou
(`UiIntent.ShapesStart`) a skončí, když auto vyjede ze staveniště bez úkolu nebo se nahraje hra. V rohovém panelu je
vždy obrázek toho, co se má udělat.

1. **Sklad tvarů** (jména těles). Žofie jmenuje těleso, ukáže ho v rohovém panelu i s věcí z domova („Koule. Je
   kulatá jako míč.“) a dítě k jeho polici zajede. Prvních šest se zlatou policí, pak šest bez ní jen podle obrázku a
   hlasu. U každého tělesa Žofie řekne, co umí: krychle má všechny stěny stejné, koule nemá žádný roh, kužel má špičku.
2. **Co se kutálí** (kuželky). Dítě vozí tělesa po jednom na horní konec rampy a Žofie je pustí. **Koule a válec se
   skutálejí a srazí kuželky, krychle a kvádr zůstanou stát a kužel se zatočí do kolečka.** Spadlé kuželky Žofie
   počítá nahlas a tabule u dráhy ukáže tečky a číslici. Pak tři kola: „Přivez něco, co srazí kuželky“; zkusit se dá
   cokoli, nic nevybírá, jen zkouší. Na konci: „Co je kulaté, to se kutálí.“
3. **Otisky a otvory** (rovinné tvary). Žofie namočí těleso do barvy a otiskne ho na zem: krychle nechá **čtverec**,
   válec **kruh**, střecha **trojúhelník**, kvádr **obdélník**. Pak plot s otvory: u otvoru stojí ježčátko a chce
   těleso, které jím projde. Dítě přiveze těleso a zastaví u otvoru; to, které pasuje, projede a sjede do bedny, to,
   které nepasuje, ťukne („Ťuk, nevejde se.“) a zůstane na přívěse. Čtyři otvory, pak čtyři v náhodném pořadí.
4. **Na, pod, vedle** (předložky). Na desce stojí jedno těleso a Žofie řekne a ukáže, kam dát další: „Dej kostku
   **na** válec.“, „Dej míč **vedle** krabice.“, „**Před** kužel.“, „**Za** kužel.“. U slova **pod** Žofie horní
   těleso zvedne a podrží ho krkem ve vzduchu, dítě přiveze nové a ona ho položí pod něj. Šest úkolů, při prvních dvou
   svítí zlaté pole, potom ne.
5. **Doleva, doprava** (vlevo a vpravo). Rohový panel ukáže dvě ruce; levá má na sobě červenou rukavici a na volantu
   auta svítí její strana. Žofie stojí v uličkách a na každé křižovatce zavolá „Doleva!“ nebo „Doprava!“ a na panelu
   se rozsvítí ta ruka. Kdo zahne špatně, dojede do slepé uličky s kytičkami a Žofie řekne „To byla pravá. Zkus levou.“
   Na konci bludiště čeká ježčátko s obrázkem. Pak totéž na desce: „Dej kostku **vlevo** od válce.“ a „**Vpravo**.“
6. **Vzory** (řady). Na vzorových sloupcích stojí začátek řady a dítě přiveze, co následuje: nejdřív barvou (červená,
   modrá, červená, modrá, …), pak tvarem (koule, krychle, koule, …), pak delší vzory (koule, koule, kužel; červená,
   žlutá, zelená). Žofie řadu ukazuje krkem a říká nahlas rytmicky, jako se to dělá ve škole. Pět řad, v každé dvě
   tělesa doplnit.
7. **Věže podle plánku** (počítání kostek). Rohový panel ukáže plánek desky shora: na poli číslo a tolik teček, kolik
   kostek má věž mít (1 až 5). Dítě naloží ve skladu kostky (Žofie je nakládá po jedné a počítá, dokud auto stojí) a na
   poli stojí, dokud věž nemá dost; Žofie každou kostku počítá nahlas. Jedna navíc? „Hups, o jednu víc.“ a Žofie ji
   vrátí na přívěs. Plánky rostou: dvě pole, tři, pak celá řada. V druhé polovině lekce není plánek, ale **hotová věž**
   na kraji dvora a dítě postaví stejnou.
8. **Domeček pro ježky** (velká stavba). Rohový panel ukáže domeček a Žofie řekne, co přijde na řadu: dvě krychle
   vedle sebe, kvádr na ně, střecha na kvádr, válec jako komín vpravo na střechu a kužel jako praporek. Dítě vozí
   tělesa a staví na základu u silnice (Žofie přijde s ním a dělá jeřáb). Bez zlatých polí. S nejvýš dvěma chybami
   dostane dítě poslední razítko, ježci se nastěhují a zamávají a **žirafátko Kostička** přiběhne ze staveniště.

Která tělesa, barvy, vzory a plánky se dávají, losuje semínko hry a číslo pokusu, takže se lekce při opakování liší.

## Odměny

- 2 mince za každý úkol hotový napoprvé a 10 za razítko lekce (`ShapePlans`); opakovaná lekce dává jen mince za úkoly
  napoprvé, aby se dítě vracelo procvičovat, ale netěžilo mince;
- za celý průkaz **žirafátko Kostička** a **domeček ježků** u silnice, kde bydlí rodina ježků;
- **volné stavění.** Po velké stavbě je deska dítěte: vozí si ze skladu, co chce, staví, co chce, a stavba zůstane
  uložená. Žofie ji pochválí a pojmenuje, co na ní je („Máš tam tři koule a věž z pěti kostek.“), nic nehodnotí.

## Otázky

Žádné. Staveniště nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `ShapeLesson` (jako
`RescueLesson`), který si přívěs drží (`ShapesUseTrailer` drží ostatní úkoly s přívěsem stranou a lekce skončí, když
začne jiný úkol s přívěsem).

## Uložení

`SaveData.Shapes`: `Stamps` (osm pravdivostních hodnot) a `Board` (volná stavba: devět sloupců po nejvýš pěti
tělesech, každé jako těleso a barva). Rozjetá lekce se neukládá: po nahrání začne znovu a deska je prázdná, jako na
hodinovém náměstí. Pravidlo `HasInvalidShapes` v `OutlandRules`: osm hodnot, razítko lekce jen s razítky lekcí před
ní, stavba jen se všemi razítky, nejvýš pět těles na poli a jen známá tělesa a barvy, panel jen u Žofie. Uložení a
obnova jsou v `Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdným
průkazem. `SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `ShapeYardSite.cs` (hledání staveniště a místa domečku), `World.ShapeYard.cs` (plánování,
  `InShapeYardZone`, stavba).
- `Buildings`: `ShapeYard.cs` (dvůr, sklad, deska, rampa s kuželkami, plot s otvory, vzorové sloupky, uličky),
  `ShapePlans.cs` (tělesa, barvy, úkoly lekcí, vzory, plánky, mince, rozměry), `ShapeSolids.cs` (sítě šesti těles ve
  velkém i malém), `HedgehogHouse.cs` (základ a domeček ježků).
- `Tasks`: `ShapeLesson.cs` (běh bez uzlů scény: úkol, chyby, razítko) a `ShapeBoard.cs` (devět sloupců těles a čisté
  funkce: platí *na, pod, vedle, před, za, vlevo, vpravo*, odpovídá věž plánku, doplňuje těleso vzor, kutálí se, projde
  otvorem), takže se dá vyzkoušet bez scény.
- `Characters`: `CraneRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, žirafa s krkem, který se ohýbá jako jeřáb, v
  `CharacterCatalog.cs`, žirafátko v `CollectorPet.cs` a `WorldPetCatalog.cs`, ježci jako obyvatelé domečku.
- `App`: `Game.ShapeYard.cs` (tenký: panel, začátek a konec lekce, odměny), systém `shapes` v `Game.Systems.cs`, panel v
  `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v `OutlandTexts.cs` (nebo vlastní
  `ShapeTexts.cs` jako `RescueTexts`).
- `Ui`: `GameUi.Shapes.cs` (průkaz a rohový panel) a `ShapePicture.cs` (tělesa, otisky, deska od brány, ruce,
  plánky s tečkami a číslicemi, vzory, domeček jako vektorové obrázky).
- Kutálení a kuželky nejsou fyzika enginu, ale připravený pohyb (koule rovně, válec rovně, kužel do kruhu), aby
  dopadl vždy stejně.

## Kontroly

`shapes-checks` projde staveniště vstupy samotné hry: rozhovor se Žofií, průkaz, každou lekci se správným i špatným
tělesem a místem (nic nepostaví, žádné mince dolů), naložení a odebrání tělesa, kutálení a počet spadlých kuželek,
otvory, všech sedm vztahů na desce z pohledu od brány, bludiště se špatnou odbočkou, vzory, věže podle plánku s kostkou
navíc, velkou stavbu se dvěma a se třemi chybami, uložení a nahrání během lekce i po ní, volnou stavbu a její uložení,
žirafátko a ježky v domečku. `ContentChecks` potřebuje staveniště, Žofii, místo domečku a žirafátko na každém semínku a
projde se přes `./test.ps1 -Suite content -Seeds (1..300)`. `world-fingerprint-checks` hlídá nový otisk
`seed-N.shapes.txt` a to, že se žádný starší nezměnil. `unit-checks` vyzkouší `ShapeBoard` bez scény.

## Výkon

Tělesa jsou jednoduché sítě (nejvýš 45 na desce a 10 kuželek), sdílené pro každý tvar v rámci instance staveniště.
Žádné nové světlo ani částice. Na dálku vše schová `DistantDetails` jako jinde v údolí.

## Snímky

`shapes` (staveniště shora), `shapes-close` (sklad a Žofie u desky), `shapes-ramp` (koule mezi kuželkami),
`shapes-wall` (válec u kulatého otvoru), `shapes-board` (rohový panel s deskou od brány), `shapes-plan` (plánek věží),
`shapes-house` (domeček s ježky), `shapes-panel` (prázdný a plný průkaz) a `shapes-pet` (žirafátko za autem).

## Postup

1. **Místo a model.** `PlanShapeYard`, `InShapeYardZone`, dvůr, sklad, deska, rampa, plot, uličky, místo domečku, nový
   otisk, první `shapes-checks` a `ContentChecks`.
2. **Žofie, průkaz a stavění.** Postava s krkem jako jeřáb, panel, razítka, uložení, `ShapeBoard`, naložení a položení
   tělesa, lekce 1 a 4.
3. **Rampa a otvory.** Lekce 2 a 3.
4. **Vlevo a vpravo, vzory, plánky.** Lekce 5 až 7.
5. **Domeček ježků, žirafátko a volné stavění.**

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Zastavit na správném poli.** Pole jsou velká (4 m), stačí na nich stát kteroukoli částí auta a zlatý okraj ukazuje
  to správné. Stavění začne, až auto stojí půl vteřiny, aby se nestavělo při průjezdu.
- **Vlevo a vpravo od brány.** Deska se ukazuje vždy od brány a Žofie stojí za ní čelem k dítěti, takže by se mohlo
  plést „vlevo ode mě“ a „vlevo od Žofie“. Proto se v lekci 4 vlevo a vpravo vůbec neříká a v lekci 5 jen tehdy, když
  auto jede od brány ke Žofii; bludiště se jezdí podle strany auta, kde je to jednoznačné.
- **Kolik je pět.** V sedmé lekci se kostky počítají stáním; Žofie počítá pomalu (jedna kostka za vteřinu) a nahlas a
  kostka navíc se jen vrátí, nic se nepočítá jako chyba.
- **Přívěs.** Lekce si přívěs drží jako hodinové náměstí a záchranná stanice; když je na něm náklad jiného úkolu, Žofie
  řekne, ať ho dítě nejdřív doveze.
- **Velikost.** Je to největší z „nečtenářských“ činností; kdyby se nevešla do jednoho kroku práce, dá se postavit
  po krocích z Postupu a každý krok je hratelný sám (razítka dalších lekcí jen zatím chybějí).

## Jiné nápady, které se zvažovaly

- **Zahrádka čtyř ročních období** (prvouka). Ježek zahradník chce zahrádku: dítě vozí semínka, vodu a kompost, vidí
  semínko klíčit, růst a kvést (kořen, stonek, list, květ, plod), jezdí jako čmelák od květu ke květu, sklízí a třídí
  ovoce a zeleninu (co roste nad zemí a co pod ní) a jabloň u zahrádky prochází jarem, létem, podzimem a zimou.
- **Tržiště s korunami** (peníze). Veverka kupkyně prodává na trhu a dítě platí skutečnými českými mincemi (1, 2, 5,
  10 a 20 Kč), které vhazuje do kasičky, dokud nemá cenu; cena je jen v tečkách a číslici. Učí, že pětikoruna jsou
  pět korunek. Riziko: dvě různé měny ve hře (mince hry a koruny).
- **Hlásková pošta** (příprava na čtení) a **statek s mláďaty** z dřívějších návrhů zůstávají ve hře taky.
- **Zrcadlový domek** (souměrnost) se dá přidat jako devátá lekce staveniště: polovina domku stojí a dítě dostaví druhou
  jako v zrcadle. Pro první třídu je to spíš na konec roku, proto v návrhu zatím není.

## Co rozhodne uživatel

1. Jestli stavět kostkové staveniště, nebo jiný nápad.
2. Jméno a zvíře (žirafa jeřábnice Žofie) a mazlíček (žirafátko Kostička).
3. Jestli je v lekcích i **vlevo a vpravo** s bludištěm (doporučuju, v autě se to učí nejlépe), nebo jen předložky.
4. Jestli odměnou je **volné stavění** na desce, které se uloží (doporučuju), nebo jen mazlíček a domeček.
5. Jestli přidat devátou lekci **zrcadlový domek** (doporučuju zatím ne).

## Jak to dopadlo

Uživatel odpověděl „Postav ho“ (2026-12-08), takže platí všech pět doporučení: kostkové staveniště s osmi razítky,
žirafa jeřábnice Žofie a žirafátko Kostička, lekce vlevo a vpravo, uložené volné stavění a bez deváté lekce. Rozdíly
proti plánu:

- **Bludiště není.** Lekce vlevo a vpravo má na dvoře tři zlaté kruhy; auto do svítícího kruhu vjede a vyjede z něj
  doleva nebo doprava. Strana se posuzuje podle směru, kterým auto do kruhu vjelo, takže je to vždy levá nebo pravá
  ruka řidiče, ať auto jede odkudkoli; průjezd rovně není chyba. `shapes-checks` ověřuje stranu ve světě (`Up × směr
  jízdy`), ne v rámci dvora, který je při pohledu shora zrcadlený (`LESSONS.md`). Rohový panel ukazuje velkou šipku,
  ne ruce s rukavicí. Pak se dává těleso vlevo a vpravo od tělesa uprostřed desky, jak je vidí dítě od brány.
- **Domeček ježků** se staví na desce (Žofie zůstává za deskou a nikam nechodí) a pak stojí na parcele u silnice hned
  vedle brány, ne 100 až 300 m daleko; zlaté šipky k ní auto dovedou a ježci se nastěhují, až k nim auto dojede.
  Domeček je jednodušší: na prostřední řadě desky krychle se střechou, kvádr se střechou a válec s kuželem.
- **Pod** nedostává Žofie do krku: těleso přivezené pod to uprostřed se zasune vespod věže. Pod těleso jde vždy
  krychle, nikdy koule nebo špička kuželu. Na, pod, vedle, před a za se v lekci 4 dávají kolem válce nebo kvádru.
- **Otvory** nemají skluzavku: těleso, které pasuje, projede zdí k ježčátku, a zastavení u otvoru, kde žádné ježčátko
  nečeká, není chyba, jen blikne ten správný.
- **Vzorových sloupků** je devět, ne deset; řada jich ukazuje čtyři nebo šest a dítě doplní dvě. Sloupek, který
  nesvítí, nic nevezme a chyba to není.
- **Věže podle obrázku** nestojí na kraji dvora, ale jsou nakreslené v rohovém panelu. Kostka navíc se vrátí na přívěs
  a do pole se musí znovu přijet; mince za ten úkol pak nejsou, chyba se ale nepočítá.
- **„Otoč se ke mně“** Žofie neříká, protože strana v kruzích se počítá od směru jízdy a vlevo a vpravo na desce se
  dává až od brány.
- **Volné stavění** začíná velkým tlačítkem pod průkazem. Stavba stojí na desce, kdykoli neběží lekce; prázdný přívěs
  na poli vezme vrchní těleso zpátky. Když auto vyjede ze dvora, Žofie řekne, co na desce stojí, a hra se uloží.
- **Zvuky** říká hlas hry jako u záchranné stanice: ťuknutí, kutálení, náraz kuželek, dopad a průchod otvorem
  (`ShapeTexts.Sound`, výška v `Game.SayShapeSound`).
- **Podlaha dvora** leží na svahu: na seedech 1 až 300 našel místo do 2,5 m převýšení žádný, do 4 m 271 a do 6 m
  29 (`content-checks`). Vrstvy nátěru jsou proto 6 cm nad zemí a od sebe po 6 cm, jinak z dálky prosvítala tráva a
  rám desky se bil s poli (`LESSONS.md`).
- **Pád při ukončení.** S dvorem padal `content-checks-54` po `CONTENT_CHECKS_PASSED` asi v polovině běhů; byl to
  úklid paměti .NET uprostřed bourání Godotu, ne chyba dvora. `Game._ExitTree` teď paměť uklidí dřív, a tím skončil i
  starší dluh `balloon-checks-7421` (`LESSONS.md`, A crash at quit after the check passed).
- **Soubory:** parcela a domeček nejsou `HedgehogHouse.cs`, ale část `ShapeYard`; rampa je `ShapeRamp.cs`, zeď
  `ShapeWall.cs`, texty vlastní `ShapeTexts.cs`; model žirafátka je `GiraffeCalfModel.cs`, protože
  `CollectorPet.World.cs` by přerostl 1000 řádků. `HedgehogHouse`, uličky a obrubníky nejsou.
- **Kontroly:** `shapes-checks` projde na semínkách 1, 42 a 7421 všech osm lekcí se špatnou policí, kuželem, který
  kuželky nesrazí, tělesem, které otvorem neprojde, otvorem bez ježčátka, špatným polem desky, průjezdem rovně a
  špatnou odbočkou, sloupkem, který nesvítí, polem bez věže, kostkou navíc, domečkem se třemi a se dvěma chybami a
  návštěvou ježků; dál volnou stavbu a její uložení, lekci opuštěnou odjezdem a poškozená uložení. `unit-checks`
  zkouší pravidla desky bez scény.
- **Snímky:** `shapes`, `shapes-full`, `shapes-close`, `shapes-panel`, `shapes-store`, `shapes-ramp`, `shapes-places`,
  `shapes-posts`, `shapes-towers` a `shapes-house`; `shapes-wall`, `shapes-board`, `shapes-plan` a `shapes-pet` nejsou.
