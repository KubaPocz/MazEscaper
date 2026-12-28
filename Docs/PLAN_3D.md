# MazEscaper: przejście prototypu na 3D (plan prac)

Gałąź: `prototype-3d`. Etapy robimy po kolei. Każdy kończy się grywalną wersją, zielonymi testami i jednym commitem.

Zasady gry i balans się nie zmieniają. `Core`, `Data` i `Simulation` nie znają widoków, więc przebudowa dotyczy warstwy widoku.

## Przyjęte decyzje

1. **Kość kładzie się na budynek.** Przeciągasz ją z listy osadników prosto na budynek w osadzie. Budynek się podświetla i pokazuje, co ta kość da.
2. **Lista osadników jest z boku ekranu**, jeden pod drugim. Od lewej: zdjęcie, imię, ikony statusów, kości.
3. **Na ekranie jest mało tekstu.** Zwykle widać same ikony. Przytrzymanie Shifta pokazuje nazwy i szczegóły, np. nazwy statusów.
4. **Labirynt to makieta wokół osady.** Kamera się oddala i widać okrągły labirynt. Strefy odsłaniają się po zmapowaniu, a ekipa idzie po trasie.
5. **2D zostaje tylko jako osobne okienka**, wysuwane z boku albo otwierane kliknięciem w obiekt. Można je otworzyć zawsze.
6. **Kamera** jest izometryczna i ortograficzna, z przesuwaniem i przybliżaniem.
7. **Nowe ekrany najpierw jako makieta.** Do Unity trafiają po akceptacji.
8. **Układ ekranu osady:** lista osadników po lewej, porcja jedzenia na dole pośrodku, zdarzenia dnia po prawej.
9. **Miejsca w osadzie:** dzień wolny na namiotach, Ognisko i Rozmowa na placu, ulepszenia na placu budowy.

## Co już mamy

Modele Patryka z gałęzi `patryk/models` i ich miejsce w grze:

| W grze | Model |
| --- | --- |
| Uprawa | Farm |
| Studnia, Głębsza Studnia | Well_Poor, po ulepszeniu Well |
| Wyrąb | Sawmill |
| Kamieniołom | Quarry |
| Warsztat | Workshop |
| Ognisko, Rozmowa | Campfire |
| Opieka | Infirmary |
| Dzień wolny, Kąt do odpoczynku | Tent, po ulepszeniu Tent_Insulated |
| Spichlerz | Storehouse |
| Wyprawa i widok labiryntu | Watchtower |
| Piec | Smokehouse (do potwierdzenia z Patrykiem) |
| Osadnicy | Settler_A do Settler_F i 17 animacji |
| Kość | Dice |
| Teren i mur osady z 4 bramami | Enviro, Labyrinth |

Czego brakuje:

| Brak | Potrzebne w etapie | Do tego czasu |
| --- | --- | --- |
| Więcej twarzy osadników (jest 6, po 3 na grupę imion) | 6 | powtórzona twarz jest odbita w lustrze |
| Cysterna i wygląd Lepszej Uprawy | 4 | prosta bryła w kolorach palety |
| Łukowe ściany i przejścia labiryntu | 7 | ściany tworzone w kodzie z kształtów stref |
| Punkty orientacyjne, Komora, Wyjście | 7 | proste bryły z ikoną |
| Ilustracje zdarzeń | 9 | sama ikona |
| Muzyka i dźwięki | 10 | cisza |

## Etapy

### Etap 1: scena 3D, modele i kamera (zrobiony 2026-12-28)

- Scalenie gałęzi `patryk/models`, z zachowaniem autorstwa commitów Patryka.
- Nowy moduł `World` na widoki 3D. Korzysta z `Core` i `UI`, a `Core` o nim nie wie.
- Scena osady: teren, mur, budynki na swoich miejscach, światło.
- Kamera z przesuwaniem, przybliżaniem i granicami.
- Obecny ekran 2D otwiera się nad sceną zakładkami Przydział i Labirynt, więc gra działa cały czas.

**Gotowe, gdy:** da się obejrzeć całą osadę, a partię nadal można przejść do końca.

### Etap 2: makieta nowego ekranu (zrobiony 2026-12-28)

- Makieta na tle prawdziwego widoku osady z etapu 1.
- Lista osadników w wersji z ikonami i z wciśniętym Shiftem.
- Zasoby, dzień i przycisk fazy.
- Opis budynku przy najechaniu, przy przeciąganiu kości i po położeniu kości.
- Miejsca zdarzeń dnia, porcji jedzenia i wyprawy.

**Gotowe, gdy:** makieta jest zaakceptowana. Bez kodu.

### Etap 3: lista osadników i tekst pod klawiszem (zrobiony 2026-12-28)

- Lista osadników według makiety. Zdjęcia robimy z modeli 3D.
- Jeden wspólny mechanizm „pokaż szczegóły” dla całego interfejsu.
- Kliknięcie osadnika otwiera jego kartę, jak dotąd.

**Gotowe, gdy:** lista pokazuje wszystko, co dziś pokazuje wiersz tabeli.

### Etap 4: kości na budynkach (zrobiony 2026-12-28)

- Przeciąganie kości na budynek, z podświetleniem i podglądem wyniku.
- Położone kości widać przy budynku. Można je przenieść, zdjąć i cofnąć ruch.
- Dzień wolny, Ognisko, Rozmowa, Opieka i Budowa mają swoje miejsca w osadzie.
- Ulepszenia widać na mapie: plac budowy, a potem gotowy budynek.
- Tabela przydziału znika.

- Razem z tabelą zniknął panel „Dziś w osadzie”, więc wydarzenia (prawa kolumna) i porcje jedzenia (dół ekranu) mają już miejsca z makiety.

**Gotowe, gdy:** cały dzień w osadzie da się rozegrać bez tabeli.

### Etap 5: osobne okienka zamiast stałego ekranu (zrobiony 2026-12-28)

- Kliknięcie budynku otwiera jego okienko, np. Warsztat, magazyn albo ulepszenia.
- Dziennik, raport i statusy wysuwają się z boku.
- Stary ekran znika całkowicie.
- Faza Poranek znika: doba to Dzień i Wieczór, a poranne nowości podaje okienko „Co się zmieniło”.

**Gotowe, gdy:** każda funkcja starego ekranu ma nowe miejsce. Sprawdzamy to z listą.

### Etap 6: osadnicy w osadzie (gotowy 2026-12-28)

- Każdy osadnik ma swoją postać i idzie do pracy, do której dostał kości.
- Animacja pasuje do zajęcia: motyka, młot, siedzenie przy ognisku, odpoczynek.
- Sposób chodzenia pokazuje stan: ranny, zmęczony, wypoczęty.
- Postacie tylko pokazują stan gry i nigdy nie wstrzymują gracza.

**Gotowe, gdy:** po samym widoku osady wiadomo, kto co robi.

### Etap 7: labirynt 3D (gotowy 2026-12-28)

- Makieta widoku labiryntu do akceptacji.
- Płynne oddalenie kamery od osady do całego labiryntu.
- Ściany i przejścia powstają z tych samych kształtów stref co mapa 2D.
- Nieznane strefy są zakryte. Wskazówki, cel, trasa i zamykane przejścia mają te same kolory co dziś.
- Dopasowanie 4 bram osady do wylosowanych przejść pierwszego kręgu.
- Mapa 2D zostaje jako okienko.

**Gotowe, gdy:** z widoku 3D da się wybrać cel i odczytać wskazówki.

### Etap 8: wyprawy (gotowy 2026-12-28)

- Planowanie wyprawy przy bramie albo wieży: przeciągasz ludzi i przedmioty.
- Ekipa wychodzi przez bramę i idzie po trasie na makiecie.
- Na zdarzeniu ekipa staje, a okienko decyzji otwiera się przy niej.
- Powrót z łupem albo nocleg w labiryncie.

**Gotowe, gdy:** wyprawę da się zaplanować, prowadzić i zakończyć bez starego panelu.

### Etap 9: pory dnia i nastrój (gotowy 2026-12-28)

- Światło poranka, dnia i wieczoru.
- Zdarzenia widać w osadzie: szczury, susza, mróz, zatrucie.
- Efekty obrazu i drobny ruch: ogień, dym, kurz.
- Im mniej dni zostało, tym bardziej niepokojący jest labirynt.
- Ekrany startu i zakończenia na tle osady.

**Gotowe, gdy:** po widoku osady poznajesz porę dnia i zdarzenie, a tekst nadal jest czytelny.

### Etap 10: menu, dźwięk i polskie znaki

- Menu główne z kontynuacją gry, pauza i ustawienia.
- Czcionka z polskimi znakami i poprawa wszystkich tekstów.
- Muzyka i dźwięki zależne od pory dnia.
- Krótki samouczek pierwszego dnia.

**Gotowe, gdy:** nowa osoba uruchamia grę i zaczyna partię bez pomocy.

**Stan (2026-12-28):** menu, pauza, ustawienia, samouczek, muzyka i dźwięki są w grze. Do odsłuchania: dobór nagrań i głośność.

### Etap 11: testy z ludźmi i domknięcie

- Płynność na słabszym komputerze i różne rozdzielczości.
- Wersja dla testerów i ankieta.
- Poprawki po testach.
- GDD, architektura i README zgodne z gotową grą.

**Gotowe, gdy:** wersja 3D zastępuje prototyp 2D na `main`.

## Kolejność i zależności

- Etapy 1-5 idą po kolei. Po etapie 5 osada jest w całości w 3D.
- Etap 6 zależy od 4.
- Etap 8 zależy od 7.
- Etapy 9 i 10 mogą się zamienić miejscami.
- Modele można dorabiać równolegle, bo każdy brak ma prosty zamiennik.

Do `main` scalamy po etapie 5, po etapie 8 i na końcu.

## Zasady techniczne

- Widoki 3D tylko czytają stan gry, a zmieniają go te same komendy co dotąd.
- Budynek i pole w UI przyjmują kość przez ten sam interfejs, więc zasady upuszczania są w jednym miejscu.
- Powiązanie budynku ze stanowiskiem trzymamy w danych, nie w kodzie.
- Logikę widoków (stan budynku, zajęcie postaci, układ ścian) piszemy jako zwykłe klasy z testami.

## Do ustalenia po drodze

- Etap 1: czy Smokehouse to Piec i kto robi Cysternę (z Patrykiem).
- Etap 7: ustalone, nieznane strefy leżą pod ciemnym dachem.
