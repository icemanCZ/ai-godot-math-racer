# Návrh: zahrádka a trh křečice trhovkyně Madly

**Stav:** hotovo (2026-12-11; uživatel „Postav ho“: všechna doporučení)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti, sběrném dvoře, hodinovém náměstí,
záchranné stanici a kostkovém staveništi. Zase to **není kvíz**: dítě nic nevybírá ze tří odpovědí, ale **pěstuje,
sklízí, vozí na trh, prodává a platí**. Hra zatím neučí dvě velké věci z první třídy: z prvouky **rostlinu a to, odkud
se bere jídlo**, a z matematiky **peníze do dvaceti korun** (mince, skládání ceny, vracení do deseti). Obojí spojuje
jeden příběh, který dítě zná z obchodu a od babičky na zahrádce: *zasadím, vyroste, sklidím, prodám, koupím.*

## Nápad v jedné větě

Za starým údolím je **zahrádka se šesti záhony, studnou a jabloní** a vedle ní **malý trh se čtyřmi stánky**.
**Křečice trhovkyně Madla** naučí dítě v **osmi lekcích**, co rostlina potřebuje, jak z květu vznikne plod, co roste pod
zemí a co nad ní, jak vypadají **české koruny** (1, 2, 5, 10 a 20 Kč), jak zaplatit přesně, nakoupit podle obrázkového
seznamu a vrátit, co zbývá do deseti; nakonec dítě **prodává na vlastním stánku** zvířátkům z údolí, za autem běhá
**křečátko Grošík** a zahrádka i trh jsou od té doby jeho: pěstuje, prodává, šetří do kasičky a kupuje si za koruny
ozdoby na auto.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Semínko, voda, slunce a hlína; kořen, stonek, list, květ a plod; ovoce a
  zelenina; mince do dvaceti, rozklad čísla (sedm je pět a dvě), **doplnění do deseti** při vracení, počítání po
  dvou. Peníze jsou v osnovách první třídy a dítě je zná z obchodu, ale ve hře nikde nejsou.
- **Mnoho správných cest, žádná nabídka odpovědí.** Sedm korun se dá zaplatit pětikorunou a dvoukorunou, nebo třemi
  dvoukorunami a korunou. Dítě mince **pokládá na misku**, Madla je nahlas počítá a miska ukazuje tečky; nikdo
  nevybírá „správné tlačítko“.
- **Nic se nečte.** Cena je na cedulce v **tečkách a číslici** (číslice do dvaceti prvňáček zná), mince se poznají podle
  barvy, velikosti a tvaru a mají na sobě i tečky, seznam na nákup je z obrázků a teček a Madla všechno říká nahlas.
- **Řízení je hra, ne doplněk.** Voda se vozí od studny v sudu na přívěsu, auto je **čmelák**, který létá od květu ke
  květu, sklizeň se vozí do beden, nákup se objíždí po stáncích a zboží se nakládá stáním, jako kostky u Žofie.
- **Chyba se netrestá.** Mince navíc Madla vrátí („To je moc, tahle zbyde.“), záhon bez vody jen svěsí listy a počká na
  zalití, mrkev ve špatné bedně Madla vytáhne a ukáže, kde roste. Mince hry se nikdy neberou.
- **Výsledek zůstane a roste.** Po celé knížce je zahrádka dítěte: co zasadí, roste i během jiných úkolů, a co prodá,
  může si ušetřit. Šetření na větší věc (dvacet korun za vlajku na auto) je pro šestileté dítě nová a cenná zkušenost.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako kostkové staveniště, lekce běží jako `ShapeLesson`, razítka
  jsou jako na průkazu malého stavitele, náklad na přívěsu se neukládá (`Trailer.SetCargo`), zvuky říká hlas hry
  (`Game.SpeakSound`, rozhodnutí uživatele u záchranné stanice), nakládání stáním je ze staveniště a ozdoby auta jsou
  `VehicleToys`.

## Postavy

- **Křečice trhovkyně Madla** (`MarketRole`, `ActorIds.Grocer` hned po `MazeGardener`, `Last` se posune): baculatá
  křečice v zástěře s kapsami a v šátku, s plnými lícemi (když schovává sklizeň, nafoukne tváře). Stojí u svého stánku
  mezi zahrádkou a trhem. Žlutou značku má, dokud trhová knížka nemá všech osm razítek.
- **Prodavači na trhu**: ježek zelinář, veverka ovocnářka, králíček pekař (jeho bratranec peče v údolí) a koza
  mlékařka. Jen stojí u stánků, nakládají zboží a počítají nahlas.
- **Zákazníci** v poslední lekci a ve volné hře: postavy z údolí, které dítě zná (pastýř Bohouš, hajná Božena, Žofie,
  Barry, …), přicházejí k jeho stánku.
- **Křečátko Grošík** (`CollectorPetKind.HamsterPup`): malé křečátko s mincí v tlapkách. Za celou knížku **běhá za
  autem** jako ostatní mazlíčci.

Jiná jména: křeček kupec Matěj, veverka trhovkyně Věrka. Mazlíček křečátko Drobeček nebo Penízek.

## Místo

`World.PlanMarket` běží po zahradním bludišti (`PlanMaze`) s náhodnými čísly vlastními, takže se nic, co v údolí už
bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.market.txt`.

- **Zahrádka a trh** jsou jeden dvůr asi **60 × 40 m** u silnice za starým údolím. Hledá se jako kostkové staveniště
  (nejblíž středu vesnice, mimo silnice, řeky, písek a místa jiných plánů, s postupně volnějším povoleným převýšením a
  s volnějšími průchody jen tehdy, když přísné pravidlo nic nenašlo; obsah musí být na všech semínkách 1 až 300). Dvůr
  smí ležet na svahu jako staveniště; záhony a stánky stojí na nízkých podestách. Rostliny a věci u cesty dvůr vynechají
  přes `InMarketZone`.
- **Zahrádka** (levá půlka): **šest záhonů** ve dvou řadách po třech (každý 4 × 3 m, dá se po nich jet jako po poli
  staveniště), **studna** s rumpálem, **kompost**, **jabloň** a **hruška**, tři **bedny** pod stříškou (na sklizeň) a
  **vyvýšený záhon s květinami** šesti barev pro čmeláka.
- **Trh** (pravá půlka): **čtyři stánky** s plachtou (zelenina, ovoce, pečivo, mléko), každý se zbožím a cedulkami s
  cenou v tečkách a číslici, Madlin stánek s **pokladnou** a velkou prasátkovou **kasičkou**, a **stánek dítěte**, do
  poslední lekce zakrytý plachtou.
- **Směnárna** je okénko v Madlině stánku s pěti **pokladničkami** (1, 2, 5, 10 a 20 Kč), do kterých se mince třídí.

## Koruny

Mince jsou kreslené podle skutečných, ale zjednodušeně, aby se poznaly i bez čtení:

- **1 Kč** malá stříbrná, jedna tečka;
- **2 Kč** stříbrná s vlnkovaným okrajem, dvě tečky;
- **5 Kč** velká stříbrná, pět teček;
- **10 Kč** měděná, deset teček ve dvou řadách po pěti (jako desítkový rámeček ze školy);
- **20 Kč** zlatavá, dva desítkové rámečky.

Koruny jsou **jen na trhu**, v **peněžence** dítěte (rohový panel), a s mincemi hry se nikdy nemění: za lekce hra dál
platí svými mincemi jako jinde, koruny dítě dostává jen za prodanou úrodu a utrácí jen na trhu. Proto se nepletou s
mincemi garáže a hra nemusí řešit kurz. Peněženka i kasička se ukládají.

## Jak se platí a nakládá

- **Placení:** u stánku se otevře rohový panel s peněženkou a **miskou**. Dítě ťuká na mince v peněžence a ty se
  přesouvají na misku; ťuknutí na minci na misce ji vrátí. Madla (nebo prodavač) každou minci na misce **přičte nahlas**
  („pět… šest… sedm“) a nad miskou se plní tečky vedle teček ceny. Když miska ukazuje přesně cenu, prodavač si mince
  vezme a zboží naloží. Je-li na misce víc, prodavač to nevezme a ukáže, kolik je navíc; nikdy to není chyba.
- **Nakládání:** u stánku se zbožím stačí stát; prodavač nakládá po jednom kuse za vteřinu a počítá nahlas, jako Žofie
  kostky. Kus navíc dá zpátky („Hups, o jedno víc.“). Zboží jede na přívěsu jako náklad, který se neukládá.

## Lekce

Trhová knížka (`GameState.MarketStatus` 51, `GameUi.MarketPanel`) má **osm razítek**: tři na zahrádce, čtyři na trhu a
vlastní stánek. Lekce se otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou
fajfkou (`UiIntent.MarketStart`) a skončí, když auto vyjede ze dvora bez úkolu nebo se nahraje hra. Rostliny v lekcích
rostou zrychleně (za minutu), aby dítě celý život rostliny vidělo najednou.

1. **Semínko** (co rostlina potřebuje). Madla dá na přívěs pytlík semínek a rohový panel ukáže semínko, hlínu, kapku a
   slunce. Dítě zastaví na zlatém záhonu a Madla zasadí; pak naloží sud u studny a zastaví tam znovu, Madla zalije.
   Semínko před očima **pustí kořen, vystrčí stonek, dostane listy a rozkvete**; Madla každou část jmenuje a panel
   ji obtáhne. Tři záhony; když dítě s vodou nepřijede, rostlinka jen svěsí listy a počká. Nakonec Madla shrne: „Semínko
   potřebuje hlínu, vodu a slunce.“
2. **Čmelák** (z květu je plod). Na květinovém záhonu kvetou květy šesti barev a auto dostane tykadla a pruhy čmeláka
   (jen během lekce). Madla řekne a ukáže barvu („Leť na žlutý květ“) a dítě jezdí od květu ke květu stejné barvy;
   opylený květ se zavře a **vyroste z něj plod** (z rajčete rajče, z okurky okurka, z jabloně jablko). Květ jiné barvy
   jen zabzučí. Pět kol, pak dvě barvy střídavě (žlutá, modrá, žlutá, …), což navazuje na vzory staveniště.
3. **Pod zemí a nad zemí** (sklizeň a třídění). Na záhonech dozrála **mrkev, brambory a ředkvičky** (pod zemí),
   **rajčata, okurky a hrách** (nad zemí) a na stromech **jablka a hrušky**. Dítě zastaví u záhonu, Madla sklidí a
   naloží, a dítě vezme úrodu k bedně: bedna s **kořínky** (roste pod zemí), bedna s **listy** (nad zemí) a bedna se
   **stromem** (ovoce). Ve druhé půlce lekce Madla říká i **ovoce a zelenina** a bedny jsou dvě. Ve špatné bedně
   Madla úrodu vytáhne a ukáže na záhonu, kde rostla; nic se nebere.
4. **Poznej koruny** (mince a jejich hodnota). Madla úrodu vykoupí a platí: každou minci ukáže, řekne a položí na misku
   („Tohle je pětikoruna. Je v ní pět korunek.“) a dítě ji odveze do správné pokladničky ve směnárně. Pak **směna**:
   Madla naloží pět korunek, dítě je odveze do okénka a dostane za ně pětikorunu; pak dvě pětikoruny za desetikorunu
   a dvě desetikoruny za dvacetikorunu. Dítě tak vidí, že jedna velká mince je „hodně malých“.
5. **Zaplať přesně** (skládání ceny). Na stáncích jsou ceny do deseti korun. Madla řekne, co koupit („Kup housku“), dítě
   zastaví u stánku a zaplatí z peněženky. Nejdřív stačí jedna mince (cena 1, 2, 5 nebo 10), pak ceny, které jedna
   mince nezaplatí (3, 4, 6, 7, 8, 9), a nakonec ty, kde peněženka nemá nejpohodlnější mince, takže se musí hledat jiná
   cesta (osm bez pětikoruny). Madla po každém nákupu pochválí i jinou cestu („Mohl jsi dát i pět a tři korunky.“).
6. **Nákupní seznam** (počítání a sčítání). Rohový panel ukáže Madlin seznam: obrázky zboží a u každého tolik teček,
   kolik kusů (2 rohlíky, 3 jablka, 1 mléko). Dítě objíždí stánky, u každého stojí, dokud prodavač nenaloží správný
   počet, a zaplatí; hotové řádky seznamu se odškrtnou. Nejdřív stojí každý kus korunu, ve druhé půlce dvě koruny a cena
   se počítá po dvou („dva, čtyři, šest“). Nákup se doveze Madle, která ho schová do lící.
7. **Kolik vrátit** (doplnění do deseti). Teď je dítě za pokladnou a nakupuje Madla: zboží stojí méně než deset a Madla
   platí desetikorunou. Na panelu je **desítkový rámeček**: tolik teček, kolik stojí zboží, je červených a zbytek je
   prázdný; dítě vrací z pokladny mince, dokud se rámeček nezaplní („Sedm a tři je deset.“). Ve druhé půlce Madla platí
   dvacetikorunou zboží za víc než deset a rámečky jsou dva.
8. **Můj stánek** (velké prodávání). Plachta z dětského stánku spadne a na pultu je úroda ze zahrádky. Přichází pět
   zákazníků z údolí; každý ukáže obrázek a tečky (co a kolik chce), dítě nabere zboží ze zahrádky (zastaví u bedny,
   nakládá stáním), přiveze ho ke stánku, zákazník zaplatí a dítě vrátí, co přebývá. Bez zlatých záhonů a bez nápověd na
   míse. S nejvýš dvěma chybami dostane dítě poslední razítko, Madla zavolá celý trh tleskat a **křečátko Grošík**
   přiběhne od kasičky.

Které rostliny, barvy, zboží, ceny, seznamy a zákazníky lekce dávají, losuje semínko hry a číslo pokusu
(`MarketRules`), takže se lekce při opakování liší a stejnou cenu nikdy nedá dvakrát za sebou.

## Odměny

- 2 mince hry za každý úkol hotový napoprvé a 10 za razítko lekce (`MarketPlans`); opakovaná lekce dává jen mince za
  úkoly napoprvé, jako na staveništi;
- za celou knížku **křečátko Grošík** a **vlastní stánek na trhu**;
- **volná zahrádka a trh.** Po celé knížce dítě sází na šesti záhonech, co chce (semínka kupuje za koruny u Madly),
  rostliny rostou i během jiných úkolů (stádium po stádiu, asi deset minut hry), úrodu prodává zákazníkům a koruny
  si může **dát do kasičky**. Za koruny se na trhu kupují **ozdoby na auto** (vlaječka za 5, balónek za 10, korunka na
  střechu za 20 Kč) z `VehicleToys`; kasička ukazuje, kolik do další věci chybí, tečkami v rámečcích.

## Otázky

Žádné. Trh nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `MarketLesson` (jako
`ShapeLesson`), který si přívěs drží (`MarketUsesTrailer` drží ostatní úkoly s přívěsem stranou a lekce skončí, když
začne jiný úkol s přívěsem).

## Uložení

`SaveData.Market`: `Stamps` (osm pravdivostních hodnot), `Wallet` a `PiggyBank` (počet mincí každé hodnoty), `Beds`
(šest záhonů: rostlina a stádium; jen ve volné hře) a `Toys` (koupené ozdoby). Rozjetá lekce se neukládá: po nahrání
začne znovu, jako na staveništi. Pravidlo `HasInvalidMarket` v `OutlandRules`: osm hodnot, razítko lekce jen s razítky
lekcí před ní, záhony a ozdoby jen se všemi razítky, počty mincí od 0 do rozumné hranice, jen známé rostliny a stádia.
Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5` a stará hra se nahraje s
prázdnou knížkou. `SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `MarketSite.cs` (hledání dvora) a `World.Market.cs` (plánování, `InMarketZone`, stavba).
- `Buildings`: `MarketYard.cs` (dvůr, záhony, studna, stromy, bedny, stánky, směnárna, kasička), `MarketPlans.cs`
  (rostliny, zboží, ceny, mince, rozměry), `GardenPlants.cs` (stádia rostlin od semínka po plod, sdílené sítě v rámci
  instance).
- `Tasks`: `MarketLesson.cs` (běh bez uzlů scény: úkol, chyby, razítko), `MarketRules.cs` (losování cen, seznamů a
  zákazníků) a `Coins.cs` (čisté funkce: součet misky, dá se cena zaplatit z peněženky, co vrátit, co je navíc), takže
  se dá vyzkoušet bez scény.
- `Characters`: `MarketRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, křečice s lícemi, které se nafukují, a prodavači v
  `CharacterCatalog.cs`, křečátko v `CollectorPet.cs` a `WorldPetCatalog.cs` (model ve vlastním souboru, ať
  `CollectorPet.World.cs` nepřeroste 1000 řádků).
- `App`: `Game.Market.cs` (tenký: panel, začátek a konec lekce, odměny), systém `market` v `Game.Systems.cs`, panel v
  `Game.Panels.cs`, tlačítka (mince do misky a zpět, kasička, nákup ozdoby) v `UiIntent.cs` a `Game.Intents.cs`, texty
  ve vlastním `MarketTexts.cs` jako `ShapeTexts`.
- `Ui`: `GameUi.Market.cs` (knížka, peněženka, miska, seznam, desítkový rámeček) a `CoinPicture.cs` (mince, tečky,
  rámečky, rostliny a jejich části, zboží jako vektorové obrázky).

## Kontroly

`market-checks` projde dvůr vstupy samotné hry: rozhovor s Madlou, knížku, každou lekci se správným i špatným krokem
(záhon bez vody, květ jiné barvy, úroda ve špatné bedně, mince ve špatné pokladničce, miska s mincí navíc, kus zboží
navíc, špatně vrácené peníze: nic se nebere, žádné mince hry dolů), směnu mincí, nákup podle seznamu, vlastní stánek se
dvěma a se třemi chybami, uložení a nahrání během lekce i po ní, peněženku a kasičku, růst záhonů ve volné hře, nákup
ozdoby a křečátko. `ContentChecks` potřebuje dvůr, Madlu, stánky a křečátko na každém semínku a projde se přes
`./test.ps1 -Suite content -Seeds (1..300)`. `world-fingerprint-checks` hlídá nový otisk `seed-N.market.txt` a to, že
se žádný starší nezměnil. `unit-checks` vyzkouší `Coins` a `MarketRules` bez scény (každá vylosovaná cena se dá
zaplatit z peněženky, kterou lekce dá, a vracení nikdy nepotřebuje minci, která v pokladně není).

## Výkon

Rostliny jsou jednoduché sítě (nejvýš šest záhonů po devíti rostlinách a dva stromy), zboží na pultech je sdílené v
rámci instance trhu. Žádné nové světlo ani částice. Na dálku vše schová `DistantDetails` jako jinde v údolí.

## Snímky

`market` (dvůr shora), `market-close` (Madla u stánku), `market-garden` (záhony ve všech stádiích), `market-bee` (auto
jako čmelák u květu), `market-crates` (tři bedny se sklizní), `market-coins` (peněženka a miska), `market-list`
(nákupní seznam), `market-change` (desítkový rámeček), `market-stall` (stánek dítěte se zákazníkem), `market-panel`
(prázdná a plná knížka) a `market-pet` (křečátko za autem).

## Postup

1. **Místo a model.** `PlanMarket`, `InMarketZone`, dvůr, záhony, studna, stromy, stánky, nový otisk, první
   `market-checks` a `ContentChecks` na semínkách 1 až 300.
2. **Madla, knížka a zahrádka.** Postava, panel, razítka, uložení, stádia rostlin, lekce 1 až 3.
3. **Koruny.** `Coins`, peněženka, miska, směnárna a pokladničky, lekce 4 a 5.
4. **Nakupování a vracení.** Nakládání stáním, seznam, desítkový rámeček, lekce 6 a 7.
5. **Vlastní stánek, křečátko a volná hra.** Lekce 8, zákazníci, růst záhonů mimo lekci, kasička a ozdoby.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Dvě měny.** Mince hry a koruny by se mohly plést. Proto mají koruny jiné místo (peněženka v rohovém panelu jen na
  trhu), jiný vzhled (stříbrné, měděné a zlatavé, s tečkami) a nikdy se na mince hry nemění.
  Kdyby se to ukázalo jako matoucí, dá se trh postavit i bez peněženky: koruny by dítě dostalo vždy jen na jeden nákup.
- **Ťukání na malé mince.** Mince v peněžence jsou velké tlačítka (jako tlačítka tleskání) a stejné mince se skládají
  do sloupečku s číslicí počtu, ne do dlouhé řady.
- **Čas růstu.** Ve volné hře rostlina roste jen během hry (ne mezi spuštěními), aby se po týdnu bez hraní nic
  nezměnilo v plevel; v lekcích roste za minutu.
- **Peníze na vlastní stánek.** V osmé lekci musí mít dítě v pokladně mince na vracení; lekce je dává sama a
  `unit-checks` ověří, že každá vylosovaná platba jde vrátit.
- **Velikost.** Je to stejně velké jako kostkové staveniště. Každý krok z Postupu je hratelný sám (razítka dalších
  lekcí jen zatím chybějí), takže se dá stavět po částech.

## Jiné nápady, které se zvažovaly

- **Hlásková ulice** (příprava na čtení). Každý domek ulice má „zvukový obrázek“ jako ve slabikáři (had *sss*, včela
  *bzz*, kráva *mmm*) a dítě rozváží balíčky podle **první hlásky** slova, které hlas řekne, později podle poslední, a
  skládá slova z hlásek (m-á-m-a). Učí přesně to, co prvňáček na podzim potřebuje ke čtení. Riziko: hlas Windows nemusí
  umět vyslovit samotnou hlásku, takže by se nejdřív musel vyzkoušet.
- **Statek s mláďaty** (zvířata a jejich mláďata, co dávají, čím se krmí) a **zahrádka čtyř ročních období** (jabloň
  přes jaro, léto, podzim a zimu, co dělají zvířata v zimě) z dřívějších návrhů; roční období by se dala přidat jako
  devátá lekce této zahrádky.
- **Hudební altán** (vysoko a nízko, dlouze a krátce, rytmus k zopakování). Hra ale zvuky říká hlasem, ne tóny.

## Co rozhodne uživatel

1. Jestli stavět zahrádku a trh, nebo jiný nápad (doporučuju zahrádku a trh: peníze ve hře chybí a matematika je
   jádro hry).
2. Jméno a zvíře (křečice trhovkyně Madla) a mazlíček (křečátko Grošík).
3. Jestli jsou koruny **oddělené od mincí hry** jen na trhu (doporučuju), nebo se za ně dá kupovat i v garáži.
4. Jestli je v lekcích i **zahrádka** (lekce 1 až 3, doporučuju, dává trhu příběh), nebo jen trh s pěti razítky.
5. Jestli odměnou je **volná zahrádka s kasičkou a ozdobami na auto** (doporučuju), nebo jen mazlíček a stánek.

## Jak to dopadlo

Postaveno podle doporučení všech pěti bodů. Hra se od návrhu liší takto:

- **Prodavači a zákazníci** jsou zvířata záchranné stanice (`RescueModels`): ježek, kachna, králíček a liška. Postavy
  z údolí by stály na dvou místech najednou. Zákazníci tleskat nechodí; poslední razítko slaví hra jako jinde.
- **Čtyři květy** místo šesti a auto nedostává tykadla. Lekce čmeláka má čtyři květy po jednom a pak čtyři kola dvou
  barev střídavě.
- **Dvůr leží na zemi** bez podest a bez kompostu. Každé místo, kde auto zastaví, je barevná ploška, která umí svítit
  zlatě. Rostliny první lekce rostou po necelých dvou vteřinách na část.
- **Mince** na obrázcích mají barvu a číslici (čísla dítě zná), trojrozměrné mince na přívěsu a nad pokladničkami
  tečky. Dvoukoruna nemá vlnkovaný okraj.
- **Miska** je celý Madlin panel, ne rohový: nahoře zboží a cena s tečkami, uprostřed miska se součtem, dole mince
  peněženky s počtem. Mince přičítá hlas hry. Panel zavřený křížkem misku vrátí a další zastávka ji otevře znovu.
- **Poznej koruny:** minci dá Madla u pultu a dítě ji odveze do pokladničky. Při směně dítě samo naloží malé mince z
  jejich pokladničky (stáním), u pultu je vymění a velkou minci odveze do její pokladničky. Málo mincí u pultu Madla
  jen spočítá a pošle auto pro další.
- **Zaplať přesně** nepochválí jinou cestu; slyší jen „Přesně!“. Peněženku dává každý úkol svou.
- **Nákupní seznam** naloží u stánku přesně počet ze seznamu, kus navíc nikdy; rohový panel ukazuje řádky s obrázkem,
  číslicí a tečkami, které se plní zlatě a po zaplacení zezelenají.
- **Kolik vrátit** je jen do deseti (Madla vždy platí desetikorunou); rámeček má tečky ceny šedé, ne červené.
- **Můj stánek:** zákazník platí pětikorunou, desetikorunou a poslední dvacetikorunou.
- **Odměna:** není kasička ani semínka za koruny a nejsou ozdoby na auto (`VehicleToys` by potřebovaly model pro každé
  vozidlo). Koruny jdou do **peněženky** (výdělek poslední lekce a volné zahrádky) a kupují se za ně **ozdoby
  dětského stánku**: praporky za 5, balónky za 10 a korunka za 20 Kč. Záhony volné zahrádky rostou o stádium každých
  45 s hry, ať je auto kdekoli; suchý záhon čeká na vodu.
- **Uložení:** `SaveData.Market` má `Stamps`, `Wallet`, `Beds` (jen stádium; plodina patří záhonu) a `Decor`.
- Lekce začíná `UiIntent.MarketLesson`; tlačítka misky jsou `MarketCoin` a `MarketCoinBack`, ozdoby `MarketDecor`.
- Pravidla bez scény jsou `MarketLesson`, `MarketRules` a `Coins`; texty `MarketTexts` (s českými tvary čísel a
  zboží); hra je `Game.Market` a `Game.MarketEvents`. Kontroly `market-checks` (lekce projeté přes vstupy hry, uložení,
  poškozená uložení) a `MarketUnitChecks` v `unit-checks`. Otisk `Tests/Worlds/seed-N.market.txt` pro semínka 1, 42 a
  7421; žádný starší otisk se nezměnil.
