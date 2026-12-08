# Návrh: hodinové náměstí kocoura hodináře Tobiáše

**Stav:** hotovo (2026-12-08)

Další činnost pro dítě v první třídě, které ještě neumí číst, po dopravním hřišti (`TRAFFIC_PARK_PLAN.md`) a sběrném
dvoře (`RECYCLING_PLAN.md`). Zase to **není kvíz**: nic se nevybírá z tlačítek, dítě se **učí hodiny tím, že je samo
nastavuje autem**. Celé hodiny, části dne a to, co v kterou hodinu děláme, se probírají v prvouce a v matematice první
třídy a ve hře je zatím nic neučí.

## Nápad v jedné větě

Za starým údolím leží **hodinové náměstí**: obrovský ciferník vydlážděný na zemi, s **dvanácti kameny s čísly** po
obvodu a s **věží s kukačkovými hodinami** uprostřed. **Auto je malá ručička.** Když dítě jede po okruhu kolem
ciferníku, táhne za sebou po zemi zlatou ručičku a ručička na věži se otáčí s ním. Když zastaví u čísla, otevřou se
dvířka a **kukačka zakuká tolikrát, kolik je hodin**. **Kocour hodinář Tobiáš** učí dítě v **šesti lekcích** a po
**velkém dni** za ním z věže přiletí **kukačka Kukulka**.

Proč právě takhle:

- **Učí, co se prvňáček opravdu učí.** Čísla na ciferníku jdou dokola od jedničky do dvanáctky, ručičky jdou jen jedním
  směrem („ve směru hodinových ručiček“), malá ručička ukazuje hodiny, a když je velká nahoře, je celá hodina. A k tomu
  **části dne** (ráno, poledne, odpoledne, večer, noc) a **denní režim**: v sedm vstáváme, v osm začíná škola, ve
  dvanáct je oběd, v osm večer jdeme spát.
- **Ruka si to zapamatuje.** Dítě ručičku nehledá na obrázku, **samo ji otáčí**: jede, a ručička na věži jede s ním.
  Takové spojení pohybu a pojmu se z obrázku v sešitě nenaučí.
- **Nic se nečte.** Čísla jsou číslice, které prvňáček zná z matematiky, a pod každou je tolik teček, kolik znamená,
  takže se dají i spočítat. Co se má nastavit, říká Tobiáš nahlas a rohový panel to ukazuje obrázkem: ciferník, sluníčko
  nebo měsíc a co se v tu hodinu dělá.
- **Počítá se i ušima.** Kukačka kuká tolikrát, kolik je hodin, takže dítě po každém nastavení slyší, kolik nastavilo,
  a v jedné lekci počítá kukání bez obrázku.
- **Chyba se netrestá mincemi.** Když dítě zastaví u jiného čísla, dvířka zůstanou zavřená, Tobiáš řekne, u kterého
  čísla auto stojí, a ručička na věži ukáže, kam ještě kus chybí. Dítě popojede dál dokola.
- **Staví na tom, co ve hře funguje.** Místo se hledá jako dopravní hřiště, lekce běží jako `TrafficLesson`, razítka
  jsou jako na řidičském průkazu, cesty pro hodiny v údolí jako hromádky sběrného dvora, hlas je `Speak` a odměna je
  mazlíček za autem. Hra už má i hodiny dne (`Weather.Clock`), takže velký den může ukázat večer a noc na obloze.

## Postavy

- **Kocour hodinář Tobiáš** (`ClockmakerRole`, `ActorIds.Clockmaker` hned po `Recycler`, `Last` se posune): mourovatý
  kocour s kulatými brýlemi, v zelené vestě s kapesními hodinkami na řetízku. Stojí u vjezdu na náměstí, u šestky.
  Žlutou značku má, dokud hodinářský list nemá všech sedm razítek. Kočka ani kocour ve hře zatím nejsou.
- **Kukačka Kukulka** (`CollectorPetKind.Cuckoo`): bydlí ve věži a vykukuje z dvířek. Za celý list **vyletí z věže a
  létá za autem** jako ostatní mazlíčci.

Jiná jména: kocour hodinář Vendelín, kočka hodinářka Minda, sýkorka Kuku. Kohout se nabízel, ale kohoutek Kokrháček už
je mazlíček balónu a sova je kartografka Mapka.

## Místo

`World.PlanClockTower` běží po sběrném dvoře (`PlanRecyclingYard`) s náhodnými čísly vlastními, takže se nic, co v
údolí už bylo, nepohne. Místo drží nový otisk `Tests/Worlds/seed-N.clock.txt`.

- **Náměstí** je kruh o průměru asi **48 m** na rovném místě u silnice za starým údolím. Po obvodu vede **jednosměrný
  okruh** široký 6 m (poloměr středu okruhu asi 16 m, obvod asi 100 m), po kterém se jezdí jen ve směru hodinových
  ručiček; když dítě jede obráceně, Tobiáš řekne, že hodiny jdou jen tudy, a ukáže šipky.
- **Dvanáct kamenů s čísly** stojí na vnější straně okruhu jako na ciferníku: dvanáctka naproti vjezdu, šestka u
  vjezdu. Na každém je velká číslice a pod ní tečky. Před každým kamenem je na okruhu **pole** dlouhé asi 8 m, na
  kterém se zastaví. Mezi čísly jsou drobné čárky jako na ciferníku.
- **Uprostřed** je kruhový trávník se záhonem a **hodinová věž** asi 12 m vysoká se čtyřmi ciferníky, dvířky kukačky a
  zvonem. Z paty věže k dvanáctce vede po zemi **velká ručička**, dlouhá a modrá, která se nehýbe: „Velká ručička je
  nahoře, je celá hodina.“ **Malá ručička** je zlatá a krátká a vede od věže k autu.
- **Hledání místa jako u dopravního hřiště:** nejblíž středu vesnice podél silnic za starým údolím, mimo silnice, řeky,
  písek, mosty a místa jiných plánů (hřiště a sběrný dvůr včetně), s postupně větším povoleným rozdílem výšek a na
  konci s volnějšími průchody, které běží jen tehdy, když přísné pravidlo nic nenašlo (`LESSONS.md`, obsah na všech
  semínkách). Rostliny a věci u cesty kruh vynechají přes `InClockZone`, na kterou se ptá `InBorderfolkZone`.
- **Čtvery zastavené hodiny** pro pátou lekci stojí na sloupku u silnic za starým údolím, 100 až 600 m od náměstí,
  aspoň 80 m od sebe a nikdy v zóně jiného místa (hledají se jako hromádky sběrného dvora).

## Lekce

Hodinářský list (`GameState.ClockStatus` 45, `GameUi.ClockPanel`) má **sedm razítek**: šest lekcí a velký den. Lekce se
otevírají postupně, další až po předchozí, a každou lze jezdit znovu. Lekce začne zelenou fajfkou
(`UiIntent.ClockStart`) a skončí, když auto vyjede z náměstí nebo se nahraje hra. V rohovém panelu je vždy obrázek
toho, co se má nastavit.

1. **Dokola** (čísla a směr). Dítě objede okruh jednou celý. Každý kámen, kolem kterého projede, se rozsvítí a Tobiáš
   počítá nahlas: „Jedna, dvě, tři…“ U dvanáctky kukačka jednou kukne a Tobiáš řekne: „Takhle jdou hodiny, pořád
   dokola. Tomu se říká ve směru hodinových ručiček.“ Zlatá ručička na zemi i ručička na věži jedou s autem.
2. **Malá ručička** (nastavit hodinu podle hlasu). Tobiáš řekne pět hodin za sebou, třeba „Nastav tři hodiny“, a v
   rohovém panelu je číslice 3 se třemi tečkami. Dítě zastaví na poli u trojky, dvířka se otevřou a kukačka třikrát
   zakuká. Při prvních dvou hodinách svítí pole cíle zlatě, potom už ne.
3. **Kolik je hodin?** (číst ciferník). Ciferníky věže ukážou hodinu samy, třeba čtyři, a rohový panel ukáže velký
   ciferník bez čísla nahlas. Tobiáš se ptá: „Kolik je hodin? Ukaž mi to autem.“ Zlatá ručička auta musí **přikrýt**
   ručičku na ciferníku. I dítě, které čísla ještě plete, vidí, kam má ručička ukazovat. Pětkrát.
4. **Poslouchej kukačku** (počítat ušima). Dvířka se otevřou a kukačka zakuká, třeba sedmkrát, bez obrázku a bez
   čísla. „Kolikrát kukačka kukala? Zastav u toho čísla.“ Dítě může poprosit o další kukání troubením (nebo tlačítkem
   s uchem v rohovém panelu). Pětkrát, od jedné do sedmi, potom až do dvanácti.
5. **Můj den** (části dne a denní režim). Šest obrázků jednoho dne kocourova synovce: probuzení v sedm, škola v osm,
   oběd ve dvanáct, hraní venku ve tři, večeře v šest a spaní v osm večer. Tobiáš vypráví („Ráno v sedm se Tomík
   probudí. Nastav sedm.“) a na věži se nad ciferníkem otočí kotouč: **sluníčko vychází, stojí nahoře, zapadá a vyjde
   měsíc**. Dítě se tak učí, že sedm ráno a sedm večer jsou na ciferníku na stejném místě a liší je to, jestli svítí
   slunce nebo měsíc.
6. **Zastavené hodiny** (hodiny v údolí). Čtvery hodiny u cest se zastavily, každé na jiné hodině. Zlaté šipky vedou k
   nejbližším. Když u nich auto zastaví, rohový panel ukáže jejich ciferník, Tobiáš řekne „Tyhle hodiny se zastavily.
   Odvez je ke mně!“ a hodiny se naloží na přívěs. Na náměstí dítě zastaví u hodiny, kterou zastavené hodiny ukazují:
   hodiny se rozjedou, tiknou a pověsí se na stěnu dílny pod věží. Kde stály, zůstane jen sloupek s cedulkou
   ručiček. Za všechny čtyři je razítko.
7. **Velký den** (závěrečná jízda). Tobiáš vypráví celý den od rána do noci a dítě nastavuje hodiny **bez zlatých polí
   a bez čísla v panelu**, jen podle obrázku a hlasu. **Obloha nad celým údolím jde s ním** (`Weather.SetClock`): ráno
   den, v šest večer oranžový večer, v osm a v devět noc s hvězdami, a na konci zase ráno. S nejvýš dvěma chybami
   dostane dítě poslední razítko, kukačka Kukulka vyletí z věže a od té doby létá za autem.

Kde se hodina vybírá, losuje ji semínko hry a číslo pokusu, takže se lekce při opakování liší.

## Odměny

- 3 mince za každou správně nastavenou hodinu napoprvé a 10 za razítko lekce (`ClockPlans`); opakovaná lekce dává jen
  minci za hodinu napoprvé, aby se dítě vracelo procvičovat, ale netěžilo mince;
- za opravené hodiny 5 mincí za kus;
- za celý list **kukačka Kukulka**;
- **hodinová věž ukazuje čas údolí.** Po velkém dni ručička na věži ukazuje, kolik je hodin v údolí podle hodin dne
  (`Weather.Clock`), takže dítě může kdykoli přijet a podívat se. Den údolí trvá 20 minut, tedy asi minutu na hodinu.

## Otázky

Žádné. Hodinové náměstí nemá hodnotu `Departure` a nebere nic z `QuizSession`. Lekce je vlastní běh `ClockLesson`
(jako `TrafficLesson`), který si přívěs půjčí přes `TaskSlot` jen v šesté lekci, takže zároveň nemůže běžet jiný úkol.

## Uložení

`SaveData.ClockTower`: `Stamps` (sedm pravdivostních hodnot) a `Fixed` (čtyři: které zastavené hodiny už jsou
opravené). Rozjetá lekce se neukládá: po nahrání začne znovu, jako lekce na dopravním hřišti; rozvezené hodiny, které
ještě nebyly opravené, jsou zpátky na sloupku. Pravidlo `HasInvalidClockTower` v `OutlandRules`: sedm a čtyři
hodnoty, razítko lekce jen s razítky lekcí před ní, razítko šesté lekce jen se všemi opravenými hodinami, panel jen u
Tobiáše. Uložení a obnova jsou v `Game.Persistence.cs`, nová pole v `LegacySaves.AddedAfterVersion5` a stará hra se
nahraje s prázdným listem. `SaveStore` ani `SaveDataV4` se nemění a verze uložené hry zůstává 5.

## Kód

- `Valley`: `ClockSite.cs` (hledání náměstí a čtverých hodin), `World.ClockTower.cs` (plánování, `InClockZone`,
  stavba).
- `Buildings`: `ClockTower.cs` (náměstí, okruh, kameny s čísly, věž, ciferníky, dvířka a kukačka, kotouč slunce a
  měsíce, ručičky, dílna), `ClockPlans.cs` (lekce, hodiny dne a obrázky, mince, rozměry, převod hodiny na úhel a na
  `Weather.Clock`), `StoppedClocks.cs` (hodiny u cest).
- `Tasks`: `ClockLesson.cs`, běh bez uzlů scény: cíl lekce, na kterém poli auto stojí, správně nebo špatně, kolik
  hodin zbývá, razítko. Úhel auta kolem věže se převádí na hodinu jedinou funkcí, takže se dá celý vyzkoušet bez scény.
- `Characters`: `ClockmakerRole` v `ActorRoles.cs`, ID v `ActorIds.cs`, kocour v `CharacterCatalog.cs`, kukačka v
  `CollectorPet.cs` a `WorldPetCatalog.cs`.
- `Vehicles`: zastavené hodiny na přívěsu jako náklad, který se neukládá (`Trailer.SetCargo`, jako u sběrného dvora).
- `App`: `Game.ClockTower.cs` (tenký: panel, začátek a konec lekce, odměny, obloha velkého dne), systém `clock tower`
  v `Game.Systems.cs`, panel v `Game.Panels.cs`, tlačítka v `UiIntent.cs` a `Game.Intents.cs`, texty v
  `OutlandTexts.cs`.
- `Ui`: `GameUi.ClockTower.cs` (hodinářský list, rohový panel) a `ClockPicture.cs` (ciferník s ručičkami, číslice s
  tečkami, sluníčko a měsíc, šest obrázků dne jako vektorové obrázky).
- Kukání a zvon jsou zvuky generované pro každou instanci, nikdy ve `static` poli (`docs/LESSONS.md`).

## Kontroly

`clock-checks` projde náměstí vstupy samotné hry: rozhovor s Tobiášem, list, každou lekci se správným i špatným
zastavením (zavřená dvířka, žádné mince dolů), jízdu obráceně, ručičku věže, která jde s autem, počet kukání, kotouč
slunce a měsíce, cestu pro zastavené hodiny a jejich opravu, velký den s oblohou a jejím návratem, uložení a nahrání
během lekce i po ní a kukačku. `ContentChecks` potřebuje náměstí, věž, Tobiáše, čtvery hodiny a kukačku na každém
semínku a projde se přes `./test.ps1 -Suite content -Seeds (1..300)`. `world-fingerprint-checks` hlídá nový otisk
`seed-N.clock.txt` a to, že se žádný starší nezměnil.

## Výkon

Kameny, čárky ciferníku a obrubník okruhu jsou `MultiMesh`. Ručičky jsou dvě sítě, které se jen otáčejí. Žádné nové
světlo; rozsvícený kámen a zlaté pole jsou emise materiálu. Na dálku vše schová `DistantDetails` jako jinde v údolí.

## Snímky

`clock` (náměstí shora), `clock-close` (věž s kukačkou venku), `clock-hand` (auto na okruhu se zlatou ručičkou a
ručička věže na stejné hodině), `clock-panel` (prázdný a plný list), `clock-day` (kotouč slunce a měsíce, obrázek dne v
rohu), `clock-stopped` (zastavené hodiny u cesty), `clock-night` (velký den v noci) a `clock-pet` (kukačka za autem).

## Postup

1. **Místo a model.** `PlanClockTower`, `InClockZone`, náměstí s věží, kameny a ručičkami, nový otisk, první
   `clock-checks` a `ContentChecks`.
2. **Tobiáš a list.** Postava, panel, razítka, uložení.
3. **Lekce 1 až 5.** `ClockLesson`, ručička za autem, kukačka a zvon, rohový panel, kotouč slunce a měsíce.
4. **Zastavené hodiny, velký den a kukačka.**

Po každém kroku prochází `./build.ps1 -Test`. Fixtury v `Tests/Saves` a staré otisky v `Tests/Worlds` se nemění.

## Rizika

- **Zastavit u čísla.** Pole je dlouhé asi 8 m a auto se počítá podle svého středu; s přívěsem (šestá lekce) se
  počítá jen auto. Kdo přejede, objede okruh ještě jednou, což trvá asi deset vteřin. Kdyby to bylo moc, okruh dovolí
  i couvnout o jedno pole.
- **Sedm a devatenáct.** Ciferník má dvanáct hodin, den čtyřiadvacet. Hra nikde neříká „devatenáct“: říká „sedm
  večer“ a ukazuje měsíc, jak se to prvňáček učí.
- **Hádání.** Dítě může objíždět a zastavovat u každého čísla, dokud se dvířka neotevřou. Proti tomu jsou mince jen za
  napoprvé a velký den s nejvýš dvěma chybami, ne trest.
- **Obloha velkého dne** změní čas celého údolí jako čarodějnice. Na konci velkého dne se vrátí ráno; světlušky,
  maják a drak se řídí časem jako po čarodějnici.
- **Čísla 10, 11 a 12** prvňáček na začátku roku ještě nezná. Proto tečky pod číslem a lekce, ve kterých jdou hodiny
  nejdřív do sedmi a teprve potom do dvanácti.

## Jiné nápady, které se zvažovaly

- **Statek s mláďaty.** Po údolí se rozutekla mláďata (tele, hříbě, sele, kůzle, jehně, kuře) a dítě je vozí k
  maminkám podle toho, jak volají; potom je krmí tím, co jí, a vozí, co nám zvířata dávají (mléko, vejce, vlna).
- **Zahrádka čtyř ročních období.** Na jaře sít, v létě zalévat vodou z řeky, na podzim sklízet a v zimě krmit ptáčky;
  roční období jdou po sobě a dítě pozná, kterou část rostliny jíme (mrkev kořen, salát list, rajče plod).

## Co rozhodne uživatel

1. Jestli stavět hodinové náměstí, nebo jiný nápad.
2. Jméno a zvíře hodináře (kocour Tobiáš) a mazlíček (kukačka Kukulka).
3. Jestli smí velký den měnit oblohu celého údolí.
4. Jestli po hotovém listu smí dítě na věži samo nastavit čas údolí (ráno, večer, noc), jako to umí čarodějnice.

## Jak to dopadlo

Uživatel schválil všechny čtyři body (2026-12-08) a náměstí je postavené podle plánu. Rozdíly proti plánu:

- **Zrcadlený rámec.** Rámec místa je při pohledu shora zrcadlený (jízdou podél +Y je pravá ruka na -X). Ciferník byl
  nejdřív obráceně, trojka vlevo; teď ho drží `ClockPlans.OnCircle` a `ClockPlans.Yaw` a `clock-checks` hlídá, že
  při vjezdu u šestky je trojka po pravé ruce (`docs/LESSONS.md`).
- **Kukání znovu.** Troubení ani tlačítko s uchem nejsou. Kukačka zakuká hodinu znovu sama po chybném zastavení a po
  šestnácti vteřinách bez zastavení.
- **Přívěs** si šestá lekce nepůjčuje přes `TaskSlot`, ale jako sběrný dvůr: `ClockUsesTrailer` drží mývala, čápa a
  volný přívěs stranou a lekce skončí, když začne jiný úkol s přívěsem.
- **Zastavené hodiny** se po opravě všech čtyř znovu nejezdí (u cest už žádné nejsou). Hodiny opravené po chybě dají
  2 mince místo 5.
- **Velký den** začne v údolí v šest ráno a po posledním obrázku se vrátí do sedmi ráno, i když razítko nedal.
- **Hledání místa:** sweep obsahu na semínkách 1 až 300 našel náměstí všude, na 137 při rozdílu výšek 2,5 m a na 163
  při 4 m. Volnější průchody (6, 8 a 11 m) zůstávají pro jiná údolí.
- **Kameny** nejsou `MultiMesh`, ale uzly jako na dopravním hřišti (jedenáct kamenů); `MultiMesh` je živý plot.
  Snímková frekvence se neměřila (`benchmark.ps1`).
- **Snímky:** navíc `clock-full` a `clock-round`; `clock-pet` (kukačka za autem) chybí.

