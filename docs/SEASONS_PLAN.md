# Návrh: Kolo roku plšice Matyldy

**Stav:** hotovo (2026-12-14; uživatel „Postav ho“: všechna doporučení)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti, sběrném dvoře, hodinovém náměstí,
záchranné stanici, kostkovém staveništi, zahrádce s trhem a taneční louce. Zase to **není kvíz**: dítě nic nevybírá ze
tří odpovědí, ale **vozí, obléká, schovává, pozoruje a objíždí**.

Celá činnost je o **čase v přírodě**, jak ho učí prvouka v první třídě a jak ho ve hře ještě nikdo neučil:

- **čtyři roční období** a co se v nich děje (sníh, kvetoucí sněženky, jahody, padající listí);
- **pořadí a koloběh**: po zimě je zase jaro, co bylo před létem, co přijde po podzimu;
- **změny v přírodě**: strom během roku, co dělají zvířata v zimě (spí, odletí, mají zásoby, potřebují krmítko);
- **počasí** a jeho značky (slunce, mraky, déšť, vítr, bouřka, sníh), teplo a zima;
- **oblékání podle počasí**, což dítě každé ráno dělá samo;
- **dny v týdnu**: pořadí, včera, dnes, zítra, pracovní dny a víkend.

Části dne a denní režim už učí hodinové náměstí (lekce Můj den), proto tu nejsou. Zahrádka s trhem učí, jak roste
rostlina; tady se rostliny jen mění s ročním obdobím.

## Nápad v jedné větě

Za starým údolím je **Kolo roku**: kulatá zahrada rozdělená na **čtyři čtvrtě**, ve kterých je pořád jedno roční
období (zasněžená zima, kvetoucí jaro, zlaté léto, barevný podzim), kolem nich **okružní cesta se čtyřmi branami** a
uprostřed **Strom roku**, který se oblékne do toho období, ve kterém zrovna je auto. Hospodyní zahrady je **plšice
Matylda**. Plši spí celou zimu, a tak Matylda **ještě nikdy neviděla sníh** a neví, co se v zimě dělá. Dítě jí v
**osmi lekcích** ukáže celý rok: roztřídí věci do období, objede kolo roku, pomůže stromu a zvířátkům, pozoruje
počasí, obleče jejího synka a naučí ho dny v týdnu. Na konci Matylda poprvé vydrží vzhůru celý rok, uvidí sníh a za
autem začne cupitat **plšík Hajánek**.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Roční období, změny v přírodě, počasí, oblékání a dny v týdnu jsou v každém
  školním vzdělávacím programu první třídy (prvouka, Lidé a čas a Rozmanitost přírody).
- **Čas se dá objet.** Rok je kolo, které má auto pod koly: jaro, léto, podzim a zima jsou čtvrtě, které jdou po sobě,
  a za zimou je zase jaro. Pořadí si dítě odjezdí, nemusí si ho pamatovat jako říkanku.
- **Chyba je vidět, ne trestaná.** Sněhulák odvezený do léta roztaje v kaluž, sněženka v létě uvadne, plšík v
  sandálech v zimě drkotá zuby a v kulichu v létě se potí. Matylda se zasměje, vysvětlí to a věc se vrátí na přívěs.
  Mince se nikdy neberou.
- **Nic se nečte.** Roční období mají čtyři značky (sněženka, sluníčko s jahodou, javorový list, vločka), počasí má
  obrázky jako v televizi, dny v týdnu mají barvu a tečky od jedné do sedmi. Matylda všechno říká nahlas a zvuky říká
  hlas hry (`Game.SpeakSound`).
- **Výsledek zůstane.** Zahrada žije pořád: v zimní čtvrti sněží, v podzimní padá listí, Strom roku se mění. Za celý
  kalendář plšík za autem a (podle rozhodnutí uživatele) roční období celého údolí.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako taneční louka, lekce běží jako `DanceLesson` a
  `MarketLesson`, razítka jsou jako v tanečním průkazu, náklad na přívěsu se neukládá (`Trailer.SetCargo`), stání na
  plošce a nakládání stáním jsou ze staveniště a trhu, pás karet je z tanečních kroků a počasí je to, co už umí
  `Weather` (jasno, déšť, vítr, bouřka).

## Postavy

- **Plšice Matylda** (`SeasonsRole`, `ActorIds.Dormouse` hned po `Dancer`, `Last` se posune): šedohnědá plšice s
  velkýma černýma očima, huňatým ocasem, zástěrou a pletenou čepicí, kterou si pořád zapomíná. Stojí u svého **dutého
  stromu** u brány a žlutou značku má, dokud kalendář roku nemá všech osm razítek. Občas zívne.
- **Plšík Hajánek** (`CollectorPetKind.DormouseKit`): malý plšík s ocáskem větším než on sám. V lekci oblékání se
  obléká, v lekci týdne chodí do školy. Za celý kalendář **cupitá za autem** jako ostatní mazlíčci.
- **Zvířátka na zimu** v lekci 4: ježek, vlaštovka, čáp, srnka, sýkorka, zajíc a žába, postavené z jednoduchých tvarů
  jako zvířata záchranné stanice (`RescueModels`).

Jiná jména: plšice Pospíšilka, plšice Bětuška. Mazlíček plšík Chrupínek nebo Spinkáček. Veverka (Oříška ze stop hajné)
a medvědice (hajná Božena) už ve hře jsou, proto plch: „spí jako plch“ zná každé dítě.

## Místo

`World.PlanSeasons` běží po taneční louce (`PlanDance`) s náhodnými čísly vlastními, takže se nic, co v údolí už bylo,
nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.seasons.txt`.

- **Kolo roku** je jeden dvůr asi **56 × 56 m** u silnice za starým údolím. Hledá se jako taneční louka (nejblíž
  středu vesnice, mimo silnice, řeky, písek a místa jiných plánů, s postupně volnějším povoleným převýšením a s
  volnějšími průchody jen tehdy, když přísné pravidlo nic nenašlo; obsah musí být na všech semínkách 1 až 300). Dvůr
  leží na zemi (`GroundCover`, `GroundTilt`) a rostliny ho vynechají přes `InSeasonsZone`.
- **Strom roku** uprostřed na nízkém kulatém pahorku: velká jabloň, jejíž koruna má čtyři podoby (jaro: bílé květy a
  budka; léto: zelené listí a červená jablíčka; podzim: oranžové a žluté listí, které padá; zima: holé větve se
  sněhem a krmítko). Pod ním **hromádka listí** pro ježka a **dutina** ve kmeni.
- **Čtyři čtvrtě** kolem stromu (vnitřek kruhu asi do 16 m), každá s barvou země a věcmi svého období:
  - **jaro**: světle zelená tráva, sněženky, tulipány, ptačí budka, hnízdo s vajíčky, kraslice na proutku;
  - **léto**: žlutozelená louka, jahodový záhon, slunečnice, brouzdaliště, slunečník;
  - **podzim**: hnědá země s listím, dýně, houby, drak na tyči, jablka v bedýnce;
  - **zima**: bílá země, sněhulák, sáňky na malém kopečku, zamrzlá kaluž, krmelec.
- **Okružní cesta** asi 4 m široká kolem čtvrtí (do 20 m od stromu) s **namalovanými šipkami** ve směru roku. Na
  hranici čtvrtí stojí **čtyři brány roku** (oblouk ze sněženek, ze slunečnic, z listí a z rampouchů); průjezd branou
  začne další období a Strom roku se přestrojí.
- V rozích dvora mimo kruh: **dutý strom Matyldy** s košem roku (věci k roztřídění), **šatník** (domeček s věšáky
  oblečení), **budka počasí** (bílá meteorologická budka, korouhvička, srážkoměr, velký teploměr a **tabule počasí** se
  šesti ploškami) a **jižní brána** pro tažné ptáky (vrátka ve plotě s obrázkem slunce za kopcem).
- Podél zadního plotu **ulička týdne**: sedm domečků v oblouku, každý své barvy a s tečkami jedna až sedm nad
  dveřmi. Pět domečků má na dveřích školní aktovku, sobota a neděle houpací síť a vlaječky. Od neděle vede krátká
  cestička zpátky k pondělí, takže i týden je kolo.

## Jak se posuzuje období a směr

Čtvrť, ve které auto je, se počítá ve světě podle úhlu kolem středu stromu, nikdy v rámci dvora. **Směr roku** je po
směru hodinových ručiček při pohledu shora, jako na hodinovém náměstí; rám dvora je při pohledu shora zrcadlený
(`LESSONS.md`, The frame of a site is mirrored as seen from above), proto se směr počítá ve světě (`Up × směr jízdy`)
a kontrola ho zkouší od obou stran dvora. Všechno jsou čisté funkce v `Calendar` (bez scény): čtvrť podle bodu,
další a předchozí období, další a předchozí den, kolik dní do, kam patří věc, co se hodí na jaké počasí a kde zvíře
tráví zimu.

## Lekce

Kalendář roku (`GameState.SeasonsStatus` 53, `GameUi.SeasonsPanel`) je kolo se čtyřmi čtvrtěmi a **osmi razítky**.
Lekce se otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou fajfkou
(`UiIntent.SeasonsLesson`) a skončí, když auto vyjede ze dvora bez úkolu nebo se nahraje hra. V rohovém panelu je
vždy obrázek toho, co se má udělat.

1. **Čtyři zahrádky** (poznat roční období). Matylda dítě provede: auto jede kolem kruhu, v každé čtvrti zastaví a
   Matylda řekne „Tohle je zima. Tady je sníh a mráz.“, panel ukáže značku období a Strom roku se přestrojí. Pak
   **koš roku**: stáním u dutého stromu se na přívěs naloží jedna věc (sáňky, malý sněhulák, brusle, jahody, kornout
   zmrzliny, kyblíček s lopatkou, drak, dýně, hříbek, sněženka, kraslice, kuřátko, vánoční stromeček) a dítě ji
   odveze do čtvrti, kam patří. Ve špatné čtvrti se věc **projeví**: sněhulák roztaje, sněženka uvadne, zmrzlina
   zmrzne na kámen, drak spadne do trávy (v létě nefouká). Matylda řekne proč a věc se vrátí na přívěs. Věci jsou
   vybrané tak, aby patřily jen do jednoho období.
2. **Kolo roku** (pořadí a koloběh). Auto stojí v jedné čtvrti a Matylda se ptá: „Teď je léto. Co přijde potom?“ Dítě
   jede po šipkách branou do další čtvrti. Pak obráceně: „Co bylo před jarem?“ a jede se proti šipkám (Matylda
   řekne „jedeme zpátky v čase“ a šipky na cestě zblednou). Potom **celé kolo**: auto objede rok a Strom roku se
   čtyřikrát přestrojí, Matylda zpívá „jaro, léto, podzim, zima“ a za zimou zase jaro. Nakonec **pás čtyř karet** se
   značkami období (jako taneční pás), kde jedna chybí; dítě do chybějící čtvrti dojede.
3. **Strom celý rok** (změny v přírodě). Strom má v každém období svou práci, kterou dítě udělá: na jaře **pověsí
   budku** (odveze ji ze dvora pod strom a sýkorka do ní vletí), v létě **česá jablíčka** (stání pod korunou je setřese
   na přívěs a dítě je odveze do bedýnky), na podzim **hrabe listí** (projede hromádkami a přívěs se plní listím pro
   ježka) a v zimě **sype do krmítka**. Potom panel ukáže čtyři obrázky stromu pomíchané a dítě je seřadí na
   pásu ťukáním, od jara do zimy; Strom roku je pak předvede po sobě.
4. **Zvířátka v zimě** (kdo spí, kdo odletí, kdo zůstane). Na podzim se zvířátka chystají na zimu a dítě každé
   odveze tam, kde zimu přečká: **ježek** pod hromádku listí, **žába** do bahna pod zamrzlou kaluží, **vlaštovka** a
   **čáp** k jižní bráně (odletí přes kopec do teplých krajin), **srnka** a **zajíc** ke krmelci a **sýkorka** ke
   krmítku na Stromu roku. Matylda sama se schová do dutiny („a já spím jako plch“) a z dutiny je slyšet chrápání.
   Špatné místo: ježek u jižní brány smutně řekne „já létat neumím“, vlaštovka pod listím „tady je mi zima“. Na konci
   dítě objede kolo do jara a **všechno se vrátí**: ptáci přiletí branou zpátky, ježek a Matylda se probudí.
5. **Počasí** (značky počasí, teplo a zima). U budky počasí Matylda zamíchá počasí nad údolím (`Weather`: jasno,
   déšť, vítr, bouřka; mraky jsou zatažené jasno a sníh padá jen v zimní čtvrti) a dítě ho **zapíše**: dojede na
   plošku tabule s tou značkou a stojí. Pak **teploměr na přívěsu**: velký sloupec, který v zimní čtvrti klesne k
   modré vločce a v létě vystoupá k červenému sluníčku; Matylda chce „Najdi, kde je největší teplo“ a „Kde je
   nejvíc zima?“. Nakonec **korouhvička a drak**: když fouká vítr, drak na přívěsu letí, a dítě má s drakem objet
   podzimní čtvrť, dokud vítr nepřestane.
6. **Oblékni Hajánka** (oblečení podle počasí). Hajánek jde ven a Matylda řekne kam: do zimy, do deště na podzim, do
   letního sluníčka nebo do jarní přeháňky. Panel ukáže Hajánka s prázdnými místy (hlava, krk, ruce, tělo, nohy) a
   dítě vozí ze šatníku jednu věc po druhé (kulich, šála, palčáky, zimní bunda, sněhule; kšiltovka, tričko, kraťasy,
   sandály, sluneční brýle; pláštěnka, holínky, deštník; lehká bunda, tepláky, tenisky). Hajánek se obléká přímo ve
   dvoře. Nehodící se věc je vidět: v sandálech v zimě drkotá zuby a nožky mu zmodrají, v kulichu v létě se potí,
   v kraťasech v dešti je mokrý. Věc se vrátí na přívěs. Hotovo, když má Hajánek na každém místě něco, co se hodí.
7. **Týden** (dny v týdnu). Hajánek chodí do školy. Matylda vypráví týden a auto jede uličkou týdne od pondělí do
   neděle; každý domeček zazvoní a řekne svůj den, a domečky s aktovkou řeknou „škola“, sobota a neděle „hurá,
   jsme doma“. Pak úkoly: „Dnes je úterý. Kam pojedeš zítra?“, „Kde jsme byli včera?“, „Kolik dní je do soboty?“
   (dítě jede a domečky cestou počítají nahlas), „Kam se jde po neděli?“ (cestičkou zpátky k pondělí) a „Odvez
   aktovku do všech školních dnů“. Domečky mají barvu a tečky, takže je dítě pozná i bez jmen.
8. **Velký rok** (všechno dohromady). Matylda se rozhodne, že tentokrát zimu nepřespí. Auto objede celý rok a v
   každém období udělá jednu věc: na jaře přiveze věc z koše roku, v létě obleče Hajánka, na podzim odveze zvířátko
   na zimu a zapíše počasí, v zimě nasype do krmítka a odpoví, co přijde po zimě. Mezi tím jeden úkol z uličky týdne.
   Bez blikajících míst a bez nápovědy. S nejvýš dvěma chybami dostane dítě poslední razítko, v zimní čtvrti
   **začne opravdu hustě sněžit**, Matylda poprvé v životě vidí sníh, postaví s dítětem sněhuláka a **plšík Hajánek**
   přiběhne k autu.

Které věci, zvířátka, počasí, oblečení, dny a chybějící karty lekce dávají, losuje semínko hry a číslo pokusu
(`SeasonsRules`), takže se lekce při opakování liší a stejný úkol nikdy nedá dvakrát za sebou.

## Odměny

- 2 mince hry za každý úkol hotový napoprvé a 10 za razítko lekce (15 za velký rok, jen s nejvýš dvěma chybami);
  opakovaná lekce dává jen mince za úkoly napoprvé, jako na taneční louce;
- za celý kalendář **plšík Hajánek** (mazlíček v údolí) a sněhulák v zimní čtvrti, který tam už zůstane;
- **roční období celého údolí** (rozhodne uživatel, bod 5): u Stromu roku se dá zvolit období, ve kterém je celé
  údolí. Levná podoba: tráva a listí stromů změní barvu (jarní světlá, letní jako dnes, podzimní oranžová a žlutá,
  zimní bílošedá s holými korunami), kolem auta padají okvětní lístky, listí nebo vločky (jedna `MultiMesh` jako
  déšť v `Weather`). Silnice, terén a domy se nemění, sníh se nikam neukládá. Výchozí je léto, tedy údolí jak je dnes.

## Otázky

Žádné. Kolo roku nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `SeasonsLesson` (jako
`DanceLesson`), který si přívěs drží (`SeasonsUsesTrailer`) a skončí, když začne jiný úkol s přívěsem. Ve hře pro dva
lekci vede auto, které ji začalo, a je v `LeadBusy`.

## Uložení

`SaveData.Seasons`: `Stamps` (osm pravdivostních hodnot) a `ValleySeason` (0 = léto, údolí jak je dnes; jen s celým
kalendářem a jen když uživatel bod 5 schválí). Rozjetá lekce se neukládá: po nahrání začne znovu. Pravidlo
`HasInvalidSeasons` v `OutlandRules`: osm hodnot, razítko lekce jen s razítky lekcí před ní, jiné období údolí než léto
jen s celým kalendářem a jen známé období. Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v
`LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdným kalendářem a letním údolím. `SaveStore` ani
`SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `SeasonsSite.cs` (hledání dvora) a `World.Seasons.cs` (plánování, `InSeasonsZone`, stavba).
- `Buildings`: `SeasonsYard.cs` (dvůr, čtvrtě, okružní cesta, brány, ulička týdne), `SeasonTree.cs` (Strom roku ve
  čtyřech podobách, budka, krmítko, hromádka listí), `SeasonsModels.cs` (věci koše roku, oblečení, zvířátka, budka
  počasí a teploměr) a `SeasonsPlans.cs` (rozměry, mince, seznamy věcí a oblečení).
- `Tasks`: `SeasonsLesson.cs` (běh bez uzlů scény: úkol, chyby, razítko), `SeasonsRules.cs` (losování) a
  `Calendar.cs` (čisté funkce popsané výše), takže se dá vyzkoušet bez scény.
- `Characters`: `SeasonsRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, plšice v `CharacterCatalog.cs` (model ve
  vlastním `DormouseModel.cs`), plšík v `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.Seasons.cs` (tenký: panel, začátek a konec lekce, odměny), systém `seasons` v `Game.Systems.cs`, panel
  v `Game.Panels.cs`, tlačítka (lekce, karty pásu, období údolí) v `UiIntent.cs` a `Game.Intents.cs`, texty ve
  vlastním `SeasonsTexts.cs`.
- `Ui`: `GameUi.Seasons.cs` (kalendář, rohový panel, pás karet, Hajánek k oblékání) a `SeasonsPicture.cs` (značky
  období, počasí, teploměr, domečky týdne s tečkami, oblečení a strom ve čtyřech podobách jako vektorové obrázky).
- Období údolí (je-li schválené): `ValleySeason` ve `Valley` nastaví barvy `Grass.gdshader` (`grass_low`,
  `grass_high`) a `leaf_color` listí (`Foliage.gdshader`) a `Weather` dostane padající vločky a listí vedle deště.

## Kontroly

`seasons-checks` projde Kolo roku vstupy samotné hry na jednom semínku: rozhovor s Matyldou, kalendář, každou lekci se
správným i špatným krokem (sněhulák v létě, cesta proti šipkám, když se má jet po nich, obrázky stromu ve špatném
pořadí, ježek u jižní brány, špatná ploška počasí, sandály v zimě, špatný domeček týdne: nic se nebere, žádné mince
hry dolů), velký rok se dvěma a se třemi chybami, uložení a nahrání během lekce i po ní, období údolí a jeho
uložení, plšíka a poškozená uložení. Směr roku a čtvrtě zkouší ve světě, auto jede vlastní fyzikou od jižní i od
severní strany dvora, aby zrcadlený rám dvora nemohl rok obrátit. `ContentChecks` potřebuje dvůr, Matyldu a plšíka na
každém semínku a projde se přes `./test.ps1 -Suite content -Seeds (1..300)`. `world-fingerprint-checks` hlídá nový
otisk `seed-N.seasons.txt` a to, že se žádný starší nezměnil. `unit-checks` vyzkouší `Calendar` a `SeasonsRules` bez
scény (každá věc patří do jednoho období, každé počasí má oblečení, týden je kolo).

## Výkon

Země čtvrtí je barva dvora (`GroundCover`), žádná nová textura. Strom roku je jeden strom se čtyřmi korunami, z nichž
je vidět jedna. Vločky v zimní čtvrti a listí v podzimní jsou malé `MultiMesh` jako déšť, jen když je auto blízko.
Na dálku vše schová `DistantDetails`. Období údolí mění jen barvy už existujících materiálů; po něm se změří
`./benchmark.ps1`, aby padající vločky nestály víc než déšť.

## Snímky

`seasons` (dvůr shora), `seasons-close` (Matylda u dutého stromu), `seasons-panel` (prázdný a plný kalendář),
`seasons-tree` (Strom roku ve čtyřech podobách), `seasons-basket` (sněhulák v létě), `seasons-animals` (ptáci u
jižní brány), `seasons-weather` (tabule počasí a teploměr), `seasons-dress` (Hajánek a panel oblékání),
`seasons-week` (ulička týdne), `seasons-snow` (velký rok se sněhem) a, je-li schválené, `seasons-valley-winter` a
`seasons-valley-autumn`.

## Postup

1. **Místo a model.** `PlanSeasons`, `InSeasonsZone`, čtvrtě, cesta, brány, Strom roku, budka, šatník, ulička týdne,
   nový otisk, první `seasons-checks` a `ContentChecks` na semínkách 1 až 300.
2. **Matylda, kalendář a období.** Postava, panel, razítka, uložení, `Calendar`, lekce 1 a 2.
3. **Příroda.** Lekce 3 a 4, zvířátka a jejich místa na zimu.
4. **Počasí a oblékání.** Lekce 5 a 6, teploměr, Hajánek s oblečením.
5. **Týden, velký rok a plšík.** Lekce 7 a 8, sníh, mazlíček.
6. **Období údolí**, je-li schválené, a měření `./benchmark.ps1`.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Věci patřící do dvou období.** Deštník, drak nebo jablko se hodí do víc ročních období. Koš roku proto
  bere jen věci s jedním obdobím (`unit-checks` to hlídá na seznamu) a drak je v podzimní čtvrti, protože se tak
  učí ve škole; kdyby to bylo sporné, drak vypadne.
- **Oblečení na jaro a na podzim** je skoro stejné. Úkol proto neříká období, ale počasí (déšť, sluníčko, mráz), a
  hotový je, když se každá věc na Hajánkovi na to počasí hodí; „správná“ sada není jen jedna.
- **Dny v týdnu bez čtení.** Barvy domečků nejsou ve škole jednotné; tečky (pondělí jedna, neděle sedm) jsou opora,
  hlavní je hlas a pořadí. Kdyby se tečky pletly s čísly z jiných lekcí, zůstanou jen barvy a obrázky (aktovka a
  houpací síť).
- **Sníh v údolí.** Změnit barvu trávy a listí je levné, ale tráva, keře a stromy mají materiálů víc a některé se
  sdílí; je třeba je najít všechny, jinak bude zimní údolí strakaté. Kdyby to nešlo hezky, období údolí se odloží a
  sníh bude jen v zimní čtvrti.
- **Směr roku.** Kolo jde po směru hodinových ručiček, stejně jako ručička na hodinovém náměstí, aby se dítěti
  nepletly dva směry. Zrcadlený rám dvora hlídá kontrola z obou stran.
- **Velikost.** Je to stejně velké jako taneční louka. Každý krok z Postupu je hratelný sám (razítka dalších lekcí
  jen zatím chybějí), takže se dá stavět po částech.

## Jiné nápady, které se zvažovaly

- **Statek s mláďaty** (kráva, tele a býk; co nám zvířata dávají; čím se krmí; kde bydlí). Dobré téma prvouky, ale ve
  hře už je zoo, ovčí stádo, pšeničné pole a stopy zvířat, takže by se opakovalo.
- **Hlásková ulice** (první a poslední hláska slova, skládání slova z hlásek m-á-m-a). Učí přesně to, co prvňák ke
  čtení potřebuje, ale hlas Windows hlásky samotné neumí říct (místo „m“ říká „em“); bez nahraných zvuků to nejde.
- **Váhy a míry** (delší a kratší, těžší a lehčí, kam se vejde víc vody; měření kroky a kostkami). Hezky by se vozilo
  na váhy, ale pro osm lekcí je to tenké a porovnávání čísel už je kvíz.
- **Pět smyslů a moje tělo.** Ve hře jde jen zrak a sluch; čich, chuť a hmat by se jen předstíraly.
- **Měsíce v roce** jako tři sloupky v každé čtvrti. Ve většině škol až ve druhé třídě; dají se přidat později jako
  devátá lekce, Kolo roku na ně má místo.

## Co rozhodne uživatel

1. Jestli stavět Kolo roku, nebo jiný nápad (doporučuju Kolo roku: roční období, příroda, počasí, oblékání a týden jsou
   jádro prvouky první třídy a ve hře zatím chybějí).
2. Jméno a zvíře (plšice Matylda) a mazlíček (plšík Hajánek).
3. Jestli je v lekcích **týden** (lekce 7, doporučuju; je to čas jako roční období a ulička týdne je taky kolo), nebo
   jen sedm lekcí o roce.
4. Jestli jsou ve hře **měsíce** (doporučuju zatím ne, viz Jiné nápady).
5. Jestli smí dítě po celém kalendáři **přepnout roční období celého údolí** v levné podobě popsané v Odměnách
   (doporučuju ano, jako čas údolí na hodinové věži; když nebude hezké, zůstane sníh jen v zimní čtvrti), nebo jen
   uvnitř Kola roku.

## Jak to dopadlo

Postaveno podle doporučení všech pěti bodů: Kolo roku, plšice Matylda a plšík Hajánek, týden jako sedmá lekce, bez
měsíců a s ročním obdobím celého údolí. Hra se od návrhu liší takto:

- **Dvůr** je 56 × 62 m: kolo se čtyřmi zahrádkami a okružní cestou uprostřed, ulička týdne podél zadního plotu, budka
  počasí s pěti tabulemi (slunce, déšť, vítr, bouřka, sníh) podél levého plotu, šatník vlevo u brány, dutý strom
  Matyldy s košem roku vpravo u brány. Jaro je u brány, léto vlevo, podzim vzadu a zima vpravo, rok jde po směru
  hodinových ručiček při pohledu shora. Ve zkoušce na semínkách 1 až 300 se dvůr postaví všude, nejvýš se
  sklonem 6 m.
- **Koš roku** má dvanáct věcí, tři pro každé období (sněženka, kraslice, kuřátko; jahody, zmrzlina, kyblíček; drak,
  dýně, kaštany; sáňky, sněhulák, vánoční stromek). Věc ve špatné čtvrti se neprojeví vlastní animací: Matylda řekne,
  že ji v tom období nepotřebujeme, a věc zůstane na přívěsu.
- **Zvířátka v zimě** mají pět míst: hromádku listí u podzimního stromu, zamrzlou kaluž, jižní bránu, krmelec a krmítko
  na zimním stromu. Šest ze sedmi zvířátek na lekci, každé místo aspoň jednou.
- **Počasí** nastaví opravdové nebe údolí (`Weather.Begin`); sníh padá jen v zimní čtvrti. Drak na přívěsu se počítá
  na metry ujeté podzimní čtvrtí.
- **Oblékání:** Hajánek čeká ve čtvrti toho počasí. Dítě v panelu šatníku vybere najednou až šest kousků, odveze je
  jednou jízdou a Hajánek si oblékne, co se hodí; co se nehodí, zůstane na přívěsu a počítá se jako chyba. V zimě,
  v dešti a ve větru se chyba ozve „Brrr!“; Hajánek se nepotí ani nemodrá, chybu ukazuje věc, která zůstala na přívěsu.
- **Velký rok** má pevné pořadí: věc z koše na jaro, Hajánek ve sluníčku, zvířátko na zimu, počasí, krmítko v zimě, co
  přijde po zimě, a nakonec „kam pojedeš zítra“ v uličce týdne. Nejvýš dvě chyby na razítko.
- **Roční období údolí** je jen barva: globální `valley_season` v shaderech trávy, listí a louky barví jen zelené
  barvy, takže silnice, domy, jehličnany a květiny zůstanou. Jarní tráva je světlejší, podzimní slámová a koruny
  oranžové, zimní tráva bílá a koruny ojíněné; koruny nejsou holé. Kolem auta padají okvětní lístky, listí nebo
  vločky. Přechod trvá asi tři vteřiny. Žádný otisk se nezměnil.
- **Hraní pro dva:** lekce je v `LeadBusy`, druhé auto ji nepřevezme.
