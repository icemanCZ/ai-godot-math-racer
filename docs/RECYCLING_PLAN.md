# Návrh: sběrný dvůr mývala popeláře Metoděje

**Stav:** hotovo; postaveno s doporučenými volbami, které uživatel schválil („Postav ho“).

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti (`TRAFFIC_PARK_PLAN.md`). Zase to
**není kvíz**: nic se nevybírá z tlačítek, dítě odpad **odveze a vysype do správného kontejneru jízdou**. Třídění
odpadu podle barev se v první třídě probírá v prvouce a dítě ho potká doma i u školy, ve hře ho zatím nic neučí.

## Nápad v jedné větě

Za starým údolím stojí **sběrný dvůr** se **sedmi kontejnery**: **žlutý na plast, modrý na papír, zelený na sklo,
hnědý na bioodpad, šedý na kovy, oranžový na nápojové kartony a bílý na oblečení**. U cest zůstaly **hromádky
odpadků**. **Mýval popelář Metoděj** v oranžové vestě posílá dítě s přívěsem pro hromádky a na dvoře je dítě vysype
tam, kam patří. Nejdřív se třídí čtyři známé barvy, potom Metoděj otevře **druhou řadu** se třemi dalšími. Za každou
hromádku je razítko na **ekokartičce**, na konci přijde **velký úklid**, smíšený pytel, který se třídí celý najednou,
a za celou kartičku přiběhne **mýválek Šustík**.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Plast patří do žluté, papír do modré, sklo do zelené a slupky do hnědé,
  plechovky do šedé a krabice od mléka do oranžové. Oblečení se nevyhazuje, dá se do bílého kontejneru a **pomůže
  ještě někomu jinému**. A také to, že **z odpadu vzniká něco nového**: když se kontejner naplní, objeví se vedle něj,
  co se z něj udělalo.
- **Po krůčcích.** Sedm barev najednou je na prvňáčka moc. Proto se nejdřív učí čtyři, které zná od popelnic doma, a
  další tři přijdou, až první čtyři umí.
- **Nic se nečte.** Kontejnery se poznají podle barvy, odpad podle obrázku na přívěsu a co veze, řekne Metoděj nahlas.
  Ekokartička je řada barevných razítek.
- **Volí se jízdou, ne tlačítkem.** Dítě zastaví auto na barevném poli před kontejnerem. Je to stejný úkon jako všude
  ve hře, jen tady záleží na tom, **kde** zastaví.
- **Je vidět, co dítě udělalo.** Kde byla hromádka, vykvetou kytičky a přiletí motýli. Údolí je čím dál čistší.
- **Chyba se netrestá mincemi.** Špatný kontejner nechá víko zavřené, Metoděj zavrtí hlavou a řekne, kam to patří.
  Dítě popojede ke správnému.
- **Staví na tom, co ve hře funguje.** Přívěs a jeho náklad (`Trailer`, `HaulLoad`), zlaté šipky, rohový panel,
  razítka jako u Kamila (`KeeperStamps`), hlas (`Speak`) a mazlíček za autem.

## Postavy

- **Mýval popelář Metoděj** (`RecyclerRole`, `ActorIds.Recycler` hned po `TrafficWarden`, `Last` se posune): stojí
  u brány dvora v oranžové vestě a v rukavicích, s koštětem. Mýval se hodí, protože se rád přehrabuje v odpadcích a
  myje si tlapky. Žlutou značku má, dokud ekokartička není plná. Ve hře zatím mýval není.
- **Mýválek Šustík** (`CollectorPetKind.Raccoon`): za plnou kartičku běhá za autem jako ostatní mazlíčci (jako šnek
  Pomalík). Do té doby sedí u Metoděje na kontejneru.

Jiná jména: mýval Mikuláš, ježek popelář Jarda (ježek už je ve hře jako schovaný kamarád), mývalka Majda.

## Místo

`World.PlanRecyclingYard` běží po dopravním hřišti (`PlanTrafficPark`) s náhodnými čísly vlastními, takže se nic, co
v údolí už bylo, nepohne. Místo i hromádky drží nový otisk `Tests/Worlds/seed-N.recycling.txt`.

- **Dvůr** je asi **44 × 30 m**, oplocený, s jednou bránou. Uvnitř je **jednosměrný okruh** ve tvaru písmene U: dítě
  vjede branou a po pravé straně má **první řadu** (žlutý, modrý, zelený a hnědý kontejner), na konci se otočí a cestou
  zpátky k bráně má po pravé straně **druhou řadu** (šedý, oranžový a bílý). Před každým kontejnerem je na zemi
  **barevné pole** v barvě kontejneru, velké jako auto a půl, na které se zastaví. Couvat se nemusí.
- **Druhá řada** je zpočátku zakrytá plachtou a zavřená. Odkryje se, až má každá barva první řady obě razítka.
- **Hledání místa jako u dopravního hřiště:** nejblíž středu vesnice podél silnic za starým údolím, mimo silnice,
  řeky, písek, mosty, místa jiných plánů (dopravní hřiště včetně) a dál od statků a staveb. Terén se nemění; dvůr leží
  na terénu jako hřiště a hledá se s postupně větším povoleným rozdílem výšek. Rostliny, tráva a věci u cesty půdorys
  vynechají přes `InRecyclingZone`, na kterou se ptá `InBorderfolkZone`.
- **Čtrnáct hromádek** (dvě od každého druhu) leží na krajnici silnic za starým údolím, 80 až 500 m od dvora, aspoň
  50 m od sebe a nikdy v zóně jiného místa. Naplánují se všechny hned, ale **hromádky druhé řady** (kovy, kartony,
  oblečení) se ukážou až ve chvíli, kdy se druhá řada odkryje; Metoděj řekne: „Lidi u cest nechali i plechovky, krabice
  od mléka a staré oblečení. Teď už víš dost, otevřu ti další kontejnery!“ Hromádky leží na krajnici, takže kvůli nim
  nezmizí žádná rostlina. Odvezená hromádka se nekreslí a místo ní tam kvete pár kytiček s motýlem.
- **Údolí bez místa** dvůr nemá. `recycling-checks` na 40 seedech ověří, že místo najde skoro každé údolí, a seedy
  otisků (1, 42, 7421) ho mít musí.

## Odpad

Každá hromádka je jedna věc, kterou Metoděj nahlas pojmenuje a která má na přívěsu vlastní obrázek (nové hodnoty
`HaulLoad`). Barvy jsou barvy kontejnerů v českých obcích.

První řada:

- **plast (žlutá):** plastové lahve od limonády, kelímky od jogurtu, igelitové sáčky;
- **papír (modrá):** noviny, krabice, staré sešity;
- **sklo (zelená):** sklenice od okurek, skleněné lahve, lahvičky od sirupu;
- **bio (hnědá):** ohryzky a slupky od banánu, listí a tráva, skořápky od vajíček.

Druhá řada:

- **kovy (šedá):** plechovky od limonády, konzervy od fazolí, alobal zmačkaný do koule;
- **nápojové kartony (oranžová):** krabice od mléka, krabičky od džusu s brčkem;
- **oblečení (bílá):** trička a kalhoty svázané do uzlíku, boty svázané po párech, plyšák. Metoděj řekne, že
  oblečení musí být čisté a suché a že ho ještě někdo rád ponosí.

Některé dvojice jsou tu schválně, aby dítě poznalo, že záleží na tom, **z čeho věc je**, ne jaký má tvar:

- **plastová, skleněná a plechová lahev či plechovka** (žlutá, zelená, šedá): skleněná je na přívěsu průhledná
  zelená, plastová má barevné víčko a plechovka je stříbrná;
- **papírová krabice a krabice od mléka** (modrá a oranžová): krabice od mléka má na obrázku kravičku a víčko.

V obcích, kde se kartony dávají do žluté s plastem, by to dítě mohlo plést; ve hře mají kartony svůj oranžový
kontejner, jak je to v mnoha obcích, a Metoděj to neříká jinak.

## Jak se jezdí

1. **U Metoděje.** Jeho panel (`GameState.RecyclingStatus` 44, `GameUi.RecyclingPanel`) je **ekokartička**: sedm
   sloupců v barvách kontejnerů po dvou kolečkách (sloupce druhé řady jsou zakryté, dokud se řada neotevře) a pod nimi
   pohár velkého úklidu. Zelená fajfka (`UiIntent.RecyclingStart`) zapřáhne přívěs a Metoděj řekne: „U cest je
   nepořádek. Přivez mi ho!“
2. **Pro hromádku.** Zlaté šipky vedou k nejbližší hromádce, ale dítě smí jet ke kterékoli. Když u ní zastaví, odpad
   se naloží (krátká animace) a Metoděj řekne, co dítě veze: „Vezeš noviny.“ V rohovém panelu je obrázek nákladu.
3. **Na dvůr.** Šipky vedou k bráně dvora. **U druhu, který dítě veze poprvé**, vedou šipky až na barevné pole a
   Metoděj řekne pravidlo: „Papír patří do **modrého** kontejneru.“ **Podruhé už šipky na dvoře nejsou** a dítě si
   barvu musí pamatovat.
4. **Vysypání.** Když auto stojí na barevném poli (je skoro v klidu aspoň půl vteřiny, jako u Kamilova STOP):
   - **správně:** víko se otevře, přívěs se vyklopí, zazní cinknutí a Metoděj pochválí: „Výborně, papír je v modrém!“
     Na kartičce přibude razítko. Bylo-li to napoprvé, má razítko zlatou hvězdičku;
   - **špatně:** víko zůstane zavřené, ozve se zabzučení a Metoděj řekne: „Ale ne, noviny do žlutého nepatří. Papír
     patří do **modrého**.“ Správný kontejner se rozbliká a v rohovém panelu se k obrázku nákladu přidá jeho barva.
     Dítě popojede po okruhu dál ke správnému (je-li za ním, objede okruh ještě jednou). Mince se neberou a razítko se
     dá dostat dál, jen bez hvězdičky.
5. **Co z toho vznikne.** Když kontejner dostane druhý náklad, objeví se vedle něj, co se z odpadu udělalo, a Metoděj
   to řekne. Věci na dvoře zůstanou:
   - z plastu **nová lavička**;
   - z papíru **komínek nových sešitů**;
   - ze skla **nové sklenice**;
   - z bioodpadu **kompost se záhonkem kytiček**;
   - z kovů **nová konvička** na zalévání záhonku;
   - z kartonů **kůlna se střechou z lisovaných desek**;
   - z oblečení **šňůra s vypraným oblečením** a **deka do pelíšku**, kde pak spí mýválek Šustík.

Jízdu pro hromádku lze kdykoli vzdát jako jiné úkoly. Hromádka pak zůstane, kde byla, a dá se pro ni jet znovu.

## Velký úklid

Po všech čtrnácti hromádkách Metoděj přistaví u brány **smíšený pytel** a dítě veze na přívěsu najednou **pět věcí**,
každou do jiného kontejneru a aspoň dvě z druhé řady, v rohovém panelu jako pět obrázků. Které to jsou, vybere seed
hry a pořadí razítek. Šipky nejsou. Na každém barevném poli se vysype jen ta věc, která tam patří, a v panelu zhasne.
Kdo zastaví u kontejneru, kam nepatří nic, uslyší zabzučení a Metoděj řekne, co ještě zbývá. Velký úklid je hotový,
když je všech pět věcí venku; s nejvýš jednou chybou dostane dítě pohár, jinak ho může jet znovu.

## Odměny

- 4 mince za každou hromádku (`RecyclingPlans.LoadCoins`) a 15 za velký úklid;
- za plnou kartičku (čtrnáct razítek a pohár) **mýválek Šustík**;
- velký úklid se dá jezdit znovu za 1 minci za každou věc vysypanou napoprvé, aby se dítě vracelo procvičovat, ale
  netěžilo mince.

## Otázky

Žádné. Sběrný dvůr nemá hodnotu `Departure` a nebere nic z `QuizSession`. Jízda pro hromádku **není** obyčejná cesta
s přívěsem (`HaulTrip`): ta se ptá při nakládání a má jedno místo vysypání, kdežto tady si místo vysypání vybírá dítě.
Je to vlastní běh `RecyclingRun` (jako `TrafficLesson`), který si přívěs půjčí přes `TaskSlot`, takže zároveň nemůže
běžet jiný úkol.

## Uložení

`SaveData.Recycling`: `Cleared` (čtrnáct pravdivostních hodnot: která hromádka je odvezená), `FirstTry` (čtrnáct: u
které to bylo napoprvé) a `BigCleanup` (pohár). Otevřená druhá řada se neukládá, plyne z `Cleared`. Rozjetá jízda se
neukládá: po nahrání je hromádka zpátky na svém místě a jede se pro ni znovu, jako u etapy rallye a lekce na hřišti.
Pravidlo `HasInvalidRecycling` v `OutlandRules`: čtrnáct hodnot, `FirstTry` jen u odvezené hromádky, hromádka druhé
řady jen s otevřenou řadou, pohár jen se všemi čtrnácti, panel jen u Metoděje. Uložení a obnova jsou v
`Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdnou kartičkou.
`SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `RecyclingSite.cs` (hledání dvora a hromádek), `World.Recycling.cs` (plánování, `InRecyclingZone`,
  stavba).
- `Buildings`: `RecyclingYard.cs` (plot, okruh, dvě řady kontejnerů s víky, plachta druhé řady, barevná pole, věci,
  které vzniknou), `RecyclingPlans.cs` (sedm druhů, věci, barvy, řady, mince, rozměry, rychlost zastavení),
  `LitterPiles.cs` (hromádky a kytičky místo nich, `MultiMesh`).
- `Tasks`: `RecyclingRun.cs`, běh bez uzlů scény: co je na přívěsu, na kterém poli auto stojí, správně nebo špatně,
  razítko, otevření druhé řady, velký úklid. Dá se celý vyzkoušet bez scény.
- `Characters`: `RecyclerRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, mýval v `CharacterCatalog.cs`, mýválek v
  `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `Vehicles`: hromádky odpadu na přívěsu v `Trailer.cs` (nové `HaulLoad` 17 až 23 pro plast, papír, sklo, bio, kovy,
  kartony a oblečení; čísla se ukládají a nikdy se nemění) a smíšený pytel jako pět malých hromádek.
- `App`: `Game.Recycling.cs` (tenký: panel, začátek a konec jízdy, odměny), systém `recycling` v `Game.Systems.cs`,
  panel v `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v `OutlandTexts.cs`.
- `Ui`: `GameUi.Recycling.cs` (ekokartička, rohový panel s obrázkem nákladu), `WastePicture.cs` (lahev, noviny,
  sklenice, ohryzek, plechovka, krabice od mléka, tričko a další jako vektorové obrázky).
- Cinknutí a zabzučení jsou zvuky generované pro každou instanci, nikdy ve `static` poli (`docs/LESSONS.md`).

## Kontroly

`recycling-checks` projde dvůr vstupy samotné hry: rozhovor s Metodějem, kartičku, jízdu pro hromádku a naložení,
šipky na pole jen u prvního nákladu druhu, vysypání správně i špatně (zavřené víko, bliknutí, žádné mince dolů),
zavřenou druhou řadu a její hromádky schované, dokud první řada nemá všechna razítka, a otevření řady potom, razítko s
hvězdičkou i bez, věc, která vznikne po druhém nákladu, vzdání jízdy, uložení a nahrání během jízdy i po ní, velký
úklid s chybou i bez a mýválka. Na 40 seedech ověří, že dvůr a čtrnáct hromádek najde skoro každé údolí.
`world-fingerprint-checks` hlídá nový otisk `seed-N.recycling.txt` a to, že se žádný starší nezměnil.

## Výkon

Plot je `MultiMesh`, kontejnery, hromádky, kytičky a věci jsou malé díly z `Art`, které na dálku schová
`DistantDetails` jako všechno ostatní v údolí. Žádné nové světlo, bliknutí kontejneru je jen emise materiálu.

## Snímky

`run.ps1 -Capture -View recycling` (dvůr shora s druhou řadou pod plachtou), `recycling-full` (obě řady a všechny
věci, které vznikly), `recycling-close`, `recycling-panel` (prázdná a plná kartička), `recycling-pile` (hromádka u cesty
a kytičky po ní), `recycling-tip` (přívěs se vyklápí do kontejneru), `recycling-wrong` (zavřené víko a blikající
správný kontejner) a `recycling-mixed` (velký úklid s pěti obrázky v rohu).

## Postup

1. **Místo a model.** `PlanRecyclingYard`, `InRecyclingZone`, dvůr se dvěma řadami kontejnerů, hromádky, nový otisk
   a první `recycling-checks`.
2. **Metoděj a kartička.** Postava, panel, razítka, uložení.
3. **Jízda a vysypání.** `RecyclingRun`, náklady na přívěsu, šipky, barevná pole, víka, cinknutí a zabzučení, rohový
   panel, kytičky místo hromádek a věci, které vzniknou.
4. **Druhá řada, velký úklid a mýválek.**

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Zastavit na poli s přívěsem.** Auto s přívěsem je dlouhé a okruh musí mít dost místa, aby se dalo zastavit na
  každém poli zvlášť a jet dál bez couvání. Pole jsou proto po 7 m od sebe a otočka na konci U je široká.
- **Hádání.** Dítě může jezdit od kontejneru ke kontejneru, dokud se víko neotevře. Proti tomu je hvězdička za
  napoprvé a pohár velkého úklidu jen s nejvýš jednou chybou, ne trest.
- **Hromádky u cest** nesmí ležet na mostě, v brodu ani v zatáčce, kde by do nich dítě vjelo. Leží na krajnici a
  nejsou překážka: auto jimi projede.
- **Bílý kontejner** v obcích bývá i na čiré sklo. Ve hře čiré sklo není (všechno sklo jde do zelené), takže se bílá
  s ničím neplete; kdyby se čiré sklo někdy přidalo, oblečení by potřebovalo jinou barvu.
- **Místo blízko starého údolí** pro dva plány vedle sebe (hřiště a dvůr). Když se blízko nenajde, hledá se dál po
  okruhu.

## Co rozhodl uživatel

1. Sedm druhů: k plastu, papíru, sklu a bioodpadu i **kovy, nápojové kartony a oblečení**.
2. „Postav ho“: platí všechny navržené volby. Postava je **mýval popelář Metoděj**, kontejnery mají **jen barvu**
   (obrázek kontejneru se ukáže až po chybě v rohovém panelu), **dvě řady po sobě**, **dvě hromádky od každého
   druhu** (čtrnáct), **velký úklid** na konci a odměna je **mýválek Šustík**, obyčejný mazlíček za autem.

## Jak to dopadlo

Postaveno podle plánu; rozdíly a co se ukázalo:

- **Jízda vpravo.** Kdo jede do dvora (+Z), má pravou ruku na −X, takže pruh dovnitř a první řada jsou na −X a druhá
  řada na +X; kontejnery stojí řidiči po pravé ruce. První návrh to měl obráceně.
- **Pořadí kontejnerů** v řadě se losuje podle semínka (`RecyclingPlans.SlotsOf`), aby si dítě pamatovalo barvu, ne
  místo; první řada zůstává v pruhu dovnitř a druhá v pruhu ven.
- **Bez `HaulLoad` a `HaulTrip`.** Ty se při nakládání ptají a sypou na jednom místě. Přívěs dostal náklad, který se
  neukládá (`Trailer.SetCargo`): hromádku nebo pytel velkého úklidu; sklápí se jako dřív a po vysypání zmizí.
- **Jízda jde hromádku za hromádkou.** Po vysypání šipky vedou rovnou k další hromádce a k Metodějovi se jezdí jen pro
  kartičku. Jízda skončí, když začne jiný úkol nebo se nahraje hra; tlačítko „vzdát“ není potřeba.
- **Hromádky jsou samostatné uzly**, ne `MultiMesh`: je jich čtrnáct a každá má jiný tvar.
- **Mýval** měl nejdřív černou pásku přes oči jako klobouk; páska je teď za očima, takže z ní koukají.
- **Hvězdička** za napoprvé je bílá s tmavým okrajem, protože žlutá na žlutém razítku plastu nebyla vidět. Žlutá plastu
  je sytější (`ffdc2e`), aby se nepletla s oranžovou kartonů.
- **Snímek `recycling-tip`** ukazuje auto na poli plastu hned po vysypání (mince a další věta): přívěs se sklápí ve
  vlastních snímcích hry, takže zachytit ho v půli nejde.
- Kontroly (`recycling-checks`, 402 kontrol) projdou na čtyřiceti semínkách; dvůr i hromádky se našly na všech. Staré
  otisky údolí zůstaly beze změny a přibyl `Tests/Worlds/seed-N.recycling.txt`.

## Další nápady

- Sklo ze zeleného kontejneru jako střepy pro **sklárnu**, která ze skla dělá sklenice pro vesnici.
- **Popelářské auto:** Metoděj jednou za čas objede vesnici a dítě jede za ním a vysypává popelnice u domků.
- Věci, které do žádného kontejneru nepatří (baterie, rozbitý talíř, žárovka), se vozí do zvláštní bedny na dvoře.
- Oblečení z bílého kontejneru si obléknou obyvatelé vesnice: zvířátko, které ho dostalo, má nový šátek nebo čepici.
