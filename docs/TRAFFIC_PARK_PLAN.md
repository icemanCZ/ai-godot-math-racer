# Návrh: dopravní hřiště čápa strážníka Kamila

**Stav:** hotovo; co se oproti návrhu změnilo, popisuje oddíl „Jak to dopadlo“ na konci.

Další činnost pro dítě v první třídě, které ještě neumí číst, po tleskání slov (`QuizType.Claps`). Tentokrát to
**není kvíz**: nic se nevybírá z tlačítek, dítě se učí **jízdou**. Prvňáčci v prvouce probírají bezpečnost na silnici
a mnoho škol s nimi jezdí na skutečné dopravní hřiště. Ve hře je to přirozené, protože dítě tu stejně celou dobu řídí.

## Nápad v jedné větě

Kousek za starým údolím stojí **dopravní hřiště**: malé městečko s ulicemi, křižovatkou se **semaforem**, **přechodem
pro chodce**, značkou **STOP** a ulicí u školky, kde se jezdí pomalu. **Čáp strážník Kamil** v bílých rukavičkách
učí dítě v **pěti lekcích** pravidla silnice a po **závěrečné jízdě** mu vydá **řidičský průkaz** se šesti razítky.
Za celý průkaz přileze **šnek Pomalík**, nejpomalejší účastník silničního provozu, a jezdí na střeše auta.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Červená znamená stůj a zelená jeď, u přechodu se zastaví, když někdo jde, u
  STOP se zastaví úplně a u školky se jezdí pomalu. Navíc **vpravo a vlevo**, se kterými má v šesti letech potíže
  skoro každé dítě a které se jinde ve hře nikdy neprocvičují.
- **Nic se nečte.** Značky se poznají podle tvaru a barvy (osmiúhelník STOP, trojúhelník s dětmi, modrý čtverec
  přechodu), semafor podle světla a co se má dělat, říká Kamil nahlas. Panel je průkaz s obrázky razítek.
- **Je to opak závodu.** Všude jinde ve hře se jede co nejrychleji. Tady se dítě učí zastavit a zpomalit a hra ho za
  to chválí. Rychlost ukazuje v rohu obrázek **šneka a zajíce**, ne číslo.
- **Chyba se nikdy netrestá mincemi.** Kamil zapíská na píšťalku, řekne, co se stalo, a auto se vrátí kousek zpátky,
  aby to dítě zkusilo znovu. Lekce skončí, až se pravidlo povede.
- **Staví na tom, co ve hře funguje.** Šipky cesty jsou `RouteGuide`, chodci jsou zvířátka, která hra už kreslí,
  panel s razítky je jako `KeeperStamps`, odměna je mazlíček a hlas je `Speak`.

## Postavy

- **Čáp strážník Kamil** (`TrafficWardenRole`, `ActorIds.TrafficWarden` 87): stojí u vjezdu na hřiště v bílé čepici
  s píšťalkou a v bílých rukavičkách. Žlutou značku má, dokud průkaz nemá všech šest razítek. Během lekce stojí
  uprostřed hlavní křižovatky na stupínku a ukazuje křídlem, jako skutečný strážník.
- **Chodci na přechodu** (jen na pohled, jako zvířátka na hřišti): kachní maminka s kachňátky, ježek a zajíček. Čekají
  u přechodu a přejdou, když auto zastaví.
- **Šnek Pomalík** (`CollectorPetKind.Snail`): za celý průkaz jezdí na střeše auta a když auto stojí, vystrčí růžky.

Jiná jména: čáp strážník Bohumil, sova strážnice Zdenička, jezevec policista Lojza (jezevec už je ve hře dvakrát).
Čáp se hodí, protože je vysoký, bílo-černý jako uniforma a dlouhými křídly „řídí dopravu“.

## Místo

`World.PlanTrafficPark` běží po lodi (`PlanShip`) s náhodnými čísly vlastními, takže se nic, co v údolí už bylo,
nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.trafficpark.txt`.

- **Velikost:** auto je 1,85 × 3,1 m. Ulice široké 7 m s chodníky v mřížce tři krát tři ulice se čtyřmi bloky po 14 m
  dají hřiště asi **60 × 60 m** s plotem a jedním vjezdem.
- **Hledání jako u hradu a balónu:** obě strany okruhu po 8 m, **co nejblíž silnici ze starého údolí**, protože je to
  činnost pro nejmenší a má se najít brzy. Celý půdorys mimo silnice, řeky, písek, mosty a místa jiných plánů a 120 m
  od statků, majáku, draka, balónu, hradu, loděnice, doupat a ohrady ovcí. Rozdíl výšek terénu nejvýš 2 m.
- **Terén se nemění.** Hřiště je asfaltová deska na nízkém soklu, který vyrovná svah, s nájezdem u vjezdu (jako molo
  přívozu na kůlech). Rostliny, tráva, věci u cesty a divoká zvířata půdorys vynechají přes `InTrafficParkZone`, kterou
  se ptá `InBorderfolkZone`.
- **Údolí bez místa** hřiště nemá. `traffic-park-checks` na 40 seedech ověří, že místo najde skoro každé údolí, a seedy
  otisků (1, 42, 7421) ho mít musí.

## Hřiště

Mřížka ulic s bílými čarami, obrubníky a chodníky. V blocích stojí malé domky: **školka** s prolézačkou, obchod s
ovocem, hasičárna a kašna. Na hřišti je:

- **hlavní křižovatka se semaforem** (červená, oranžová, zelená) a bílou čarou, před kterou se staví;
- **přechod pro chodce** se zebrou a modrou čtvercovou značkou;
- **křižovatka se značkou STOP** (červený osmiúhelník) a plnou čarou;
- **ulice u školky** s trojúhelníkem „Pozor, děti“ a zpomalovacím prahem;
- dvě obyčejné křižovatky, kde se odbočuje.

## Lekce

Kamilův panel (`GameState.TrafficParkStatus` 43, `GameUi.TrafficParkPanel`) je **řidičský průkaz**: autíčko dítěte v
malém 3D portrétu a šest kolečkových razítek, každé s obrázkem své lekce (semafor, zebra, dvě ruce se šipkami, STOP,
trojúhelník s dětmi, pohár). Razítko, které ještě chybí, je šedé. Pod každým je zelená fajfka
(`UiIntent.TrafficLesson`), která lekci spustí, a Kamil ji řekne nahlas. Lekce jdou po sobě, ale odemčené se dají jet
znovu. Každá lekce je jedna jízda po hřišti asi na minutu a půl; zlaté šipky (`RouteGuide`) vedou dítě ulicemi, kromě
lekce 3.

1. **Semafor.** „Na červenou stůj, na zelenou jeď.“ Auto jezdí dokola přes hlavní křižovatku. Když se blíží, naskočí
   červená; jakmile auto stojí před čarou, za dvě vteřiny přijde oranžová a zelená. Projetí na červenou: písknutí.
   Razítko za tři zastavení bez chyby za sebou.
2. **Přechod pro chodce.** U zebry čekají zvířátka. Když auto zastaví před přechodem, přejdou a zamávají. Vjede-li auto
   na zebru, když na ní někdo je nebo čeká, písknutí a zvířátka uskočí zpátky na chodník. Tři přechody bez chyby.
3. **Vpravo a vlevo.** Žádné šipky. Před každou křižovatkou Kamil řekne „Na křižovatce odboč **doprava**“ nebo
   „doleva“ (a někdy „jeď **rovně**“). Správně odbočené dá zelenou hvězdičku v rohu. Po chybě Kamil řekne „To bylo
   doleva. Doprava je na straně ruky, kterou držíš lžíci“ a v rohu se rozsvítí **ruka se šipkou** na správné straně;
   auto se vrátí před křižovatku. Šest odboček, pět z nich napoprvé správně.
4. **STOP.** U osmiúhelníku se musí zastavit **úplně** (auto skoro stojí aspoň půl vteřiny), až pak jet dál. Kdo jen
   přibrzdí, uslyší píšťalku. Tři zastavení.
5. **Pozor, děti.** Ulice u školky: od trojúhelníku po konec ulice se smí jet jen pomalu. V rohu je **tachometr bez
   čísel**: šnek vlevo, zajíc vpravo a ručička; v ulici u školky je pole zajíce červené. Kamil řekne „Jeď pomaloučku
   jako šnek“. Za dva průjezdy pomalu razítko; když auto jede moc rychle, děti na prolézačce se zastaví a Kamil zapíská.
6. **Závěrečná jízda.** Celé hřiště najednou: šipky vedou dítě přes všechno, odbočky říká Kamil, semafor naskočí
   náhodně. Kdo projede bez písknutí (nebo nejvýš s jedním), dostane poslední razítko, pohár a Kamil vydá průkaz.

Kamil mluví vždycky dvakrát: na začátku lekce řekne pravidlo celé a u každého místa jen krátce („Červená. Stůj!“).
Za každé správné zastavení nebo odbočení pochválí („Výborně!“), aby se dítě učilo z úspěchu, ne z písknutí.

Lekce se dá kdykoli opustit: kdo vyjede z hřiště nebo stiskne Escape, lekci vzdá a může ji jet znovu.

## Odměny

- za první razítko každé lekce 5 mincí (`TrafficParkPlans.LessonCoins`), za závěrečnou jízdu 15 mincí;
- za opakovanou lekci 1 mince za každé místo projeté bez chyby (aby se dítě vracelo procvičovat, ale netěžilo mince);
- za celý průkaz **šnek Pomalík** a na hřišti zavlaje vlajka s autíčkem dítěte.

## Otázky

Žádné. Dopravní hřiště je první činnost za starým údolím bez kvízu, proto nemá hodnotu `Departure` a nebere nic z
`QuizSession`.

## Uložení

`SaveData.TrafficPark`: `Stamps` (šest pravdivostních hodnot, které lekce mají razítko). Rozjetá lekce se neukládá: po
nahrání se jede znovu od začátku, jako etapa rallye. Pravidlo `HasInvalidTrafficPark` v `OutlandRules` (šest razítek,
závěrečné jen se všemi pěti lekcemi, panel strážníka jen u strážníka). Uložení a obnova jsou v `Game.Persistence.cs`,
nové pole je v `LegacySaves.AddedAfterVersion5` a stará hra se nahraje s prázdným průkazem. `SaveStore` ani
`SaveDataV4` se nemění a verze uložené hry zůstává 5.

Průkaz jde začít znovu (2026-12-16, hráč chtěl lekce plnit znovu): kulatá šipka dole v Kamilově panelu a po ní zelená
fajfka otázky smaže razítka a lekce se otevírají znovu od první. Šnek Pomalík zůstává a mince za razítko se platí jen
jednou: `SaveData.TrafficPark.Earned` drží razítka kdy získaná a za razítko získané podruhé se platí jen místa lekce.
Vlajka vlaje, dokud je průkaz plný. Stejně jdou začít znovu karty ostatních lekcí (`StampCard`, viz
`docs/ARCHITECTURE.md`).

## Kód

- `Valley`: `TrafficParkSites.cs` (hledání místa), `World.TrafficPark.cs` (plánování, `InTrafficParkZone`, stavba).
- `Buildings`: `TrafficPark.cs` (deska, ulice, domky, plot), `TrafficSigns.cs` (semafor, značky, zebra),
  `TrafficParkPlans.cs` (lekce, cesty po hřišti, mince, rychlosti).
- `Tasks`: `TrafficLesson.cs`, lekce bez uzlů scény: kde auto je na mřížce, co se po něm na kterém místě chce
  (zastavit, nevjet, odbočit, jet pomalu), písknutí, návrat zpět a razítko. Dá se celá vyzkoušet bez scény.
- `Characters`: `TrafficWardenRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, čáp v `CharacterCatalog.cs`, šnek v
  `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.TrafficPark.cs` (tenký: panel, start a konec lekce, odměny), systém `traffic-park` v `Game.Systems.cs`,
  panel v `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v `OutlandTexts.cs`.
- `Ui`: `GameUi.TrafficPark.cs` (průkaz s razítky), `TrafficHud.cs` (rohový panel: značka místa, ruka se šipkou,
  tachometr se šnekem a zajícem), `SignPicture.cs` (značky jako vektorové obrázky).
- Píšťalka je zvuk generovaný pro každou instanci, nikdy ve `static` poli (`docs/LESSONS.md`).

## Kontroly

`traffic-park-checks` projde hřiště vstupy samotné hry: rozhovor s Kamilem, průkaz, každou lekci jednou správně a
jednou s chybou (projetí na červenou, vjetí na obsazený přechod, odbočení na špatnou stranu, nedobrzdění u STOP, rychlá
jízda u školky), návrat auta po chybě, razítka a mince, opakovanou lekci, vzdání lekce vyjetím z hřiště, uložení a
nahrání během lekce i po ní, závěrečnou jízdu a šneka. Na 40 seedech ověří, že místo najde skoro každé údolí.
`world-fingerprint-checks` hlídá nový otisk `seed-N.trafficpark.txt` a to, že se žádný starší nezměnil.

## Výkon

Domky, obrubníky, čáry a plot jsou pár `MultiMesh` a spojené statické díly (`StaticMeshes`), značky jsou malé a
schovají se na dálku (`DistantDetails`). Semafor má jedno světlo, které svítí jen během lekce. `./benchmark.ps1` se
změří před a po, na návsi a na hřišti.

## Snímky

`run.ps1 -Capture -View traffic-park` (hřiště shora), `traffic-park-close`, `traffic-park-night`, `traffic-park-panel`
(prázdný a plný průkaz), `traffic-light` (auto před červenou), `traffic-crossing` (kachňátka na zebře),
`traffic-turn` (ruka se šipkou po chybě) a `traffic-slow` (tachometr u školky).

## Postup

Jedna fáze je jedna větev a jeden PR. Po každém commitu prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré
otisky v `Tests/Worlds` se nemění.

1. **Místo a model.** `PlanTrafficPark`, `InTrafficParkZone`, hřiště se značkami a semaforem, nový otisk a první
   `traffic-park-checks`. Výkon před a po.
2. **Strážník a průkaz.** Kamil, panel, razítka, uložení `Stamps`.
3. **Lekce 1, 2, 4 a 5.** `TrafficLesson`, semafor, chodci, STOP, tachometr, píšťalka a návrat auta.
4. **Vpravo a vlevo a závěrečná jízda.** Pokyny k odbočení, ruka se šipkou, závěrečná jízda, šnek a vlajka.

## Rizika

- **Jak poznat „zastavil“.** Auto po puštění plynu dojíždí. Práh rychlosti a doba stání (`StopSpeed`, `StopSeconds`)
  se musí vyladit hraním, aby dítě nepískalo, když opravdu zastavilo.
- **Vpravo a vlevo z pohledu kamery.** Kamera jede za autem, takže vpravo na obrazovce je vpravo pro auto. Při couvání
  nebo otočené kameře by se to pletlo, proto se pokyn dává jen při jízdě vpřed.
- **Místo blízko starého údolí.** Rovných 60 × 60 m blízko silnice ze starého údolí nemusí být všude. Když se nenajde
  do určité vzdálenosti, hledá se dál po okruhu.
- **Návrat auta po chybě** nesmí dítě vyděsit ani postavit auto do domku. Auto se vrátí na pevný bod před místem
  (`TrafficParkPlans.ResetPoint`), natočené po směru ulice.

## Co rozhodl uživatel

1. Postava je čáp strážník Kamil.
2. Hřiště je otevřené hned od začátku, bez dopisu od pošťáka.
3. Všech pět lekcí i se STOP a závěrečná jízda.
4. Odměna je šnek Pomalík, ale jako obyčejný mazlíček, který jezdí za autem jako ostatní, ne na jeho střeše.

## Další nápady

- Značka zákaz vjezdu a jednosměrka: šipky vedou kolem, dítě nesmí vjet do zakázané ulice.
- Kruhový objezd s blinkrem: dítě zabliká, než z něj vyjede.
- Noční jízda se světly: na hřišti se setmí a dítě musí rozsvítit.
- Kamarád z vesnice jako chodec, kterého dítě pustí přes přechod a který mu pak zamává ve vesnici.

## Jak to dopadlo

Hřiště je postavené celé v jedné větvi. Žádná fixtura ani starý otisk se nezměnily, přibyly jen otisky
`seed-1.trafficpark.txt`, `seed-42.trafficpark.txt` a `seed-7421.trafficpark.txt`. Proti návrhu:

- **Žádná deska ani sokl.** Ulice, chodníky, trávníky a čáry jsou jedna síť barev na vrcholech, která leží na terénu,
  jak je. Proto se místo hledá s povoleným rozdílem výšek 2,5 m, pak 4 m a nakonec 6 m. Všechny tři seedy otisků
  potřebovaly 4 m. Místo je nejbližší ke středu vesnice podél silnic za starým údolím, po 8 m na obou stranách.
- **Šnek Pomalík** jezdí za autem jako ostatní mazlíčci, jak rozhodl uživatel; čeká u Kamila, dokud průkaz nemá
  všech šest razítek.
- **Kamil stojí u vjezdu** i během lekce, ne na stupínku uprostřed křižovatky. Když zapíská, zastaví se i děti na
  prolézačce u školky.
- **Chodci jsou jen kachny:** maminka a dvě kachňátka. Mimo lekci přechodu a závěrečnou jízdu odpočívají u kašny, aby
  u zebry nečekal nikdo, koho by auto smělo objet.
- **Šipky jsou vlastní** zlaté šipky hřiště (`TrafficPark.ShowArrows`), ne `RouteGuide`. Lekce vpravo a vlevo i
  závěrečná jízda jsou bez šipek a řídí je jen Kamilův hlas.
- **Semafor** svítí v lekci červeně, dokud auto nepostojí u čáry; pak přijde na 1,2 s červená s oranžovou a zelená. V
  závěrečné jízdě je červená v 65 % průjezdů.
- **Chyba nesmaže, co už se povedlo.** Auto se po písknutí vrátí před místo a počet zvládnutých míst zůstane. Lekce
  vpravo a vlevo chce šest správných odboček; při chybě Kamil zopakuje pokyn a v rohu se ukáže ruka se šipkou.
- **Vpravo a vlevo:** doprava je „na straně ruky, kterou podáváš na pozdrav“, doleva „na straně srdíčka“. Lžíce by
  nesedělo dětem, které jedí levou rukou.
- **Opakovaná lekce** platí jen minci za každé zvládnuté místo, mince za razítko jen poprvé.
- **Lekce skončí vyjetím z hřiště** (auto je víc než 3 m za plotem déle než vteřinu) nebo nahráním hry. Escape hru jen
  pozastaví, jako všude jinde.
- **Průkaz v panelu** je karta se šesti obrázky lekcí a zeleným razítkem. Portrét autíčka v něm není.
- **Soubory:** místo je `Valley/TrafficParkSite.cs`. Rohový panel a obrázky jsou v `Ui/GameUi.TrafficPark.cs` a
  `Ui/TrafficPicture.cs` (`TrafficPicture`, `TrafficDial`, `TrafficDots`). Systém se jmenuje `traffic park` a snímky
  připravuje `Diagnostics/TrafficCaptures.cs`.
- **České dopravní značky** podle vyhlášky 294/2015 Sb., aby je dítě poznalo i na ulici:
  - P 6 „Stůj, dej přednost v jízdě!“ je červený osmiúhelník s bílým lemem a nápisem STOP;
  - IP 6 „Přechod pro chodce“ je modrý čtverec s bílou linkou, v něm bílý trojúhelník a pán v klobouku, který jde
    přes zebru;
  - A 10 „Světelné signály“ je výstražný trojúhelník se třemi světly a stojí na cestě k semaforu;
  - A 12b „Děti“ je výstražný trojúhelník, v němž jde menší holčička v sukýnce a větší kluk s aktovkou;
  - IP 2 „Zpomalovací práh“ je modrý čtverec s hrbolem v bílém trojúhelníku a stojí u prahu.

  Výstražný trojúhelník má červený okraj a tenký bílý lem. Obrázky lekcí v průkazu a v rohovém panelu mají stejné
  značky. Trojúhelník je tenký hranol (`PrismMesh`), protože válec Godotu má nejméně čtyři strany, takže z něj
  vycházel kosočtverec.
- **Snímky:** `traffic`, `traffic-full`, `traffic-close`, `traffic-panel`, `traffic-light`, `traffic-zebra`,
  `traffic-turns`, `traffic-stop`, `traffic-nursery` a `traffic-signs`, který ukazuje značky IP 6 a A 10 zepředu.
- **Výkon** se `./benchmark.ps1` neměřil. Benchmark měří náves a hřiště leží daleko za ní. Plot a šipky jsou
  `MultiMesh` a světla semaforu nesvítí skutečným světlem, jen emisí materiálu.
