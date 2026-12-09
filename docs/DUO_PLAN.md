# Návrh: mraveniště pro dva mravenců nosičů Tika a Taka

**Stav:** hotovo (2026-12-09)

První činnost, která je **jen pro hru ve dvou** (`Game.SplitScreen`, hra pro dva na rozdělené obrazovce). Dosud obě
auta hrála celou hru, ale každý úkol vedlo jen jedno z nich a druhé se mohlo jen dívat nebo sbírat mince
(`Game.Lead`). Tady **úkol udělají jen obě auta spolu**: jedno samo nestačí. Hodí se pro sourozence nebo pro dítě s
rodičem. Je to zase činnost pro prvňáčka, který ještě nemusí číst: čísla jsou i v tečkách a mravenci všechno říkají.

## Nápad v jedné větě

Za starým údolím je **mraveniště** a před ním louka s očíslovanými polštářky. Mravenci nosiči **Tik a Tak** všechno
nosí ve dvou, a tak chtějí, aby jim pomohla **dvě auta najednou**: zastavit spolu, najít stejné číslo, **složit
spolu číslo** (ty máš 3, já mám 2, dohromady 5) a nakonec převézt **dlouhou kládu na dvou autech**, která spadne, když
se auta od sebe vzdálí nebo do sebe narazí. Postava má nad hlavou **červenou značku** místo žluté, a jen tehdy, když
se hraje ve dvou.

Proč právě takhle:

- **Spolupráce, ne závod.** Rallye a závody ve hře už jsou; pro dva hráče různého věku (sourozenci, rodič a dítě) je
  lepší, když vyhrají spolu. Nikdo neprohraje proti druhému.
- **Rozklad čísla je učivo první třídy.** „Kolik ti chybí do pěti?“ je přesně to, co se prvňáček učí, a ve dvou je to
  přirozené: jeden si vybere číslo a druhý musí dopočítat to své. Je víc správných odpovědí (1 a 4, 2 a 3, …), takže se
  hráči musí domluvit.
- **Domluva u jedné obrazovky.** Kdo stojí na kterém polštářku, oba vidí ve své polovině obrazovky a nahlas si řeknou,
  co udělají. To je na tom to nejcennější.
- **Staví na tom, co ve hře funguje.** Lekce běží jako `RescueLesson` nebo `ShapeLesson`, razítka jsou na průkazu jako
  u Žofie a Barryho, místo se hledá jako u staveniště a „zastav na místě“ funguje jako pady sběrného dvora.

## Červená značka

- Úkoly pro dva mají nad hlavou postavy **červený otazník** (`ff3b30`) místo žlutého (`ffeb3b`). Žlutá zůstává všem
  ostatním. Barvu určí role: `ActorRole.ForTwo` (nové, výchozí `false`), takže každá další činnost pro dva dostane
  červenou značku jedním řádkem.
- **Ve hře pro jednoho značka není** a postava nezve k rozhovoru. Když k ní dítě přesto dojede a promluví, Tik řekne:
  „Nás je dva a hrajeme si ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře rozdělí obrazovku.“ a tlačítko hry pro dva
  vpravo nahoře blikne.
- Ve hře pro dva se značka objeví, jakmile se obrazovka rozdělí, a zmizí, když se zase spojí. Na značce je obrázek
  **mraveniště**, jen červené (`Art.RoleTaskIcon`, ikona `duo`; původně dvě autíčka, uživatel chtěl mraveniště).
- Polštářky, na kterých se má stát, a zlaté šipky k mraveništi mají v této činnosti také červenou barvu, aby si to
  dítě spojilo.

## Postavy

- **Mravenci nosiči Tik a Tak** (`DuoRole`, `ActorIds.Ants` hned po `Crane`, `Last` se posune): dva malí mravenci v
  červených čepicích, kteří stojí vedle sebe u vchodu do mraveniště a mluví střídavě (Tik vlevo pro první auto, Tak
  vpravo pro druhé). Jsou jedna postava s jedním ID a dvěma těly, jako stopované zvířátko hajné Boženy je jedna postava.
  Červenou značku mají, dokud průkaz dvojice nemá všech šest razítek.
- **Mravenečci Drobek a Zrnko** (`CollectorPetKind.Ants`): za celý průkaz **běhá za každým autem jeden mraveneček**,
  Drobek za prvním a Zrnko za druhým. Ve hře pro jednoho běhá jen Drobek.

Jiná jména: veverky dvojčata Čipa a Čapa, bobři Hop a Šup, mravenci Pepík a Pepina.

## Místo

`World.PlanDuoMeadow` běží po staveništi (`PlanShapeYard`) s náhodnými čísly vlastními, takže se nic, co v údolí už
bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.duo.txt`.

- **Mraveniště** je velká kupa jehličí (asi 8 m vysoká) s vchody, u lesa a u silnice za starým údolím. Hledá se jako
  staveniště: nejblíž středu vesnice podél silnic za starým údolím, mimo silnice, řeky, písek, mosty a místa jiných
  plánů, s postupně větším povoleným rozdílem výšek a na konci s volnějšími průchody, které běží jen tehdy, když přísné
  pravidlo nic nenašlo. Rostliny a věci u cesty louku vynechají přes `InDuoZone`.
- **Louka** před mraveništěm asi **50 × 35 m** s nízkým plotem z větviček a širokou bránou k silnici.
- **Dvě řady polštářků** (velké kulaté listy, asi 3,5 m): levá řada 0 až 10 v barvě prvního auta, pravá řada 0 až 10
  v barvě druhého auta. Na každém je číslice a tečky jako na hrací kostce (do pěti) nebo dvě pětky teček (nad pět).
- **Tabule** mezi řadami ukazuje, co se právě hraje: dvě čísla aut a jejich součet v tečkách, nebo cílové číslo.
- **Klády** leží u mraveniště; cíl stěhování je **zásobárna** mravenců, kterou hra hledá kousek dál u silnice (100 až
  300 m) jako místa pomoci záchranné stanice.

## Lekce

Průkaz dvojice (`GameState.DuoStatus`, další číslo, `GameUi.DuoPanel`) má **šest razítek**. Lekce se otevírají
postupně, každou lze jezdit znovu. Lekce začne zelenou fajfkou (`UiIntent.DuoStart`); běží jen, dokud jsou na obrazovce
obě auta, a skončí, když obě auta vyjedou z louky, když se obrazovka spojí nebo když se nahraje hra. Každé auto
odpovídá jen na **svém** polštářku (levá řada první auto, pravá druhé); kdo kde je, ukazuje rohový panel v obou
polovinách obrazovky. Odpověď platí, až **obě auta stojí** na polštářku aspoň půl vteřiny.

1. **Spolu na start.** Oba polštářky jedné barvy se rozsvítí červeně a mravenci zavolají „Tři, dva, jedna… teď!“.
   Auta na nich musí zastavit **najednou** (do tří vteřin od sebe). Pak se rozsvítí jiná dvojice. Pět kol. Učí, že
   tady se jezdí spolu a čeká se na kamaráda.
2. **Stejné číslo.** Tabule ukáže číslo (tečky a číslici) a mravenci ho řeknou. Obě auta zastaví na polštářku s tím
   číslem, každé ve své řadě. Šest kol, čísla 1 až 10.
3. **Dohromady pět.** „Přineste nám spolu pět zrníček.“ První auto, které zastaví, si číslo vybere a mravenci ho
   řeknou: „Tik má dvě. Kolik přinese Tak?“ Druhé auto dojede na číslo, které chybí. Na tabuli jsou tečky obou čísel
   vedle sebe, každé v barvě svého auta. Šest kol, součty 2 až 5; každé kolo jiný rozklad, když to jde.
4. **Dohromady deset.** Totéž se součty 6 až 10 („kamarádi desítky“: 1 a 9, 2 a 8, …). Šest kol.
5. **Kdo má víc.** Mravenci řeknou „Tak má mít o dvě víc než Tik“ nebo „Oba stejně“ a tabule to ukáže tečkami. Je víc
   správných odpovědí, auta se musí domluvit. Šest kol, rozdíly 0 až 3.
6. **Velké stěhování.** Mravenci naloží **dlouhou kládu** napříč přes obě auta (konec na střeše každého). Auta ji
   musí dovézt do zásobárny podle červených šipek, a to **vedle sebe nebo za sebou** na vzdálenost 5 až 14 m. Když se
   auta rozjedou dál nebo k sobě blíž, kláda **sklouzne** na zem, mravenci řeknou „Pomalu, spolu!“ a naloží ji znovu,
   když obě auta zastaví u ní. Tři klády. Nic se nepočítá jako chyba, jen se jede znovu. Za třetí kládu je poslední
   razítko a za každým autem začne běhat jeho mraveneček.

Špatná odpověď ve 2. až 5. lekci: polštářek bzučí, mravenci řeknou, kolik to dělá („Dvě a čtyři je šest. Chceme pět.“),
mince se neberou a obě auta zkusí znovu. Napoprvé správně dá kolo mince. Čísla losuje semínko hry a číslo pokusu.

## Odměny

- 2 mince za každé kolo napoprvé a 10 za razítko lekce (`DuoPlans`), společné pro obě auta jako ostatní mince ve hře
  pro dva; opakovaná lekce dává jen mince za kola napoprvé;
- za celý průkaz **mravenečci Drobek a Zrnko** za auty;
- po celém průkazu zůstává louka **volnou hrou „Kolik je nás?“**: tabule sčítá čísla polštářků, na kterých auta stojí,
  a mravenci řeknou příklad nahlas („Tři a čtyři je sedm.“). Nic se nehodnotí.

## Otázky

Žádné z `QuizSession`; mraveniště nemá hodnotu `Departure`. Lekce je vlastní běh `DuoLesson` (bez uzlů scény, jako
`ShapeLesson`) s čistými pravidly v `DuoRules` (platí odpověď, kdo má víc, rozklad čísla, je kláda v pořádku), aby se
daly vyzkoušet v `unit-checks`.

## Hra pro dva v kódu

- Lekce potřebuje **obě auta**, takže čte `firstCar` i `SecondCar` přímo, ne jen vedoucí auto `vehicle`. Které auto je
  Tik a které Tak, je pevné: první auto levá řada, druhé pravá, nehledě na to, kdo vede.
- `duoLesson` je v `LeadBusy`, takže si vedení nikdo nevezme uprostřed lekce. Obě auta během lekce jezdí, protože
  hra je ve stavu `Exploring`.
- `EndSplitScreen` lekci ukončí (bez trestu) a kládu sundá. Nahrání hry je pro jednoho, takže rozjetá lekce se
  neukládá.
- Kláda není fyzika enginu: je to uzel, který leží mezi střechami obou aut a otáčí se podle nich; jen se hlídá
  vzdálenost aut a výška střech.
- Mraveneček druhého auta je nový: dnes běhají všichni mazlíčci za prvním autem (`Game.CollectorPets`). Zrnko dostane
  vlastní cíl `SecondCar`, ostatní mazlíčci se nemění.

## Uložení

`SaveData.Duo`: `Stamps` (šest pravdivostních hodnot). Pravidlo `HasInvalidDuo` v `OutlandRules`: šest hodnot, razítko
lekce jen s razítky lekcí před ní, panel jen u mravenců. Uložení a obnova v `Game.Persistence.cs`, nové pole v
`LegacySaves.AddedAfterVersion5`; stará hra se nahraje s prázdným průkazem. `SaveStore` ani `SaveDataV4` se nemění a
verze uložené hry zůstává 5.

## Kód

- `Valley`: `DuoSite.cs` (hledání louky a zásobárny), `World.Duo.cs` (plánování, `InDuoZone`, stavba).
- `Buildings`: `DuoMeadow.cs` (mraveniště, louka, polštářky, tabule, zásobárna), `DuoPlans.cs` (čísla lekcí, mince,
  rozměry).
- `Tasks`: `DuoLesson.cs` (běh lekce) a `DuoRules.cs` (čistá pravidla).
- `Characters`: `DuoRole` v `ActorRoles.cs` s `ForTwo`, ID v `ActorIds.cs`, dva mravenci v `CharacterCatalog.cs`,
  mravenečci v `CollectorPet.cs` a `WorldPetCatalog.cs`; `Character.Guide` bere barvu značky z role.
- `App`: `Game.Duo.cs` (tenký: panel, začátek a konec lekce, odměny), systém `duo` v `Game.Systems.cs`, panel v
  `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v `DuoTexts.cs`; `Game.SplitScreen` při
  rozdělení a spojení obrazovky přepne značky rolí `ForTwo`.
- `Ui`: `GameUi.Duo.cs` (průkaz a rohový panel v obou polovinách) a `DuoPicture.cs` (tečky, dvě auta, kláda).

## Kontroly

`duo-checks` projde louku vstupy samotné hry: ve hře pro jednoho mravenci značku nemají a řeknou, ať přijedou dva;
po rozdělení obrazovky mají **červenou** značku (barva se kontroluje) a ostatní postavy dál žlutou; průkaz, každou
lekci se správnou i špatnou odpovědí obou aut, auto, které stojí na cizí řadě (nic se nestane), jedno auto bez druhého
(nic se nestane), kládu, která sklouzne a znovu se naloží, spojení obrazovky uprostřed lekce, uložení a nahrání během
lekce i po ní, volnou hru a mravenečky za oběma auty. `ContentChecks` potřebuje louku, mravence, zásobárnu a
mravenečky na každém semínku (`./test.ps1 -Suite content -Seeds (1..300)`). `world-fingerprint-checks` hlídá nový otisk
`seed-N.duo.txt` a to, že se žádný starší nezměnil. `unit-checks` vyzkouší `DuoRules`. `split-screen-checks` se
nemění, jen dostane kontrolu, že spojení obrazovky ukončí lekci.

## Výkon

Polštářky, číslice a tečky jsou jednoduché sítě a štítky (22 polštářků), kláda jedna síť. Žádné nové světlo ani
částice. Na dálku vše schová `DistantDetails` jako jinde v údolí.

## Snímky

`duo` (louka shora), `duo-close` (mravenci s červenou značkou a polštářky), `duo-sum` (obě auta na polštářcích a
tabule se součtem), `duo-log` (kláda na dvou autech), `duo-panel` (prázdný a plný průkaz) a `duo-pets` (mravenečci).

## Postup

1. **Červená značka a místo.** `ActorRole.ForTwo`, mravenci, louka, polštářky, otisk, `ContentChecks`, první
   `duo-checks` (značka jen ve dvou a červená).
2. **Průkaz a lekce 1 až 3.** Panel, razítka, uložení, `DuoLesson`, `DuoRules`.
3. **Lekce 4 a 5 a volná hra.**
4. **Kláda a mravenečci.** Lekce 6, mraveneček za druhým autem.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Dva hráči různého věku.** Rodič může všechno spočítat za dítě. Proto si ve 3. až 5. lekci číslo vybírá auto, které
  **zastaví první**, a mravenci se ptají toho druhého; střídá se to samo.
- **Kláda.** Udržet vzdálenost 5 až 14 m je pro malé dítě těžké; když kláda sklouzne víc než třikrát, rozpětí se
  rozšíří na 4 až 18 m a šipky vedou jen po rovné silnici.
- **Jedno auto daleko.** Když druhé auto jezdí jinde v údolí, lekce se nespustí; mravenci řeknou „Kde je Tak? Přijeďte
  oba.“ a šipka ukáže druhému autu cestu na louku.
- **Mazlíček druhého auta** je nová věc v mazlíčcích; kdyby byla složitá, Zrnko zůstane na louce a za autem běhá jen
  Drobek.

## Jiné nápady, které se zvažovaly

- **Fotbal autíčky.** Dvě auta tlačí velký míč do branek. Zábavné, ale je to proti sobě a nic neučí.
- **Honička.** Jedno auto honí druhé a sbírá hvězdičky. Proti sobě a malý hráč prohrává.
- **Nosítka s vejcem.** Jako kláda, ale s vajíčkem, které se rozbije. Kláda je laskavější: jen sklouzne.
- **Most, který drží jen ve dvou.** Dvě páky na dvou koncích údolí, které musí auta stisknout najednou. Hodí se jako
  další činnost pro dva s červenou značkou.

## Co rozhodne uživatel

1. Jestli stavět mraveniště pro dva, nebo jiný nápad (fotbal, most).
2. Jména a zvířata (mravenci nosiči Tik a Tak, mravenečci Drobek a Zrnko).
3. Jestli je v lekcích i **kláda na dvou autech** (doporučuju, je to nejvíc „spolu“), nebo jen polštářky s čísly.
4. Jestli má **každé auto svého mravenečka** (doporučuju), nebo jen jeden za prvním autem.
5. Jestli ve hře pro jednoho postava **nemá značku vůbec** (doporučuju), nebo šedou značku, která zve přivést kamaráda.

Uživatel 2026-12-08 odpověděl „Postav ho“, tedy podle doporučení: mraveniště pro dva, mravenci nosiči Tik a Tak,
mravenečci Drobek a Zrnko (každé auto svého), kláda na dvou autech a ve hře pro jednoho žádná značka.

## Jak to dopadlo

- **Spolu na start** nemá pravidlo „do tří vteřin od sebe“. Rozsvítí se jedno číslo v obou řadách (červeně) a kolo
  platí, když na něm obě auta stojí. Kdo dojede první, uslyší, že má počkat na kamaráda. Tři vteřiny se v kontrolách,
  kde se auta posouvají po krocích, nedaly spolehlivě odlišit od čekání, a malému dítěti by vadily.
- **Panel lekce je jeden**, nahoře uprostřed přes obě poloviny obrazovky, ne jeden v každé polovině. Ukazuje číslo
  Tika modře, číslo Taka oranžově, každé s tečkami, znaménko a cíl, kroužek za každé kolo a poznámku.
- **Listy** jsou dvě mřížky po jedenácti (tři sloupce, čtyři řady, 0 až 10), asi 3,8 m široké; červeně svítí jen ve
  1. lekci. Do lekce hra postaví obě auta k bráně, takže druhé auto nemusí na louku dojet samo a riziko „jedno auto
  daleko“ odpadlo.
- **Zásobárna** stojí u téže silnice 70 až 210 m od louky. Když se tam nevejde, volnější průchody zkusí každých 10 m
  od 60 do 300 m a dál od silnice (to potřebovalo semínko 16, je proto v semínkách `content-checks`); roh louky
  zůstal jen pojistkou a `ContentChecks` ho nepřijme. Po třech sklouznutích se rozpětí klády rozšíří na 4 až 18 m;
  šipky ale dál vedou přímo k zásobárně nebo ke kládě, ne „jen po rovné silnici“.
- **Zrnko** není mazlíček z garáže, ale postavička louky: za druhým autem běží, když je průkaz plný a obrazovka
  rozdělená, jinak čeká u mraveniště. Drobek je mazlíček světa jako ostatní a běhá za prvním autem.
- Lekce skončí i nahráním hry; rozehraná lekce se neukládá, uloží se jen průkaz. Spojení obrazovky uprostřed lekce
  hlídá `duo-checks`, ne `split-screen-checks`, který se nezměnil.
- Zvuky nejsou: bzučení špatné odpovědi zastupují slova mravenců, jako jinde za starým údolím.
- **Ikona nad mravenci** je červené mraveniště, ne dvě autíčka, jak chtěl návrh; přání uživatele (2026-12-09).
