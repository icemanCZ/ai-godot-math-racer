# Návrh: fotbalové hřiště kohouta rozhodčího Kryštofa

**Stav:** hotovo (2026-12-09; uživatel „Postav ho“: všechna doporučení)

Druhá činnost **jen pro hru ve dvou** (po mraveništi Tika a Taka, `DUO_PLAN.md`). Obě auta hrají fotbal s velkým
míčem na hřišti za starým údolím, každé auto střílí do jedné branky. **Gól se ale započítá, jen když ho střelec
„potvrdí“ vyřešením kvízové otázky**: po gólu rozhodčí zapíská a střelci se otevře otázka z obvyklých druhů kvízu
(počty, slabiky, písmena, čtení, porovnávání, řady, tleskání podle nastavení v garáži). Fotbal dává zábavu a pohyb,
otázka dává učení; kdo dá gól, ten počítá.

Mraveniště plán fotbal odmítl jako „proti sobě a nic neučí“. Otázka u každého gólu tu druhou námitku ruší; první
zůstává a řeší ji oddíl „Dva hráči různého věku“.

## Nápad v jedné větě

U silnice za starým údolím je **travnaté hřiště s brankami, lajnami a ukazatelem skóre**. Kohout rozhodčí **Kryštof**
s píšťalkou (červená značka jako u mravenců) na požádání odpíská **zápas do pěti gólů**: auta strkají velký míč,
a když míč projde brankou, Kryštof zapíská „Gól!“, hra se zastaví a střelec odpoví na otázku. Správně napoprvé – gól
platí, na ukazateli přibude bod a padne pár mincí. Špatně – „Gól neplatí, tyčka!“, Kryštof řekne správnou odpověď a míč
jde na střed.

## Červená značka a hra pro jednoho

- Kryštof má `ActorRole.ForTwo` jako mravenci: **červenou značku**, jen když je obrazovka rozdělená, s obrázkem
  **fotbalového míče**, jen červeného (`Art.RoleTaskIcon`, ikona `football`).
- **Ve hře pro jednoho** značku nemá a nezve k hovoru. Když k němu dítě přesto dojede a promluví, řekne: „Fotbal se
  hraje ve dvou. Přijeďte dvě autíčka! Tlačítko nahoře rozdělí obrazovku.“ a tlačítko hry pro dva blikne
  (jako mravenci).
- Míč na hřišti leží i ve hře pro jednoho a dá se do něj strkat (bez gólů a otázek), aby hřiště nebylo mrtvé.

## Postavy

- **Kohout rozhodčí Kryštof** (`FootballRole`, `ActorIds.Referee` jako další číslo po mravencích, `Last` se posune):
  kohout v černém dresu s píšťalkou, stojí u postranní čáry u středu hřiště vedle ukazatele skóre. Během zápasu
  pobíhá podél čáry za míčem (jen po čáře, do hry nevstupuje).
- **Kuřátko Míček** (`CollectorPetKind.Chick`): mazlíček světa za **první odehraný zápas** (vyhrát nemusí nikdo
  konkrétní, odměnu dostane hra, jako mince ve hře pro dva). Běhá za prvním autem jako ostatní mazlíčci.

Jiná jména: jezevec rozhodčí Pepa, kohout Kokrháč, kuřátko Pípa.

## Místo

`World.PlanFootballPitch` běží po mraveništi (`PlanDuoMeadow`) s náhodnými čísly vlastními, takže se nic, co v údolí
už bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.football.txt`.

- **Hřiště asi 44 × 28 m** (auto má 1,9 × 3,1 m): tráva v pruzích, bílé lajny, středový kruh, pokutová území a
  **dvě branky 8 m široké a 3 m vysoké** se sítí, modrá branka prvního auta vlevo a oranžová druhého vpravo (barvy aut
  jako na panelu mraveniště). Kolem nízké mantinely, o které se míč odrazí, s **dvěma vjezdy** u středové čáry.
- Hledá se jako louka mravenců: nejblíž středu vesnice podél silnic za starým údolím, mimo silnice, řeky, písek, mosty
  a místa jiných plánů, s postupně větším povoleným rozdílem výšek a s volnějšími průchody na konci, které běží jen
  tehdy, když přísné pravidlo nic nenašlo. Hřiště potřebuje **rovnější zem** než louka; povrch hřiště je jedna rovná
  deska nad terénem (jako podlahy staveniště), takže míč se nekutálí z kopce. Rostliny a věci u cesty hřiště vynechají
  přes `InFootballZone`.
- **Ukazatel skóre** u středové čáry: dvě velká čísla v barvách aut a pět koleček pro každé auto.

## Zápas

Kryštofův panel (`GameState.FootballStatus`, další číslo, `GameUi.FootballPanel`) ukáže počet odehraných zápasů,
poslední výsledek a zelenou fajfku „Hrajeme!“ (`UiIntent.FootballStart`).

1. **Výkop.** Hra postaví obě auta na jejich poloviny čelem k míči na středu (jako lekce mravenců staví auta k bráně),
   Kryštof řekne „Tři, dva, jedna…“ a zapíská.
2. **Hra.** Auta jezdí, jak umí; míč je vlastní jednoduchá fyzika (`FootballBall`, bez uzlů enginu): koule
   s rychlostí, třením o trávu, odrazem od mantinelů, tyček a obou aut. Auto do míče „kopne“ podle své rychlosti
   a směru nárazu; míč trochu poskočí, ale nikdy nevyletí z hřiště. Když se míč 8 vteřin zasekne v rohu nebo pod
   autem, Kryštof ho vhodí zpátky na střed.
3. **Gól.** Míč celý přejde brankovou čáru mezi tyčemi. Kryštof zapíská, míč se zastaví v síti a střelec (auto, které
   do míče naposledy strčilo; při vlastním gólu soupeř) **převezme vedení** (`HandLeadTo`), takže otázku odpovídá jeho
   ovladač. Otevře se obvyklý kvízový panel (`GameState.Challenge`) s otázkou z rotace podle nastavení v garáži a
   Kryštof řekne „Gól! Platí, když vyřešíš úkol.“
4. **Odpověď.** Správně napoprvé: gól platí, bod na ukazateli, 3 mince a Kryštof řekne skóre („Dva jedna pro modré!“).
   Špatně: gól neplatí, Kryštof řekne správnou odpověď a „Tyčka! Zkusíte to znovu.“ V obou případech následuje nový
   výkop.
5. **Konec.** Kdo má první **pět platných gólů**, vyhrál; Kryštof vyhlásí vítěze, na ukazateli zablikají kolečka
   a padne ohňostroj z konfet. Zápas končí i tím, že obě auta vyjedou z hřiště, že se obrazovka spojí, nebo nahráním
   hry; nedohraný zápas se neukládá a nic se za něj nebere.

Zápas jde hrát pořád znovu; nejsou tu lekce ani razítka, jen jedno tlačítko „Hrajeme!“.

## Dva hráči různého věku

Fotbal je proti sobě a sourozenec nebo rodič může být rychlejší. Návrh proto počítá s jednou pomocí, kterou rozhodne
uživatel (otázka 3 níže):

- **Větší branka pro toho, kdo prohrává**: když jedno auto vede o dva a víc gólů, branka vedoucího auta se rozšíří
  z 8 na 11 m, dokud rozdíl neklesne.

Otázky jsou pro oba hráče stejné; zvláštní nastavení obtížnosti pro každé auto by potřebovalo dvě nastavení kvízu
v garáži a uložení, a to návrh nedělá.

## Otázky

- Nová hodnota `Departure.FootballGoal` v `Game.Quizzes.cs` (číslo za `ShipTurtle`, uložené čísla se nemění). Po
  vyřešení `StartDeparture` zavolá připsání gólu; špatná odpověď u této otázky panel **nezavře na další pokus**, jak je
  ve hře zvykem, ale ukončí otázku jako „gól neplatí“ (rozhodnutí 2).
- Otázka během zápasu se **neukládá jako rozehraná** (zápas se neukládá vůbec): uložená hra uprostřed otázky se nahraje
  jako jízda po hřišti bez otázky. `SaveRules` dostane pravidlo, že `FootballGoal` se v uložené hře nesmí objevit.

## Hra pro dva v kódu

- Zápas potřebuje obě auta: čte `firstCar` i `SecondCar` přímo. Strany jsou pevné: první auto modrá branka vlevo
  (útočí doprava), druhé oranžová vpravo, nehledě na to, kdo vede.
- `footballMatch` je v `LeadBusy`; vedení předá jen gól (`HandLeadTo(střelec)`), po otázce zůstane u střelce.
- `EndSplitScreen` zápas ukončí bez trestu a míč vrátí na střed.
- Během otázky stojí obě auta (panel je na celé obrazovce a obě čekají, jako dnes).

## Odměny

`FootballPlans`: 3 mince za každý platný gól a 10 mincí za dohraný zápas (společné jako ostatní mince ve hře pro dva),
za první dohraný zápas **kuřátko Míček**. Ukazatel skóre si pamatuje poslední výsledek.

## Uložení

`SaveData.Football`: `Matches` (počet dohraných zápasů), `LastFirst` a `LastSecond` (poslední výsledek, 0 až 5).
Pravidlo `HasInvalidFootball` v `OutlandRules`: nezáporný počet, výsledek jen 0 až 5, nanejvýš jedna strana pět,
poslední výsledek jen po aspoň jednom zápasu, panel jen u Kryštofa. Uložení a obnova v `Game.Persistence.cs`, nová pole
v `LegacySaves.AddedAfterVersion5`; stará hra se nahraje bez zápasů. `SaveStore` ani `SaveDataV4` se nemění a verze
uložené hry zůstává 5.

## Kód

- `Valley`: `FootballSite.cs` (hledání hřiště), `World.Football.cs` (plánování, `InFootballZone`, stavba).
- `Buildings`: `FootballPitch.cs` (deska, lajny, branky, mantinely, ukazatel), `FootballPlans.cs` (rozměry, mince,
  počet gólů).
- `Tasks`: `FootballBall.cs` (fyzika míče bez scény), `FootballMatch.cs` (běh zápasu: výkop, gól, skóre, konec)
  a `FootballRules.cs` (čistá pravidla: je to gól, kdo je střelec, kdo vyhrál, šířka branky), aby se daly vyzkoušet
  v `unit-checks`.
- `Characters`: `FootballRole` s `ForTwo`, ID v `ActorIds.cs`, kohout v `CharacterCatalog.cs` (`RoosterModel.cs`),
  kuřátko v `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `App`: `Game.Football.cs` (tenký: panel, začátek a konec zápasu, gól a otázka, odměny), systém `football`
  v `Game.Systems.cs`, panel v `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty
  ve `FootballTexts.cs`.
- `Ui`: `GameUi.Football.cs` (panel Kryštofa a proužek se skóre nahoře přes obě poloviny obrazovky).

## Kontroly

`football-checks` projde hřiště vstupy samotné hry: ve hře pro jednoho Kryštof značku nemá a řekne, ať přijedou dva;
po rozdělení má **červenou** značku; panel a výkop; míč strčený autem se pohne a odrazí od mantinelu; gól do každé
branky a otázka, kterou odpovídá **ovladač střelce**; správná odpověď gól připíše, špatná ne; vlastní gól; míč
zaseknutý v rohu se vrátí na střed; zápas do pěti, vítěz, mince a kuřátko; spojení obrazovky uprostřed zápasu;
uložení a nahrání uprostřed otázky i po zápasu. `unit-checks` vyzkouší `FootballRules` a fyziku míče (odraz, tření).
`ContentChecks` potřebuje hřiště, Kryštofa a kuřátko na každém semínku (`./test.ps1 -Suite content -Seeds (1..300)`).
`world-fingerprint-checks` hlídá nový otisk `seed-N.football.txt` a to, že se žádný starší nezměnil.

## Výkon

Míč je jedna koule a pár výpočtů za snímek; hřiště jsou jednoduché sítě (deska, lajny jako jedna textura, branky ze
sloupků a průhledné sítě). Žádné nové světlo ani částice kromě konfet na konci zápasu. Na dálku vše schová
`DistantDetails` jako jinde v údolí.

## Snímky

`football` (hřiště shora), `football-close` (Kryštof s červenou značkou a ukazatel), `football-play` (obě auta a míč),
`football-goal` (míč v síti a otázka) a `football-panel` (panel Kryštofa).

## Postup

1. **Místo a postava.** Hřiště, Kryštof s červenou značkou jen ve dvou, otisk, `ContentChecks`, první
   `football-checks`.
2. **Míč.** `FootballBall` a `FootballRules`, strkání míče auty i ve hře pro jednoho.
3. **Zápas a otázka u gólu.** Panel, výkop, gól, `Departure.FootballGoal`, skóre, konec, uložení.
4. **Odměny a pomoc slabšímu.** Mince, kuřátko, větší branka.

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Míč bez fyziky enginu.** Auta jsou `CharacterBody3D`, míč tedy nemůže auto odstrčit; odráží se jen on. To je pro
  děti dobře (míč nikoho nepřevrátí), ale kopnutí musí být citlivé, aby se dal míč vést i pomalým autem.
- **Rovná zem.** Na kopcovitých semínkách se hřiště nemusí vejít; volnější průchody pak hledají dál od silnice a deska
  hřiště srovná do 1,5 m rozdílu výšek (okraje dosednou svahem jako u staveniště).
- **Špatná odpověď bere gól.** Pro malé dítě to může být líto; proto se o tom rozhoduje (rozhodnutí 2).

## Co rozhodne uživatel

1. Jména a zvířata: **kohout rozhodčí Kryštof** a **kuřátko Míček**, nebo jiná.
2. Co se stane při **špatné odpovědi**: gól neplatí hned po první chybě (doporučuju, otázka pak má váhu), nebo může
   zkoušet, dokud neodpoví správně, a gól pak platí vždy (otázka jen zdrží), nebo dvě šance.
3. Jestli má **ten, kdo prohrává, větší branku soupeře** (doporučuju), nebo jsou branky stejné pořád.
4. Zápas **do pěti gólů** (doporučuju), do tří, nebo na čas (tři minuty).
5. Jestli ve hře pro jednoho Kryštof **nemá značku a míč jde jen strkat** (doporučuju, jako mravenci), nebo hra pro
   jednoho dostane trénink střelby na branku s otázkami.

## Jak to dopadlo

- **Hřiště je rovné: leží na desce nad terénem** (`FootballDeck`), jak návrh chtěl. Nejdřív leželo na zemi, jak je,
  a uživatel chtěl kopce pryč (2026-12-09). Srovnat samotnou zem nešlo: otisky světa počítají výšky země za starým
  údolím po 25 m a domovy zvířat, a ty by se změnily. Deska je proto o 20 cm výš než nejvyšší zem pod hřištěm, ze
  strany silnice k ní vede rovnoměrná rampa (od 3 do 8,5 m od silnice) a po ostatních stranách hliněný sráz. Deska má
  kolizi a auta znají její výšku (`Vehicle.Deck`, jako most), takže se na ní nenaklánějí podle země pod ní. Hledání
  místa nebere místo, kde by deska stála víc než 2,5 m nad zemí u vjezdů; proto teď víc semínek bere průchod se 4 m
  rozdílu výšek. `football-checks` projede autem s jeho fyzikou ze silnice po rampě až na hřiště.
- **Správnou odpověď Kryštof řekne jen u příkladů a značek**, kde jde vyslovit. U ostatních druhů otázek (slabiky,
  tleskání, obrázky) řekne jen, že gól neplatí. Přeškrtnuté špatné odpovědi ukazuje panel jen u některých druhů otázek,
  a tak se po chybě panel zavře hned a správná odpověď se neukazuje.
- **Míč ve hře pro jednoho** jde strkat po celém hřišti; když zapadne do branky, nic se neptá a za chvíli se sám
  vykutálí zpátky na střed.
- **Otázka gólu se neukládá**: `CaptureProgress` ji z uložené hry vždycky vyjme (`WithoutFootballGoal`), takže hra
  uložená uprostřed otázky se nahraje jako jízda bez zápasu; `HasInvalidDeparture` otázku gólu v souboru odmítne.
- Rozhodnutí uživatele platí, jak je návrh doporučil: kohout Kryštof a kuřátko Míček, gól neplatí po první špatné
  odpovědi, branka auta, které vede o dva góly, je širší (11 m), zápas do pěti gólů a ve hře pro jednoho bez značky.
