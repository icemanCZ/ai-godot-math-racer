# Návrh: zahradní bludiště kozla zahradníka Bertíka

**Stav:** hotovo (2026-12-09; uživatel „Postav ho“: všechna doporučení)

Třetí činnost **jen pro hru ve dvou** (po mraveništi Tika a Taka, `DUO_PLAN.md`, a fotbalovém hřišti Kryštofa,
`FOOTBALL_PLAN.md`). Mravenci učí spolupráci na jednom místě, fotbal je proti sobě. Bludiště je **spolupráce, kde
každý vidí něco jiného**: rozdělená obrazovka tu není jen dvakrát totéž, ale nutí děti spolu mluvit. Brána na cestě
jednoho auta se otevře jen tehdy, když **druhé auto** najede na správnou dlaždici na své cestě. Kdo stojí u brány,
vidí číslo; kdo stojí u dlaždic, vidí příklady. Musí si to říct: „Potřebuju sedm!“ – „Tady je tři plus čtyři!“

## Nápad v jedné větě

U silnice za starým údolím je **zahrada s nízkým živým plotem** rozdělená na dvě cesty, modrou pro první auto a
oranžovou pro druhé. Obě vedou do **dvorku s truhlou uprostřed**. Na každé cestě stojí branky s číslem a vedle nich
přes plot výklenky s dlaždicemi pro to druhé auto. Auta se střídají: jedno čeká u branky, druhé najde dlaždici
s příkladem, jehož výsledek je číslo na brance, a branka se otevře. Když obě auta dojedou do dvorku, kozel zahradník
Bertík otevře truhlu.

## Červená značka a hra pro jednoho

- Bertík má `ActorRole.ForTwo` jako mravenci a Kryštof: **červenou značku**, jen když je obrazovka rozdělená,
  s obrázkem **branky v živém plotu**, jen červené (`Art.RoleTaskIcon`, ikona `maze`).
- **Ve hře pro jednoho** značku nemá a nezve k hovoru. Když k němu dítě přesto dojede a promluví, řekne: „Bludiště se
  chodí ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře rozdělí obrazovku.“ a tlačítko hry pro dva blikne.
- Ve hře pro jednoho jsou všechny branky zavřené; do začátku obou cest se dá vjet, dál ne.

## Postavy

- **Kozel zahradník Bertík** (`MazeRole`, `ActorIds.Gardener` jako další číslo po Kryštofovi, `Last` se posune):
  kozel v zástěře s nůžkami na živý plot, stojí u vchodu do zahrady mezi oběma cestami. Vtip pro děti: plot zastřihuje
  tím, že ho okusuje. Během bludiště chodí po dvorku u truhly.
- **Kůzlátko Mekulka** (`CollectorPetKind.GoatKid`): mazlíček světa za **všechny tři zahrady** na kartě. Běhá za
  prvním autem jako ostatní mazlíčci.

Jiná jména: koza zahradnice Róza, kůzlátko Bé. (Ježek, zajíc, jezevec a veverka už ve hře jsou, proto kozel.)

## Místo

`World.PlanMaze` běží po fotbalovém hřišti (`PlanFootballPitch`) s náhodnými čísly vlastními, takže se nic, co
v údolí už bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.maze.txt`.

- **Zahrada asi 40 × 40 m** na rovné desce nad terénem s rampou od silnice, jako hřiště (`FootballDeck`). Desku
  vezme sdílená třída (`LevelDeck`), kterou bude používat hřiště i zahrada; hřiště se tím nepohne a jeho otisk zůstane.
- **Živý plot 1,1 m vysoký** s kolizí: auta přes něj nepřejedou, ale kamera za autem přes něj vidí, takže dítě vidí
  i druhé auto a jeho cestu. Uprostřed zahrady vede **dělicí plot** od vchodu až ke dvorku; levá polovina je modrá cesta
  prvního auta, pravá oranžová cesta druhého (barvy aut jako na panelech mravenců a fotbalu).
- **Každá cesta je klikatá chodba 6 m široká** se třemi zatáčkami (auto má 1,9 × 3,1 m, couvat se dá vždy).
  Na každé cestě jsou **tři branky** z dřevěných latěk v barvě cesty, s velkou cedulí s číslem a tečkami.
- **Výklenky s dlaždicemi.** U dělicího plotu je vedle každé branky jedné cesty „okno“ (nižší plot) a za ním na druhé
  cestě výklenek se **třemi dlaždicemi 2 × 2 m**, na každé příklad nebo číslo. Pořadí je střídavé: modrá branka 1 má
  dlaždice na oranžové cestě **před** oranžovou brankou 1, oranžová branka 1 má dlaždice na modré cestě **za** modrou
  brankou 1 a tak dál. Auto tak ke svým dlaždicím vždy dojede dřív, než potřebuje svou další branku.
- **Dvorek s truhlou** na konci obou cest; vede do něj jedna poslední branka z každé cesty.
- Hledání místa jako u hřiště: nejblíž středu vesnice podél silnic za starým údolím, mimo silnice, řeky, písek, mosty
  a místa jiných plánů (`InMazeZone`), s volnějšími průchody na konci, které běží jen tehdy, když přísné pravidlo nic
  nenašlo. Rostliny a věci u cesty zahradu vynechají.

## Bludiště

Bertíkův panel (`GameState.MazeStatus`, další číslo, `GameUi.MazePanel`) je karta pro dva se třemi zahradami
a volnou hrou, jako karta mravenců. Každou zahradu otevře ta předchozí; zelená fajfka „Jdeme!“ (`UiIntent.MazeStart`).

1. **Zahrada Stejné číslo.** Jen jedna branka na každé cestě (ostatní stojí otevřené). Branka ukáže číslo do deseti
   s tečkami, dlaždice ukazují čísla. Pro nejmenší: najdi stejné číslo.
2. **Zahrada Plus.** Dvě branky na každé cestě, dlaždice ukazují sčítání do deseti („3 + 4“).
3. **Zahrada Plus a mínus.** Tři branky na každé cestě, sčítání i odčítání do deseti.
4. **Volná hra** (po třech zahradách): tři branky, příklady v rozsahu počítání z garáže (jako ostatní otázky hry), nová
   čísla při každém spuštění.

Průběh jedné zahrady:

- **Start.** Hra postaví obě auta ke vchodům jejich cest (jako lekce mravenců staví auta k bráně) a Bertík řekne,
  kdo začíná.
- **Čekání u branky.** Když auto dojede k zavřené brance, rozsvítí se nad ní číslo a nad výklenkem druhého auta
  šipka. Proužek nahoře přes obě poloviny obrazovky ukáže: „Modré čeká u branky 7. Oranžové, najdi sedmičku!“
- **Dlaždice.** Druhé auto najede na dlaždici a zastaví na ní. Správně: dlaždice zezelená, zazvoní zvonek, branka se
  otevře (latě se sklopí) a obě auta dostanou po minci. Špatně: dlaždice krátce zčervená, ozve se „mé“ a Bertík řekne
  „Tahle dá jinou hodnotu, zkus další.“ Žádná ztráta, zkouší se, dokud to nevyjde.
- **Dvorek.** Když obě auta stojí ve dvorku, Bertík otevře truhlu, vyletí konfety a padnou mince. Zahrada je splněná
  a na kartě přibude razítko.
- **Konec bez dokončení.** Zahrada skončí, když obě auta vyjedou ze zahrady, obrazovka se spojí nebo se nahraje hra.
  Branky se zavřou a nic se nebere ani neukládá.

Branky se otevírají jen správnou dlaždicí, nikdy samy; čísla na brankách zahrady zná jen hra, ne ukládání.

## Proč to učí

- Sčítání a odčítání do deseti „pozpátku“: dítě nehledá výsledek příkladu, ale příklad k výsledku.
- Mluvení a střídání: bez druhého se nikdo nepohne, žádné auto nemůže prohrát ani zůstat pozadu.
- Malé dítě zvládne první zahradu (stejné číslo s tečkami), větší sourozenec pak může nahlas pomáhat.

## Hra pro dva v kódu

- Bludiště potřebuje obě auta: čte `firstCar` i `SecondCar` přímo. Strany jsou pevné, první auto modrá cesta vlevo,
  druhé oranžová vpravo, nehledě na to, kdo vede.
- Běžící zahrada (`mazeRun`) je v `LeadBusy`; vedení se během ní nepředává, protože žádný panel se neotevírá a obě auta
  jen jezdí.
- `EndSplitScreen` zahradu ukončí bez trestu a branky zavře.

## Odměny

`MazePlans`: 1 mince každému autu za otevřenou branku (společné jako ostatní mince ve hře pro dva), 10 mincí z truhly
za splněnou zahradu, 5 ve volné hře, za třetí zahradu **kůzlátko Mekulka**.

## Uložení

`SaveData.Maze`: `Gardens` (kolik zahrad karty je splněných, 0 až 3) a `FreeRounds` (počet splněných zahrad ve volné
hře). Pravidlo `HasInvalidMaze` v `OutlandRules`: zahrady jen 0 až 3, volná hra jen po třech zahradách, nezáporné
počty, panel jen u Bertíka. Uložení a obnova v `Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5`;
stará hra se nahraje bez zahrad. `SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5. Rozjetá zahrada
se neukládá, a proto nepotřebuje žádný nový `Departure` (bludiště se na kvízový panel neptá vůbec).

## Kód

- `Valley`: `MazeSite.cs` (hledání zahrady), `World.Maze.cs` (plánování, `InMazeZone`, stavba).
- `Buildings`: `LevelDeck.cs` (deska s rampou sdílená s hřištěm), `MazeGarden.cs` (plot s kolizí, branky, dlaždice,
  truhla, cedule), `MazePlans.cs` (půdorys cest, místa branek a výklenků, mince).
- `Tasks`: `MazeRun.cs` (běh zahrady: která branka čeká, kdo je na které dlaždici, dvorek, konec) a `MazeRules.cs`
  (čistá pravidla: čísla branek, příklady na dlaždicích, aby právě jedna dlaždice seděla, pořadí střídání), aby se daly
  vyzkoušet v `unit-checks`.
- `Characters`: `MazeRole` s `ForTwo`, ID v `ActorIds.cs`, kozel v `CharacterCatalog.cs` (`Character.Goat.cs`),
  kůzlátko v `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.Maze.cs` (tenký: panel, začátek a konec zahrady, odměny), systém `maze` v `Game.Systems.cs`, panel
  v `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v `MazeTexts.cs`.
- `Ui`: `GameUi.Maze.cs` a `MazePicture.cs` (karta Bertíka a proužek nahoře přes obě poloviny obrazovky).

## Kontroly

`maze-checks` projde zahradu vstupy samotné hry: ve hře pro jednoho Bertík značku nemá a řekne, ať přijedou dva;
po rozdělení má **červenou** značku; panel a start; auto u zavřené branky neprojede (plot i branka mají kolizi);
špatná dlaždice branku neotevře, správná ano; střídání branek na obou cestách; dvorek, truhla, mince, razítko
a kůzlátko po třetí zahradě; spojení obrazovky uprostřed zahrady; uložení a nahrání uprostřed zahrady i po ní.
Jedno auto projede svou fyzikou po rampě až do první branky. `unit-checks` vyzkouší `MazeRules` (na každé dlaždicové
trojici právě jedna správná, čísla v rozsahu, střídání). `ContentChecks` potřebuje zahradu, Bertíka a kůzlátko na
každém semínku (`./test.ps1 -Suite content -Seeds (1..300)`). `world-fingerprint-checks` hlídá nový otisk
`seed-N.maze.txt` a to, že se žádný starší nezměnil.

## Výkon

Plot jsou krabice s jednou zelenou texturou listí (asi 40 kusů, sloučené do jedné sítě), branky a dlaždice jsou
jednoduché sítě, čísla jsou `Label3D` jako cedule jinde. Žádné nové světlo ani částice kromě konfet z truhly. Na dálku
vše schová `DistantDetails` jako jinde v údolí.

## Snímky

`maze` (zahrada shora), `maze-close` (Bertík s červenou značkou u vchodu), `maze-gate` (auto u branky s číslem a
druhé auto u dlaždic), `maze-chest` (obě auta ve dvorku a otevřená truhla) a `maze-panel` (karta Bertíka).

## Postup

1. **Místo a postava.** `LevelDeck`, zahrada s plotem, Bertík s červenou značkou jen ve dvou, otisk, `ContentChecks`,
   první `maze-checks`.
2. **Branky a dlaždice.** `MazeRules`, `MazeRun`, otevírání branek, proužek nahoře.
3. **Karta a odměny.** Panel, tři zahrady, volná hra, truhla, mince, kůzlátko, uložení.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Kamera v úzké chodbě.** Plot je proto nízký (1,1 m); kdyby kamera za autem v zatáčkách přesto zajížděla do plotu,
  chodby se rozšíří na 7 m.
- **Rovná zem.** Zahrada je o něco menší než hřiště, deska a rampa jsou stejné, takže by se měla vejít všude, kde se
  vešlo hřiště; jinak pomohou volnější průchody.
- **Děti, které ještě nečtou.** První zahrada je jen číslo s tečkami proti číslu; i příklady na dlaždicích mají pod
  sebou tečky (●●● + ●●●●), jako ukazatel mravenců.

## Co rozhodne uživatel

1. Jména a zvířata: **kozel zahradník Bertík** a **kůzlátko Mekulka**, nebo jiná.
2. Obsah dlaždic: **čísla a příklady do deseti s tečkami, ve volné hře rozsah z garáže** (doporučuju), nebo vždy
   rozsah z garáže, nebo i jiné druhy otázek (slabiky, písmena: na brance obrázek, na dlaždici první písmeno).
3. Počet zahrad: **tři zahrady a volná hra** (doporučuju), nebo jedna zahrada pořád dokola.
4. Jestli ve hře pro jednoho Bertík **nemá značku a branky jsou zavřené** (doporučuju, jako mravenci), nebo hra pro
   jednoho dostane zahradu, kde dlaždice a branka jsou na téže cestě.

## Jiné nápady, které se zvažovaly

- **Pexeso na louce.** Velké kartičky na trávě, auta se střídají v otáčení (příklad a výsledek jako dvojice). Pěkné,
  ale tahové a jedno auto pořád čeká.
- **Štafeta.** Jedno auto veze kolík k předávce, druhé dojede do cíle. Jen závod, učení by bylo navěšené.
- **Přetahovaná lanem.** Proti sobě a silnější hráč vyhraje.

## Jak to dopadlo

- **Deska je sdílená.** `FootballDeck` se přejmenovala na `LevelDeck` s tvarem `DeckShape`; hřiště ji staví se stejnými
  čísly jako dřív (otisky `seed-N.football.txt` se nezměnily) a zahrada se svými. `World.DeckTop` vrací desku hřiště
  nebo zahrady.
- **Cesty nejsou klikaté chodby, ale řady.** Zahradu dělí prostřední plot a pět příčných plotů; průjezdy se střídají
  u vnějšího a u prostředního plotu, takže každé auto jede klikatě nahoru. Chodby mezi ploty jsou 6,7 m hluboké.
  Branky stojí v průjezdech: modrá 1 a oranžová 1 ve druhé řadě, dvojky ve čtvrté a trojky v páté, u vnějšího plotu,
  kudy se vjíždí do dvorku.
- **Dlaždice nejsou ve výklencích za okny, ale napříč chodbou.** Tři dlaždice 2 × 2 m leží vedle sebe uprostřed chodby
  druhého auta (auto 3,1 m na nich stojí celé, žádná se nedotýká plotu), první u prostředního plotu. Dlaždice poslední
  oranžové branky leží ve dvorku. Přes nízký plot je dlaždice i číslo nad brankou vidět z obou aut. Dlaždice se počítá,
  až když na ní auto půl sekundy stojí; přejetí přes ni nic neotevře.
- **Mince:** otevřená branka 2, razítko z truhly 10, zahrada jetá znovu a volná hra 5.
- **Truhla zůstane otevřená, dokud obě auta neodjedou ze zahrady**, s hromádkou zlata nad okrajem, aby byla vidět i
  z dálky; branky po zahradě stojí otevřené, dokud je v zahradě nějaké auto, aby nikdo nezůstal zavřený.
- **Volná hra počítá do deseti** jako celá hra (otázky hry nikdy nejdou přes deset), ne „v rozsahu z garáže“.
- **Uložení:** `SaveData.Maze` má `Stamps` (tři razítka, každé jen po předchozím) a `Free` (počet volných zahrad, jen
  s plnou kartou) místo počtu zahrad.
- **Tlačítko** je `UiIntent.MazeGarden(číslo zahrady)`, jedno pro každou zahradu karty i pro volnou hru.
- **Snímky:** `maze`, `maze-close`, `maze-panel`, `maze-gate` a `maze-chest` (`MazeCaptures`).
