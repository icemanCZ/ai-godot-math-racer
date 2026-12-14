# Návrh: taneční parket stonožky tanečnice Rozárky

**Stav:** hotovo (2026-12-14; uživatel „postav to“: všechna doporučení, jen vpravo je „kde drží tužku“)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti, sběrném dvoře, hodinovém náměstí,
záchranné stanici, kostkovém staveništi a zahrádce s trhem. Zase to **není kvíz**: dítě nic nevybírá ze tří odpovědí,
ale **objíždí, vozí, zrcadlí, tančí a programuje**. Celá činnost je o jediné věci, se kterou mají šestiletí největší
potíže: **vlevo a vpravo**.

Hra vlevo a vpravo už trochu učí: na dopravním hřišti se odbočuje podle Kamilova hlasu a u Žofie se vyjíždí z kruhu na
stranu, kterou řekne, a staví se těleso vlevo nebo vpravo od jiného. To všechno je ale jen **první krok**: vlevo a
vpravo od sebe, když jedu. Ve škole se v první třídě učí mnohem víc a právě to ve hře chybí:

- **levá a pravá věc podle tvaru** (bota, rukavice), aby si dítě obulo správnou botu;
- **zleva doprava** jako směr čtení a psaní a jako směr, kterým rostou čísla na číselné ose;
- **kolikátý zleva a zprava** v řadě;
- **zrcadlo**, které levou a pravou prohodí (a proč dítě píše trojku obráceně);
- **otočení**: šipka „doleva“ znamená něco jiného, když jdu k obrazovce a když od ní;
- **člověk, který stojí proti mně**: jeho pravá ruka je u mé levé;
- **pokyny za sebou**, jak je děti ve škole skládají pro robotickou včelku (programování z první třídy).

## Nápad v jedné větě

Za starým údolím je **taneční louka** s velkým dřevěným **parketem**, **botárnou**, **kouzelnou zrcadlovou bránou** a
**pódiem pro bál**. **Stonožka tanečnice Rozárka** se chystá na velký bál, ale má **dvacet nohou a boty pomíchané**,
neumí si spočítat hosty na lavičce a její malé stonožčátko se teprve učí tančit. Dítě jí v **osmi lekcích** pomůže:
objíždí balónky z té správné strany, třídí levé a pravé boty, rovná obrázky a čísla zleva doprava, posílá věci
kouzelným zrcadlem, tančí po parketu podle šipek, tančí s Rozárkou čelem k sobě a nakonec **naprogramuje stonožčátko**,
aby doťapkalo k mamince. Na bále dostane poslední razítko, za autem začne cupitat **stonožčátko Cupitko** a parket je
od té doby jeho: v noci pod autem svítí a dítě na něm může stonožčátku skládat tance.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí, a v pořadí, jak se to učí.** Nejdřív vlevo a vpravo na sobě, pak na věcech, pak v
  řadě, pak v zrcadle a po otočení a až nakonec u někoho, kdo stojí proti mně. Každá lekce staví na té předchozí.
- **Jedna kotva pro celou hru.** Jako na dopravním hřišti je **vlevo na straně srdíčka**; **vpravo je na straně
  ruky, kterou držíš tužku**. Během lekce má auto na levém zadním rohu **červený praporek se srdíčkem** a na
  pravém **žlutý praporek s tužkou**, takže je kamera za autem vidí pořád. Rohový panel ukazuje auto zezadu se stejnými
  praporky. Rozárka nosí srdíčko na levé straně těla a tužku za pravým uchem, takže i u ní se dá stranu „přečíst“.
- **Ruka a oko, ne výběr z nabídky.** Strana se objede, bota se odveze, věc se pošle zrcadlem a podívá se, co se s ní
  stalo, tanec se odjede. Že zrcadlo udělá z levé boty pravou, dítě nevybírá, ale **vidí**.
- **Nic se nečte.** Strany jsou srdíčko a tužka, pokyny jsou šipky a hlas, čísla jsou číslice do deseti s tečkami, které
  prvňáček zná. Rozárka všechno říká nahlas a zvuky říká hlas hry (`Game.SpeakSound`).
- **Chyba se netrestá.** Balónek ze špatné strany jen zhoupne, bota ve špatném regálu se vrátí na přívěs, špatný krok
  v tanci Rozárka zopakuje a stonožčátko, které narazí do květináče, se zasměje a vrátí se na start. Mince se nikdy
  neberou.
- **Výsledek zůstane.** Svítící parket, stonožčátko za autem a volné skládání tanců. A dítě si opravdu obuje správnou
  botu.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako zahrádka s trhem, lekce běží jako `MarketLesson`, razítka
  jsou jako v trhové knížce, náklad na přívěsu se neukládá (`Trailer.SetCargo`), zastavení na barevné plošce a
  nakládání stáním jsou ze staveniště a trhu a strana se posuzuje jako v Žofiiných kruzích ve světě (`Up × směr
  jízdy`), ne v rámci dvora (`LESSONS.md`, The frame of a site is mirrored as seen from above).

## Postavy

- **Stonožka tanečnice Rozárka** (`DanceRole`, `ActorIds.Dancer` hned po `Grocer`, `Last` se posune): dlouhá zelená
  stonožka s mašlí a sukýnkou, která stojí vzpřímeně na zadních nožkách a předníma rukama ukazuje. Na levé straně má
  červené srdíčko, na pravé tužku. Nožičky se jí vlní, když jde nebo tančí. Stojí na kraji parketu u botárny a
  žlutou značku má, dokud taneční průkaz nemá všech osm razítek.
- **Stonožčátko** (`CollectorPetKind.CentipedeLet`): malá stonožka s velkýma očima, deset párů nožiček, s mašličkou.
  V sedmé lekci ho dítě programuje, v osmé doťapká k mamince a od té doby **cupitá za autem** jako ostatní mazlíčci.
- **Hosté na bále**: zvířata záchranné stanice (`RescueModels`) jako prodavači na trhu: ježek, kachna, králíček a liška
  a k nim žába. Sedí na lavičce u pódia.

Jiná jména: stonožka Lola, stonožka Bětka, stonožka švadlenka Dorotka. Mazlíček stonožčátko Ťapka nebo Cupínek.

## Místo

`World.PlanDance` běží po zahrádce a trhu (`PlanMarket`) s náhodnými čísly vlastními, takže se nic, co v údolí už bylo,
nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.dance.txt`.

- **Taneční louka** je jeden dvůr asi **56 × 44 m** u silnice za starým údolím. Hledá se jako zahrádka s trhem (nejblíž
  středu vesnice, mimo silnice, řeky, písek a místa jiných plánů, s postupně volnějším povoleným převýšením a s
  volnějšími průchody jen tehdy, když přísné pravidlo nic nenašlo; obsah musí být na všech semínkách 1 až 300). Dvůr
  leží na zemi jako trh (`GroundCover`, `GroundTilt`) a rostliny ho vynechají přes `InDanceZone`.
- **Parket** uprostřed: **5 × 5 dlaždic po 4 m**, světlé a tmavé dřevo střídavě, každá dlaždice umí svítit barvou. Na
  dvou dlaždicích mohou stát **květináče**, kterým se v tanci a při programování vyhýbá.
- **Pódium** za parketem s lampiony a **velkým zrcadlem** na zadní stěně, ve kterém se auto vidí, když jede k pódiu.
- **Lavička hostů** u pódia: pět židliček v řadě, před nimi na zemi **namalované stopy**, kde má auto stát čelem k
  lavičce.
- **Botárna**: domeček s pultem a policí pomíchaných bot. Vedle ní **dva regály**: červený se srdíčkem (levé) a žlutý s
  tužkou (pravé), a mezi nimi **koš s ponožkou** na věci, které jsou na obě strany.
- **Balónková dráha** podél jedné strany dvora: šest kuželů s balónky.
- **Číselný plot** podél druhé strany: jedenáct sloupků s cedulkami 0 až 10, před plotem namalované stopy čelem k plotu.
  Vedle něj **čtyři stojany na obrázky** příběhu.
- **Zrcadlová brána**: oblouk s lesklou blánou, kterou se projíždí jako myčkou. Co je na přívěsu, když auto bránou
  projede, se **zrcadlově obrátí**.

## Jak se posuzuje strana

Hra nikdy nepočítá vlevo a vpravo podle obrazovky ani podle dvora, ale vždy ve světě a vždy z pohledu toho, o koho jde:

- **Strana auta**: kde leží věc vzhledem ke směru jízdy (`Up × směr`), jako v Žofiiných kruzích.
- **Odbočení na dlaždici**: ze směru, kterým auto na dlaždici vjelo, a směru, kterým z ní vyjelo.
- **Řada** (plot, lavička, obrázky) se počítá zleva tak, jak ji vidí ten, kdo stojí na namalovaných stopách čelem k ní.
  Lekce s řadou chce, aby auto stálo na stopách nebo jelo podél řady čelem k ní (do 60°); jinak Rozárka řekne
  „Postav se čelem k lavičce“ a panel ukáže stopy.
- **Rozárka a stonožčátko** mají vlevo a vpravo podle toho, kam se dívají; srdíčko na jejich levém boku to ukazuje.

Všechno to jsou čisté funkce v `Sides` (bez scény), které zkouší `unit-checks` i na zrcadleném rámu dvora.

## Lekce

Taneční průkaz (`GameState.DanceStatus` 52, `GameUi.DancePanel`) má **osm razítek**. Lekce se otevírají postupně, další
až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou fajfkou (`UiIntent.DanceLesson`) a skončí, když auto
vyjede ze dvora bez úkolu nebo se nahraje hra. V rohovém panelu je vždy obrázek toho, co se má udělat, a auto má
praporky srdíčka a tužky.

1. **Srdíčko a tužka** (vlevo a vpravo od sebe). Rozárka ukáže na panelu auto zezadu a řekne: „Tady máš srdíčko, to je
   vlevo. Tady ruka, která drží tužku, to je vpravo.“ Na balónkové dráze pak říká, z které strany má balónek zůstat:
   „Balónek ať je na straně srdíčka.“ Projede-li auto správně, balónek se uvolní a odletí k pódiu; ze špatné strany
   se jen zhoupne a Rozárka řekne „To byla tužka. Srdíčko je tady,“ a praporek srdíčka na autě zabliká. První tři
   kužely bliká praporek správné strany sám, pak už ne. Ve druhé půlce **slalom**: dva kužely za sebou, „srdíčko,
   tužka“.
2. **Levá a pravá bota** (tvar věci). Stání u pultu botárny naloží na přívěs jednu botu, velkou, aby byl vidět její
   tvar. Panel ukáže **dvě bosé nohy shora**, jak se dítě dívá na své nohy, a botu nad nimi: palec u nohy je uvnitř,
   bota se ohýbá k druhé noze. Dítě botu odveze k regálu se srdíčkem, nebo s tužkou. Nejdřív Rozárka botu ukáže na
   správné noze, pak už ne. Pak **rukavice** (palec je uvnitř), a mezi nimi občas **ponožka** nebo **čepice**, které
   jdou do koše s ponožkou: „Ponožka je na obě nohy!“ Bota ve špatném regálu se vrátí na přívěs, Rozárka ji přiloží k
   noze a ukáže, proč nesedí. Na konci si Rozárka obuje pět párů a počítá po dvou: „dva, čtyři, šest, osm, deset.“
3. **V řadě** (zleva doprava a kolikátý). Tři části:
   - **Příběh**: na čtyřech stojanech jsou obrázky (semínko, klíček, květ, jablko; vajíčko, kuřátko, slepička, hnízdo).
     Dítě je „přečte“: jede podél stojanů od levého a u každého zastaví; Rozárka obrázek vypráví. Obrázek přeskočený
     nebo zprava jen nezazní. „Obrázky se čtou zleva doprava, jako knížka.“
   - **Číselný plot**: na plotě chybějí dvě nebo tři cedulky. Cedulka se naloží u botárny a dítě ji přiveze na její
     místo; „Čísla rostou doprava.“ Na špatném místě Rozárka cedulku přiloží, řekne sousední čísla a vrátí ji.
   - **Kolikátý**: na lavičce sedí pět hostů. Dítě stojí na stopách čelem k lavičce a Rozárka chce „Dej mašli
     **třetímu zleva**.“ Dítě přijede před židličku a stojí; panel ukazuje lavičku a ruku, která počítá tečkami od té
     správné strany. Nejdřív jen zleva, pak i **zprava**.
4. **Kouzelné zrcadlo** (zrcadlo prohodí stranu). Rozárka dá na přívěs levou botu a řekne „Potřebuju k ní pravou.“
   Dítě projede zrcadlovou bránou a bota na přívěsu je **pravá**. Pak tři úkoly, kde dítě samo rozhodne, jestli bránou
   jet:
   - **pár bot**: Rozárka má jednu botu, dítě veze stejnou z pultu, a pár je, jen když projede zrcadlem;
   - **motýl**: na pódiu je motýl s jedním křídlem, dítě veze křídlo a druhé musí být zrcadlové;
   - **obrácená čísla**: cedulky číselného plotu přijedou někdy **obrácené** (Ɛ místo 3, obrácená sedmička) a dítě je
     buď zrcadlem otočí, nebo veze rovnou na plot. Obrácená cedulka na plotě se jen zatřese. To je přesně chyba, kterou
     prvňáčci dělají při psaní číslic.

   Ve velkém zrcadle za pódiem se auto vidí; Rozárka ukáže, že praporek se srdíčkem je v zrcadle **na druhé straně**.
5. **Taneční kroky** (šipky po otočení). Na panelu je **pásek tanečních karet**, který se čte zleva doprava: šipka
   rovně, šipka na stranu srdíčka a šipka na stranu tužky. Auto začne na zlaté dlaždici a jede z dlaždice na
   dlaždici; na každé dlaždici, kde karta říká otočit, musí zahnout na tu stranu. Rozárka kartu řekne a dlaždice, na
   kterou má auto vjet, svítí. Karty jsou vždy z pohledu auta, takže když tanec vede **zpátky ke kameře**, je doleva
   pořád na straně srdíčka, i když to na obrazovce vypadá obráceně. Nejdřív tři karty, pak pět a nakonec sedm a bez
   svítící dlaždice. Špatný krok: dlaždice zčervená, Rozárka kartu zopakuje a auto vjede znovu.
6. **Čelem k sobě** (strany toho, kdo stojí proti mně). Rozárka stojí na parketu **zády k autu**: její srdíčko i
   praporek auta jsou na stejné straně. Řekne „Podej mi botu do pravé ruky“ a dítě přijede k její ruce. Pak se Rozárka
   **otočí čelem** a srdíčko je teď na druhé straně obrazovky: „Teď se dívám na tebe. Moje pravá ruka je u tvé levé.“
   Dítě znovu podává do ruky, kterou řekne. Ve druhé půlce **tanec v zrcadle**: Rozárka tančí proti autu a říká „Krok
   na stranu mého srdíčka“; dítě jede na tu dlaždici, kam se Rozárka posunula, a slyší, že **jeho** strana je ta
   druhá. Po třech chybách v jednom úkolu se Rozárka otočí zády (strany se zase shodují) a úkol projde bez mincí, aby
   dítě nezůstalo trčet.
7. **Stonožčátko programuje** (pokyny za sebou). Auto stojí na kraji parketu a panel se zvětší na celou obrazovku:
   nahoře parket shora se stonožčátkem a kytičkou (nebo maminkou), dole pásek karet a tři velká tlačítka (rovně, na
   stranu srdíčka, na stranu tužky), zpět a zelené „Jdi!“. Dítě ťukáním skládá karty zleva doprava a stonožčátko je pak
   odťapká po dlaždicích; otáčí se na místě, jako robotická včelka ve škole. Narazí-li do květináče nebo vyjde z
   parketu, zasměje se a vrátí na start a karty zůstanou, aby se daly opravit. Nejdřív se stonožčátko dívá **od dítěte**
   (strany se shodují), pak **k dítěti** (jeho srdíčko je na druhé straně, stejně jako u Rozárky čelem) a nakonec
   cestu mezi dvěma květináči. Úkol je hotový, když stonožčátko dojde; počet pokusů se nepočítá.
8. **Velký bál** (všechno dohromady). Hosté přicházejí a Rozárka chce: posadit hosta na místo „druhé zprava“,
   přivézt jí poslední pár bot ze zrcadla, zatančit pásek pěti karet a nakonec, čelem k ní, krok na stranu jejího
   srdíčka. Pak dítě naprogramuje stonožčátko k mamince přes celý parket. Bez zlatých dlaždic a bez blikajícího
   praporku. S nejvýš dvěma chybami dostane dítě poslední razítko, parket se rozsvítí všemi barvami, hosté tleskají
   (hlas hry) a **stonožčátko Cupitko** přiběhne k autu.

Které strany, boty, obrázky, čísla, hosté, pásky karet a cesty lekce dávají, losuje semínko hry a číslo pokusu
(`DanceRules`), takže se lekce při opakování liší a stejný úkol nikdy nedá dvakrát za sebou; každá vylosovaná cesta
stonožčátka jde projít a žádný tanec nevede z parketu ani do květináče.

## Odměny

- 2 mince hry za každý úkol hotový napoprvé a 10 za razítko lekce (`DancePlans`); opakovaná lekce dává jen mince za
  úkoly napoprvé, jako na staveništi a na trhu;
- za celý průkaz **stonožčátko Cupitko** (mazlíček v údolí);
- **svítící parket**: po celém průkazu se pod autem na parketu rozsvěcují dlaždice barvami, v noci víc;
- **volné tance**: tlačítko pod průkazem otevře panel sedmé lekce bez úkolu; dítě skládá pásek až dvanácti karet a
  stonožčátko (teď už mazlíček, přiběhne z auta) ho odtančí po parketu. Poslední složený tanec se uloží.

## Otázky

Žádné. Taneční louka nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `DanceLesson` (jako
`MarketLesson`), který si přívěs drží (`DanceUsesTrailer` drží ostatní úkoly s přívěsem stranou a lekce skončí, když
začne jiný úkol s přívěsem). Ve hře pro dva lekci vede auto, které ji začalo, a je v `LeadBusy`.

## Uložení

`SaveData.Dance`: `Stamps` (osm pravdivostních hodnot) a `Program` (poslední volný tanec: nejvýš dvanáct karet, každá
jedna ze tří). Rozjetá lekce se neukládá: po nahrání začne znovu, jako na staveništi a na trhu. Pravidlo
`HasInvalidDance` v `OutlandRules`: osm hodnot, razítko lekce jen s razítky lekcí před ní, program jen se všemi
razítky, nejvýš dvanáct karet a jen známé karty. Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v
`LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdným průkazem. `SaveStore` ani `SaveDataV4` se nemění a
verze uložené hry zůstává 5.

## Kód

- `Valley`: `DanceSite.cs` (hledání dvora) a `World.Dance.cs` (plánování, `InDanceZone`, stavba).
- `Buildings`: `DanceYard.cs` (dvůr, parket se svítícími dlaždicemi, pódium, lavička, plot, stojany, balónková dráha),
  `ShoeShop.cs` (botárna, regály, koš, boty a rukavice stavěné kódem s levou i pravou podobou), `MirrorGate.cs`
  (brána a obracení nákladu), `DancePlans.cs` (rozměry, mince, obrázky příběhů).
- `Tasks`: `DanceLesson.cs` (běh bez uzlů scény: úkol, chyby, razítko), `DanceRules.cs` (losování) a `Sides.cs` (čisté
  funkce: strana bodu vůči směru, odbočení z vjezdu a výjezdu, kolikátý zleva a zprava při pohledu odněkud, zrcadlo,
  běh programu po mřížce), takže se dá vyzkoušet bez scény.
- `Characters`: `DanceRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, stonožka s vlnícími se nožičkami v
  `CharacterCatalog.cs` (model ve vlastním `CentipedeModel.cs`), stonožčátko v `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.Dance.cs` (tenký: panel, začátek a konec lekce, odměny), systém `dance` v `Game.Systems.cs`, panel v
  `Game.Panels.cs`, tlačítka (lekce, karty programu, zpět, jdi, volný tanec) v `UiIntent.cs` a `Game.Intents.cs`, texty
  ve vlastním `DanceTexts.cs`, praporky auta zavěšené v `HandLeadTo`.
- `Ui`: `GameUi.Dance.cs` (průkaz, rohový panel, panel programu) a `DancePicture.cs` (auto zezadu s praporky, bosé
  nohy shora, boty, rukavice, řada s počítající rukou, karty se šipkami, parket shora jako vektorové obrázky).

## Kontroly

`dance-checks` projde louku vstupy samotné hry na jednom semínku: rozhovor s Rozárkou, průkaz, každou lekci se správným
i špatným krokem (balónek ze špatné strany, bota ve špatném regálu, ponožka v regálu, obrázek přeskočený, cedulka na
špatném místě, mašle špatnému hostu, pár bez zrcadla, obrácená cedulka na plotě, špatné odbočení, ruka čelem k sobě,
tři chyby a otočení zády, program do květináče: nic se nebere, žádné mince hry dolů), bál se dvěma a se třemi chybami,
uložení a nahrání během lekce i po ní, volný tanec a jeho uložení, stonožčátko a poškozená uložení. Strany zkouší ve
světě, auto jede vlastní fyzikou od jižní i od severní strany dvora, aby zrcadlený rám dvora nemohl stranu převrátit.
`ContentChecks` potřebuje dvůr, Rozárku a stonožčátko na každém semínku a projde se přes
`./test.ps1 -Suite content -Seeds (1..300)`. `world-fingerprint-checks` hlídá nový otisk `seed-N.dance.txt` a to, že se
žádný starší nezměnil. `unit-checks` vyzkouší `Sides` a `DanceRules` bez scény.

## Výkon

Parket je jedna síť s barvou na vrcholech (svítící dlaždice mění barvu, žádné světlo). Velké zrcadlo nic neodráží
doopravdy: za sklem jede **zrcadlová kopie auta** (model se zápornou škálou), jen když je auto na parketu; žádný
`SubViewport` ani `ReflectionProbe`. Nožičky stonožek jsou krátké válce, které se kývají v jedné smyčce. Na dálku vše
schová `DistantDetails` jako jinde v údolí.

## Snímky

`dance` (dvůr shora), `dance-full` (s hosty a lampiony), `dance-close` (Rozárka), `dance-panel` (prázdný a plný
průkaz), `dance-flags` (auto zezadu s praporky), `dance-balloons`, `dance-shoes` (regály a panel s nohama),
`dance-row` (lavička a plot), `dance-mirror` (brána a auto ve velkém zrcadle), `dance-steps` (parket s páskem karet),
`dance-face` (Rozárka čelem), `dance-program` (panel programu) a `dance-night` (svítící parket).

## Postup

1. **Místo a model.** `PlanDance`, `InDanceZone`, parket, pódium, botárna, plot, lavička, brána, nový otisk, první
   `dance-checks` a `ContentChecks` na semínkách 1 až 300.
2. **Rozárka, průkaz a strany.** Postava, panel, razítka, uložení, `Sides`, praporky auta, lekce 1 a 2.
3. **Řada a zrcadlo.** Lekce 3 a 4, obracení nákladu a zrcadlová kopie auta.
4. **Parket.** Svítící dlaždice, lekce 5 a 6.
5. **Program, bál, stonožčátko a volné tance.** Lekce 7 a 8.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Čelem k sobě je těžké.** Mnoho dětí zvládne strany člověka naproti až ve druhé třídě. Proto je to až šestá lekce,
  Rozárka nosí srdíčko, nejdřív stojí zády a po třech chybách se zády zase otočí, aby lekce šla dokončit. Kdyby to
  bylo pořád moc, dá se lekce 6 vynechat a bál ji nechce.
- **Zleva u řady závisí na tom, odkud se díváš.** Proto namalované stopy, panel kreslený z nich a lekce, která čeká,
  než auto stojí čelem k řadě.
- **Zrcadlo a záporná škála.** Godot u modelu se zápornou škálou otáčí strany trojúhelníků; boty, rukavice a cedulky
  se proto staví kódem rovnou v levé i pravé podobě a zrcadlová kopie auta se ověří na snímku `dance-mirror`. Kdyby
  kopie vypadala špatně, zrcadlo na pódiu bude jen lesklé a Rozárka ukáže stranu na panelu.
- **Ťukání karet.** Tlačítka jsou velká (jako tleskání a mince na trhu), pásek má nejvýš osm karet v lekcích a dvanáct
  ve volném tanci a karta se dá vzít zpět.
- **Stejné jako jinde.** Balónková dráha připomíná Žofiiny kruhy; tady se ale jede kolem věci, ne ven z kruhu, a je to
  jen první lekce, která připomene kotvu srdíčka a tužky.
- **Velikost.** Je to stejně velké jako trh. Každý krok z Postupu je hratelný sám (razítka dalších lekcí jen zatím
  chybějí), takže se dá stavět po částech.

## Jiné nápady, které se zvažovaly

- **Pouť** (kolotoč, střelnice „druhá kachna zleva“, zrcadlové bludiště, autodrom). Pestré, ale každá atrakce je jiný
  model a příběh drží slaběji než Rozárčin bál.
- **Přístav s levobokem a pravobokem** (červené světlo vlevo, zelené vpravo, lodě se míjejí levými boky). Pěkné, ale
  loď Albatros a přívoz už ve hře jsou a pravidla lodí jsou pro prvňáčka moc.
- **Krab, který chodí bokem**, na pláži u mušlí: chůze doleva a doprava bez otáčení. Dobré na jednu lekci, ne na osm.
- **Hasičská zbrojnice** (hadice doleva, doprava, žebřík na kolikáté okno zleva). Podobné, ale bez zrcadla a bot.

## Co rozhodne uživatel

1. Jestli stavět taneční louku, nebo jiný nápad (doporučuju louku: vlevo a vpravo jsou v ní ve všech sedmi podobách,
   které se v první třídě učí, a botu si dítě obouvá každý den).
2. Jméno a zvíře (stonožka tanečnice Rozárka) a mazlíček (stonožčátko Cupitko).
3. Jestli je kotva **srdíčko vlevo a tužka vpravo** s praporky na autě (uživatel: vpravo je ruka, která drží tužku),
   nebo jiná (červená mašle na levé straně).
4. Jestli je v lekcích **čelem k sobě** (lekce 6, doporučuju s podporou popsanou v Rizicích), nebo jen sedm lekcí.
5. Jestli je v lekcích **programování stonožčátka** (lekce 7 a volné tance, doporučuju; ve škole se to s robotickou
   včelkou dělá od první třídy), nebo jen jízda.

## Jak to dopadlo

Postaveno podle doporučení všech pěti bodů; vpravo je „kde se drží tužka“, vlevo srdíčko. Hra se od návrhu liší takto:

- **Kamera** jede vždy za autem, takže auto i dítě se dívají stejným směrem. Záměna „vlevo na obrazovce“ a „vlevo auta“
  se proto ukáže jen na mapce parketu v panelu (auto otočené k dítěti) a v lekci čelem k sobě.
- **Rozárka stojí vpravo od brány** (strana tužky) se stonožčátkem a balónkovou dráhou; botárna, regály a zrcadlová
  brána jsou vlevo (strana srdíčka). Na sloupcích brány je srdíčko vlevo a tužka vpravo, jak je vidí auto, které vjíždí.
- **Číselný plot** je řada šesti cedulek přes zadní konec dvora (počítá se zleva), ne jedenáct sloupků; vedle ní pět
  židliček hostů. Příběhy jsou tři, každý o čtyřech obrázcích.
- **Regály** jsou tři: srdíčko, tužka a koš na věci na obě strany (ponožka, čepice).
- **Čelem k sobě:** Rozárka se při úkolu přesune na dlaždici parketu čelem k autu a po lekci se vrátí k bráně. Po
  třech chybách v jednom úkolu se otočí zády k autu, aby se strany shodovaly.
- **Stonožčátko** chodí, když je panel zavřený: zelené „jeď“ panel zavře a postaví auto, ať se dítě dívá. Panel zavřený
  křížkem pás odloží a další rozhovor s Rozárkou ho otevře znovu; ve volném tanci křížek tanec ukončí a pás uloží.
- **Přívěs** se zapřáhne ke každé lekci kromě volných tanců (nese botu, obrázek nebo cedulku) a po lekci zůstane.
- **Odměna:** první razítko lekce dá 10 mincí, velkého bálu 15 (jen s nejvýš dvěma chybami); úkol dá 2, v opakované
  lekci 1.
  Osm razítek přinese stonožčátko Cupitko a prapor se srdíčkem u brány; motýl na pódiu má po zrcadlové lekci obě
  křídla.
- **Uložení:** `SaveData.Dance` má `Stamps` a `Program` (pás volného tance). Lekce rozjetá se neukládá.
- Lekce začíná `UiIntent.DanceLesson`; karty pásu jsou `DanceCard`, `DanceCardBack` a `DanceGo`. Pravidla bez scény
  jsou `Sides`, `DanceRules` a `DanceLesson`, texty `DanceTexts`, hra `Game.Dance` a `Game.DanceEvents`. Kontroly
  `dance-checks` (lekce projeté přes vstupy hry, uložení, staré uložení bez louky, odmítnutá poškozená uložení),
  `DanceUnitChecks` v `unit-checks`, otisk `seed-N.dance.txt` a `content-checks` na semínkách 1 až 300. Snímky
  `dance`, `dance-full`, `dance-close`, `dance-panel`, `dance-balloons`, `dance-shoes`, `dance-row`, `dance-mirror`,
  `dance-steps`, `dance-face`, `dance-strip` a `dance-walk`.
