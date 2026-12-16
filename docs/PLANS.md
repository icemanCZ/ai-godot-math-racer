# Plány a otevřené dluhy

Každá větší změna má plán v `docs/<NÁZEV>_PLAN.md`. Plán je česky, protože se o něm rozhoduje s uživatelem, a pod
nadpisem má řádek `**Stav:** …`, který začíná jedním z těchto slov:

- `návrh` – čeká na rozhodnutí uživatele, nic se nestaví;
- `rozpracováno` – část je hotová; řádek říká která;
- `hotovo` – hra odpovídá plánu; řádek uvádí commit a datum, oddíl „Jak to dopadlo“ (nebo „Jak je to postavené“) na
  konci říká, v čem se hotová hra od návrhu liší;
- `odloženo` – uživatel rozhodl, že se zatím nedělá.

Co zůstalo otevřené, se píše do oddílu „Otevřené dluhy“ níže, ne jen do plánu, aby se to dalo najít na jednom místě.
`repo-checks` selže, když plán nemá řádek se stavem nebo tu chybí v seznamu.

## Plány

- [`REFACTORING_PLAN.md`](REFACTORING_PLAN.md) – architektonické úpravy, fáze 0 až 5: hotovo.
- [`MAP_EXPANSION_PLAN.md`](MAP_EXPANSION_PLAN.md) – šestkrát větší údolí s přírodními hranicemi: hotovo, fáze 5
  odložená.
- [`POST_AND_LIGHTHOUSE_PLAN.md`](POST_AND_LIGHTHOUSE_PLAN.md) – pošta do čtyř koutů a maják na mysu: hotovo.
- [`DRAGON_PLAN.md`](DRAGON_PLAN.md) – drak pod horami: hotovo.
- [`BALLOON_PLAN.md`](BALLOON_PLAN.md) – balónové stanoviště: hotovo.
- [`TRACKING_PLAN.md`](TRACKING_PLAN.md) – stopy hajné Boženy: hotovo.
- [`SHEEP_PLAN.md`](SHEEP_PLAN.md) – ztracené ovečky pastýře Bohouše: hotovo.
- [`RALLY_PLAN.md`](RALLY_PLAN.md) – rallye převoznice Venduly: hotovo.
- [`EXPLORER_PLAN.md`](EXPLORER_PLAN.md) – mapa sovy kartografky: hotovo.
- [`SHELLS_PLAN.md`](SHELLS_PLAN.md) – mušle a příliv: hotovo.
- [`FERRY_PLAN.md`](FERRY_PLAN.md) – přívoz a ptačí ostrůvek: hotovo.
- [`CASTLE_PLAN.md`](CASTLE_PLAN.md) – hrad na kopci: hotovo.
- [`MAINLINE_PLAN.md`](MAINLINE_PLAN.md) – velká trať přes údolí: hotovo.
- [`SHIP_PLAN.md`](SHIP_PLAN.md) – loď Albatros a Želví ostrov: hotovo.
- [`TRAFFIC_PARK_PLAN.md`](TRAFFIC_PARK_PLAN.md) – dopravní hřiště čápa strážníka Kamila: hotovo.
- [`RECYCLING_PLAN.md`](RECYCLING_PLAN.md) – sběrný dvůr mývala popeláře Metoděje: hotovo.
- [`CLOCK_TOWER_PLAN.md`](CLOCK_TOWER_PLAN.md) – hodinové náměstí kocoura hodináře Tobiáše: hotovo.
- [`RESCUE_PLAN.md`](RESCUE_PLAN.md) – záchranná stanice bernardýna Barryho: hotovo.
- [`SHAPES_PLAN.md`](SHAPES_PLAN.md) – kostkové staveniště žirafy jeřábnice Žofie: hotovo.
- [`DUO_PLAN.md`](DUO_PLAN.md) – mraveniště pro dva mravenců nosičů Tika a Taka: hotovo.
- [`FOOTBALL_PLAN.md`](FOOTBALL_PLAN.md) – fotbalové hřiště pro dva kohouta rozhodčího Kryštofa: hotovo.
- [`MAZE_PLAN.md`](MAZE_PLAN.md) – zahradní bludiště pro dva kozla zahradníka Bertíka: hotovo.
- [`MARKET_PLAN.md`](MARKET_PLAN.md) – zahrádka a trh křečice trhovkyně Madly: hotovo.
- [`DANCE_PLAN.md`](DANCE_PLAN.md) – taneční parket stonožky tanečnice Rozárky (vlevo a vpravo): hotovo.
- [`SEASONS_PLAN.md`](SEASONS_PLAN.md) – Kolo roku plšice Matyldy (roční období, počasí, týden): hotovo.
- [`MUSIC_PLAN.md`](MUSIC_PLAN.md) – hudební paseka kosa kapelníka Bedřicha (výška, síla, tempo, rytmus, nástroje,
  melodie): hotovo.
- [`ICECREAM_PLAN.md`](ICECREAM_PLAN.md) – pojízdná zmrzlinárna tučňáka Kornela (rozvoz po celé velké mapě, u
  každého zákazníka otázka): hotovo.

`PRODUCTION_CHAINS.md`, `ALGORITHMS.md` a `VALIDATION.md` nejsou plány, ale popis hry, jak je.

## Otevřené dluhy

- **Řádky `Game`.** Cíl refaktoringu (všechny partialy `Game.*.cs` dohromady nejvýš 2 500 řádků) splněný není: na konci
  refaktoringu jich bylo 3 295 (`REFACTORING_PLAN.md`, Metriky úspěchu), 2026-12-09 je jich 15 332. Jeden soubor má
  nejvýš 1 000 řádků (`repo-checks`), ale třída `Game` jako celek roste s každou funkcí. Postup je brát z ní celé
  funkce do menších tříd, ne do dalších partialů: první krok bylo album pohlednic (karty a pravidla otázek v
  `PostcardCatalog`, vyhlídky v `PostcardViewpoints`, `Game.Postcards.cs` z 510 na 281 řádků). Další kandidáti jsou
  největší funkce (`Game.Rescue.cs`, `Game.ShapeYard.cs`, `Game.Ship.cs`, `Game.Ferry.cs`, `Game.ClockTower.cs`).
- **Soubory pod `App` dál sahají na `Game`.** Listový jmenný prostor `Foundation` (`Settings`, `LaunchOptions`,
  `GameState`) a kontrola směru závislostí v `contract-checks` už jsou; 39 souborů v nižších složkách ale dál používá
  `MathRacer.App` (cesty končí `Game.Finish…Dump`, role otevírají toky `Game`, pravidla uložení čtou jeho konstanty a
  `Departure`, stavby za starým údolím berou cedule z `OutlandTexts`). Jsou vyjmenované v
  `ContractChecks.CheckDependencies` a seznam se smí jen zkracovat (`ARCHITECTURE.md`, Source layout).
- **Knihovna `MathRacer.Logic` bez Godotu** s testy xUnit se nestavěla: `SaveData` a otázky dnes potřebují `Vector3`,
  `ProjectSettings` a `GD` (`REFACTORING_PLAN.md`, Ostatní položky). Dokud pravidla uložení sahají na `Game` (dluh
  výše), nejde je do knihovny přesunout; ten dluh je třeba splatit první.