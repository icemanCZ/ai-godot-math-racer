# Návrh: záchranná stanice bernardýna Barryho

**Stav:** hotovo (schváleno 2026-12-08)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti (`TRAFFIC_PARK_PLAN.md`), sběrném
dvoře (`RECYCLING_PLAN.md`) a hodinovém náměstí (`CLOCK_TOWER_PLAN.md`). Zase to **není kvíz**: dítě nic nevybírá
z nabídky odpovědí, ale **samo vytočí číslo, vyjede s hasičským autem, sanitkou nebo policií a pomůže**. Prvouka první
třídy učí bezpečné chování, jak si říct o pomoc a jak mluvit s operátorem tísňové linky, a ve hře to zatím nic neučí.

## Nápad v jedné větě

Za starým údolím stojí **záchranná stanice** se třemi garážemi: **červenou hasičskou (150)**, **žlutozelenou sanitkou
(155)** a **modrobílou policejní (158)**, a na věži nad nimi svítí **112**. Když v údolí někdo potřebuje pomoc, zazvoní
velký telefon, dítě **vytočí správné číslo**, vjede do správné garáže, **auto dostane maják a sirénu** a jede pomoct:
uhasit hořící kupku sena, opatrně odvézt zraněného ježka nebo najít ztraceného zajíčka a dovézt ho domů. **Bernardýn
záchranář Barry** učí dítě v **šesti lekcích** a po **velkém poplachu** za ním běhá **štěně dalmatina Flíček**.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Tři čísla tísňových linek a 112 pro všechno, kdo jezdí s jakým autem a co dělá,
  že všechna záchranná auta mají modrý maják, a hlavně **co říct do telefonu: co se stalo, kde to je a jak se
  jmenuju**. K tomu pravidla, která se v první třídě probírají: oheň není hračka, při požáru utíkám ven a neschovávám
  se, když se ztratím, zůstanu stát a řeknu policistovi, jak se jmenuju a kde bydlím.
- **Ruka si to zapamatuje.** Číslo se netiskne z nabídky, **vytáčí se na telefonu** se stejnými klávesami, jaké má
  mobil doma: jedna, pět, nula a zelené sluchátko. To je dovednost, kterou dítě opravdu potřebuje.
- **Nic se nečte.** Čísla jsou číslice, které prvňáček zná z matematiky. Co se stalo, ukazuje rohový panel obrázkem
  (kouř nad kupkou sena, ježek s obvázanou tlapkou, plačící zajíček) a Barry to říká nahlas. Garáže se poznají podle
  barvy, obrázku auta a čísla na vratech.
- **Orientace v údolí.** Kdo volá, řekne, **co vidí kolem sebe** (větrný mlýn, kamennou bránu, obří muchomůrku), a
  dítě podle toho místo najde. Tak se učí, proč je důležité říct, kde jsem, a zároveň poznává údolí.
- **Chyba se netrestá.** Špatné číslo: telefon zatůtá obsazeno a Barry řekne, komu se dovolalo („To je policie. Kdo
  hasí oheň?“). Špatná garáž: vrata zůstanou zavřená a ty správné bliknou. Mince se nikdy neberou.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako hodinové náměstí, lekce běží jako `ClockLesson`, razítka
  jsou jako na hodinářském listu, místa nehod v údolí jako zastavené hodiny, přívěs nese náklad, který se neukládá
  (`Trailer.SetCargo`), hlas je `Speak` a osm divů kartografky (`LandmarkModels`) dává místa, podle kterých se volající
  orientují.

## Postavy

- **Bernardýn záchranář Barry** (`RescuerRole`, `ActorIds.Rescuer` hned po `Clockmaker`, `Last` se posune): velký
  hnědobílý bernardýn v oranžové záchranářské bundě s reflexními pruhy, s helmou na hlavě a se soudečkem na krku.
  Stojí na dvoře stanice u velkého telefonu. Žlutou značku má, dokud průkaz malého záchranáře nemá všech sedm razítek.
  Pes jako postava ve hře zatím není (štěně ovčáka Alík je mazlíček).
- **Štěně dalmatina Flíček** (`CollectorPetKind.Dalmatian`): bílé s černými flíčky, jako psi, kteří kdysi běhali před
  hasičskými povozy. Za celý průkaz **běhá za autem** jako ostatní mazlíčci.
- **Kdo volá:** zvířátka z údolí, která ve hře už jsou nebo se jim podobají (ježek, liška, kachna, zajíc), takže dítě
  nepotřebuje nikoho nového poznávat.

Jiná jména: bernardýn Bernard, bernardýnka Bára, jezevec hasič Hugo. Štěně Fleka, Puntík.

## Místo

`World.PlanRescueStation` běží po hodinovém náměstí (`PlanClockTower`) s náhodnými čísly vlastními, takže se nic, co v
údolí už bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.rescue.txt`.

- **Stanice** je dvůr asi **40 × 30 m** na rovném místě u silnice za starým údolím. V zadní části stojí budova se
  **třemi garážemi** vedle sebe: červená vrata s hasičským autem a číslem 150, žlutozelená se sanitkou a 155,
  modrobílá s policejním autem a 158. Nad nimi je **věž** se sirénou a velkou cedulí 112. Vrata se otevírají, když k nim
  přijede auto, a uvnitř je vidět auto té služby.
- **Velký telefon** stojí na dvoře u Barryho jako sloup s obrovským sluchátkem; zazvoní a zabliká, když přijde volání.
- **Hydrant** (červený sloupek) stojí u vjezdu; z něho se plní cisterna na přívěse.
- **Ošetřovna** je čtvrtá, menší brána s červeným křížem na boku budovy, kam sanitka vozí pacienty.
- **Hledání místa jako u hodinového náměstí:** nejblíž středu vesnice podél silnic za starým údolím, mimo silnice,
  řeky, písek, mosty a místa jiných plánů (hřiště, sběrný dvůr a náměstí včetně), s postupně větším povoleným rozdílem
  výšek a na konci s volnějšími průchody, které běží jen tehdy, když přísné pravidlo nic nenašlo (`LESSONS.md`, obsah na
  všech semínkách). Rostliny a věci u cesty dvůr vynechají přes `InRescueZone`, na kterou se ptá `InBorderfolkZone`.
- **Místa pomoci v údolí** (hledají se jako zastavené hodiny, u silnic za starým údolím, 100 až 700 m od stanice, aspoň
  80 m od sebe a mimo zóny jiných míst): **čtyři kupky sena** na kraji pole s hydrantem u cesty opodál, **čtyři místa
  zraněných zvířátek** a **tři domečky ztracených mláďat** (nora, hnízdo, chaloupka), každý u jiného divu kartografky,
  aby se daly popsat. Kupka hoří, zvířátko čeká a mládě pláče jen během lekce, jinak tam není nic vidět.

## Auto jako záchranka

Když dítě vjede do otevřené garáže, auto dostane **maják na střechu** a **pruh v barvě služby** po boku a houká
sirénou té služby. Každé auto ve hře (retro, bugina, pickup, kombi) si ho nasadí po svém. Přívěs se změní podle
služby: **cisterna s hadicí** u hasičů, **nosítka pod stříškou** u záchranky a **klícka s polštářkem** u policie (pro
ztracené mládě). Barry k tomu řekne, že všechna záchranná auta mají **modrý maják** a že jim ostatní auta uhýbají.
Po lekci auto maják i pruh vrátí v garáži. Siréna je zvuk generovaný pro každou instanci, nikdy ve `static` poli
(`docs/LESSONS.md`), a houká potichu, ne naplno.

## Lekce

Průkaz malého záchranáře (`GameState.RescueStatus` 46, `GameUi.RescuePanel`) má **sedm razítek**: šest lekcí a velký
poplach. Lekce se otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou fajfkou
(`UiIntent.RescueStart`) a skončí, když auto vyjede ze stanice bez úkolu nebo se nahraje hra. V rohovém panelu je vždy
obrázek toho, co se má udělat.

1. **Tři garáže** (kdo pomáhá). Barry ukáže tři vrata. Dítě vjede ke každým, vrata se otevřou, auto uvnitř zahouká a
   rozbliká maják a Barry řekne, kdo v něm jezdí, co dělá a jaké má číslo: „Hasiči hasí oheň a pomáhají, když je
   nebezpečí. Jejich číslo je jedna pět nula.“ Na konci zasvítí věž se 112: „A když nevíš, komu volat, zavolej jedna
   jedna dva. To pomůže vždycky.“
2. **Volám o pomoc** (vytočit číslo). Velký telefon zazvoní, rohový panel ukáže, co se stalo (kouř nad kupkou, ležící
   ježek, plačící zajíček), a vedle obrázku **velký telefon s klávesnicí jako na mobilu**. Dítě vyťuká číslo a zelené
   sluchátko. Ozve se operátor a Barry dítěti napoví, co říct: „Řekni: co se stalo, kde to je a jak se jmenuješ.“ Pak se
   rozsvítí vrata té služby. Pětkrát, z toho jednou platí jen 112 („Nevíš? Jedna jedna dva!“). Při prvních dvou voláních
   svítí na telefonu správné klávesy, potom už ne. Na začátku Barry řekne: „Na tísňová čísla voláme jen, když se opravdu
   něco děje. Tady na stanici si to zkoušíme.“
3. **Hoří!** (hasiči). Nad kupkou sena v údolí stoupá kouř, vidět zdaleka. Dítě vytočí 150, vjede do červené garáže,
   na dvoře naplní cisternu u hydrantu (zastaví u něj a voda šplouchá, dokud není plno) a zlaté šipky ho vedou ke
   kouři. U kupky zastaví a hadice stříká, kouř řídne a oheň zhasne. Barry pak řekne pravidlo dne: „Sirky a zapalovač
   patří dospělým.“ a „Když hoří, utíkej ven a neschovávej se.“ Dvě kupky; u druhé už cisterna nevystačí a dítě dojede
   k hydrantu u cesty.
4. **Někdo se zranil** (záchranka). Ježek spadl z kola a bolí ho tlapka. Dítě vytočí 155, vyjede se sanitkou a
   šipky ho dovedou k ježkovi; ježek se naloží na nosítka. Zpátky se jede **opatrně**: rohový panel ukáže srdíčko a
   ježkův obličej, a když auto prudce brzdí, smykem zatáčí nebo skáče přes hrbol, ježek řekne „au“ a srdíčko bliká.
   Na ošetřovně mu Barry tlapku obváže. Dvě zvířátka; čím míň „au“, tím víc mincí, ale nic se neopakuje.
5. **Ztracené mládě** (policie). Někde v údolí pláče zajíček, který se ztratil. Dítě vytočí 158 a vyjede s policií.
   **Šipky nejsou, mládě se hledá ušima**: pláč je čím blíž, tím hlasitější, a rohový panel ukazuje ucho, které se
   zvětšuje. Když ho dítě najde, mládě řekne, kde bydlí, **obrázkem místa** („Bydlím u velkého dubu s dvířky.“), a dítě
   ho tam doveze k mamince. Barry řekne pravidlo dne: „Když se ztratíš, zůstaň stát. Řekni policistovi, jak se
   jmenuješ a kde bydlíš.“ Tři mláďata.
6. **Kde jsi?** (orientace). Volající neví, jak se místo jmenuje, a řekne jen, co vidí: rohový panel ukáže div
   kartografky (kamennou bránu, obří muchomůrku, dinosauří kostru…) a Barry ho popíše. **Šipky se ukážou až po minutě
   hledání.** Dvě volání, jedno pro hasiče a jedno pro záchranku. Na konci: „Vidíš? Když voláš o pomoc, vždycky řekni,
   co je kolem tebe.“
7. **Velký poplach** (závěrečná jízda). Tři volání za sebou v náhodném pořadí služeb, bez rozsvícených kláves, bez
   zlatých vrat a s šipkami jen po minutě. Chyba je špatné číslo nebo špatná garáž. S nejvýš dvěma chybami dostane dítě
   poslední razítko, Barry mu připne odznak, na věži zahouká siréna a **štěně Flíček vyběhne z garáže** a od té doby
   běhá za autem.

Které místo a které zvířátko se volá, losuje semínko hry a číslo pokusu, takže se lekce při opakování liší.

## Odměny

- 3 mince za každé volání vytočené napoprvé a 10 za razítko lekce (`RescuePlans`); opakovaná lekce dává jen minci za
  volání napoprvé, aby se dítě vracelo procvičovat, ale netěžilo mince;
- 5 mincí za uhašenou kupku, převezeného pacienta a dovezené mládě (u pacienta 2 až 5 podle počtu „au“);
- za celý průkaz **štěně dalmatina Flíček** a odznak malého záchranáře na průkazu;
- **maják pro vlastní auto.** Po velkém poplachu si dítě může v garáži hry (`Garage`) zapnout na své auto maják a
  troubení se změní v krátké zahoukání sirény. Jen pro radost, nic se tím nezrychlí.

## Otázky

Žádné. Záchranná stanice nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `RescueLesson`
(jako `ClockLesson`), který si přívěs drží jako hodinové náměstí v šesté lekci (`RescueUsesTrailer` drží ostatní úkoly s
přívěsem stranou a lekce skončí, když začne jiný úkol s přívěsem).

## Uložení

`SaveData.Rescue`: `Stamps` (sedm pravdivostních hodnot) a `Beacon` (jestli má auto zapnutý maják z odměny). Rozjetá
lekce se neukládá: po nahrání začne znovu, jako na hodinovém náměstí; hořící kupka zhasne, pacient i mládě jsou zpátky
na svém místě. Pravidlo `HasInvalidRescue` v `OutlandRules`: sedm hodnot, razítko lekce jen s razítky lekcí před ní,
maják jen se všemi razítky, panel jen u Barryho. Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v
`LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdným průkazem. `SaveStore` ani `SaveDataV4` se nemění a
verze uložené hry zůstává 5.

## Kód

- `Valley`: `RescueSite.cs` (hledání stanice a míst pomoci), `World.Rescue.cs` (plánování, `InRescueZone`, stavba).
- `Buildings`: `RescueStation.cs` (dvůr, budova se třemi garážemi a ošetřovnou, vrata, věž se 112, velký telefon,
  hydrant), `RescuePlans.cs` (lekce, volání, služby a jejich čísla, barvy a sirény, mince, rozměry),
  `RescueSpots.cs` (kupky s kouřem, zraněná zvířátka, domečky mláďat a hydranty u cest).
- `Tasks`: `RescueLesson.cs`, běh bez uzlů scény: které volání běží, vytočené číslice, správná služba, cisterna, počet
  „au“, nalezené mládě, chyby a razítko. Vytáčení i hodnocení jízdy jsou čisté funkce, takže se dají vyzkoušet bez
  scény.
- `Characters`: `RescuerRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, bernardýn v `CharacterCatalog.cs`, dalmatin v
  `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `Vehicles`: `RescueLivery.cs` (maják, pruh a siréna na každém ze čtyř aut), cisterna, nosítka a klícka na přívěse
  jako náklad, který se neukládá (`Trailer.SetCargo`).
- `App`: `Game.Rescue.cs` (tenký: panel, volání, začátek a konec lekce, odměny), systém `rescue` v `Game.Systems.cs`,
  panel v `Game.Panels.cs`, tlačítka (fajfka, klávesy telefonu, zelené a červené sluchátko) v `UiIntent.cs` a
  `Game.Intents.cs`, texty v `OutlandTexts.cs`.
- `Ui`: `GameUi.Rescue.cs` (průkaz, rohový panel, telefon) a `RescuePicture.cs` (služby a jejich auta, co se stalo,
  srdíčko, ucho, domečky a divy jako vektorové obrázky).
- Pláč mláděte je prostorový zvuk (`AudioStreamPlayer3D`), který slábne se vzdáleností; i ten se generuje pro každou
  instanci.

## Kontroly

`rescue-checks` projde stanici vstupy samotné hry: rozhovor s Barrym, průkaz, každou lekci se správným i špatným
číslem (obsazeno, žádné mince dolů) a se špatnou garáží (zavřená vrata), maják a pruh na všech čtyřech autech a jejich
vrácení, cisternu a hydrant, uhašení kupky, převoz pacienta s počítáním „au“ při prudkém brzdění, hlasitost pláče
podle vzdálenosti, dovezení mláděte domů, šipky až po minutě v šesté lekci, velký poplach se dvěma a se třemi chybami,
uložení a nahrání během lekce i po ní, štěně a maják z odměny. `ContentChecks` potřebuje stanici, Barryho, všechna
místa pomoci a štěně na každém semínku a projde se přes `./test.ps1 -Suite content -Seeds (1..300)`.
`world-fingerprint-checks` hlídá nový otisk `seed-N.rescue.txt` a to, že se žádný starší nezměnil.

## Výkon

Budova, vrata a auta v garážích jsou pár jednoduchých sítí. Kouř je jeden malý `GPUParticles3D` jen u hořící kupky a
jen během lekce. Maják bliká emisí materiálu, ne novým světlem. Na dálku vše schová `DistantDetails` jako jinde v
údolí.

## Snímky

`rescue` (stanice shora), `rescue-close` (tři garáže s otevřenými vraty), `rescue-phone` (rohový panel s telefonem),
`rescue-fire` (auto s cisternou u hořící kupky), `rescue-ambulance` (sanitka s ježkem na nosítkách a srdíčko v rohu),
`rescue-police` (ucho v rohu a mládě u cesty), `rescue-cars` (maják na všech čtyřech autech), `rescue-panel` (prázdný
a plný průkaz) a `rescue-pet` (štěně za autem).

## Postup

1. **Místo a model.** `PlanRescueStation`, `InRescueZone`, stanice s garážemi, místa pomoci, nový otisk, první
   `rescue-checks` a `ContentChecks`.
2. **Barry, průkaz a telefon.** Postava, panel, razítka, uložení, lekce 1 a 2.
3. **Auto jako záchranka.** Maják, pruh, sirény, náklady přívěsu.
4. **Lekce 3 až 6.** Hasiči, záchranka, policie a orientace podle divů.
5. **Velký poplach, štěně a maják z odměny.**

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Strach.** Oheň je jen kupka sena na poli, nikdy dům ani zvíře v nebezpečí, zraněný ježek má jen odřenou tlapku a
  všechno dobře dopadne. Siréna je tichá a krátká.
- **Volání doopravdy.** Dítě by si mohlo chtít zkusit 155 na skutečném telefonu. Barry to říká na začátku telefonní
  lekce i velkého poplachu a průkaz má obrázek telefonu se srdíčkem: voláme, jen když se opravdu něco děje.
- **Hledání po sluchu.** Pláč musí být slyšet i z reproduktorů notebooku. Kdo mládě do dvou minut nenajde, tomu se
  ukážou šipky; kontrola hlídá, že pláč u mláděte je aspoň čtyřikrát hlasitější než na 150 m.
- **Divy kartografky.** Šestá lekce potřebuje divy, které dítě nemusí znát; obrázek je proto velký a barevný a šipky
  přijdou po minutě. Místa pomoci se hledají jen u divů, které na daném semínku jsou.
- **Opatrná jízda** se nesmí změnit v trest. „Au“ jen ubírá mince (nejmíň 2) a nikdy nic nezastaví.
- **Přívěs.** Lekce 3 až 7 si přívěs drží jako hodinové náměstí; když je na něm náklad jiného úkolu, Barry řekne, ať
  ho dítě nejdřív doveze.

## Jiné nápady, které se zvažovaly

- **Stavebnice tvarů** (geometrie). Stavitel krtek potřebuje postavit domek podle obrázku z kostek: krychle, koule,
  válec, kužel a kvádr se vozí z lomu na přívěse a kladou **na, pod, vedle, před a za** to, co už stojí; potom se plot
  dostaví podle vzoru (červená, modrá, červená…) a druhá polovina domku se dostaví souměrně jako v zrcadle.
- **Hlásková pošta** (příprava na čtení). Poštovní vláček veze obrázky (pes, auto, máma) a dítě je rozváží do domečků,
  na jejichž dveřích je obrázek věci, která **začíná stejnou hláskou**; pošťák každou věc řekne nahlas. Nic se
  nečte, učí se ale první krok ke čtení: slyšet první hlásku.
- **Statek s mláďaty** a **zahrádka čtyř ročních období** z návrhu hodinového náměstí zůstávají ve hře taky.

## Co rozhodne uživatel

1. Jestli stavět záchrannou stanici, nebo jiný nápad.
2. Jméno a zvíře záchranáře (bernardýn Barry) a mazlíček (štěně dalmatina Flíček).
3. Jak se vytáčí číslo: **na velkém telefonu v rohovém panelu** jako na mobilu (doporučuju, je to dovednost, kterou dítě
   potřebuje doma), nebo autem po obří klávesnici na dvoře, kdy se zastaví na každé číslici.
4. Jestli může hořet kupka sena (doporučuju), nebo místo ohně zachraňovat kočku ze stromu.
5. Jestli smí po celém průkazu vlastní auto jezdit s majákem a troubit sirénou.

## Jak to dopadlo

Uživatel odpověděl „Postav ji“ (2026-12-08), takže platí všech pět doporučení a stanice je postavená podle plánu.
Rozdíly proti plánu:

- **Telefon** není v rohovém panelu, ale je to panel u Barryho (`GameState.RescueStatus`), který se otevře sám: když
  volání čeká a auto stojí na dvoře, telefon dvě a půl vteřiny zvoní a pak se zvedne. Velký obrázek ukazuje, co se
  stalo (a div, který volající vidí), pod ním je displej s vytočenými číslicemi, klávesy 0 až 9 jako na mobilu a zelené
  a červené sluchátko. Červené smaže číslice, a když žádné nejsou, položí telefon a lekce skončí.
- **Maják z odměny** se zapíná u Barryho na průkazu, ne v garáži hry. **Siréna místo troubení** není, protože auto ve
  hře troubit neumí; siréna zazní, když auto vyjíždí z garáže. Maják sedí na každém modelu auta nahoře nad nejvyšší
  viditelnou částí (`RescueLivery`).
- **Zvuky** nejsou nahrané ani generované, ale říká je hlas hry, jak by je řeklo dítě (uživatel, 2026-12-08: „pro
  zvuky použij existující syntetizátor řeči“): hasiči „Húúú, húúú“, záchranka „Tú tá, tú tá“, policie „Ijú, ijú“,
  telefon „Crrr, crrr“, obsazeno „Tú, tú, tú“, zavřená vrata „Ťuk, ťuk“, voda „Šplouch“, pláč „Bú hú hú“ a „Au, au“
  (`RescueTexts.Sound`, výška a rychlost v `Game.SayRescueSound`). Zvonění, voda a pláč se vynechají, když někdo
  mluví; Barryho slova hned po jiném zvuku na něj počkají. Tóny kláves nejsou, číslici řekne Barry.
- **Ztracené mládě** je zajíček, liščátko nebo kachňátko a jeho maminka čeká u divu, kde bydlí. Pláč zazní každé
  tři a půl vteřiny tak hlasitě, jak blízko je auto (`RescuePlans.CryLoudness`); na 10 m je asi sedmkrát hlasitější
  než na 150 m.
- **Cisterna** se plní na stanici u hydrantu; když dojde voda u velkého ohně, šipky vedou k hydrantu u cesty té kupky.
- **Kouř** není `GPUParticles3D`, ale pár světle šedých koulí, které stoupají (černý kouř na prvním snímku byl moc
  strašidelný); po uhašení z kupky stoupá jen bílá pára. Snímková frekvence se neměřila (`benchmark.ps1`).
- **Hledání místa:** sweep obsahu na semínkách 1 až 300 našel stanici i osm míst pomoci všude, na 153 semínkách při
  rozdílu výšek 2,5 m a na 147 při 4 m. Volnější průchody (6, 8 a 11 m) zůstávají pro jiná údolí.
- **Soubory:** místa pomoci a hydranty plánuje `World.Rescue.cs`, `RescueSite` je jen rámec; scény u cest jsou
  `RescueScenes.cs` (ne `RescueSpots.cs`), modely `RescueModels.cs`, texty a zvuky `RescueTexts.cs`, protože
  `OutlandTexts.cs` by přerostl délku souboru.
- **Skok hry** (auto přenesené hrou, ne odjeté) se nepočítá jako jízda, takže zraněné zvířátko kvůli němu nekřičí
  (`RescuePlans.Jump`).
- **Kontroly:** `rescue-checks` projde všech sedm lekcí na semínkách 1, 42 a 7421 včetně špatného čísla, špatných
  vrat, položeného telefonu, uložení uprostřed lekce, prázdné cisterny, prudkého brzdění, pláče, šipek po minutě a
  velkého poplachu se třemi a se dvěma chybami.
- **Snímky:** `rescue`, `rescue-full`, `rescue-close`, `rescue-panel`, `rescue-phone`, `rescue-garage`, `rescue-fire`,
  `rescue-ambulance` a `rescue-police`; `rescue-cars` a `rescue-pet` nejsou.
