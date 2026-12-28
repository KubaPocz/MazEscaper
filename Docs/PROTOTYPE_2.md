# MazEscaper: prototyp 2.0 (plan prac)

Plan powstał po partiach testowych prototypu 1.0 (2026-12-21). Decyzje są przyjęte. Kolejne etapy robimy po kolei. Każdy etap kończy się grywalną wersją, zielonymi testami, zaktualizowanymi botami i jednym commitem. Liczby oznaczone ROBOCZE ustalamy symulacją w etapie, w którym się pojawiają.

## Diagnoza

Wspólna przyczyna większości uwag: gracz rzadko ma prawdziwy wybór.

- Przydział punktów akcji jest codziennie taki sam.
- Opłaca się tylko mapowanie dwójką ludzi:
  - osadnik w osadzie daje 18 jednostek dziennie, a dwie osoby zbierające w labiryncie razem tylko 12-20;
  - części nie mają zastosowania.
- Zdarzenia w labiryncie to rzut, na który gracz nie ma wpływu.
- Strach jest losowany (40%), a jeden nocleg potrafi zbić morale osady z 3 do 1.
- Odpoczynek za 1 PA dziennie zupełnie blokuje Zmęczenie.
- Labirynt bywa zablokowany: róg mapy leżał 8 przejść od bazy.
- Droga do ucieczki to tylko kliknięcia (mapowanie Komory, potem drugi raz zbieranie). Wskazówka ginie w tekście.

## Przyjęte decyzje

1. **Kości zamiast punktów akcji.**
   - Każdy osadnik rano rzuca kośćmi: domyślnie 2 kości k6.
   - Gracz przydziela kości do stanowisk i czynności. Produkcja stanowiska zależy od progów sumy oczek.
   - Słabe rzuty też mają zastosowanie, bo niektóre czynności przyjmują dowolną kość.
   - Statusy, cechy, a później Archiwum zmieniają liczbę kości, oczka i przerzuty.
2. **Stres każdego osadnika zamiast morale osady.**
   - Skala 0-3, zmiany są przewidywalne (bez rzutów).
   - Stres 3 oznacza Strach.
   - Morale osady znika.
3. **Odpoczynek to cały dzień wolny osadnika.** Zmęczenie narasta z kolejnymi dniami pracy.
4. **Labirynt daje to, czego osada nie wytworzy.**
   - Części służą do wytwarzania wyposażenia w warsztacie.
   - Leki są potrzebne do leczenia.
   - Żywność i woda z labiryntu są ratunkiem przy kryzysie.
5. **Labirynt z kontrolowaną losowością.**
   - Każdy sektor leży blisko bazy, a mapa ma więcej pętli.
   - Komora i Wyjście leżą w różnych kierunkach.
   - Element zdobywa się bez podwójnej drogi.
6. **Ucieczka wymaga myślenia.**
   - Wskazówki są ograniczeniami (np. odległość od punktu orientacyjnego, kierunek).
   - Mapa zaznacza sektory zgodne ze wszystkimi wskazówkami, a gracz zawęża miejsce.
   - Finał to wyjście całej osady.
7. **Czytelność faz.**
   - Pasek faz.
   - Przycisk fazy podświetla się po zalecanych akcjach, ale zawsze da się go kliknąć.
   - Okna „Na pewno?” przy niewydanych kościach i przy niewysłanej wyprawie.

## Etapy

### Etap 0: poprawki i czytelność (bez zmiany zasad gry), zrobiony 2026-12-21

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 0.1 | Panel planowania wyprawy: legenda, przycisk „Wyślij” i komunikaty mieszczą się w ramce i na siebie nie nachodzą. | Zrzut ekranu w Play Mode bez nakładania. |
| 0.2 | Odwołanie wyprawy: odtworzyć w Play Mode, naprawić ponowne wysłanie. | Odwołanie, a potem ponowne wysłanie działa; test w Core. |
| 0.3 | Ślad mapuje tylko sektor połączony ze znaną mapą (dziś potrafi zmapować sektor za nieznanym celem misji). | Test regresji. |
| 0.4 | Pasek faz (Poranek › Dzień › Wieczór). Gotowość fazy liczona w Core (`PhaseReadiness`: niewydane punkty, możliwa wyprawa, czekająca decyzja). Przycisk podświetlony, gdy gotowe. | Testy gotowości, zrzut ekranu. |
| 0.5 | Wspólne okno potwierdzenia: niewydane punkty, brak wyprawy, gdy można ją wysłać. | Okno pojawia się tylko wtedy, gdy powinno. |
| 0.6 | Wskazówka do celu widoczna: kierunek ze Śladu zapisany w stanie gry (i w zapisie), pokazany na mapie i w osobnej sekcji, nie tylko w historii wyprawy. | Wskazówka widoczna na mapie po wczytaniu gry. |

### Etap 1: labirynt z kontrolowaną losowością, zrobiony 2026-12-21

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 1.1 | Generator gwarantuje: każdy sektor najwyżej N przejść od bazy (ROBOCZE: 6), więcej pętli, Komora i Wyjście w różnych kierunkach od bazy. | Test na 1000 ziaren sprawdza wszystkie gwarancje. |
| 1.2 | Element bez podwójnej drogi: pierwsza wyprawa, która dotrze do Komory, może zdobyć element. Wymaga czasu na miejscu, dziś dwie osobne misje. Szczegół do decyzji na starcie etapu: osobna misja „Zbadaj” albo opcja w zdarzeniu. | Testy ucieczki, symulacja. |
| 1.3 | Symulacja botów: odsetek wygranych i dzień zdobycia elementu wobec obecnych wyników. | Wyniki zapisane w PROJECT_STATE. |

### Etap 2: kości w osadzie (największy etap), zrobiony 2026-12-22

Ustalone na starcie etapu (2026-12-21):
- Każdy osadnik w osadzie rzuca rano 3 kośćmi k6 (jak dawne 3 PA). Ekipa w labiryncie nie rzuca.
- Plon liczy się z każdej kości osobno: 1-2 oczka = 50%, 3-4 = 100%, 5-6 = 150% podstawy (żywność i woda: 3 / 6 / 9).
- Wymagania czynności: Opieka kość 4+, Ognisko dowolna kość i 4 drewna, Odpoczynek dowolna kość.
- Statusy: Zmęczenie, Głód, Pragnienie, Rana -1 kość; Ciężka rana -2 kości (zostaje co najmniej 1);
  Choroba -1 oczko na każdej kości. Rolnik, Wodonosz, Wprawa: +1 oczko na swoim stanowisku. Wypoczęty: 1 przerzut.
- Zamiast sumy kości na stanowisku (krok 2.2, ROBOCZE) każda kość liczy się osobno według progu.
- Ekran: kości przeciąga się myszką na pole (drag and drop), projekt zaakceptowany 2026-12-22.
- Balans (2.7): plon żywności i wody 5 na kość średniego progu (2 / 5 / 7). Rozsądny bot 45,8%, wyrocznia 99,6%, losowy 0% z brakami w co drugiej grze.

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 2.1 | Model: kości osadnika (liczba, ściany, modyfikatory), poranny rzut przez `IRandom`, stan w `GameState` i w zapisie. | Testy rzutu i zapisu. |
| 2.2 | Reguły przydziału: kości na stanowiska i czynności. Wymagania kości są w danych: dowolna kość, kość ≥ X, suma. Progi produkcji należą do stanowiska (ROBOCZE: suma 3+ / 6+ / 9+, 12+ daje premię). Kilku osadników może łączyć kości na jednym stanowisku. | Testy progów, łączenia i wartości granicznych. |
| 2.3 | Komendy cofalne: przydziel kość, zdejmij kość, przerzut (np. Wypoczęty). | Testy cofania. |
| 2.4 | Zastąpienie PA: kary statusów działają na kościach (np. Zmęczenie -1 kość, Choroba -1 oczko). Usunięcie PA z Core, treści i zapisu. | Wszystkie testy zielone bez PA. |
| 2.5 | Prognoza, raport wieczorny i dziennik liczą z kości. | Test zgodności prognozy z wieczorem. |
| 2.6 | Ekran przydziału: kości osadnika jako żetony, stanowisko z paskiem sumy i progami, podpowiedzi. Projekt ekranu do akceptacji przed budową. | Akceptacja czytelności przez gracza. |
| 2.7 | Bot przydziela kości, symulacja, strojenie progów. | Wyniki zbliżone do celów z GDD 9.2. |

### Etap 3: stres i odpoczynek, zrobiony 2026-12-22

Ustalone na starcie etapu (2026-12-22):
- Odpoczynek: jedna dowolna kość zajmuje cały dzień, pozostałe kości osoby przepadają.
- Stres 2: -1 oczko na każdej kości. Stres 3: Strach.
- Konflikt: dwie osoby w osadzie ze stresem 2+ rano, bez losowania.
- Ognisko: nadal tylko w Mroźną noc, dodatkowo -1 stresu każdemu w osadzie.
- Balans (3.5): żywność i woda 6 na kość średniego progu (3 / 6 / 9), Zmęczenie po 4 dniach pracy. Rozsądny bot 40,8%, wyrocznia 99,7%, losowy 0%.

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 3.1 | Stres osadnika 0-3 i jego źródła bez losowania:<br>- noc w groźnym sektorze: +1;<br>- śmierć towarzysza: +2;<br>- głód lub pragnienie: +1;<br>- dzień wolny: -1;<br>- ognisko: -1. | Testy reguł stresu. |
| 3.2 | Skutki stresu:<br>- stres 2 zabiera oczko lub kość (do decyzji z wynikami etapu 2);<br>- stres 3 to Strach (nie idzie na wyprawę);<br>- Konflikt z napięć dwojga osadników albo braków.<br>Usunięcie morale osady i rzutów na Strach. | Testy, zapis bez morale. |
| 3.3 | Odpoczynek jako cały dzień wolny. Zmęczenie narasta z dniami pracy. Wypoczęty daje przerzut. | Testy zmęczenia, bot nie nadużywa odpoczynku. |
| 3.4 | UI: wskaźnik stresu przy osadniku i na kafelku ekipy, podpowiedzi. | Zrzut ekranu. |
| 3.5 | Bot i symulacja. | Wyniki w PROJECT_STATE. |

### Etap 4: wyprawy na kościach, ekipa, części, zrobiony 2026-12-22

Ustalone na starcie etapu (2026-12-22):
- Pula ekipy: 3 kości na osobę, jak w osadzie.
- Ukryty rzut na zgubienie drogi usunięty; zostaje zdarzenie Zgubiona droga, częstsze w groźnych sektorach.
- Warsztat: kość 4+ i 4 części w ciągu dnia, wybrany przedmiot gotowy wieczorem, Majsterkowicz +1 oczko.
- Okno decyzji: kości z puli przeciąga się na opcję i zatwierdza.
- Balans (4.7): budżet dnia 8, 2-4 zdarzenia i jedno po noclegu, licznik 26 dni. Rozsądny bot 46,7%, wyrocznia 99,5%, losowy 0%.
- Kroki 4.4 i 4.6 tylko częściowo: trzecia osoba i zbieranie części wychodzą w symulacji mniej więcej na zero, a nie na plus. Do sprawdzenia w partiach testowych (Etap 6).


| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 4.1 | Pula kości ekipy rzucana rano w dniu wymarszu i po noclegu. Wydane kości znikają z puli. | Testy puli. |
| 4.2 | Opcje zdarzeń z wymaganiem kości (jedna ≥ X, suma ≥ Y, para) zamiast ukrytej szansy. Opcje pewne kosztują czas. Przepisanie katalogu GDD 7.4. | Testy rozstrzygania, zgodność assetów z prototypem. |
| 4.3 | Okno decyzji: kości puli, wybór kości do opcji, skutek widoczny przed wyborem. | Akceptacja czytelności. |
| 4.4 | Większa ekipa ma sens: więcej kości, więcej łupu (udźwig na osobę), opcje wymagające 3+ osób. | Symulacja: ekipy 3-4 osobowe bywają opłacalne. |
| 4.5 | Warsztat: części zamienia się w wyposażenie (Latarka: +czas misji, Lina: pewniejsze opcje, Plecak: +łup), zabierane na wyprawę i zużywane. | Testy, symulacja. |
| 4.6 | Łup sektorów przeliczony: części i leki są głównym powodem zbierania, żywność i woda pomocą przy kryzysie. | Symulacja: bot zbiera, gdy się opłaca. |
| 4.7 | Bot i symulacja. | Wyniki w PROJECT_STATE. |

### Etap 5: ucieczka, zrobiony 2026-12-22

Ustalone na starcie etapu (2026-12-22):
- Ranni: osada czeka. Ucieczka jest zablokowana, dopóki ktoś nie może iść (Rana, Ciężka rana, Silne zmęczenie, Strach).
- Komora i Wyjście są ukryte do zmapowania, także po otwarciu Wyjścia. Szuka się obu, a wskazówki o Wyjściu można zbierać od początku.
- Źródła wskazówek: zdarzenie Ślad i zmapowanie punktu orientacyjnego. Ślad nie mapuje już sektora na drodze.
- Ucieczka to wyprawa całej osady ze zdarzeniami: wspólna pula kości, zapasy dla każdego, droga w jedną stronę.
- Wynik symulacji: rozsądny bot 41,6%, wyrocznia 96,0%, losowy 0%.

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 5.1 | Punkty orientacyjne w sektorach (np. źródło, zawał, posąg), widoczne po zmapowaniu. | Testy generatora. |
| 5.2 | Wskazówki jako ograniczenia, zawsze prawdziwe, tworzone z prawdziwego położenia celu (odległość od punktu orientacyjnego, kierunek, cecha sektora). Źródła: Ślad, notatki, lokacje. | Test: każda wskazówka jest prawdziwa, a komplet wskazuje jeden sektor. |
| 5.3 | Mapa zaznacza sektory zgodne ze wszystkimi wskazówkami, a panel je wypisuje. | Akceptacja czytelności. |
| 5.4 | Wyjście całej osady: misja Ucieczka bierze wszystkich żyjących, z zapasami na drogę. Szczegół do decyzji na starcie etapu: co z rannymi i chorymi (niesienie, czekanie, pozostawienie). | Testy wygranej. |
| 5.5 | Teksty wskazówek i zakończeń, bot i symulacja. | Wyniki w PROJECT_STATE. |

### Poprawki po partii testowej Etapu 5, zrobione 2026-12-23

Ustalone z graczem (zastępują ustalenia z etapów 2-4 w tych punktach):
- Produkcja: suma oczek wszystkich kości na stanowisku i premia z progów (6 / 12 / 18 / 24 oczka: +3 / +8 / +15 / +22).
- Stres w procentach, różny dla różnych wydarzeń; obniżają go dzień wolny, Ognisko i Rozmowa.
- Zwykłe zdarzenia bez kości: osoba, przedmiot albo czas. Kości tylko w Komorze i przy bramie do Wyjścia.
- Każdy osadnik ma cechę osadową i labiryntową. Zagrożenia sektora są znane przed wymarszem.
- Cel: ma być ważne, kto idzie i ile osób. Wynik: bot dobierający ekipę 41,1% wygranych, bot wysyłający zawsze tę samą dwójkę 28,3%.

### Etap 6: balans i zamknięcie 2.0

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 6.1 | Symulacje wszystkich botów, strojenie liczb ROBOCZYCH. | Cele z GDD 9.2. |
| 6.2 | Partie testowe graczy i poprawki z notatek. | Akceptacja graczy. |
| 6.3 | Aktualizacja GDD i PROJECT_STATE do stanu gry. | Dokumenty zgodne z grą. |

Stan (2026-12-23): 6.1 i 6.3 zrobione, 6.2 czeka na partie testowe. Decyzje z początku etapu:

- Zdarzenia wyprawy to zapowiedziane zagrożenia sektora i osobno niespodzianki (mapowanie 1, zbieranie 1-2, ucieczka 1, każdy kolejny dzień 1). Niespodzianka nigdy nie jest zagrożeniem.
- Cztery nowe zagrożenia, razem po dwa na cechę labiryntową: Rozpadlina, Gniazdo, Zamknięte wrota, Ciemny korytarz.
- Osoba ze Zmęczeniem albo stresem od 50%, która zajmie się zagrożeniem bez pasującej cechy, na pewno odnosi Ranę.
- Trudność: rozsądny bot ma wygrywać około 40% gier.

Ryzykant ma wygrywać mniej więcej tak samo często jak rozsądny gracz, ale z częstymi brakami i ranami (GDD 9.2). W symulacji: 41,8% i 41,0%.

### Etap 7: części, warsztat i nowe stanowiska (projekt zaakceptowany 2026-12-27, gotowy 2026-12-28)

Notatki z partii: wygrana w 26. dniu z 27. Podpowiedzi i podświetlanie możliwych sektorów Komory i Wyjścia zostają bez zmian. Pełny projekt jest w GDD: warsztat i wyposażenie w 4.10, stanowiska i ulepszenia osady w 4.2 i 4.6, wyposażenie wyprawy w 3.4, zdarzenia w 7.4. GDD i prototyp są zgodne.

Zasady projektu:

- Ulepszenie musi mieć fizyczny sens. Każda część działa wszędzie tak samo (blacha wzmacnia, pasek uwalnia ręce, żarówka świeci), a przedmiot przyjmuje tylko trzy części, które do niego pasują.
- Kosztem ulepszenia jest sama część, bo brakuje jej wtedy na inny przedmiot. Nie ma sztucznych wad ani losowania.
- Jedna osoba niesie jeden przedmiot, więc wielkość ekipy decyduje też o wyposażeniu.
- Każde z 8 zagrożeń ma przedmiot, który na nie odpowiada, ale w jednej grze da się wytworzyć tylko 6-9 z 14 przedmiotów (sprawdzone dla wszystkich 28 zestawów części). Zestaw części musi dawać odpowiedź na co najmniej 4 zagrożenia; spełnia to 24 z 28.

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 7.1 | Oczka ponad 6, Wypoczęty 2 dni. | Testy, kość pokazuje 7. |
| 7.2 | Wyrąb i Kamieniołom, 2 jednostki za oczko żywności i wody, nowe progi. | Testy, cztery stanowiska w tabeli przydziału. |
| 7.3 | Osiem rodzajów części, pula 6 na grę, części w sektorach, nowa wersja zapisu. | Testy, mapa pokazuje części. |
| 7.4 | 14 przedmiotów, użycia, jeden przedmiot na osobę, nowe opcje w zdarzeniach. | Testy każdego przedmiotu. |
| 7.5 | Okno Warsztatu i ulepszenia. | Akceptacja projektu ekranu przed budową, testy, akceptacja w grze. |
| 7.6 | Dzień pracy w Warsztacie, Majsterkowicz z dodatkowym ulepszeniem. | Testy. |
| 7.7 | Skrytka rzemieślnika i schematy. | Testy. |
| 7.8 | Budowa i trzy ulepszenia osady. | Symulacja: opłacają się, ale nie w każdej grze. |
| 7.9 | Boty i balans do około 40% wygranych rozsądnego bota, PROJECT_STATE, ARCHITECTURE. | Cele z GDD 9.2. |

Wynik balansu (3000 gier na seedach, których nie użyto do strojenia): rozsądny gracz budujący ulepszenia 38,9% wygranych, bez budowania 35,0%, ryzykant 32,1%. Liczby i powody są w PROJECT_STATE, Etap 7.

Nadal ROBOCZE, do sprawdzenia w partiach z ludźmi: koszty przepisów i schematów, liczba części w sektorze, częstość Skrytki rzemieślnika.

### Etapy 8-12: dopracowanie prototypu (projekt i makiety zaakceptowane 2026-12-28)

Notatki z partii: ucieczka w 21. dniu. Drewno i kamień były prawie niepotrzebne, o jedzenie nie trzeba było się martwić, części i przedmiotów było mało, a Szczury nie miały szans wystąpić. Latarka była jednorazowa, a Kusza z Hakiem działała bez końca. Pomiar przed zmianami (1000 gier rozsądnego bota): Szczury i Zatrucie 0 razy, 6,3 części i 1,3 przedmiotu na grę, 0,7 wyprawy po surowce na grę.

Pełny projekt jest w GDD. GDD i prototyp są zgodne od 2026-12-28. Liczby są ROBOCZE do partii testowych.

Zasady projektu:

- Surowce zależą od siebie: jedzenie wymaga drewna, woda kamienia, a złoża odnawia labirynt.
- Suma oczek i progi zostają na każdym stanowisku; premie Wyrębu i Kamieniołomu są dodatkiem.
- Każde złe wydarzenie ma odpowiedź na dziś (kość) i trwałe zabezpieczenie (ulepszenie osady).
- Wyjęcie elementu jest punktem zwrotnym gry.
- Nie dodajemy więcej statusów, części ani przedmiotów.
- Każdy nowy ekran najpierw jako makieta w designerze, do akceptacji.
- Każdy etap to grywalna wersja z testami, zaktualizowanymi botami i jednym commitem.

### Etap 8: gospodarka i osada (gotowy 2026-12-28)

Wynik (1000 gier): rozsądny bot 40,3% wygranych, ryzykant 35,1%, przy liczniku 32 dni zamiast 26. Każde wydarzenie występuje. Liczby i powody są w PROJECT_STATE, Etap 8.

| Krok | Zakres (GDD) | Gotowe, gdy |
|---|---|---|
| 8.1 | Uprawa 2 drewna, Studnia 2 kamienie dziennie (bez materiału połowa jednostek za oczko), start 60/60/20/20, magazyn żywności i wody 150 (4.1, 4.6). Prognoza i raport liczą opłatę, boty oszczędzają materiał. | Testy, nagłówek stanowiska pokazuje opłatę i jej brak. |
| 8.2 | Porcje: skromna 3, zwykła 5, obfita 8 (4.5). | Testy, prognoza liczy wybraną porcję, bot z nich korzysta. |
| 8.3 | Złoża po 60, +40 za zmapowany sektor z drewnem lub kamieniem; para na Wyrębie +4, każda 5 i 6 w Kamieniołomie +2 (4.6). | Testy, w symulacji więcej wypraw po surowce. |
| 8.4 | Szczury od 90 żywności z zapowiedzią, Zatrucie od 5 zepsutych, odpowiedzi za kość, Mroźna noc dwa razy częściej od 14. dnia (4.9). | Testy; w symulacji każde wydarzenie występuje. |
| 8.5 | Spichlerz, Cysterna, Piec; Wypoczęty 1 dzień, z Kątem do odpoczynku 2 dni (4.2). | Testy; makieta okna z sześcioma ulepszeniami zaakceptowana przed budową. |
| 8.6 | Panel „Dziś w osadzie” zamiast kolumn Opieka, Ognisko, Rozmowa i Budowa (10.1). | Makieta zaakceptowana przed budową. |
| 8.7 | Balans etapu. | Rozsądny bot około 40%, ryzykant nie lepszy. |

### Etap 9: okrągły labirynt (gotowy 2026-12-28)

Wynik: rozsądny bot 38,8% wygranych, ryzykant 34,4%, losowy 0% (1000 gier). Komora i Wyjście leżą 4-6 przejść od osady; przy 5-6 rozsądny bot wygrywał 18-20%, bo okrągła mapa ma dłuższe drogi, a przejścia się zamykają.

| Krok | Zakres (GDD) | Gotowe, gdy |
|---|---|---|
| 9.1 | Model sektora bez siatki: krąg, kąt początku i końca, sąsiedzi ze wspólną ścianą zamiast `GridPosition` i `Direction`; nowa wersja zapisu (6.1). | Testy Core, zapis i odczyt. |
| 9.2 | Generator: 24 sektory w kręgach 4-5, 7-8 i reszta, jeden na dwa kręgi, 25% dodatkowych przejść, najdalej 6 przejść, duże sektory z większym łupem i zagrożeniem (6.1, 6.2). | Testy na wielu ziarnach: każdy sektor osiągalny, limit odległości, Komora i Wyjście w zasięgu. |
| 9.3 | Wskazówki: krąg, odległość w sektorach, strona (6.3). | Test: komplet wskazówek zawsze wskazuje jeden sektor. |
| 9.4 | Mapa według makiety „5. Okragla mapa labiryntu” w designerze. | Akceptacja w grze. |
| 9.5 | Zamykanie przejść dzień po dostarczeniu elementu, najpóźniej od 18. dnia, co 3 dni, z zapowiedzią (6.4, 8.1). | Testy: nic nie jest odcięte, trasa ekipy bezpieczna. |
| 9.6 | Boty i balans etapu. | Jak w 8.7. |

### Etap 10: Warsztat i przedmioty (gotowy 2026-12-28)

Wynik: rozsądny bot 47,2% wygranych, ryzykant 43,6%, losowy 0% (500 gier). Przedmioty starczają na dłużej, więc trudność wyrównuje Etap 12.

| Krok | Zakres (GDD) | Gotowe, gdy |
|---|---|---|
| 10.1 | 2 użycia przedmiotu, zadziałanie ulepszenia kosztuje użycie, naprawa (4.10). | Testy. |
| 10.2 | 3-4 części w sektorze, startowy komplet części do wyboru (4.10). | Testy; w symulacji 3-5 przedmiotów na grę. |
| 10.3 | Nowe okno Warsztatu: od razu widać, co da się zrobić i czego brakuje, a osobę wybiera się w tym samym oknie. Opis okna w GDD 10.1 zmieniamy po akceptacji makiety. | **Makieta zaakceptowana przed budową**, akceptacja w grze. |

### Etap 11: historia i powtarzalność (gotowy 2026-12-28)

Wynik (1000 gier): rozsądny bot 45,9% wygranych, ryzykant 44,1%, budujący 40,4%. Wygrane według sytuacji startowej: 41-54%, każda w granicach 10 punktów od średniej. Teksty kartek i epilogów są ROBOCZE, do akceptacji.

| Krok | Zakres (GDD) | Gotowe, gdy |
|---|---|---|
| 11.1 | Cztery sytuacje startowe (4.11). | Testy; żadna nie zmienia wygranych bota o więcej niż około 10 punktów. |
| 11.2 | Dziennik poprzedniej osady: pięć kartek przy punktach orientacyjnych (8.2). | Teksty zaakceptowane, kartki do ponownego przeczytania w Dzienniku. |
| 11.3 | Osiem pragnień osadników (5.10). | Testy każdego; w symulacji każde da się spełnić. |
| 11.4 | Podsumowanie po grze i epilog (8.3). | Makieta zaakceptowana przed budową. |

### Etap 12: zamknięcie prototypu (balans gotowy 2026-12-28, zostały partie testowe)

Licznik 30 dni zamiast 32. Wynik (1000 gier na bota):

| Bot | Wygrane | Gry z brakami | Rany na grę |
|---|---|---|---|
| rozsądny | 38,1% | 0,8% | 1,0 |
| ryzykant | 36,6% | 33,2% | 7,0 |
| budujący ulepszenia | 32,7% | 0,2% | 1,1 |
| zawsze ta sama para | 21,4% | - | - |
| zna położenie Komory i Wyjścia | 83,9% | - | - |
| losowy | 0% | 100% | 0,3 |

- Przedmioty: rozsądny bot robi 2,2 na grę. Nie z braku części: gdy każe się mu robić więcej (2,7), wygrywa 35% zamiast 39%, bo każdy przedmiot to dzień pracy. Cel „3-5 przedmiotów” z kroku 10.2 zostaje do sprawdzenia na żywych graczach.
- Ulepszenia osady obniżają wygrane bota o kilka punktów. Bot buduje je bez patrzenia na sytuację, więc to też trzeba sprawdzić w partiach.

| Krok | Zakres | Gotowe, gdy |
|---|---|---|
| 12.1 | Balans całości, także długość licznika. | Cele z GDD 9.2. |
| 12.2 | Partie testowe z ludźmi i poprawki z notatek. | Akceptacja graczy. |
| 12.3 | GDD, PROJECT_STATE i ARCHITECTURE zgodne z grą. | Potem osada i labirynt w 3D. |

Próby przed etapami (1000 gier na wariant):

- **Opłaty:** po nauczeniu bota oszczędzania 28-32% wygranych przy liczniku 26 dni i 38-40% przy 28 dniach, ryzykant 25% i 34%. Stary bot bez oszczędzania: 17-26%. Opłata za każdą kość była za ostra (około 5%).
- **Podlewanie Uprawy wodą:** odrzucone, -3 do -5 punktów wygranych i żadnej nowej decyzji.
- **Okrągła mapa** (generator próbny): 24 sektory, około 32 przejść jak na siatce, średnia odległość 3,6 zamiast 3,3, jednoznaczne wskazówki w 98-99% układów, resztę generator losuje od nowa.
- **Niesprawdzone:** porcje, złoża, zimniejsze noce, zamykanie po wyjęciu elementu, pragnienia, sytuacje startowe.

Gdyby trzeba było ciąć zakres: najpierw premie Wyrębu i Kamieniołomu, na końcu punkt zwrotny po wyjęciu elementu.

## Kolejność i zależności

- Etap 0 i etap 1 są niezależne.
- Etap 2 zmienia ekonomię i jest podstawą etapów 3 i 4.
- Etap 5 wymaga etapu 1, bo punkty orientacyjne powstają w generatorze.
- Etapy 8, 9 i 10 są od siebie niezależne w kodzie, ale balans robimy po kolei. Etap 11 wymaga 9 (punkty orientacyjne na nowej mapie), a część pragnień także 8 i 10.
- Boty i symulator są aktualizowane w każdym etapie, żeby gra zawsze dawała się zbalansować i testy były zielone.

## Po prototypie: osada i labirynt w 3D

Prototyp jest cały w UI. Po jego zamknięciu osada i labirynt przechodzą do 3D, a stały układ ekranu znika.

- Z 2D zostają pojedyncze okienka: wysuwane z boku albo otwierane kliknięciem w obiekt (raporty, dziennik, mapa labiryntu, Warsztat).
- Już w prototypie każda funkcja jest osobnym oknem (`WindowView`), które może otworzyć dowolny obiekt. Okna otwierają się zawsze; ograniczona bywa tylko akcja w środku.
- Reguły w `Core` nie znają widoków, więc przebudowa dotyczy tylko `UI`.
