# MazEscaper: stan projektu dla nowego czatu (kontekst skompresowany)

Ten plik razem z `ARCHITECTURE.md` (zasady kodu) i GDD (reguły gry) wystarcza, żeby kontynuować pracę bez historii poprzednich rozmów. Aktualizuj go po każdej skończonej części.

---

## 0. Instrukcja dla agenta (jak pracować z tym użytkownikiem)

- Język: polski, krótko i konkretnie. Użytkownik: student informatyki (Kuba), robi grę jako projekt do portfolio.
- **Od 2026-12-14 kod, testy i ustawienia Unity robi agent** (przez Unity Pipeline: kompilacja, testy, Play Mode, zrzuty ekranu). Kod jak produkcyjny: interfejsy i wzorce tam, gdzie pasują, bez skrótów; testy jednostkowe od razu z każdą zmianą logiki.
- Commity: po angielsku, bez stopki o współautorstwie, **jeden commit na całą część prototypu** (nie na kroki). Pliku `UnitOptions.db` (Visual Scripting) nie commitujemy. Pushuje użytkownik.
- Gdy użytkownik wkleja kod: **zrób jeden kompletny przegląd**, wypisz wszystkie błędy naraz od najważniejszych (blokujące kompilację/uruchomienie, potem logiczne, potem styl), z krótkim uzasadnieniem. Nie oceniaj kodu kawałkami w kolejnych wiadomościach: użytkownik jest tym zmęczony.
- Przy opisie skryptu zawsze podaj: **po co jest klasa**, co zawiera, czego nie robi.
- Przy błędach z Unity (NullReference itp.) wskaż konkretną przyczynę i jak sprawdzić w Inspectorze.
- Reguły gry bierz z GDD (v3, "po Części 1"), reguły kodu z `ARCHITECTURE.md`. Gdy coś nie jest rozstrzygnięte w GDD, zaproponuj decyzję z uzasadnieniem, nie zgaduj po cichu.
- Testy: odchudzone podejście. Testuj arytmetykę, zaokrąglenia, wartości graniczne, zgodność dwóch ścieżek liczenia. Nie testuj getterów ani widoków.
- Pytaj najwyżej jedno pytanie na raz. Nie pytaj "czy to dobrze?" w kółko: oceniaj sam.

---

## 1. Gra w skrócie

MazEscaper: strategiczny survival z zarządzaniem osadą w labiryncie. Gracz zarządza osadą (mieszkańcy, surowce, kości), wysyła ekspedycje do labiryntu, cel: zebrać elementy ucieczki i wyjść. Doba ma dwie fazy: **Dzień** (wydarzenie w osadzie, kości na budynki, decyzje wyprawy), **Wieczór** (raport: produkcja, zużycie, psucie, wpisy do logu; planowanie wypraw).

Gra: osada w 3D z osobnymi okienkami (gałąź `prototype-3d`), okrągły labirynt z 24 stref, 5 mieszkańców, cztery stanowiska produkcji (Uprawa, Studnia, Wyrąb, Kamieniołom), Warsztat i trzy ulepszenia osady. Prototyp 2.0 (sekcja 8) zastępuje liczby i część reguł z wcześniejszych opisów.

### Plan prototypu (części)

| Część | Zakres | Status |
|---|---|---|
| 0 | Setup: projekt, assembly, config, generator losowości z seedem, scena z przyciskiem fazy | zrobiona |
| 1 | Dzień i surowce: fazy, magazyn, zużycie, psucie, prognoza z kolorami, log zdarzeń | zrobiona |
| 2 | Mieszkańcy i punkty akcji: cechy, przydział PA, produkcja | zrobiona |
| 3 | Statusy mieszkańców i wydarzenia w osadzie | zrobiona |
| 4 | Ekspedycja (ekipa, labirynt 5x5, czas misji) | zrobiona |
| 5 | Zdarzenia w wyprawie, rany, śmierć | zrobiona |
| 6 | Zamknięcie pętli (zapis, wygrana/porażka, licznik zamykania) | zrobiona |
| 7 | Bot i symulacje bez edytora | zrobiona |

---

## 2. Struktura repozytorium

```
<root repo>/
├─ Docs/              MazEscaper_GDD.docx, ARCHITECTURE.md, PROJECT_STATE.md
├─ Tools/SimulationCli/  konsolowy symulator .NET 9 (kompiluje Core i Simulation z Assets, bez Unity)
└─ MazEscaper/        projekt Unity (6000.3, URP, uGUI + TMP)
   └─ Assets/
      ├─ Core/        asmdef MazEscaper.Core (No Engine References = ON), czysty C#
      │  │            luzem: GameState, Storehouse, ResourceStore, Resident, Assignment, AssignmentPlan,
      │  │            EveningReport, ResourceForecast, EventLog, EventLogEntry, IRandom, SeededRandom, ILogSink
      │  ├─ Commands/      ICommand, IUndoableCommand, AdvancePhaseCommand, AssignPointCommand, RemovePointCommand, CommandHistory
      │  ├─ Config/        GameConfig
      │  ├─ Definitions/   TraitDefinition, PositionDefinition, GameContent
      │  ├─ Enums/         Phase, ResourceType, ForecastLevel, TraitDomain
      │  ├─ Rules/         ConsumptionRules, ProductionRules, AssignmentRules
      │  └─ Systems/       PhaseSystem, EveningPhaseSystem, ResidentGeneratorSystem, ResourceForecastSystem
      ├─ Data/        asmdef MazEscaper.Data: GameConfigAsset, TraitAsset, PositionAsset, StatusAsset, GameContentAsset;
      │               GameConfig.asset, Content/ (GameContent.asset, Traits/, Positions/, Statuses/)
      ├─ Simulation/  asmdef MazEscaper.Simulation (tylko Core, bez Unity): IBot, SimpleBot, GameRunner, statystyki
      ├─ UI/          asmdef MazEscaper.UI: GameController, UnityLogSink; Views/ (widoki), Prefabs/
      ├─ Scenes/      Prototype.unity
      └─ Tests/       asmdef MazEscaper.Tests (Editor, NUnit, UNITY_INCLUDE_TESTS)
```

Zależności: UI → Data → Core, UI → Core, Simulation → Core, Tests → Core + Data + Simulation. Core nie zna nikogo.

Namespace'y: jeden na assembly: `Core`, `Data`, `UI`, `Tests` (także GameConfig, enumy i TestHelpers). Nazwy assembly mają prefiks `MazEscaper.`. C# 9 (bez zapisu plikowego namespace'a, bez `record` z `init`). W Core zakaz: `UnityEngine`, `Mathf`, `Debug`, `Time`, `Input`, zmiennych pól statycznych, magicznych liczb.

---

## 3. Architektura (skrót zasad)

- Stan to dane (`GameState`), reguły to klasy statyczne (systemy i `...Rules`) przyjmujące `GameState`, zmiana stanu tylko przez komendy (`ICommand.Execute(state)`).
- Metody obliczające są czyste (`Calculate...`), zmieniające to `Apply...`. Prognoza i wieczór liczą **tymi samymi funkcjami** (jedno źródło reguły).
- Widoki (`GameView.Render(GameState)`) tylko wyświetlają, nie zmieniają stanu. Kliknięcia idą zdarzeniami w górę: komórka → wiersz → panel → `GameController` → komenda → odświeżenie widoków.
- Config: jedna płaska klasa `GameConfig`, czytana przez `state.Config`. Asset zwraca kopię (`Clone`). Po zmianie wartości w kodzie zresetować asset w Inspectorze.
- Losowość tylko przez `IRandom` ze stanu (`SeededRandom`: własny SplitMix64, odtwarzalny na każdej platformie); `UnityEngine.Random` wyłącznie do wylosowania seeda w kontrolerze.
- Interfejs tworzymy, gdy kod traktuje wiele implementacji jednakowo (komendy) albo Core potrzebuje czegoś z Unity (np. `ILogSink` → `UnityLogSink`). Nie robimy `ISystem`.

---

## 4. Stan kodu: Core

### GameState (`Core/`)

`Config`, `Random`, `Phase`, `CurrentDay` (start 1), `Storehouse`, `Content` (GameContent), `Residents` (List<Resident>), `Assignments` (AssignmentPlan), `ResidentCount` (= Residents.Count), `EveningReport` (null przed pierwszym wieczorem), `EventLog` (nigdy null). Konstruktor: `(GameConfig, IRandom, GameContent content = null)`; null daje `GameContent.CreatePrototype()`. Mieszkańców generuje `ResidentGenerator` z `StartingResidentCount`.

### Magazyn

- `ResourceStore`: `Capacity`, `CurrentAmount`, `AddResource(n)` (przycina do pojemności, zwraca ile dodano), `RemoveResource(n)` (nie poniżej 0, zwraca ile zdjęto), `PreviewRemove(n)`; ujemny argument rzuca wyjątek.
- `Storehouse`: sześć `ResourceStore` (Food, Water, Wood, Stone, Parts, Medicine), `Get(ResourceType)`. Pojemności z configu (osobne dla grup zasobów: FoodWater 400, WoodStone, Parts, Medicine), wartości startowe 80/80/40/20/0/0.

### Fazy

`PhaseSystem.NextPhase(state)`: Dzień → Wieczór → Dzień (Poranek usunięty w Etapie 5 planu 3D); dzień rośnie przy zawinięciu z Wieczoru; liczba faz z enuma. Potem `OnPhaseEntered`: `switch (state.Phase)`: **Evening** → `EveningPhaseSystem.ApplyPhase(state)`; **Day** → `state.Assignments.Clear()`.

### Wieczór (GDD 2.1, 4.7)

`EveningPhaseSystem.CalculateReport(state)` (czysta) i `ApplyPhase(state)` (zmienia stan). Kolejność: **produkcja z planu → zużycie → psucie reszty żywności**. Raport `EveningReport` (tylko do odczytu): NeededFood/UsedFood/SpoiledFood/NeededWater/UsedWater, ProducedFood/Water, LostFood/Water (nadwyżka ponad pojemność), `MissingFood/Water` = Needed − Used. Zasób nie spada poniżej zera. `ApplyPhase` dopisuje wpisy do `EventLog` (produkcja, przepadło, zużyto, zepsuło się, brakuje).

### Reguły

- `ConsumptionRules`: `NeededFood/Water(state)` = suma po mieszkańcach `stawka * (100 + procent cechy) / 100` (Skromny −25% → 3 zamiast 4), `SpoiledFood(foodAfterUse, config)` = floor(zapas × `FoodSpoilageRate`), a poniżej `FoodSpoilageMinStock` (20) zero, `StockAfterProduction(current, produced, capacity)`, `FoodAfterDay(current, produced, needed, capacity, config)` (produkcja → zużycie → psucie), `WaterAfterDay(...)` (bez psucia).
- `ProductionRules`: `UnitsPerPoint(config, type)` (Food/Water: `FoodWaterPerActionPoint` = 8, Wood/Stone: 4), `Produced(state, resource)` = suma po wpisach planu na stanowiskach z tym zasobem: `punkty * jednostki * (100 + premia cechy) / 100`.
- `AssignmentRules`: `FindResident`, `AvailablePoints` (= ActionPointsPerDay; Część 3 odejmie kary ze statusów), `FreePoints`, `CanAssign(state, residentId, targetId)` (faza Dzień, osoba istnieje, ma wolny PA, cel istnieje, stanowisko poniżej limitu; odpoczynek zawsze), `CanRemove`.
- `ResidentGeneratorSystem.Generate(count, content, random)`: unikalne imiona, po jednej cesze z każdej dziedziny, reszta losowo, tasowanie (reguła trzech dziedzin z GDD 5.7).

### Prognoza (GDD 4.7)

`ResourceForecastSystem.ForecastFood/ForecastWater(state)` → `ResourceForecast` (TomorrowAmount, DailyBalance = jutro − dziś, DaysToEmpty `int?`, Level). Zakłada, że obecny plan dnia powtarza się w kolejnych dniach. Dni do wyczerpania liczone symulacją na horyzoncie 10 dni (`null` = dłużej, poziom zielony). Poziomy: Red ≤ 1 dzień (`ForecastRedDays`), Yellow 2–3 (`ForecastYellowDays`), Green więcej. Prognoza nie jest zapisywana w stanie (liczona w `Render`).

### Model i definicje

`Resident` (Id, Name, Trait możliwy null, Experience), `Assignment` (ResidentId, TargetId, Points), `AssignmentPlan` (`RestId = "rest"`, `Add`, `Remove`, `GetPoints`, `PointsUsedBy`, `PointsOn`, `Clear`, `Entries`), `EventLog`/`EventLogEntry` (dzień, faza, tekst).
`GameContent.CreatePrototype()` (treść w kodzie, docelowo ScriptableObjecty): cechy Rolnik (+25% żywności), Wodonosz (+25% wody), Majsterkowicz, Skromny (−25% zużycia), Twardziel, Tropiciel (cztery ostatnie bez efektu do Części 3–5); dziedziny `TraitDomain` {Production, Construction, Survival}; stanowiska `farm` (Uprawa, Food, limit 6 pkt/dzień) i `well` (Studnia, Water, limit 6); 12 imion.

### Komendy

`ICommand.Execute(state)`; `IUndoableCommand : ICommand` z `Undo(state)`; `AdvancePhaseCommand`; `AssignPointCommand(residentId, targetId)` i `RemovePointCommand(...)` (niedozwolone wykonanie rzuca `InvalidOperationException`; widok sprawdza wcześniej `CanAssign/CanRemove`); `CommandHistory` (napisana przez użytkownika: `Add`, `Remove(state)` cofa ostatnią, `Clear(state)`, `CanUndo`).

---

## 5. Stan kodu: Data i UI

- `GameConfigAsset` (Data): `[SerializeField] GameConfig`, `ToConfig()` zwraca `Clone()`.
- `GameController` (UI): pola `configAsset`, `fixedSeed` (0 = losuj), `List<GameView> views`, `AssignmentPanelView`. `Start`: seed z `UnityEngine.Random`, log przez `UnityLogSink`, tworzy stan, `RenderViews`, subskrybuje zdarzenia panelu. `OnNextPhaseClicked` (podpięte w On Click przycisku): komenda fazy, `commandHistory.Clear`, odświeżenie. `OnAssignRequested/OnRemoveRequested`: komenda, `commandHistory.Add`, odświeżenie. `OnUndoButtonClicked`. `RenderViews` woła `Render` na widokach i ustawia aktywność przycisku "Cofnij" z `CanUndo`.
- Widoki (`UI/Views/`): `GameView` (abstrakcyjny `Render(GameState)`), `LabelView` (baza etykiet), `PhaseLabelView`, `DayLabelView`, `EveningReportView`, `ResourceBarView` + `ResourceRowView` (wiersz per zasób, typ ustawiany w Inspectorze; żywność i woda z prognozą i kolorem), `EventLogView` (Scroll View, wpisy, przewijanie na dół).
- Ekran przydziału (w trakcie): `AssignmentCellView` (jeden mieszkaniec, jeden cel: tekst punktów, przyciski + i −, zdarzenia `PlusClicked/MinusClicked(residentId, targetId)`, `Refresh` ustawia `CanAssign/CanRemove`), `AssignmentRowView` (jeden mieszkaniec: imię, cecha, wolne PA, komórki: po jednej na stanowisko i odpoczynek), `AssignmentPanelView : GameView` (wiersze, nagłówek "Uprawa 4/6", zdarzenia `AssignRequested/RemoveRequested`). Tylko panel jest w tablicy widoków kontrolera.
- Scena: `Assets/Scenes/Prototype.unity` (jedyna w Build Settings). Podpięcie w scenie: prefaby `AssignmentCell` i `AssignmentRow`, prefab etykiety nagłówka, obiekt `AssignmentPanel` w Canvasie (Vertical Layout Group z kontenerami Header i Rows), przycisk "Cofnij".

---

## 6. Decyzje z GDD, które wpływają na kod

- **Skala jednostek:** zużycie 4 żywność + 4 woda na mieszkańca dziennie; 1 PA = 8 jednostek żywności/wody lub 4 drewna/kamienia; 3 PA na mieszkańca; utrzymanie osoby ≈ 1 PA z 3.
- **Magazyn:** pojemność osobno na zasób, nadwyżka przepada i jest w raporcie; start 80/80/40/20/0/0; pojemność żywność/woda 400 (ROBOCZE; przy 200 maksymalne psucie to 10/dzień i Zatrucie z progiem 15 nie mogłoby wystąpić).
- **Psucie:** 5% pozostałego zapasu żywności po zużyciu, w dół, poniżej 20 jednostek nic; woda i reszta się nie psują.
- **Niedobór:** zasób do zera, brak zapisany w raporcie; decyzja "kto je" i statusy Głód/Pragnienie dopiero w Części 3.
- **Produkcja** zapisuje się wieczorem; przydział PA tylko w fazie Dzień; plan czyszczony na początku dnia (Poranek); niewykorzystane PA przepadają; odpoczynek to cel bez produkcji (efekt w Części 3).
- **Prognoza:** horyzont 10 dni, progi 1 / 3 dni, odświeżana na żywo przy zmianie planu.
- **Zatrucie pokarmowe (4.9):** próg 15 jednostek zepsutej żywności (`FoodPoisoningSpoiledThreshold`), osiągalny od ok. 300 jednostek zapasu po zużyciu. Zaopatrzeniowiec (12.3): 2000 jednostek żywności.

Inne wartości configu (pełna lista w `GameConfig`): `ActionPointsPerDay` 3, `MissionTimeBudget` 10, `StartingResidentCount` 5, `ForecastHorizonDays` 10, `RiskChancePerPoint` 0,05, `DailyEventChance` 0,30, `MinCrewSize`/`MaxCrewSize` 2/4, `ClosingCounterDays` 25 i pozostałe pola na Części 3–6 (z komentarzem źródła w GDD).

---

## 7. Testy (EditMode, 795 zielonych, stan 2026-12-28)

- `TestHelpers.MakeState(food, water, trait)`: stan z jawnie ustawionym configiem i **pięcioma neutralnymi mieszkańcami** (testy nie zależą od losowych cech); `Trait(id)`, `SetTrait(state, id, traitId)`. Pojemność żywność/woda 400.
- Istniejące pliki: ResourceStore, GameState, PhaseSystem, AdvancePhaseCommand, SeededRandom, EveningPhaseSystem, ResourceForecastSystem (w tym zgodność prognozy z rzeczywistością przez 20 dni), EventLog, ResidentGenerator (trzy dziedziny dla 200 seedów), AssignmentRules, ProductionRules, ConsumptionRules, AssignmentCommands, EveningProduction, ForecastWithProduction, Labyrinth (generator dla 100 seedów, znana droga), Expedition (ocena, blokady, komendy, pełny przebieg, wypadek i nocleg, prognoza).
- Konwencja nazw: `Metoda_Warunek_Wynik`; przypadki liczbowe przez `[TestCase]`.
- Typowa pułapka: komunikat `Expected / But was` z liczbą mniejszą od oczekiwanej to zwykle ucięcie przez pojemność magazynu.

---

## 8. Plan dalszych prac (stan 2026-12-14)

Stan po sprawdzeniu w Play Mode: scena `Prototype` startuje bez błędów (seed w konsoli, `NullReferenceException` usunięty), w fazie Dzień jest 5 wierszy po 3 komórki. Testy `CommandHistoryTests` i `BalanceOverTenDaysTests` napisane i zielone (96/96).

### Część 2: zrobiona (2026-12-14)

Układ ekranu (Canvas 1920x1080, górny pasek, magazyn i raport po lewej, przydział na środku, dziennik po prawej), polskie teksty przez `UiText`, efekt cechy pod jej nazwą, pełny raport wieczorny, bez `Debug.Log` w widokach, testy generatora i `SeededRandom.State`. Lista ręczna sprawdzona w Play Mode: poza fazą Dzień przyciski nieaktywne, limit 3 PA na osobę i 6 na stanowisko, "Cofnij" cofa po kolei i jest nieaktywne po zmianie fazy.

### Część 3: statusy i wydarzenia w osadzie

1. ~~Treść w ScriptableObjectach~~ (zrobione 2026-12-14): `TraitAsset`, `PositionAsset`, `GameContentAsset.ToContent()`; assety w `Data/Content/`; `GameController.contentAsset`. Konstruktor `GameContent` odrzuca puste i powtórzone id oraz stanowisko z id `rest`. `GameContent.CreatePrototype()` zostaje dla testów i symulacji, a `GameContentAssetTests` pilnuje, że asset i prototyp są identyczne (zmiana w jednym = zmiana w drugim).
2. ~~Model statusów~~ (zrobione 2026-12-14): `StatusDefinition` (kara PA, czas trwania albo null, czy daje ochronę, blokowane stanowiska), `ResidentStatus` (DaysLeft), `Resident.Statuses` i `ProtectedUntilDay`. `StatusRules`: najwyżej 2 negatywne, ten sam negatywny się nie nakłada, kara PA najwyżej −2, minimum 1 PA, okres ochronny tylko dla statusów z czynności. `StatusSystem`: Grant, Remove, EndOfDay. `AssignmentRules` liczy PA ze statusów i nie pozwala przydzielić na zablokowane stanowisko.
3. ~~Upływ statusów~~ (zrobione razem z modelem): `StatusSystem.EndOfDay` na końcu wieczoru, przed nadaniem nowych statusów. Status na N dni nadany rano działa od razu przez N dni, a nadany wieczorem przez N kolejnych dni (GDD 2.2, testy w `StatusSystemTests`). Koniec Głodu/Pragnienia nie daje ochrony.
4. ~~Racje przy niedoborze~~ (zrobione 2026-12-14, poprawione tego samego dnia): przycisk "Je" w wierszu mieszkańca. Bez niedoboru jest zapalony i nieaktywny (jedzą wszyscy). Przy niedoborze (`RationRules.IsShortage`: zapas po dzisiejszej produkcji < potrzeba jedzenia lub wody) gracz zaznacza tylko tylu, ilu da się w pełni wyżywić i napoić (`CanReserve`, liczy dawkę każdej osoby, np. Skromny 3). Wybór obowiązuje jeden dzień (czyści go Poranek), `ToggleRationCommand` jest cofalny. Wieczorem najpierw jedzą zaznaczeni, potem reszta wg listy; dawka cała albo żadna. Niedożywieni dostają Głód/Pragnienie, najedzeni je tracą (bez okresu ochronnego). Panel pokazuje podsumowanie ("jedzenia starczy dla X z N"). Statusy w treści: `StatusAsset`, `Data/Content/Statuses/`, stałe id w `StatusIds`. Na później: "po 2 dniach głodu Ranny" (GDD 5.8).
4a. ~~Produkcja na ekranie przydziału~~ (2026-12-14): `ProductionRules.Breakdown` (baza, premia cechy, premia statusu; jedno źródło dla wieczoru, prognozy i widoku). Komórka pokazuje "baza +premia" (premia jasnopomarańczowa, ten sam kolor co efekt cechy pod nazwą cechy), nagłówek kolumny łączną produkcję stanowiska.
4b. ~~Przejrzystość ekranu~~ (2026-12-14):
   - Magazyn ma nagłówki kolumn (Stan / Jutro / Dzien / Starczy na).
   - PA pokazują źródło kary ("-1 Zmeczenie", `StatusRules.ApPenaltySources`).
   - `AssignmentRules.BlockReason` (enum `AssignBlockReason`) zwraca, dlaczego nie można dodać punktu. Zablokowana komórka pokazuje nazwę statusu na czerwono.
   - Komórka pokazuje ryzyko ("ryz.15%"), a odpoczynek to, co da.
   - Pod imieniem po ">" jest przewidywanie pewnych statusów na wieczór: `ActivityRules.ForecastTonight` korzysta z tych samych reguł co `ActivityStatusSystem`, a test na 12 dni sprawdza ich zgodność.
   - Podpowiedzi po najechaniu: `TooltipView` w Canvasie i `TooltipTrigger` na imieniu, PA, "Je", komórkach i nagłówkach kolumn. Treść składa `UiTooltips`.
   - Raport wieczorny ma sekcję zmian statusów (`GameState.RecentStatusChanges`, `StatusChange`).
   - Dziennik jest pogrupowany po dniach, najnowszy dzień na górze.
   - Przycisk fazy mówi, co zrobi (Rozpocznij dzien / Zakoncz dzien / Nastepny ranek; `NextPhaseButtonView`).
   - Wyróżnienie w całym UI: status zawsze pogrubiony i kolorowy (`UiText.Status`), zasób z ikonką (`UiText.Resource`, tag `<sprite>`). Ikonki to placeholdery: brązowy i niebieski kwadrat w `UI/Resources/Sprite Assets/ResourceIcons.asset`; do podmiany na grafiki pod nazwami food i water. Dziennik (tekst z Core) wyróżnia `LogHighlighter`. Kolory mają jedno znaczenie każdy (`UiColors`): czerwony = zagrożenie (ryzyko, niedobór), zielony = dobry status, pomarańczowy = premia, szary = tekst pomocniczy. Złe statusy są tylko pogrubione. Ryzyko jest w nagłówku kolumny i w podpowiedzi, nie w komórkach. Przewidywanie wieczoru: "> +Wypoczety -Zmeczenie" (+ dojdzie, - zniknie).
   - Odpoczynek: najwyżej `RestPointsPerResident` (1) punkt na osobę dziennie (GDD 4.3: wszystkie efekty daje 1 punkt). `AssignBlockReason.RestLimitReached`.
5. ~~Statusy z czynności~~ (zrobione 2026-12-14): `ActivityRules` (czyste) + `ActivityStatusSystem` (Roll przed upływem czasu, Apply po nim), `ActivityOutcome`. Oparzenie: ryzyko stanowiska z treści (`PositionDefinition.RiskStatusId`, szansa `RiskChancePerPoint` za punkt), 1-2 dni losowo, blokuje uprawę. Zmęczenie: 3 dni z rzędu wszystkie PA na pracę (`Resident.ConsecutiveWorkDays`), -1 PA, znika po 1 dniu z odpoczynkiem. Wyczerpanie: Zmęczenie 2 dni bez odpoczynku (`StatusSystem.Escalate`, bez okresu ochronnego), blokuje pracę, znika po 2 dniach z odpoczynkiem. Wypoczęty: odpoczynek + pełna dawka, -50% szansy na statusy z czynności przez 1 dzień. Wprawa: >= `SkillMinPoints` na to samo stanowisko dziś i wczoraj (`GameState.PreviousAssignments`), +25% produkcji tam przez 1 dzień. `StatusDefinition` dostał zakres czasu, zdejmowanie odpoczynkiem, blokadę pracy, premię produkcji i zmianę szansy; `GameContent` sprawdza odwołania stanowisko-status. Testy: `ActivityStatusTests` z `FakeRandom`; testy wielodniowej ekonomii używają `TestHelpers.EconomyContent()` (bez statusów). Na później: "Zmęczenie: wyższa szansa na urazy" (gdy dojdzie Uraz nogi), blokada wyprawy przy Wyczerpaniu (Część 4), skracanie statusów odpoczynkiem (Przeziębienie, przy wydarzeniach).
6. ~~Wydarzenia w osadzie~~ (zrobione 2026-12-15):
   - Treść: `SettlementEventDefinition` (czas `EventTiming`, warunek `EventCondition`, waga, czas trwania, skutki jako dane) i `ActionDefinition` (czynność pomocnicza z limitem na osadę i kosztem w surowcu). Assety: `SettlementEventAsset`, `ActionAsset`, `Data/Content/Events`, `Data/Content/Actions`.
   - Warunki jako strategia: `IEventCondition` i `EventConditions.For` (Szczury: magazyn żywności >= `RatsFoodFillPercent`; Zatrucie: wieczorem zepsuło się >= `PoisoningSpoiledFoodThreshold` albo zabrakło wody).
   - Stan: `GameState.SettlementEvents` (`SettlementEvent`: StartDay i czas trwania wylosowany od razu, więc prognoza jest dokładna).
   - `SettlementEventRules` (czyste): trwające w dniu, zapowiedzi, modyfikatory produkcji i zużycia na dzień, kandydaci (warunek, nie dwa negatywne dzień po dniu, bez powtórki), losowanie z wagami, neutralizacja czynnością, wskaźniki ryzyka.
   - `SettlementEventSystem`: rano zapowiedziane na dziś zaczyna się na pewno, inaczej rzut `DailyEventChance`; pogoda (Announced) staje się zapowiedzią na jutro, reszta zaczyna się od razu. Wieczorem skutki nocne (Mroźna noc: 50% na Przeziębienie u każdego, chyba że było Ognisko).
   - Zestaw: Mroźna noc, Susza (2-3 dni, -50% produkcji i +50% zużycia wody), Szczury (-20% żywności), Zatrucie (Choroba u 2 osób), Dobre zbiory (+25% żywności). Nowe statusy: Przeziębienie (-1 PA, 2 dni, odpoczynek skraca o 1: `StatusDefinition.RestShortensDays`), Choroba (-1 PA, 3 dni).
   - Ognisko: cel przydziału tylko w dniu Mroźnej nocy (`AssignmentRules.TargetsToday`), 1 punkt na osadę, 4 drewna płacone wieczorem; blokady `ActionUnavailable`, `NotEnoughResources`.
   - Produkcja (`ProductionBreakdown.EventBonus`) i dawki (`ConsumptionRules.Need(state, resident, resource, dayOffset)`) liczą wydarzenia danego dnia; prognoza magazynu liczy kolejne dni z ich wydarzeniami (zapowiedziana Susza skraca "starczy na").
   - Na później: większe zużycie drewna na opał przy Mroźnej nocy (gdy dojdzie opał), Pożar, Burza, Epidemia, Konflikt, Wędrowiec, Awaria narzędzi, Wieczór przy ognisku, Niepokojące odgłosy (wymagają budynków, namiotów, morale lub labiryntu).
7. ~~UI wydarzeń~~ (zrobione 2026-12-15): pasek w TopBar (`EventBarView`: dziś, jutro, ryzyko; skutki w podpowiedzi), kolumna Ogniska pojawia się i znika z listą celów dnia (kolumny 112 px, przebudowa przy zmianie celów), nagłówek stanowiska ma ryzyko w trzeciej linii.

**Część 3 skończona (2026-12-15).**

### Część 4: ekspedycja

**Zrobione 2026-12-15.**

1. ~~Labirynt~~: `Labyrinth` (siatka `Sector`, przejścia dwustronne `Connect`), `GridPosition` (etykieta "B3"), `SectorState` (Unknown/Mapped/Explored), `ThreatLevel` 1-3.
   - `LabyrinthGenerator`: drzewo przejść losowym DFS z bazy (wszystko osiągalne) + dodatkowe przejścia (`MazeExtraPassageChance`), zagrożenie i łup rosną z odległością, części i leki od `RareLootMinDistance`. Własny strumień losowości z seeda gry (`GameState`), więc mapa nie zmienia losowań rozgrywki.
   - `LabyrinthRules`: znana droga (BFS tylko przez znane sektory; cel może być nieznany = granica mapy), widoczność przejść. Mapowanie odkrywa przejścia, więc może skrócić drogę.
2. ~~Planowanie~~ (`ExpeditionPlan` → `ExpeditionRules.Estimate` → `ExpeditionEstimate` z `ExpeditionBlockReason`):
   - wieczorem, wymarsz następnego ranka (GDD 2.2); jedna wyprawa naraz (`MaxActiveExpeditions`);
   - czas: dojście = przejścia znanej drogi x `TravelTimePerSector` (1), tam i z powrotem, plus mapowanie 1 albo przeszukanie 2; ponad 10 = nocleg (2 dni), ponad 20 = za daleko. Decyzja: koszt dojścia liczony w przejściach, nie stałe 1-3 z GDD (w 5x5 róg to 4 przejścia), żeby układ labiryntu miał znaczenie;
   - zapasy 4+4 na osobę i dzień schodzą z magazynu od razu (`PlanExpeditionCommand`, cofalne; `CancelExpeditionCommand` przed wymarszem); opcja "zapas na dodatkowy dzień" jako asekuracja;
   - ryzyko: zgubienie drogi wg zagrożenia celu (10/20/35%), Tropiciel w ekipie o połowę mniej (`TraitDefinition.ExpeditionAccidentPercent`); dla nieznanego sektora "nieznane".
3. ~~Przebieg~~ (`ExpeditionSystem`, `Expedition`, `ExpeditionResult`):
   - ekipa poza osadą od wymarszu do wieczoru powrotu: 0 PA (`AssignBlockReason.OnExpedition`), nie je z magazynu (`ExpeditionRules.AtHome` w zużyciu, racjach, prognozie i produkcji prognozy), nie dostaje statusów z wydarzeń osady;
   - każdy wieczór poza osadą: ekipa je zapasy wyprawy (brak = Głód/Pragnienie), noc w labiryncie = Zmęczenie;
   - wieczór dnia powrotu: raz losowany wypadek (+3 czasu); ponad budżet zaplanowanych dni = nieplanowany nocleg i powrót dzień później;
   - powrót: mapowanie odkrywa sektor, zbieranie przynosi 6-10 na osobę (do wyczerpania sektora, nadwyżka ponad magazyn przepada), niezjedzone zapasy wracają, +3 XP (GDD 5.2); raport w raporcie wieczornym i dzienniku.
   - Prognoza magazynu wieczorem zaczyna się od jutra (wcześniej liczyła dzień już rozliczony).
4. ~~UI~~: zakładki środkowego panelu (`CenterTabsView`: Przydział w dzień, Labirynt wieczorem), `ExpeditionPanelView` (mapa 5x5 z przejściami, `SectorCellView`: kolor wg wiedzy, "?" na granicy, "!" zagrożenie, łup; plan: misja, ekipa, zapas, ocena z marginesem czasu i ryzykiem, powód blokady; stan zaplanowanej i trwającej wyprawy, odwołanie), w przydziale "na wyprawie B3, wraca dnia N" i szare "Je".
5. Na później (Część 5 i dalej): zdarzenia z wyborem w trakcie wyprawy, rany i śmierć, wyposażenie (latarka, plecak, narzędzia), Silny/Szczęściarz/Nocny marek, zablokowane przejścia, lokacje i nagrody fabularne, kilka wypraw naraz.

**Część 4 skończona (2026-12-15).**

### Część 5: zdarzenia w wyprawie, rany, śmierć

**Zrobione 2026-12-15.**

0. ~~Czytelność ekranów~~ (przed Częścią 5, na prośbę użytkownika): `UiStyle` (skala tekstu: Title 26, Key 24, Body 18, Secondary 15 wyciszony, Caption 14 WIELKIMI wyciszony; `Row` z kolumną wartości). Labirynt: nagłówek celu dużo + szczegóły drobno, podpisy MISJA / EKIPA n/4 / OCENA WYPRAWY, ocena jako wiersze CZAS / POWROT / RYZYKO / LUP / ZAPASY z rozbiciem czasu drobnym drukiem, nieznane sektory prawie przezroczyste. Przydział: wolne PA dużą liczbą ("3/3 PA"), zera i niedostępne +/- wyciszone, "Je" ledwo widoczne bez niedoboru, ciemne przyciski +/-, węższe kolumny (5 kolumn mieści się w panelu), "Cofnij" jako przycisk drugorzędny.
1. ~~Zdarzenia z wyborem~~ (`ExpeditionEventDefinition` / `ExpeditionOptionDefinition` / `ExpeditionEffect` jako dane, `ExpeditionEventInstance`, `ExpeditionEventRules`, `ExpeditionEventSystem`, `ResolveExpeditionEventCommand`):
   - rano w dniu wymarszu 1-3 losowe pasujące do misji (Rozwidlenie tylko mapowanie, Skrzynia tylko zbieranie, Pułapka zawsze, waga rośnie z zagrożeniem), bez powtórzeń;
   - decyzja w ciągu dnia (Poranek/Dzień): `PhaseRules` blokuje koniec dnia, dopóki ekipa czeka (`AdvancePhaseCommand` rzuca, przycisk "Decyzja w labiryncie"); decyzji nie da się cofnąć (rzut);
   - skutki: czas misji (+/-), rana losowego członka, pogorszenie rany, +% łupu ponad zasób sektora, zawrócenie (misja przerwana, bez mapy i łupu), nocleg;
   - systemowe: rana ze zdarzenia losowego wywołuje "Ranny członek ekipy" (iść dalej z ryzykiem pogorszenia / opatrzyć za czas / zawrócić); wypadek (zgubienie drogi) losowany rano dnia powrotu, po decyzjach "Zapada noc", gdy czas przekracza budżet (nocować / wracać po ciemku z ryzykiem rany). Bez definicji w treści nocleg jest automatyczny (testy Części 4).
   - Decyzja: zamiast "użyć leków" przy rannym jest "opatrzyć" za czas: leki są w osadzie, ekipa ich nie nosi (wyposażenie później).
2. ~~Szansa~~: niska/średnia/wysoka wg `ChanceLevelLowMax`/`ChanceLevelHighMin`; cecha w ekipie podnosi szansę (Tropiciel: skrót i powrót po ciemku, Majsterkowicz: rozbrojenie, Twardziel: przebiegnięcie, wyważenie, dalszy marsz z raną). Podpowiedź opcji pokazuje skutek udany i nieudany.
3. ~~Rany, opieka, śmierć, morale~~:
   - Ranny (-1 PA, 3 dni, opieka skraca o 1), Ciężko ranny (-2 PA, goi się tylko w dni z opieką, `UntreatedDeathDays` dni bez opieki z rzędu = śmierć); oba blokują wyprawę (`StatusDefinition.BlocksExpedition`, `CareShortensDays`, `RequiresCare`; `ResidentStatus.CaredToday`, `UntreatedDays`);
   - Opieka jako czynność (`ActionKind.Care`): kolumna w przydziale, gdy ktoś w osadzie jest ranny, limit = ranni x `CareCostPoints`; `CareRules` (kolejka: najpierw zagrożeni śmiercią), `CareSystem` wieczorem przed końcem dnia statusów; ciężko ranny pod opieką zużywa 1 lek, jeśli jest (dzień szybciej);
   - `MortalitySystem`: mieszkaniec znika z osady, trafia do `GameState.Fallen`, morale -1 (`GameState.Morale`, start 3/5, na górnym pasku); wpis w dzienniku i raporcie. Wyprawa bez żywych członków nie wraca (zapasy i łup przepadają).
4. Dane: `ExpeditionEventAsset` (opcje i skutki zagnieżdżone), statusy Ranny/CiezkoRanny, czynność Opieka; `GameContentAssetTests` pilnuje zgodności z prototypem.
5. Na później: efekty morale (Część 6+), Strach i Blizna, inne zdarzenia z GDD 7.4 (Zawalony korytarz, Stworzenie, Ocalały...), leki i wyposażenie zabierane na wyprawę, procent szansy dla Zwiadowcy/Tropiciela (GDD 7.3).

**Część 5 skończona (2026-12-15).**

### Część 6: zamknięcie pętli

**Zrobione 2026-12-15.**

1. ~~Licznik zamykania~~: `GameState.ClosingDaysLeft` (start `ClosingCounterDays` = 25), `GameEndSystem` na końcu wieczoru odejmuje dzień; 0 = porażka `LabyrinthClosed`. Na górnym pasku `ClosingLabelView` ("ZAMKNIECIE ZA n dni", ostatnie 5 dni na czerwono, "ELEMENT x/1").
2. ~~Wygrana i porażka~~:
   - `Sector.Location` (`SectorLocation`: MechanismChamber / Exit) i `HasEscapeElement`; generator stawia Komorę w najdalszym sektorze, Wyjście w najdalszym sektorze na brzegu (bez łupu), losowaniem labiryntu.
   - Komora widoczna po zmapowaniu; zbieranie w niej (nieprzerwane) daje element (`EscapeElementsFound`). Po `EscapeElementsRequired` elementach Wyjście się otwiera i jest widoczne na mapie nawet niezmapowane (`EscapeRules`).
   - Misja `MissionType.Escape` (czas akcji 0) tylko do otwartego Wyjścia (`NotAnExit`, `ExitClosed`); dotarcie = `GameOutcome.Escaped`, także ostatniego dnia (ucieczka liczy się przed licznikiem).
   - Wszyscy martwi = `AllDead`. Po końcu gry `PhaseRules` i `ExpeditionRules` blokują dalszą grę (`GameOver`); `GameOverView` (zasłona z wynikiem, przeżyli/polegli/sektory/wyprawy, "Nowa gra" przeładowuje scenę).
3. ~~Zapis~~:
   - `Core/Save`: `SaveData` i klasy DTO (pola publiczne, listy, `NoValue` zamiast null, treść po id, config w całości, stan `SeededRandom` jako tekst), `SaveMapper` (w obie strony, `SaveFormatException` dla złej wersji / nieznanych id), interfejs `ISaveStore`.
   - UI: `JsonFileSaveStore` (JsonUtility, `persistentDataPath/save.json`, zapis przez plik tymczasowy). `GameController`: wczytanie przy starcie (błąd = ostrzeżenie i nowa gra), autozapis po przejściu do poranka i wieczoru (GDD 10.4) oraz po decyzji w labiryncie; po końcu gry zapis jest usuwany. Pole `useSave` w inspektorze wyłącza zapis.
   - Historia cofania nie jest zapisywana (autozapis na granicy faz, gdzie jest pusta).
4. Testy: `EscapeTests` (generator dla 100 seedów, element, otwarcie Wyjścia, blokady ucieczki, wygrana ostatniego dnia, licznik, wszyscy martwi), `SaveTests` (zapis -> JSON -> stan daje ten sam zapis; wczytana gra po 15 fazach identyczna z oryginałem; zła wersja i nieznane id).
5. Na później: efekty morale, kilka etapów (GDD 8.1: 3-4 elementy, zmiana układu labiryntu po etapie), menu główne z "Kontynuuj".

**Część 6 skończona (2026-12-15).**

### Część 7: bot i symulacje

**Zrobione 2026-12-16.**

1. ~~Assembly `MazEscaper.Simulation`~~ (tylko Core, `noEngineReferences`): `IBot` (komendy zwracane leniwie, runner wykonuje każdą przed pobraniem następnej), `GameRunner` (komendy bota, potem `AdvancePhaseCommand` jak przycisk w grze; `BotStuckException`, gdy fazy nie da się zakończyć), `GameRecord`, `SimulationSummary`, `SimulationReport` (tekst i CSV).
2. ~~`SimpleBot`~~: opieka, ognisko, odpoczynek przed zmęczeniem, reszta punktów na surowiec, który według prognozy skończy się najszybciej; wieczorem wyprawa minimalną ekipą (Tropiciel, Twardziel najpierw), jeśli zostaje zapas na 3 dni: otwarte Wyjście, Komora z elementem, najdalszy sektor do zmapowania w jeden dzień, zbieranie brakującego surowca; decyzje w labiryncie wg wartości oczekiwanej (`OptionValue`). Racji nie wybiera.
3. ~~Symulator bez edytora~~ `Tools/SimulationCli` (.NET 9, linkuje pliki Core i Simulation):
   ```
   dotnet run -c Release --project Tools/SimulationCli -- --games 2000
   ```
   Opcje: `--bot blind|oracle|all`, `--seed`, `--max-days`, `--csv plik`, `--report plik`, `--dump-config plik.json` (domyślny config do edycji), `--config plik.json` (balans bez ruszania gry). 2000 gier ok. 3,5 s. Wyniki w `Tools/SimulationCli/results/` (poza gitem).
   Test `GameConfigAsset_MatchesCodeDefaults` pilnuje, że asset configu gry = domyślne wartości z kodu (na nich gra symulator).
4. Testy `SimulationTests`: bot kończy każdą grę bez utknięcia, mapuje i wysyła wyprawy, czasem ucieka; ten sam seed = ta sama gra; runner nie zmienia configu; liczenie statystyk; zgodność configu.
5. Dwa boty do porównania (strategia eksploracji `IExplorationPolicy`, reszta decyzji wspólna): `BlindExploration` (wiedza gracza: w głąb, wyprawy jednodniowe najpierw; do otwartego Wyjścia w linii prostej) i `OracleExploration` (zna cały labirynt, mapuje sektor najbliżej celu po prawdziwych przejściach: górna granica, nie dla gracza).
6. Poprawka generatora (znaleziona symulacją): Komora i Wyjście tylko w zasięgu wyprawy z noclegiem (`ExpeditionRules.MaxReachDistance`, dziś 9 przejść). Wcześniej w 22% gier Komora, a w 11% Wyjście leżały poza zasięgiem każdej wyprawy (gra nie do wygrania).
7. Wyniki (2000 gier, config z prototypu, 25 dni): bot ślepy wygrywa 1,8% (element w 4,4% gier), bot ze ściągą 22% (element w 49%, średnio dzień 11). Nikt nie ginie; braki jedzenia/wody późno (dzień ~22). Wygrane bota ze ściągą wg odległości Komory od bazy: 4 przejścia 93%, 5: 61%, 6: 41%, 7: 10%, 8-9: 0%; a 46% gier ma Komorę 8-9 przejść od bazy (najdalszy sektor drzewa korytarzy). Bot ślepy zdobywa element prawie tylko przy odległości 4 (68%): mapuje najpierw wszystkie cele jednodniowe.
   Wniosek do decyzji (balans): nawet idealny gracz zwykle nie zdąży. Dźwignie: liczba dni (`ClosingCounterDays`, przy 40 dniach bot ślepy 13,7%), położenie Komory (nie najdalszy sektor, tylko np. 5-7 przejść), więcej przejść w labiryncie (`MazeExtraPassageChance`), mapowanie odkrywające więcej niż jeden sektor, kilka wypraw naraz.
8. Decyzja (2026-12-16): Komora bliżej. `ChamberDistanceMin`/`ChamberDistanceMax` = 5-7 przejść od bazy (losowo w zakresie, w zasięgu wyprawy). Symulacja zakresów (2000 gier, bot ślepy / ze ściągą, wygrane; element):
   | Zakres | Ślepy | Ze ściągą |
   |---|---|---|
   | 4-5 | 15,0%; 55,5% | 42,2%; 99,6% |
   | 4-6 | 13,8%; 48,9% | 40,5%; 97,7% |
   | 5-6 | 2,6%; 19,2% | 32,3%; 95,6% |
   | **5-7** | **2,4%; 17,0%** | **31,1%; 89,6%** (element średnio dzień 10,5) |
   | 6-7 | 2,3%; 14,3% | 28,2%; 84,1% |
   | 9 (najdalszy, jak wcześniej) | 1,8%; 4,4% | 22,0%; 49,1% |
   Wnioski: dobry gracz dochodzi do Komory; teraz ogranicza droga do Wyjścia (najdalszy sektor na brzegu, do 9 przejść, mapowana dopiero po zdobyciu elementu). Bot ślepy spada przy 5+ przez swoją heurystykę (najpierw wszystkie wyprawy jednodniowe, a te sięgają 4 przejść). Następne dźwignie: odległość Wyjścia, lepszy bot ślepy (w głąb zamiast wszerz).

**Część 7 skończona (2026-12-16).**

### Balans prototypu (2026-12-16)

Uwaga: wnioski z punktów 7-8 powyżej są nieaktualne. Bot miał błąd: Wyczerpanego mieszkańca nigdy nie kładł na odpoczynek, więc ten do końca gry nie pracował ani nie chodził na wyprawy (poprawione, test `SimpleBot_RestsExhaustedResident`).

Cele (ustalone przy balansie, gra ma wymagać rozsądnych decyzji):
- rozsądny gracz (bot ślepy) wygrywa w około 1/3 gier;
- ryzykant ma więcej wygranych, ale często głoduje;
- idealna wiedza (bot ze ściągą) wygrywa w około 90%, nie we wszystkich grach;
- losowe decyzje: 0% wygranych, częste braki i czasem śmierć.

Zmiany:
1. Zasady z GDD 5.8, których brakowało (bez nich braki nic nie kosztowały):
   - Głód przez 2 dni daje status Ranny (obok Głodu).
   - Ranny przez 2 dni bez opieki w osadzie (ROBOCZE) przechodzi w Ciężko rannego, a ten po 3 dniach bez opieki umiera.
   - Mechanizm jest ogólny: pola `StatusDefinition.LeadsToStatusId` / `LeadsAfterDays` i `StatusAsset.leadsTo` / `leadsAfterDays`; podpowiedź statusu ostrzega, co grozi.
   - Usunięty nieużywany `HungerToInjuredDays`.
2. Morale (GDD 4.5, 5.9, `MoraleSystem`):
   - Wieczór z brakiem w osadzie daje -1.
   - Co 3 spokojne wieczory (bez braków i śmierci) +1. To ROBOCZE: zastępuje Dobry nastrój i Ognisko.
   - Przy morale 0 nikt nie idzie na wyprawę (`ExpeditionBlockReason.LowMorale`).
3. `FoodWaterPerActionPoint` 8 -> 5 (ROBOCZE, GDD 4.6: 8). Przy 8 przetrwanie zajmowało 5 z 15 PA i nikt nigdy nie głodował. Przy 5 zajmuje ok. 8 z 15 PA, więc każda osoba na wyprawie jest odczuwalna.
4. Wyjście 5-7 przejść od bazy (`ExitDistanceMin/Max`): losowo na brzegu w zakresie, a bez takiego brzegu najdalszy brzeg bliżej.
5. Boty:
   - `BlindExploration` idzie w głąb (najdalszy sektor, także z noclegiem), bo wszerz było słabsze: 19% zamiast 47% wygranych przy starym configu.
   - `SimpleBot(reserveDays)` to ostrożność gracza, domyślnie zapas na 2 dni.
   - Nowy `RandomBot`: losowe przydziały, wyprawy i opcje.
   - CLI: `--bot blind|oracle|random|all`.

Wyniki: 2000 gier, 25 dni.

| Bot | Wygrane | Gry z brakiem | Gry z poległym |
|---|---|---|---|
| ślepy (zapas 2 dni) | 33,1% | 3,2% | 0% |
| ze ściągą | 91,5% | 0,9% | 0% |
| losowy | 0% | 31,9% | 0,9% |

Ostrożność a wygrane (bot ślepy, 1000 gier, wygrane / gry z brakiem):

| Dni zapasu | 25 dni | 30 dni |
|---|---|---|
| 0 | 43% / 30% | 51% / 40% |
| 1 | 38% / 12% | 47% / 16% |
| 2 | 33% / 3% | 41% / 5% |
| 3 | 26% / 0% | 35% / 1% |

Przy `FoodWaterPerActionPoint` 6 ostrożność prawie nic nie kosztuje (44-46%, 0-1% braków), więc gra nie wymaga decyzji.

Wnioski i dalsze dźwignie:
- Ryzyko się opłaca: śmiała wyprawa skraca drogę do ucieczki kosztem głodu.
- Głód jeszcze nie zabija bota, który pilnuje opieki. Śmierć przychodzi przez zaniedbanie: losowy bot traci ludzi w 0,9% gier.
- Kiedy dojdą choroby z Pragnienia (GDD 5.8) i konflikty przy niskim morale, ryzyko stanie się droższe. Wtedy trzeba ponowić symulacje.

### Zagrożenia z GDD i drugi balans (2026-12-16)

Zagrożenia (dane w `StatusDefinition` / `StatusAsset`, `SettlementEventDefinition` / `SettlementEventAsset`):
1. Pragnienie: każdego wieczoru 25% (ROBOCZE) na Chorobę. Pola `CausesStatusId` i `CausesChancePercent`, losowanie w `StatusSystem.RollCausedStatuses`. Choroba: 3 dni, -1 PA, opieka skraca o dzień.
2. Strach (`fear`, GDD 5.8):
   - Nadawany po śmierci towarzysza (każdemu żyjącemu, 40%) i po noclegu ekipy w sektorze o wysokim zagrożeniu (każdemu członkowi, 40%). Obie szanse ROBOCZE.
   - Szansę zmienia morale (`FearRules`): przy morale 0-1 x2, przy 4-5 o połowę mniejsza.
   - Działanie: nie może iść na wyprawę, -1 morale przy nadaniu (`MoraleLossOnGrant`), trwa 2 dni, odpoczynek skraca. Nadaje `FearSystem`.
3. Konflikt w osadzie (`quarrel`, GDD 4.9):
   - Wydarzenie warunkowe `EventCondition.LowMoraleOrShortage`: morale <= 1 albo braki poprzedniego wieczoru.
   - Status `conflict` dostają dwie osoby, każda wskazuje drugą (`StartStatusPaired`, `TargetId`). Przez 2 dni nie mogą pracować na jednym stanowisku (`AssignBlockReason.ConflictWithPartner`); wspólny odpoczynek wolno.
   - Rozmowa (1 PA) z GDD jeszcze nie istnieje.
4. Zmęczenie: każdy zmęczony członek ekipy obniża szansę opcji z rzutem o 10 pp (`ExpeditionChancePenaltyPercent`, ROBOCZE).
5. Morale:
   - Spokojne dni odbudowują je tylko do wartości startowej (3). Wcześniej rosło samo do 5, więc Strach i Konflikt prawie nie działały.
   - Podpowiedź na górnym pasku (`UiTooltips.Morale`) pokazuje skutki obecnej wartości, co obniża morale i jak wraca.
6. Usunięte nieużywane pakiety: Visual Scripting (razem z `Assets/Unity.VisualScripting.Generated`) i collab-proxy.

Wyniki: 2000 gier, 25 dni, `FoodWaterPerActionPoint` 5.

| Bot | Wygrane | Gry z brakiem | Gry z poległym |
|---|---|---|---|
| ślepy (zapas 2 dni) | 30,2% | 2,4% | 0% |
| ze ściągą | 89,0% | 0,7% | 0% |
| losowy | 0% | 32,1% | 0,9% |

Ostrożność bota ślepego (1000 gier, wygrane / gry z brakiem):

| Zapas | Wynik |
|---|---|
| 0 dni | 36% / 18% |
| 1 dzień | 33% / 8% |
| 2 dni | 29% / 3% |
| 3 dni | 24% / 1% |

Przewaga ryzykanta zmalała (wcześniej 40% / 29% przy zapasie 0), ale ryzyko nadal się trochę opłaca.

Bot nie unika noclegów w groźnych sektorach. Ryzykant dostaje średnio ok. 4 Strachy na grę, a mimo to wygrywa częściej.

Przy 28 dniach: rozsądny 35-39%, ze ściągą 94%.

### Poprawki po pierwszych partiach gracza (2026-12-17)
Z formularza: za trudno, za mało informacji przy decyzjach, monotonne wyprawy, nieczytelne statusy.
- Sprawdzone, bez błędu: rzut szansy (`SeededRandom.Chance`) i jedzenie ekipy (ekipa je tylko z zapasów wyprawy, resztki wracają). "Wysoka szansa często zawodzi" to głównie opcje 50% (poziom średni) i kara Zmęczenia.
- Balans: `FoodWaterPerActionPoint` 6 (było 5), `ClosingCounterDays` 28 (było 25).
- Znaleziska w labiryncie (GDD 6.3, 7.4): `ExpeditionEffect.FindResource/FindAmount`, `Expedition.Finds` (w zapisie), do magazynu przy powrocie, także po przerwanej misji. Zdarzenia: Sterta drewna (+8 drewna), Źródło wody (+15), Porzucony zapas (+12 żywności), Apteczka (+2 leki).
- Ślad (GDD 7.4 Notatka lub ślad, tylko mapowanie): `TrailRules` (cel etapu: Komora, po elemencie Wyjście; droga BFS po prawdziwych przejściach; kierunek słowami). Mapuje następny nieznany sektor drogi i mówi, gdzie leży cel.
- Nowe zagrożenia z katalogu: Zawalony korytarz (waga rośnie z zagrożeniem), Dzikie stworzenie (tylko średnie i wysokie zagrożenie; ucieczka może dać Strach: `FrightensMember`), Zgubiona droga (mapowanie).
- Decyzja w wyprawie: "Zdarzenie 2 z 3, czas misji 6/10 (do nocy 4)", przy opcji koszt czasu i czerwone "nocleg w labiryncie", gdy wybór przekroczy czas; szansa jako "szansa powodzenia: srednia (35-65%)" (GDD 7.3: poziom, bez dokładnego procentu).
- Statusy: jeden kolor na element (`UI/UiIconPalette`, unikalność w teście), ikonka przed nazwą wszędzie (`UiText.Status`), w wierszach przydziału i wyprawy same ikonki z dniami (`StatusCompact`), w podpowiedzi "jak zdjac" (`UiTooltips.StatusRemedy`). Atlas `StatusIcons` (TMP Sprite Asset) generowany z palety.
- Symulacja (2000 gier, 28 dni, FW 6): rozsądny bot 45.7% wygranych, 0% gier z brakiem; wyrocznia 97.1%; losowy 0%. Trudność przesunęła się z przetrwania na szukanie drogi.
- Propozycja układu ekranu do akceptacji gracza (artefakt "MazEscaper – propozycja układu ekranu"): okna dziennika, raportu i decyzji, schowana mapa w trakcie wyprawy, słownik statusów.

### Mniej statusów i ich objaśnianie (2026-12-17)
Decyzja gracza: za dużo statusów; docelowo część będzie unikalna dla scenariuszy (źródła statusu w treści etapu).
- Rodziny i stopnie: `StatusDefinition.FamilyId/Level` (głowa rodziny = stopień 1, walidacja w `GameContent`). Zmęczenie i Silne zmęczenie (dawniej Wyczerpanie), Rana i Ciężka rana. Jedna ikonka na rodzinę, wyższy stopień z cyfrą. Przeziębienie wchłonięte przez Chorobę (Mroźna noc daje Chorobę; Choroba: 3 dni, odpoczynek i opieka skracają). 13 statusów -> 10 ikonek.
- `StatusDefinition.Description`: krótki opis dla gracza (asset: pole description).
- Okienko nad ikonką: status w tekście to link TMP `status:<id>`; `TmpLinkTooltip` pokazuje nad nim `UiTooltips.StatusCard` (1. wiersz: ikonka i pogrubiona nazwa, niżej opis, skutki, jak zdjąć) przez `TooltipView.ShowAbove`; podpowiedź rodzica (`TooltipTrigger`) jest na ten czas wyciszona. Treść daje `LinkTooltips` (rejestr prefiksów).
- W ciasnych miejscach (komórki przydziału, kary PA, wiersze) sama ikonka (`UiText.StatusIconOnly`, `StatusCompact`). Ciężka rana (zagrożenie życia) ma nazwę na czerwono.
- Wiedza gracza: `IStatusCodex` / `StatusCodex` (Core), `PlayerPrefsKnownIdsStore` (profil, nie zapis gry), `StatusDiscoveryRules.Unknown`. `StatusCodexView`: karta "Nowy status" przy pierwszym spotkaniu, "Rozumiem" zapisuje; słownik z przycisku "Statusy" na górnym pasku pokazuje tylko poznane, reszta jako licznik nieznanych.

### Nowy układ ekranu (2026-12-17)
Według zaakceptowanej planszy (artefakt "MazEscaper – propozycja układu ekranu"). Czytelność czeka na zgodę gracza.
- Górny pasek: dzień, faza, zasoby w jednej linii (`ResourceStripView`, `UiTooltips.ResourceStrip`; jedzenie i woda żółte/czerwone wg prognozy, szczegóły w podpowiedzi `ResourceDetails`), morale, zamknięcie, przyciski Dziennik / Raport / Statusy. Stała tabela magazynu (`ResourceBarView`, `ResourceRowView`, prefab `ResourceRow`) usunięta.
- Okna (`UI/Windows`): `WindowView` (nakładka z treścią, otwórz/zamknij/przełącz), `WindowToggleButton`. Dziennik i raport wieczorny są oknami; raport otwiera się sam raz na wieczór i zamyka rano (`EveningReportWindow`).
- Decyzja w labiryncie: okno `ExpeditionDecisionView` (nazwa, które zdarzenie z ilu i czas misji, opis, historia wyprawy, opcje z prefabu `DecisionOption`, "Zdecyduje za chwile"). Otwiera się samo przy nowej decyzji. `ExpeditionPanelView` nie ma już opcji.
- Prawa kolumna: karta Osada (wydarzenia, dawny pasek z góry) i karta wyprawy (`ExpeditionCardView`): segmenty zdarzeń (za nami / czeka / przed ekipą, `UiExpeditionText.EventCounts`), pasek czasu misji do zmroku (`MissionTime`), przycisk decyzji i mapy. Mapa w trakcie wyprawy jest schowana (`CenterTabsView`: wieczorem mapa tylko bez aktywnej wyprawy).
- Stopka: prognoza na jutro rano (`FooterView`, `UiTooltips.TomorrowForecast`) i przycisk następnej fazy.
- Kolor ostrzeżenia `UiColors.WarningHex` (żółty: zapasu na niewiele dni).
- Wygląd z planszy: paleta w `UiColors` (tło, panel, obwódki, wiersze, akcja główna niebieska; wybrany przełącznik też niebieski, zieleń zostaje dla dobrych statusów). `UiSkin` + sprite'y `Resources/Skin/Flat` i `Surface` (9-slice, zaokrąglone; Surface ma wnętrze 0.69 jasności brzegu, więc kolor = kolor obwódki). Nagłówek dnia w dwóch liniach (`DayLabelView`: dzień z ilu, faza, zamknięcie, element); `PhaseLabelView` i `ClosingLabelView` usunięte.
- Okno decyzji jak na planszy: nagłówek z paskami (`ExpeditionStepsView`, wspólny z kartą wyprawy), miejsce na ilustrację, tytuł i opis, pasek czasu misji z ekipą (`UiExpeditionText.DecisionHeader`, `MissionInfo`), opcje dwuwierszowe (`OptionLabel` = nazwa + `OptionDetails`).
- Karta wyprawy: tytuł z misją, paski zdarzeń i czasu, `CrewLine`, niebieski przycisk decyzji; pod nią notka "Mapa schowana" w trakcie wyprawy i karta Osada.
- Tabela przydziału: kolumny dzielą szerokość panelu, wiersze osób na wyprawie przygaszone.
- Wybór ekipy: kafelki `CrewTileView` (prefab `CrewTile`: miejsce na zdjęcie, na razie inicjał; imię; cecha, statusy albo powód blokady) w siatce.
- Testy: `ScreenTextTests` (394 testy).

### Prototyp 2.0 (od 2026-12-21)

Po partiach testowych prototypu 1.0 przyjęty plan zmian: `Docs/PROTOTYPE_2.md` (diagnoza, decyzje, etapy 0-6 z krokami). Najważniejsze decyzje: kości zamiast punktów akcji, stres osadnika zamiast morale osady, odpoczynek jako dzień wolny, labirynt z kontrolowaną losowością, części do warsztatu, wskazówki do ucieczki jako ograniczenia na mapie, wyjście całej osady. Etapy robimy po kolei, commit na etap.

**Etap 0 zrobiony (2026-12-21):**
- Panel planowania wyprawy mieści się w ramce:
  - siatka 5 x 88 px;
  - kolumna planu od wysokości tytułu;
  - komunikat i ocena wyprawy mają tyle wysokości, ile potrzebuje tekst;
  - kafelki ekipy 176 px;
  - powód blokady żółty (ostrzeżenie), nie czerwony.
- Odwołanie wyprawy przywraca jej plan w panelu (`Expedition.ExtraSupplyDay`, `Expedition.ToPlan()`, także w zapisie). Bez celu panel podpowiada, żeby wybrać cel na mapie.
- Ślad liczy drogę od bazy, nie od nieznanego celu misji (`TrailRules.SectorsToReveal`). Rozpoznany sektor zawsze łączy się ze znaną mapą.
- Gotowość fazy (`PhaseReadiness`, `PhaseTodo`):
  - Dzień: ktoś ma punkty, które da się jeszcze wydać.
  - Wieczór: można wysłać wyprawę, a żadna nie jest zaplanowana.
  - Przycisk fazy jest niebieski, gdy wszystko zrobione, inaczej szary, ale działa.
  - Stopka mówi, co zostało, a pasek faz pokazuje Poranek > Dzien > Wieczor.
- Okno „Na pewno?” (`ConfirmDialogView`, obiekt `ConfirmWindow`) przed końcem fazy z zaległościami. `GameController.AdvancePhase` przechodzi bez pytania.
- Wskazówki ze Śladu zostają w stanie gry (`GameState.TrailHints`, `TrailHint`, zapis):
  - karta „Wskazowki” w prawej kolumnie (`HintsCardView`), schowana bez wskazówek;
  - napis „slad” na sektorze i opis w podpowiedzi.
  - Pokazywane są tylko wskazówki o obecnym celu etapu (`TrailRules.CurrentHints`).
- Testy: 403. Symulacja bez zmian: rozsądny bot 45,7%, wyrocznia 97,1%.

**Etap 1 zrobiony (2026-12-21):**
- Generator z gwarancjami (`LabyrinthGenerator.LimitDistances`):
  - żaden sektor dalej niż `MaxSectorDistance` (6) przejść od bazy; najdalszy sektor dostaje skrót, aż wszystko się zmieści;
  - wcześniej najdalszy sektor bywał 8-20 przejść od bazy (61% map ponad 6).
- Komora i Wyjście 5-6 przejść od bazy (było 5-7). Wyjście zawsze po innej stronie bazy niż Komora (`OnDifferentSides`).
- Element bez drugiej wyprawy: zdarzenie systemowe „Komora mechanizmu” (`ExpeditionEventKind.MechanismChamber`):
  - pojawia się każdej ekipie, która dotrze do Komory z elementem, przy mapowaniu i zbieraniu;
  - „Wyjąć element” (+2 czasu) albo „Wrócić po niego później”;
  - wyjęty element ekipa niesie (`Expedition.CarriesElement`, w zapisie) i oddaje po powrocie, także po zawróceniu;
  - samo zbieranie w Komorze już nie daje elementu.
- Testy: 409, w tym gwarancje generatora na 1000 ziaren.
- Symulacja 2000 gier:
  - rozsądny bot 57,3% wygranych (było 45,7%), element zdobyty w 66,4% gier, średnio dnia 15,4;
  - wyrocznia 100% (było 97,1%), element średnio dnia 7,7;
  - losowy bot 0,1%.
  - Gra jest łatwiejsza; balans wraca po Etapie 2 (kości zmienią ekonomię).

**Etap 2 zrobiony (2026-12-22): kości zamiast punktów akcji.**
- Model (`Core`):
  - `SettlementDice` w `GameState.Dice`, `ResidentDice` (wartości, `RerollsLeft`);
  - `DiceSystem.RollMorning` rzuca rano (też przy tworzeniu stanu): 3 kości k6 na osobę w osadzie, mniej o kary statusów (`StatusRules.DiceToRoll`), ekipa w labiryncie nie rzuca;
  - `DiceSystem.Reroll`, przerzuty z `StatusDefinition.Rerolls` (Wypoczęty 1).
- Reguły (`DiceRules`):
  - wartość skuteczna = rzut + premia oczek (cecha zasobu: Rolnik, Wodonosz; Wprawa na swoim stanowisku) − kara oczek (Choroba), w granicach 1..6;
  - próg kości (`DieTier`): 1-2 = 50%, 3-4 = 100%, 5-6 = 150% podstawy (`DieTierMidMin`, `DieTierHighMin`, `DieYield...Percent`);
  - wymaganie czynności `ActionDefinition.MinDieValue` (Opieka 4+);
  - `SuggestedDie`: dla stanowisk najwyższa wolna kość, dla czynności i odpoczynku najniższa wystarczająca.
- Przydział: `Assignment(ResidentId, DieIndex, TargetId)`; `AssignmentRules.CanAssign/BlockReason` dla konkretnej kości, `CanAssignAny/BlockReasonAny` dla dowolnej, `CanMove/MoveBlockReason` dla przeniesienia; nowe powody `NoSuchDie`, `DieAlreadyAssigned`, `DieTooLow`, `NoFreeDice`.
- Komendy: `AssignDieCommand`, `UnassignDieCommand`, `MoveDieCommand` (cofalne), `RerollDieCommand` (bez cofania; kontroler czyści po nim historię). Usunięte `AssignPointCommand`, `RemovePointCommand`.
- Produkcja, prognoza i raport liczą każdą kość osobno (`ProductionRules.DieUnits`, `Breakdown`); test zgodności prognozy z wieczorem przechodzi na prawdziwych rzutach.
- Zapis w wersji 2 (kości, `DieIndex` w przydziale); zapis w wersji 1 jest odrzucany (`SaveFormatException`).
- Nazwy w configu i treści: `DicePerResident`, `FoodWaterPerDie`, `WoodStonePerDie`, `DicePenalty`, `PipPenalty`, `PipBonus`, `FoodPipBonus`/`WaterPipBonus`, `DiceLimitPerDay`, `CostPerDie` itd.
- Ekran przydziału (projekt zaakceptowany przez gracza, kanwa „MazEscaper – propozycja układu ekranu”, plansza 4):
  - `DieView` (prefab `Die`): liczba oczek po premiach i karach, trzy kreski progu, znaczek +1 (pomarańczowy) albo -1 (szary);
  - kości przeciąga się myszką (drag and drop) na pole celu, między polami i z powrotem do wolnych; kliknięcie kości na polu zdejmuje ją;
  - `DieDropZone`: pola celu, wolne kości wiersza i „Przerzuc (n)” (widoczne tylko z przerzutem);
  - w czasie przeciągania pola, na które kość może trafić, podświetlają się i pokazują plon tej kości, a pozostałe mówią krótko, czemu nie (np. „za niska: 4+”);
  - „+ wstaw” kładzie podpowiadaną kość (`SuggestedDie`);
  - nagłówki pokazują plon kości wg progów („1-2: 2 · 3-4: 5 · 5-6: 7”), czynności wymaganą kość.
- Balans: `FoodWaterPerDie` 6 → 5 (2 / 5 / 7 na kość). Przy 6 ślepy bot wygrywał 57%, wyrocznia 100%, losowy prawie nie głodował.
- Testy: 438 (nowe: `DiceTests`, progi plonu, Choroba, przenoszenie kości).
- Symulacja 2000 gier:
  - rozsądny bot 45,8% wygranych, element w 56% gier, braki w 2,6% gier;
  - wyrocznia 99,6%;
  - losowy bot 0%, braki w 49,9% gier, poległy w 4,1%.

**Etap 3 zrobiony (2026-12-22): stres i odpoczynek.** Zastępuje opisane wyżej morale osady, status Strach i wydarzenie „Konflikt w osadzie”.
- Stres (`Resident.Stress`, 0-3, bez losowania); reguły w `StressRules`, zmienia go tylko `StressSystem`:
  - rośnie: wieczór bez pełnej dawki jedzenia lub wody +1, noc w sektorze o wysokim zagrożeniu +1, śmierć towarzysza +2, panika w labiryncie +1;
  - spada: dzień wolny -1, Ognisko -1 każdemu w osadzie (nadal tylko w Mroźną noc);
  - od 2: -1 oczko na każdej kości (`DiceRules.PipPenalty`); 3 = Strach, nie idzie na wyprawę (`ExpeditionRules.CanJoin`).
- Konflikt (`ConflictRules`, `ConflictSystem`, rano): dwie najbardziej zestresowane osoby w osadzie ze stresem 2+, najwyżej jeden naraz.
- Dzień wolny: dowolna kość na Odpoczynku zajmuje cały dzień, reszta kości osoby przepada. Kto ma kość na pracy, nie odpoczywa (`AssignBlockReason.HasWork`, `DayOff`).
- Zmęczenie po 4 dniach pracy bez dnia wolnego (dzień pracy = choć jedna kość na pracy albo wyprawa).
- Usunięte: `MoraleSystem`, `FearSystem`, `FearRules`, `MoraleLabelView`, status `fear`, wydarzenie `quarrel`.
- Zapis w wersji 3; starsze zapisy są odrzucane i gra zaczyna się od nowa.
- UI: stres przy imieniu i na kafelku ekipy (szary, od 2 żółty, 3 czerwony), wygaszone kości w dniu wolnym, sekcja „Stres” w raporcie wieczornym z zapowiedzią Konfliktu, podpowiedzi.
- Bot odpoczywa dopiero przy Zmęczeniu albo stresie 2+ i rozkłada dni wolne między ludzi.
- Balans: `FoodWaterPerDie` 5 → 6 (3 / 6 / 9 na kość), `FatigueWorkDaysThreshold` 3 → 4. Przy starych liczbach ślepy bot wygrywał 12,4% (braki w 37% gier).
- Testy: 447 (nowe: `StressTests`).
- Symulacja 2000 gier:
  - rozsądny bot 40,8% wygranych, element w 51,1% gier, braki w 4,5%, dni wolne 20,1% osobodni, 0,4 Konfliktu na grę;
  - wyrocznia 99,7%;
  - losowy bot 0%, braki w 67,9% gier, poległy w 10,5%.
- Do sprawdzenia przy dalszym balansie: u rozsądnego bota stres jest rzadki (średnio 0,3; w Strachu 0,8% czasu).

**Etap 4 zrobiony (2026-12-22): wyprawy na kościach, Warsztat i wyposażenie.** Zastępuje opisane wyżej szanse opcji (niska / średnia / wysoka), wypadek na wyprawie i karę Zmęczenia do szans.
- Pula ekipy (`Expedition.Dice`, `ExpeditionDicePool`, `PoolDie`): `ExpeditionDiceSystem.Roll` rzuca każdego ranka poza osadą, także w dniu wymarszu. Osoba wnosi tyle kości co w osadzie, z tymi samymi karami. Wydana kość znika.
- Wymagania opcji (`DiceRequirement`): jedna kość, suma, para albo bez kości; `minCrew` dla opcji od 3 osób. Cecha w ekipie obniża wymaganie (`traitPips`). Skutek jest zawsze pewny. Każde zdarzenie musi mieć opcję bez kości dla każdej ekipy (pilnuje tego konstruktor definicji).
- `ExpeditionDiceRules.Suggest` podaje najtańszy zestaw; korzystają z niego przycisk „+ wstaw” i bot.
- Nocleg: nowa pula i jedno nowe zdarzenie (`RandomEventsPerExtraDay`), chyba że ekipa zawraca.
- Warsztat: czynność `workshop` (1 kość 4+ dziennie, 4 części), wybór przedmiotu w nagłówku kolumny (`SelectWorkshopItemCommand`), wieczorem `WorkshopSystem`.
- Wyposażenie (`EquipmentDefinition`, `EquipmentStore`, `EquipmentRules`): Latarka +4 czasu, Lina +3 kości, Plecak +50% łupu; po sztuce na wyprawę, zużywa się, wraca przy odwołaniu i cofnięciu.
- Łup: części albo leki w 60% sektorów od 2 przejść od bazy (`RareLootPercent`, `RareLootMinDistance`).
- UI: `ExpeditionDecisionView` z pulą kości i opcjami w dwóch kolumnach (`DecisionOptionView`, szkic w `DicePlacement`), wyposażenie i liczba kości w panelu wyprawy, cechy pełnym zdaniem w podpowiedzi osadnika.
- Zapis w wersji 4; starsze zapisy są odrzucane i gra zaczyna się od nowa.
- Usunięte: `ChanceLevel`, `ExpeditionAccidentPercent`, `ExpeditionChancePenaltyPercent`, pola `Accident*` w configu.
- Balans: `MissionTimeBudget` 10 → 8, zdarzenia 1-3 → 2-4, `ClosingCounterDays` 28 → 26. Przy starych liczbach ślepy bot wygrywał 62,6%.
- Testy: 469 (nowe: `ExpeditionDiceTests`, `WorkshopTests`; przepisane: `ExpeditionEventTests`).
- Symulacja 2000 gier:
  - rozsądny bot 46,7% wygranych, element w 57,1% gier, braki w 2,6%, 0,6 rany, 13,1 wyprawy (1,1 zbierania), 6,3 przedmiotu na grę;
  - wyrocznia 99,5%;
  - losowy bot 0%, braki w 63% gier, poległy w 7,5%.
- Do sprawdzenia przy dalszym balansie:
  - trzecia osoba w ekipie nie podnosi wygranych (45,8% przy ekipie do 3), daje mniej ran (0,4 zamiast 0,6), ale więcej braków (4,9%);
  - bot zbierający części wygrywał w próbie mniej więcej tyle samo co niezbierający (52,9% i 54,2% przy 28 dniach);
  - rozsądny bot nie traci ludzi (0% gier z poległym).

**Etap 5 zrobiony (2026-12-22): wskazówki i ucieczka całej osady.** Zastępuje opisane wyżej `TrailRules` i `TrailHint` (usunięte) oraz Wyjście widoczne od razu po otwarciu.
- Punkty orientacyjne (`Landmark`, `Sector.Landmark`): pięć różnych, 1-4 przejścia od bazy, nie obok siebie. `LabyrinthGenerator.PlaceLandmarks` losuje układ od nowa, dopóki `ClueRules.IsComplete` nie potwierdzi, że komplet wskazówek daje jeden sektor dla Komory i jeden dla Wyjścia.
- Wskazówka (`Clue`: cel, rodzaj, punkt odniesienia, wartość) to ograniczenie liczone z prawdziwego położenia celu. Rodzaje (`ClueKind`): odległość w polach bez skosów, północ/południe, wschód/zachód, brzeg mapy.
- `ClueRules.Candidates`: nieznane sektory zgodne ze wszystkimi wskazówkami. `ClueSystem` daje tylko wskazówki, które coś wykluczają: najpierw o Komorze, potem o Wyjściu. Źródła: zmapowany punkt orientacyjny i zdarzenie Ślad (`ExpeditionEffect.GivesClue`).
- Wyjście jest ukryte do zmapowania (`EscapeRules.IsLocationVisible`, `CanPlanEscape`).
- Ucieczka: ekipa to `EscapeRules.Crew` (wszyscy żyjący) bez limitu 4 osób, czas bez powrotu (`ExpeditionRules.ReturnTime`), zapasy dla każdego, 4 zdarzenia (`EscapeEvents`). Blokady: `SettlementIncomplete`, `SettlementNotReady`.
- Zdarzenia tylko dla ucieczki: Ruchome ściany, Osada opada z sił, Zardzewiała brama. Znaleziska mają warunek `ReturningMission`, więc nie wypadają w ucieczce.
- UI: `UiClueText`, `HintsCardView` (cele, pasujące sektory, wskazówki), „Komora?” i „Wyjscie?” na mapie, zablokowane kafelki ekipy przy ucieczce, ekran końca mówi, czego zabrakło i gdzie to leżało.
- Zapis w wersji 5; starsze zapisy są odrzucane i gra zaczyna się od nowa.
- Bot (`BlindExploration`) mapuje najbliżej sektorów pasujących do wskazówek, a przy znanym, otwartym Wyjściu czeka na komplet osady.
- Testy: 484 (nowe: `ClueTests`; rozszerzone: `EscapeTests`).
- Symulacja 2000 gier (liczby w configu bez zmian względem Etapu 4):
  - rozsądny bot 41,6% wygranych, element w 94,4% gier (średnio dzień 13,7), braki w 3,0%, 0,6 rany, 13,9 wyprawy;
  - wyrocznia 96,0%;
  - losowy bot 0%, braki w 59,5% gier, poległy w 5,6%.
- Do sprawdzenia przy dalszym balansie:
  - powody przegranych bota (1169 z 2000): Wyjście nieznalezione 838, Wyjście znane, ale za późno 218, brak elementu 113. Od znalezienia Wyjścia do wygranej mijają średnio 2,1 dnia, a ucieczkę najczęściej wstrzymuje ktoś, kto nie może iść;
  - ekipa do 3 osób nadal się nie opłaca (38,9% wygranych, braki w 6,6%).

**Po Etapie 5 (2026-12-23): suma oczek na stanowisku, stres w procentach, wyprawy bez kości, dwie cechy.** Zmiany po partii testowej gracza. Zastępuje opisane wyżej: progi pojedynczej kości (`DieTier`, usunięty), stres 0-3, pulę kości w zwykłych zdarzeniach, jedną cechę na osobę, Linę jako +3 kości, Ognisko tylko w Mroźną noc.
- Produkcja (`ProductionRules.Station`, `StationYield`, `YieldThreshold`): 1 oczko = 1 surowca, suma ze wszystkich kości stanowiska, premia tylko z najwyższego progu: 6 → +3, 12 → +8, 18 → +15, 24 → +22. `Breakdown` pokazuje oczka jednej osoby, `DieGain` zysk z przeciąganej kości (razem z progiem, który przekroczy).
- Stres 0-100% (`StressRules`, liczby w `GameConfig`): od 50% -1 oczko, od 60% dwie osoby dają Konflikt, od 80% Strach.
  - Rośnie: dzień w labiryncie 15% minus 5% za każdą osobę ponad dwie, nocleg 10% (groźny sektor 20%), brak jedzenia lub wody 20%, śmierć towarzysza 40%, zajęcie się zdarzeniem 10-30%.
  - Maleje: spokojna noc 5%, dzień wolny 30%, Ognisko 15% każdemu (codziennie, 4 drewna), Rozmowa 20% najbardziej zestresowanej osobie (`talk`, `TalkRules`, kość 4+).
- Dwie cechy (`TraitKind`): osadowa (Rolnik, Wodonosz, Majsterkowicz, Opiekun, Skromny) i labiryntowa (Tropiciel, Twardziel, Saper, Zwinny), każda najwyżej u dwóch osób. Próba na 40 000 rozdań: przy dwóch zupełnie losowych cechach ok. 70% osad ma kogoś nieprzydatnego w labiryncie. Przy jednej z każdego rodzaju obsłużenie obu zagrożeń zabiera z osady kogoś od żywności lub wody w ok. 73% przypadków.
- Zdarzenia: opcja kosztuje osobę, przedmiot (Lina) albo czas (`ExpeditionOptionDefinition`: `NeedsMember`, `Stress`, `ExpertOnly`, `EquipmentId`). Osoba działa raz na wyprawę (`Expedition.HasActed`), a z pasującą cechą bez stresu.
- Kości ekipy tylko w kulminacjach (`ExpeditionEventDefinition.UsesDice`): Komora mechanizmu i brama (`ExpeditionEventKind.FinalGate`, zawsze na końcu ucieczki). Pula powstaje dopiero wtedy.
- Zagrożenia sektorów (`Sector.HazardIds`, `HazardRules`, `HazardSystem`): 1 / 2 / 3 przy niskim / średnim / wysokim zagrożeniu, znane przed wymarszem, na pewno na drodze ekipy, po powrocie losowane od nowa. Nowa gra losuje je osobnym strumieniem z ziarna, więc układ labiryntu dla danego ziarna się nie zmienił.
- UI:
  - `DragToken` i `DropZone<T>` jako wspólna baza przeciągania kości i osób (`PersonTokenView`, `PersonDropZone`);
  - nagłówek stanowiska: suma + premia, ile brakuje do progu, ryzyko i pasek progów (`StationYieldBarView`);
  - plan wyprawy: zagrożenia celu, kto sobie poradzi i jakiej cechy brakuje.
- Zapis w wersji 6; starsze zapisy są odrzucane i gra zaczyna się od nowa.
- Boty: `ICrewPolicy` (`MatchedCrew` dobiera ludzi do zagrożeń, `FixedPairCrew` zawsze wysyła tę samą dwójkę); w konsoli `--bot pair`.
- Balans: `MissionTimeBudget` 8 → 9, `ClosingCounterDays` 26 → 28; zdarzenia: mapowanie 1-2, zbieranie 2-3, Komora 3-4, ucieczka 3 i brama.
- Testy: 503 (nowe: `HazardTests`; przepisane: `ProductionRulesTests`, `ProductionBreakdownTests`, `ExpeditionEventTests`, `StressTests`).
- Symulacja 2000 gier:
  - rozsądny bot 41,1% wygranych, element w 93,1% gier, braki w 33,5% gier (średnio niecały 1 wieczór na grę), stres średnio 13,5%, dwie najczęściej wysyłane osoby to 52,6% składu ekip;
  - ta sama dwójka na każdej wyprawie 28,3%, stres średnio 19,3%, w Strachu 10,0% czasu;
  - wyrocznia 97,6%, losowy bot 0% (braki w 94,3% gier, poległy w 26,0%).
- Wielkość ekipy (700 gier, te same liczby): dobierana 40,7%, zawsze dwie osoby 33,3%, zawsze trzy 26,0%.
- Do sprawdzenia przy dalszym balansie:
  - rozsądny bot nie ma ran (0,0 na grę), bo prawie zawsze wybiera osobę albo czas;
  - wyrocznia, która zna położenie celów, wygrywa prawie zawsze: trudność leży głównie w szukaniu Komory i Wyjścia.

**Etap 6 (2026-12-23): balans.** Zastępuje opisane wyżej: liczbę zdarzeń na misję (`MappingEvents…`, `GatheringEvents…`, `ChamberEvents…`, `EscapeEvents`, `RandomEventsPerExtraDay`, usunięte) i 28 dni licznika.
- Zdarzenia wyprawy = wszystkie zagrożenia sektora + niespodzianki (`ExpeditionEventRules.Surprises`, `DepartureSurprises`): mapowanie 1, zbieranie 1-2 (także Komora), ucieczka 1, każdy kolejny dzień 1. Niespodzianka nigdy nie jest zagrożeniem.
- Cztery nowe zagrożenia: Rozpadlina (`chasm`), Gniazdo (`nest`), Zamknięte wrota (`vault`), Ciemny korytarz (`dark`). Na cechę labiryntową przypadają dwa: jedno wszędzie, jedno od średniego zagrożenia. Specjalista zawsze coś zyskuje (woda, drewno, leki, czas).
- Latarka działa też w Ciemnym korytarzu, ale zużywa się zawsze; wraca tylko nieużyta Lina (`EquipmentDefinition.ComesBackUnused`).
- Rana osoby nie w formie (`StressRules.IsStrained`, `ExpeditionEventRules.WoundsActor`): Zmęczenie albo stres od 50% i zagrożenie bez pasującej cechy = pewna Rana. Ostrzegają: wiersz Ryzyko w ocenie wyprawy, żeton osoby i opcja.
- Liczby: Rana 3 → 4 dni, `ClosingCounterDays` 28 → 27, waga Śladu 3 → 2.
- Boty: `PlayStyle` (rozsądny, ryzykant) zamiast `reserveDays`; w konsoli `--bot risky`. Ryzykant zostawia zapas na 1 dzień i woli ranę od straty czasu.
- Testy: 513. Symulacja 2000 gier:

| Bot | Wygrane | Gry z brakami | Rany na grę | Gry z poległym |
|---|---|---|---|---|
| rozsądny | 41,0% | 29,4% | 0,9 | 0,1% |
| zawsze ta sama dwójka | 21,7% | 0,1% | 1,4 | 0,0% |
| ryzykant | 41,8% | 67,6% | 6,3 | 0,9% |
| wyrocznia | 91,2% | 15,0% | 0,7 | 0,1% |
| losowy | 0,0% | 93,8% | 1,3 | 34,3% |

- Wielkość ekipy (te same liczby): dobierana 41,0%, zawsze dwie osoby 33,3%, trzy 33,9%, cztery 21,1%.
- Dlaczego Rana trwa 4 dni: przy 3 bot, który bierze ok. 6 ran na grę, wygrywał częściej od ostrożnego (51,7% do 44,2%), przy 5 wyraźnie rzadziej (39,7% do 42,7%), przy 4 równo.
- Ryzykant wygrywa tak samo często jak rozsądny bot, ale płaci brakami i ranami (cel z GDD 9.2); bez żadnej rezerwy zapasów wygrywa 31,6%.
- Otwarte: partie testowe graczy (6.2) jeszcze się nie odbyły.

**Etap 7 (2026-12-28): części, Warsztat, nowe stanowiska, ulepszenia osady, balans.** Zastępuje opisane wyżej: dwa stanowiska, 1 surowiec za oczko, progi +3/+8/+15/+22, części jako jedną liczbę, dwa przedmioty, zużycie 4 na osobę, Ranę na 4 dni i 27 dni licznika.
- Stanowiska: Uprawa i Studnia (2 jednostki za oczko, `PositionDefinition.UnitsPerPip`), Wyrąb i Kamieniołom (1 za oczko). Progi sumy oczek: 6 → +2, 12 → +5, 18 → +10, 24 → +16.
- Części (`PartDefinition`, `PartStore`, `PartKindRules`): 8 rodzajów, w jednej grze trafia się 6.
- Warsztat (`WorkshopRules`, `WorkshopOrder`, `SetWorkshopOrderCommand`, `WorkshopSystem`): dzień pracy jednej osoby, 14 przedmiotów, ulepszenia z części, schematy ze Skrytki rzemieślnika (`SchematicRules`). Każda sztuka to osobny `EquipmentItem` z użyciami i ulepszeniami; na wyprawie jedna osoba niesie jeden przedmiot.
- Ulepszenia osady (`SettlementUpgradeRules`, `StartConstructionCommand`, `ConstructionSystem`): surowce od razu, 3 dowolne kości w kolumnie Budowa, działa od następnego dnia. Lepsza Uprawa i Głębsza Studnia: premie z progów +6. Kąt do odpoczynku: dzień wolny -60% stresu zamiast -30%.
- UI: okna Warsztatu (`WorkshopView`) i ulepszeń (`SettlementUpgradesView`) otwierają się w każdej fazie, ograniczona jest tylko akcja w środku.
- Zapis w wersji 9; starsze zapisy są odrzucane.
- Boty: `PlayStyle.Builder` i `ConstructionPlanner` (konsola: `--bot builder`) to rozsądny bot, który buduje ulepszenia. Kąt stawia dopiero, gdy stres komuś psuje kości.
- Testy: 610. Symulacja 3000 gier na seedach 40001-43000, których nie użyto do strojenia:

| Bot | Wygrane | Gry z brakami | Rany na grę | Gry z poległym |
|---|---|---|---|---|
| rozsądny, buduje ulepszenia | 38,9% | 8,2% | 1,0 | 0,0% |
| rozsądny, bez budowania | 35,0% | 14,6% | 0,9 | 0,1% |
| ryzykant | 32,1% | 57,6% | 6,8 | 0,8% |
| zawsze ta sama dwójka | 8,2% | 0,0% | 1,3 | 0,0% |
| wyrocznia | 91,5% | 5,7% | 0,7 | 0,1% |
| losowy | 0,0% | 100,0% | 0,3 | 96,2% |

- Dlaczego te liczby:
  - zużycie 4 → 5 na osobę (osada i wyprawy): przy 4 jedzenia prawie nigdy nie brakowało i nawet trzy darmowe ulepszenia dawały tylko około +2 punkty wygranych;
  - ulepszenia tańsze (30, 30 i 20 surowca, 3 kości) i mocniejsze (+6): przy 60 surowca, 4 kościach i +4 budowanie obniżało wygrane;
  - Rana 4 → 6 dni: przy 4 ryzykant wygrywał 47% do 37% ostrożnego, przy 6 równo, przy 8 wyraźnie rzadziej (25%);
  - licznik 27 → 26 dni: środek w okolicy 40%;
  - Skromny -25% → -20%: przy 5 jednostkach -25% zaokrąglało się do -40%.
- Otwarte: Kąt do odpoczynku jest dla rozsądnego bota neutralny (pomaga, gdy chodzą wciąż te same osoby); koszty przepisów i schematów nie były strojone osobno; przydałyby się partie testowe z ludźmi.

**Etap 8 (2026-12-28): gospodarka i osada.** Zastępuje opisane wyżej: start 80/80/40/20, magazyn żywności i wody 400, wybór racji, kolumny Opieka, Ognisko, Rozmowa i Budowa, Wypoczętego na 2 dni i 26 dni licznika.
- Opłaty (`UpkeepRules`): Uprawa 2 drewna, Studnia 2 kamienie dziennie, płacone wieczorem; bez materiału połowa jednostek za oczko.
- Porcje (`PortionRules`, `FoodPortion`, `SetPortionCommand`): skromna 3, zwykła 5, obfita 8 na osobę, z różnym stresem.
- Złoża drewna i kamienia (`DepositStore`, `DepositSystem`): start 60, +40 za zmapowany sektor z tym surowcem. Para na Wyrębie +4, każda 5 i 6 w Kamieniołomie +2.
- Wydarzenia: Szczury od 90 żywności z zapowiedzią, Zatrucie od 5 zepsutych, odpowiedź za kość (`SettlementEventDefinition.CounterActionId`), Mroźna noc dwa razy częściej od 14. dnia. Ulepszenie osady może chronić na stałe (`SettlementUpgradeRules.ProtectionFrom`).
- Ulepszenia: Spichlerz, Cysterna i Piec obok trzech z Etapu 7. Wypoczęty 1 dzień, z Kątem do odpoczynku 2 dni.
- Rozliczenie wieczoru (`EveningLedger`, w zapisie): stan przed i po oraz każda zmiana żywności, wody, drewna i kamienia. Raport pokazuje dokładnie te wpisy.
- UI:
  - tabela przydziału ma tylko stanowiska, dzień wolny i Warsztat (`StationHeaderView`); osadnik to kafelek z miejscem na zdjęcie;
  - panel „Dziś w osadzie” (`SettlementDayView`, `DayCardView`): wydarzenia, czynności i budowa jako karty z polem na kość, pod nimi porcja jedzenia. Komórkę tabeli i kartę łączy `IDicePlace`;
  - raport wieczorny jako rozliczenia, okno ulepszeń z grupami i porównaniem przed i po.
- Zapis w wersji 10; starsze zapisy są odrzucane.
- Symulator podaje liczbę wydarzeń na grę (`GameRecord.Events`); test pilnuje, że każde wydarzenie się zdarza.
- Testy: 671. Symulacja 1000 gier:

| Bot | Wygrane | Szczury / Zatrucie na grę |
|---|---|---|
| rozsądny, bez budowania | 40,3% | 0,44 / 0,37 |
| rozsądny, buduje ulepszenia | 37,3% | 0,49 / 0,17 |
| ryzykant | 35,1% | 0,26 / 0,28 |
| losowy | 0,0% | 0,01 / 0,63 |

- Licznik 26 → 32 dni: przy opłatach i złożach rozsądny bot wygrywał 18% gier przy 26 dniach i 31% przy 30. Ostateczna długość w Etapie 12.
- Otwarte: budowanie ulepszeń nie podnosi wygranych bota (37,3% do 40,3%), do sprawdzenia w Etapie 12.

**Etapy 11-12 (zaprojektowane 2026-12-28, do zrobienia).** Kolejno: historia i powtarzalność, zamknięcie. Plan i kroki są w PROTOTYPE_2, makiety wszystkich ekranów są zaakceptowane. GDD opisuje już stan po Etapie 12.

**Etap 9 (2026-12-28): okrągły labirynt.** Zastępuje siatkę 5x5 (`GridPosition`, `Direction`, `MazeSize` usunięte).

- Sektor ma numer (`Sector.Id`, 0 = osada), nazwę (`Label`, np. 3A) i kształt (`SectorShape`: kręgi, kąt początku, szerokość). W tekstach gry sektor to "strefa".
- `RingGeometry`: promienie kręgów, wspólne ściany (`RingWall`), pole. Z tych samych liczb korzysta generator i widok. `Labyrinth.Connect` pozwala na przejście tylko w dość długiej ścianie.
- `LabyrinthGenerator`: 24 sektory (4-5, 7-8, reszta), nierówne łuki, jeden sektor na dwóch kręgach, drzewo + 25% przejść, najdalej 6. Komora i Wyjście 4-6 przejść od osady, Wyjście w trzecim kręgu i co najmniej 90 stopni od Komory. Zły układ jest losowany od nowa.
- Duży sektor (od 150% przeciętnego pola): +50% surowca albo +1 część, +1 zagrożenie (najwyżej 3).
- Wskazówki (`ClueKind`): Ring, Distance (ściany bez względu na przejścia), Side (zgodnie z ruchem zegara albo przeciwnie od punktu orientacyjnego).
- Zamykanie przejść: `PassageClosingRules`, `PassageClosingSystem` (wieczorem po powrocie wypraw), `GameState.NextClosing` i `ClosedPassages`. Dzień po dostarczeniu elementu, najpóźniej 18. dnia, potem co 3 dni, z zapowiedzią dzień wcześniej (raport, górny pasek, żółta belka na mapie). Nic nie zostaje odcięte, cele zostają w zasięgu, droga ekipy jest bezpieczna.
- Mapa: `UI/Map/` (`MapGeometry`, `MapLines`, `SectorGraphic`, `MapLinesGraphic`) i `LabyrinthMapView`; panel strefy: `ExpeditionPanelView` z tekstami `UiExpeditionPlanText`. Misja wynika ze strefy, więc nie ma przycisków misji. Mapa zaznacza strefy pasujące do wskazówek, gdy jest ich najwyżej 8.
- Zapis w wersji 11. Labirynt otwarty w testach: kręgi po 4, 8 i 12 równych sektorów (`TestHelpers.Near`, `Beyond`, `Outer`, `Opposite`).
- Prefaby `SectorCell` i `EquipmentToggle` nie są już używane; zostały tylko dlatego, że wskazują na nie sceny w `Assets/_Recovery`.

**Etap 10 (2026-12-28): Warsztat i przedmioty.** Zastępuje okno Warsztatu z Etapu 7.

- Przedmiot ma 2 użycia (`EquipmentItem`). Zadziałanie ulepszenia w zdarzeniu też kosztuje użycie. Przedmioty na całą wyprawę (np. Latarka) działają raz za darmo.
- Naprawa: `WorkshopOrder.ForRepair`, jedna część z przepisu przywraca wszystkie użycia.
- Zlecenie i osobę wybiera się razem (`SetWorkshopOrderCommand(order, crafterId)`), cofnięcie zdejmuje oba.
- Start: dwa komplety części do wyboru (`GameState.StartingKits`, `ChooseStartingKitCommand`, `StartScreenView`). Bez wyboru faza nie idzie dalej. W sektorze leżą 3-4 części.
- Okno: treść układają czyste klasy `WorkshopRows`, `WorkshopDetailsBuilder` i `PartSource` (skąd wziąć część, tylko z tego, co gracz wie), szkic trzyma `WorkshopDraft`, a widoki (`WorkshopView`, `WorkshopDetailsView`, `WorkshopPartPageView`) tylko pokazują.
- Listy widoków z jednego prefabu obsługuje `ViewPool`, a kafelek do wybrania `ChoiceTileView`.
- Zapis w wersji 12.
- Symulacja 500 gier: rozsądny 47,2%, budujący 43,8%, ryzykant 43,6%, losowy 0%. Za łatwo wobec celu 40%, do wyrównania w Etapie 12.
- Prefaby `WorkshopTile`, `PartToken` i `UpgradeSlot` nie są już używane; zostały, bo wskazują na nie sceny w `Assets/_Recovery`.

**Etap 11 (2026-12-28): historia i powtarzalność.**

- Sytuacja startowa: `StartingSituationDefinition`, losuje ją `SituationSystem`, a skutki czytają `SituationRules` i `SettlementUpgradeRules.Cost`. Licznik gry bierz zawsze z `SituationRules.ClosingDays(state)`, nie z configu.
- Pragnienia: `WishDefinition`, `ResidentWish`, `WishSystem` (postęp), `WishRules` (przerzut na stałe). Nazwa i opis tylko przez `WishWords`, bo mają miejsce na punkt orientacyjny.
- Kartki: `DiaryPageDefinition`, `FoundPage`, `DiarySystem.Find`, tekst składa `DiaryWords`. Nieprzeczytana kartka sama otwiera okno, `ReadPageCommand` ją zabiera.
- Kronika: `GameState.Chronicle` (`ChronicleSystem`) to zdarzenia ważne dla historii. Czytają ją okno osadnika, raport i ekran końca. Dziennik zdarzeń (`EventLog`) dalej jest osobno.
- Okna: `JournalView` (zakładki Wskazówki i kartki, Zdarzenia), `DiaryPageView`, `SettlerView` (kliknięcie osoby w przydziale), `EndingView` zamiast `GameOverView`. Treść układają czyste klasy `JournalBuilder`, `EndingBuilder`, `TimelineBuilder`, `EpilogueText`.
- Odkrycia ze wszystkich gier (`DiscoveryCodex`) to profil gracza, nie zapis: `PlayerPrefsKnownIdsStore` z osobnym kluczem na rodzaj wiedzy.
- Mapa całego labiryntu po końcu gry rysuje kopię stanu (`EndingMap`), więc liczby w podsumowaniu zostają prawdziwe.
- Gra nie zna płci osadnika, dlatego teksty o osobach są bez rodzaju.
- Zapis w wersji 13.
- Symulacja 1000 gier: rozsądny 45,9%, budujący 40,4%, ryzykant 44,1%. Za łatwo wobec celu 40%, do wyrównania w Etapie 12.

**Etap 12 (2026-12-28): balans.**

- `ClosingCounterDays` 30 (wcześniej 32). Rozsądny bot 38,1%, ryzykant 36,6%, wszechwiedzący 83,9%, losowy 0% (1000 gier). Tabela i wnioski są w PROTOTYPE_2, Etap 12.
- Raport symulacji podaje osobno przedmioty zrobione i zabrane na wyprawy. Wcześniej była tylko liczba zabranych.
- Sytuację startową przypomina nagłówek panelu "Dzis w osadzie" (`UiSituationText`), a pragnienie podpowiedź przy osobie.
- Zostały partie testowe z ludźmi (12.2).
- Wersja dla testerów: menu MazEscaper > "Zbuduj wersje dla testerow" (`PlaytestBuild`) zapisuje ją w `Builds/` (poza repo). `PlayerSceneSettings` wyłącza w buildzie stały seed i włącza zapis, a scena zostaje bez zmian. Instrukcja i ankieta: `Docs/Playtest/`.

**Poprawki po partii testowej (2026-12-28).**

- Kość kliknięta z drgnięciem myszy wraca do wolnych: `DragToken` traktuje puszczenie tuż obok miejsca, z którego wzięto element, jak kliknięcie.
- Porcja, racja, zlecenie Warsztatu i budowa to wybory (`ICommand`), nie trafiają do `CommandHistory`. `IUndoableCommand.CanUndo` pozwala historii pominąć komendę, której skutek zmienił późniejszy wybór.
- Budowę, przy której nikt nie pracował, zastępuje wybór innej (`StartConstructionCommand`) albo porzuca `CancelConstructionCommand`; surowce wracają.
- Kąt do odpoczynku: Silne zmęczenie znika po 1 dniu wolnym (`RestDaysReduction`, `SettlementUpgradeRules.RestDaysNeeded`).
- Złoża: nagłówek stanowiska pokazuje, ile zostało, "dzis sie skonczy" i "zloze puste: 50% plonu". Raport wieczorny mówi, o ile złoże urosło po zmapowaniu strefy (`ExpeditionResult.DepositGain`).

**Po ankietach Patryka i Alka (2026-12-28).** Dwie partie, obie przegrane przez zamknięcie labiryntu (dzień 28 i 30), trudność 4/5, wciągnięcie 4/5, czytelność 1/5.

- Mapa zaznacza każdą strefę pasującą do wskazówek. Wcześniej ukrywała zaznaczenie, gdy pasowało więcej niż 8 stref.
- `EscapeRules.LocatedExit`: Wyjście zmapowane albo jedyna pasująca strefa. Do otwartego Wyjścia o pewnym miejscu osada ucieka bez mapowania, jeśli zna drogę.
- Podpowiedzi magazynu, Wyrębu i Kamieniołomu mówią, do czego służą drewno i kamień (`UiTooltips.ResourceUse`).
- „Przerzucają się wszystkie kości”: nie udało się odtworzyć (osada i pula ekipy, prawdziwa mysz). Pilnuje tego `DiceTests.Reroll_ChangesOnlyChosenDie`.
- Balans: rozsądny bot (`blind`) wygrywa 49% zamiast 38% (4000 gier). Ucieczka bez mapowania oszczędza wyprawę; do decyzji, czy to wyrównać.
- Otwarte wnioski: łup i budowa nie są potrzebne do przetrwania, przedmioty nie są warte dnia pracy, o Warsztacie łatwo zapomnieć, Poranek jest pustym ekranem, za mało różnic w wielkości tekstu.

### Przejście na 3D (od 2026-12-28, gałąź `prototype-3d`, plan w `PLAN_3D.md`)

**Etap 1: scena 3D, modele i kamera (2026-12-28).**

- Modele Patryka scalone z `patryk/models`. `Assets/World/Prefabs/Settlement.prefab` składa z nich osadę: mapę, budynki przy ścieżkach i ulepszenia.
- Kamera patrzy pod kątem 40° i obrotem 135°. Pod ten kierunek Patryk podzielił mury: `Walls_Far` widać, `Walls_Near` jest wyłączone.
- `SettlementCamera` czyta wejście (`CameraControls.inputactions`: WASD lub strzałki, przeciąganie prawym albo środkowym przyciskiem, kółko), a `CameraFraming` liczy przesunięcie, przybliżenie do kursora i granice.
- `SettlementUpgradesModelsView` pokazuje zbudowane ulepszenia. Bez modelu są Cysterna i Lepsza Uprawa.
- `CenterTabsView` ma trzy zakładki: Osada, Przydział, Labirynt. Kto ogląda osadę, zostaje przy niej po zmianie fazy. Pod panelami świat nie jest rysowany.

**Etap 3: lista osadników i szczegóły pod Shiftem (2026-12-28).** Makieta z Etapu 2 zaakceptowana.

- `SettlerListView` stoi na zakładce Osada: zdjęcie, imię, pasek stresu, ikony statusów, kości. Po położonej kości zostaje ikona miejsca, a kliknięcie ją zabiera. Treść wiersza liczy `SettlerRowBuilder`.
- Pod kośćmi pojawia się przerzut (upuść na niego kość) i racja „Je”, tylko gdy można ich użyć. Kładzenie kości zostaje na zakładce Przydział do Etapu 4.
- `DetailsKey` (Shift, `UiControls.inputactions`) przełącza `DetailsMode`. Widok słucha `Changed` albo dostaje komponent `DetailsOnly`.
- Zdjęcia: `SettlerLooks.asset` łączy imiona z twarzami, `UiPortraits` daje każdemu stałą twarz, a `PortraitView` pokazuje ją w każdym miejscu. Twarzy jest 6, więc przy czterech osobach z jednej grupy imion jedna się powtarza (w lustrze).
- Statusy mają ikony zamiast kolorowych kwadratów, w całej grze.

**Etap 4: kości na budynkach (2026-12-28).** Tabela przydziału i zakładka „Przydział” usunięte.

- Kość z listy osadników upuszcza się na budynek albo na jego tabliczkę. Pod kursorem widać nowy wynik („+20 > +33”, oczka, próg, ryzyko) albo powód odmowy, a pod budynkiem krąg. Liczy to `DropPreview` (`ProductionRules.StationWithDie`).
- Tabliczka: ikona, wynik, pasek do progu, osoby z kośćmi. Położoną kość można przenieść, kliknąć (wraca do wolnych) albo upuścić na wiersz osadnika. „Cofnij” stoi obok przycisku fazy.
- Miejsca: Ognisko i Rozmowa nad placem, Opieka w lecznicy, dzień wolny przy namiotach, budowa na placu, wyprawa przy wieży. Bez rannych albo bez stresu tabliczki czynności nie ma. Kliknięcie Warsztatu, placu i wieży otwiera Warsztat, ulepszenia i labirynt; decyzja ekipy ma przycisk nad wieżą.
- Plac budowy przenosi się tam, gdzie stanie wybrane ulepszenie. Modele gotowych budynków mają: Głębsza Studnia, Kąt do odpoczynku, Spichlerz, Piec. Lepsza Uprawa i Cysterna czekają na modele.
- Wydarzenia dnia (z miejscem na kość odpowiedzi), zapowiedzi i ryzyka są w prawej kolumnie, porcje jedzenia i ostrzeżenie o niedoborze na dole.

**Etap 5: osobne okienka (2026-12-28).** Makieta zaakceptowana. Stary ekran (tło, zakładki, prawa kolumna, stopka) usunięty.

- Doba ma dwie fazy: `Phase.Day` i `Phase.Evening`. Wszystko, co działo się rano, dzieje się na początku dnia, a nowości podaje `DayNewsWindow` („Co się zmieniło”, treść: `DayNews`).
- Na ekranie stoją tylko: dzień i faza (`DayBoxView`), zasoby (`ResourceBoxView`, klik otwiera Magazyn), przyciski okien, lista osadników, wydarzenia, porcje, „Cofnij”, żółta notka i przycisk fazy (`FooterView`).
- Okna w `Canvas/Windows` należą do `WindowGroup`: naraz otwarte jest jedno, a kliknięcie w przyciemnienie je zamyka. `Canvas/Modals` (pytanie „Na pewno?” i kartka z dziennika) leży wyżej, więc zwykłe okno nigdy ich nie zasłoni. `WindowSlide` wysuwa okno z boku.
- Kliknięcie budynku otwiera `BuildingWindowView` (treść: `BuildingDetailsBuilder`); Warsztat, plac budowy i wieża otwierają swoje okna. Nowe okna: Magazyn (`StorageView`) i Pomoc (`HelpView`: statusy, kolory, zasady). Raport i Dziennik wysuwają się z prawej.
- Wspólne klocki: `DetailRowView`, `TabStripView`, `ChoiceTileView`. Rozmiary tekstu w `UiStyle`: 34 / 26 / 19 / 17.
- Tabliczki budynków odsuwają się od wszystkich paneli naraz (`LabelPlacement`).
- `Assets/UI/Prefabs`: PartToken, SectorCell, UpgradeSlot i WorkshopTile są nieużywane i mają brakujące skrypty.

**Etap 6: osadnicy w osadzie (2026-12-28).** Kod w `Assets/World/Settlers`.

- `SettlersView` tworzy po jednej postaci na osobę. Model bierze z `SettlerLook.Model`, więc postać wygląda tak jak zdjęcie.
- Gdzie iść, mówi `SettlerActivity`: tam, gdzie leży najwięcej kości; bez kości i wieczorem do ogniska (`camp`), a na wyprawę przez bramę (`gate`), za którą postać znika. Chód zależy od stanu: ranny, zmęczony lub chory, wypoczęty, zwykły.
- `SettlerSpot` w scenie to punkt dla jednej osoby: id miejsca, poza i kierunek. Nowe miejsce pracy wymaga tylko nowych punktów na liście `spots`. Punkty dzieli `SpotAllocation`, po kolei z listy, więc pierwsze mają być te bliżej kamery: dalsze zasłania tabliczka z kośćmi.
- `SettlerFigure` idzie po siatce nawigacji (`SettlementNavMesh.asset`, `NavMeshSurface` na obiekcie Settlers). Po zmianie budynków siatkę trzeba policzyć od nowa, z włączonymi modelami ulepszeń. Gra nigdy nie czeka na postać.
- Postacie są 1,6 raza większe od budynków (`figureScale`), żeby było je widać z domyślnego oddalenia. Ognisko i pieńki przy namiotach mają tę samą skalę, bo się na nich siedzi.
- Motyka i młotek (`World/Prefabs/Tools`) są tymczasowe: animacje nie mają własnych narzędzi. Wyrąb i Kamieniołom używają animacji młotka, bo nie ma siekiery ani kilofa.

**Etap 7: labirynt 3D (2026-12-28).** Makieta zaakceptowana. Kod w `Assets/World/Labyrinth`, `Assets/UI/Labyrinth` i `Assets/UI/Camera`.

- Kółko myszy albo przełącznik Osada/Labirynt oddala kamerę z osady na cały labirynt. `CameraOverview` liczy kąt i obrót dla oddalenia, `SettlementCamera` prowadzi przelot i dopasowuje zasięg cieni.
- `LabyrinthModelView` buduje strefy w kodzie z tych samych kształtów co mapa 2D (`MapGeometry`, `RingGeometry`). Zmapowana strefa ma korytarze i punkt orientacyjny, nieznana ciemny dach, pasująca do wskazówek dach pomarańczowy. O wyglądzie strefy na obu mapach decyduje `ZoneLooks`.
- Wybrana strefa ma niebieski obrys i kreskowaną trasę, przejście do zamknięcia żółtą ścianę i kłódkę. Materiały trzyma `LabyrinthPalette.asset`.
- Tabliczki (`ZonePinView`) pokazują łup, a pod Shiftem też nazwę strefy i legendę. Obok stoją wskazówki z przyciskiem „Mapa 2D” (`LabyrinthSearchView`) i karta strefy (`ZoneCardView`) z przyciskiem planowania.
- Wybór strefy i szukanego celu trzyma `LabyrinthSelection`, wspólny dla widoku 3D i okna mapy.
- `SettlementWallsView` stawia mury osady z bramami tam, gdzie wypadły przejścia pierwszego kręgu, i przesuwa punkt wyjścia wyprawy do bramy.
- Dziennik, Warsztat, wieża i raport wieczorny prowadzą do widoku 3D. Skład ekipy układa się obok makiety (Etap 8).

**Etap 8: wyprawy (2026-12-28).** Makieta zaakceptowana. Kod w `Assets/UI/Expedition` i `Assets/World/Expedition`. Stary panel wyprawy usunięty; okno mapy 2D służy do oglądania i wyboru strefy.

- Plan powstaje w widoku labiryntu: osoby przeciąga się z listy osadników, przedmioty z tacy na osobę. Szkic trzyma `ExpeditionDraft` (zasady miejsc: `CrewDraft`), rysuje go `ExpeditionPlanView`. Kto niesie co, pamięta `CrewLoads`; anulowanie wyprawy przywraca szkic.
- `ExpeditionStops` liczy ze stanu gry, w którym punkcie drogi stoi ekipa (0 brama, 1 cel, 2 z powrotem w osadzie). `ExpeditionCrewView` prowadzi tam postacie po korytarzach (`CrewRoute`, `CrewFormation`). Stan gry nigdy nie czeka na postacie, tylko okienko decyzji otwiera się po ich dojściu.
- Kamera leci do ekipy i idzie za nią, dopóki gracz jej nie przejmie. Nowe miejsce kamery: `WorldPlace.Crew`.
- `ExpeditionDecisionView` stoi obok ekipy; nad głowami są tabliczki osób, które przeciąga się na odpowiedź. Kto już zajął się zdarzeniem, jest przygaszony.
- Z daleka ekipę pokazuje kafelek na trasie i kropki zdarzeń (`ExpeditionPinsView`), a jej stan panel `ExpeditionRoadView`.
- Nocleg: ognisko i wieczorne światło (od Etapu 9 z `SettlementAtmosphere`), panel ze zmianą stresu z tej nocy. Powrót: kamera pod bramą, a nad nią tabliczka z łupem.
- „Co się zmieniło” czeka z otwarciem, aż gracz wróci wzrokiem do osady.
- Zmiana w regułach: ekipa, która zawróciła, nie spotyka już zdarzeń leżących dalej na drodze.

**Przegląd po Etapie 8 (2026-12-28).** Czcionka Inter i polskie znaki we wszystkich tekstach gry, danych i testach. Metryki linii czcionki są takie jak w poprzedniej (LiberationSans), żeby układ okien się nie zmienił.

- Po element ucieczki odłożony na później można wrócić także do Komory bez łupu; wcześniej blokowało to wygraną.
- Łup niosą tylko ci, którzy przeżyli wyprawę.
- Strefa z lekami ma 3-5 sztuk (`MedicinePerSectorMin/Max`, w dużej o 1 więcej), a nie kilkadziesiąt jak surowiec.
- `GameConsistencyTests` gra losowo całe gry i sprawdza stan, zapis i cofanie po każdej komendzie.

**Etap 9: pory dnia i nastrój (2026-12-28).** Makieta zaakceptowana. Kod w `Assets/World/Atmosphere`, ekrany w `Assets/UI/Windows`.

- `MoodRules` czyta ze stanu gry porę (poranek trwa do położenia pierwszej kości), trwające wydarzenia i grozę: od 10 dni przed zamknięciem labiryntu rośnie codziennie do pełnej w ostatnim dniu. Regułami gry to nie rządzi.
- `SettlementAtmosphere` jako jedyny ustawia słońce, światło otoczenia i kolory obrazu, płynnie. Liczby wszystkich nastrojów są w `MoodPalette.asset`.
- Nad labiryntem poranek ma światło dnia, a wieczór jest jaśniejszy i mniej niebieski: kolory stref (wskazówki, wybór) muszą być czytelne.
- Ogień, dym, lampy, mgła, śnieg i rzeczy z wydarzeń to dzieci obiektu `Atmosphere` w scenie z komponentem `MoodEffect` i warunkiem w Inspectorze. Susza i mróz podmieniają materiał z paletą (`MoodGround`), oryginał zostaje bez zmian.
- Szczury i skrzynie z plonami to tymczasowe bryły (`Assets/World/Prefabs/Rat`, `HarvestCrates`), do podmiany na modele Patryka.
- `SceneShots` ustawia ujęcia kamery pod ekranem nowej gry i zakończeniami, a `GameplayUi` chowa wtedy interfejs rozgrywki. Ucieczka: `EscapeGate` obraca ujęcie tak, żeby każda brama wyglądała tak samo, i chowa drzewa zasłaniające osadników.
- Ekran nowej gry: tabliczki osób połączone liniami z postaciami przy ognisku (`StartTagView`, układ liczy `TagColumn`). Cechy i opisy pragnień pod Shiftem.

**Etap 10: menu, dźwięk i samouczek (2026-12-28).** Makieta zaakceptowana. Kod w `Assets/UI/Menu`, `Assets/UI/Settings`, `Assets/UI/Tutorial` i `Assets/World/Sound`.

- `MainMenuView`: nocna osada, "Kontynuuj" tylko przy trwającej grze. Nowa gra w trakcie innej pyta o zgodę. `GameLaunch` omija menu przy "Spróbuj jeszcze raz".
- Zapis idzie po każdym ruchu (`GameController.AfterMove`), a nie na granicy faz. Gra bez wybranego kompletu części się nie zapisuje. W edytorze zapis jest wyłączony (`useSave`), w buildzie włączony.
- `PauseView`: Esc zamyka najpierw okno na wierzchu, a gdy nic nie jest otwarte, włącza pauzę. Czas zatrzymuje tylko `GamePause`.
- `SettingsService` trzyma ustawienia w PlayerPrefs. Jakość to poziomy projektu Low, Medium i PC z własnymi plikami URP.
- Samouczek pierwszego dnia: pięć podpowiedzi, które idą dalej po zrobieniu tego, o czym mówią (`TutorialProgress`). Po ukończeniu lub pominięciu wyłącza się w ustawieniach.
- Poziomy jakości Low, Medium i PC mają włączoną synchronizację pionową: bez niej gra zajmowała kilka rdzeni procesora nawet w menu. Zbudowana wersja sprawdzona: start, zapis po restarcie, okno, jakość.
- `SoundDirector` dobiera tła do nastroju z `SettlementAtmosphere`, a odgłosy gra po zmianach stanu gry (`SoundMoment`). Pliki, warunki i głośność są w `SoundBank.asset`; brak pliku oznacza ciszę. Nagrania leżą w `Assets/Audio`, wszystkie CC0, źródła w `Assets/Audio/LICENSES.md`.

### Decyzje do podjęcia (po jednej, gdy do nich dojdziemy)

- Sposób wyboru racji (Część 3, pkt 4).

## 9. Znane odstępstwa

- Teksty logu składane w Core (docelowo rodzaj zdarzenia + liczby, tekst w widoku).

---

## 9a. Ujednolicenie projektu (2026-12-13)

Rozbieżności kod ↔ dokumenty usunięte, zanim urosną w kolejnych częściach:
- Core odcięty od Unity (`noEngineReferences: true`), usunięte `using UnityEngine` (AssignmentRules) i `using PlasticPipe...` (ICommand).
- Assembly przemianowane na `MazEscaper.Core/Data/UI/Tests` (referencje po GUID, nic nie trzeba przepinać).
- `ILogger` → `ILogSink`, `UnityLogger` → `UnityLogSink` (nazwa `ILogger` kolidowała z `UnityEngine.ILogger`).
- `SeededRandom`: SplitMix64 zamiast `System.Random`; literówka `propability` w `IRandom`.
- `GameConfig` w `namespace Core`, wartości domyślne = GDD (4/4 zużycie, 8/4 za PA, start 80/80/40/20, pojemność 400, wyprawa 4/4); nowe pola `FoodSpoilageMinStock` (20) i `FoodPoisoningSpoiledThreshold` (15); `GameConfig.asset` zaktualizowany.
- Wszystkie testy w `namespace Tests`.
- Scena `SampleScene` → `Prototype` (GUID zachowany), dokumenty w `Docs/`.
- GDD bez zmian: kod został dopasowany do GDD, a liczby nieokreślone w GDD są oznaczone ROBOCZE w configu.

## 10. Jak zacząć nowy czat

Pliki są w repo w `Docs/` (`ARCHITECTURE.md`, `PROJECT_STATE.md`, `MazEscaper_GDD.docx`). Pierwsza wiadomość:

"Kontynuujemy projekt MazEscaper (Unity). Przeczytaj PROJECT_STATE.md, ARCHITECTURE.md i GDD, pracuj w trybie z sekcji 0. Teraz robimy: [krok]. Nie pisz kodu, tylko opisuj co i jak."

Przy kolejnych krokach wklejaj tylko zmieniane klasy, nie cały projekt.
