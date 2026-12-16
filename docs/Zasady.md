# Zasady gry

## Punkty

Punkty zdobyte w kategoriach to żetony drużyny: 1 pkt = 1 żeton. Za żetony drużyny kupują korony.

## Karty fizyczne

Część kategorii korzysta z fizycznych kart z gry **Party Time**. Karty nie są częścią naszej gry: losujecie je fizycznie sami. Gra tylko odmierza czas i zapisuje punkty.

## Ustawienia w menu

Punkty, liczbę pytań i czasy każdej kategorii oraz procentowy udział kategorii na planszy zmienisz w grze: menu → **USTAWIENIA**. Wartości z menu mają pierwszeństwo przed `GameConfig`. Listy (tematy, wyzwania, kategorie wspólne) dalej edytuje się w `GameConfig`.

## Ruch

Pionki chodzą w obie strony. Na początku gry każda drużyna przy pierwszym rzucie wybiera kierunek ze startu. Na każdym rozwidleniu drużyna wybiera dowolną drogę oprócz tej, z której przyszła, a na zwykłych polach idzie dalej przed siebie. Pionek nigdy nie zawraca. Kierunek zostaje między turami.

## Kategorie na planszy

| Kategoria | Karta | Czas | Punkty za hasło | Max |
|---|---|---|---|---|
| Kalambury | Party Time – pokazywanie | 60 s | 3 pkt | 24 pkt (8 haseł) |
| Tabu | Party Time – tabu (8 haseł na karcie) | 45 s | 2 pkt | 16 pkt (8 haseł) |
| Znane osoby | Party Time – znane osoby | 60 s | 4 pkt | 32 pkt (8 haseł) |

### Pub quiz

1. Pionek staje na polu Pub quiz. Na ekranie pojawiają się przyciski z kategoriami pytań.
2. Drużyna wybiera kategorię (kliknięcie albo cyfra 1–9).
3. MG czyta drużynie 5 pytań z tej kategorii ręcznie, poza grą.
4. MG klika liczbę poprawnych odpowiedzi (0–5) albo wciska cyfrę. Za każdą poprawną odpowiedź drużyna dostaje 5 pkt, max 25 pkt.

Kategorie pytań wpisuje się w Unity: `Assets/_Game/Config/GameConfig` → Inspector → **Category Rules** → element `pubQuiz` → lista **Topics**.

### Hitster

1. Pionek staje na polu Hitster. Na ekranie pojawia się 5 kwadratów z losowymi, różnymi latami z zakresu 1950–2025, ułożonymi chronologicznie od lewej do prawej.
2. MG puszcza piosenkę ręcznie, poza grą. Drużyna wskazuje, między którymi latami powstała.
3. Jeśli drużyna ma rację, MG wpisuje rok piosenki i zatwierdza (**DOBRZE** albo Enter). Gra wstawia nowy kwadrat w odpowiednie miejsce osi, wyróżniony na złoto.
4. Jeśli drużyna się myli, MG klika **ŹLE** i rok nie trafia na oś.
5. Gra trwa 5 piosenek, więc na osi może być najwyżej 10 kwadratów. Za każdą dobrą odpowiedź drużyna dostaje 4 pkt, max 20 pkt.

Zakres lat, liczbę piosenek i punkty zmienisz w `GameConfig` → **Hitster**.

### Film

1. Pionek staje na polu Film. Drużyna podaje minutę i sekundę filmu.
2. MG pokazuje klatkę z tego momentu, poza grą, a drużyna zgaduje tytuł.
3. Gra się 2 filmy. Za każdy poprawny tytuł jest 15 pkt, max 30 pkt.
4. MG klika wynik: 0, 15 albo 30 pkt (z klawiatury cyfra 0–2, czyli liczba odgadniętych filmów).

### Wyzwanie

1. Gra losuje wyzwanie z listy i pokazuje je na ekranie.
2. Drużyna może wymienić wyzwanie na inne, pijąc kieliszek (**WYMIEŃ** albo R). Wymieniać można wielokrotnie.
3. MG klika **PODOŁALI** (T): +20 żetonów, albo **NIE** (N): −20 żetonów. Żetony nie spadną poniżej 0.

Listę wyzwań i liczbę punktów zmienisz w `GameConfig` → **Challenge**.

### Kasyno

Na planszy stoją 3 kasyna, po jednym na każdej bocznej odnodze (pola 72, 85 i 94). Żeby do nich dojść, trzeba na rozwidleniu wybrać odnogę z kasynem.

1. Gdy pionek przechodzi przez pole kasyna albo na nim staje, drużyna decyduje: **wchodzimy** albo **idziemy dalej** (klawisze T / N albo przyciski na telefonie).
2. Po wejściu pionek zostaje na polu kasyna, a reszta oczek przepada. Kategorii tego pola się nie gra.
3. Drużyna gra w Black Jacka albo Pokera przy stole, obstawiając swoje żetony.
4. MG wpisuje, ile drużyna zyskała, albo z minusem, ile straciła (np. `30` albo `-20`), i zatwierdza (**ZATWIERDŹ** albo Enter). Żetony nie spadną poniżej 0.
5. Drużyna bez żetonów nie może wejść, kasyno jest wtedy pomijane.

### Sklep

Na głównej pętli stoją 4 sklepy (pola 13, 27, 45 i 63), podpisane na ziemi „Sklep Pana Wiesia”. Przy każdym stoi sklepikarz (Pan Wiesiu).

1. Gdy pionek przechodzi przez pole sklepu albo na nim staje, sklepikarz rzuca tekstem, a drużyna decyduje: **wchodzimy** albo **idziemy dalej** (T / N albo telefon).
2. Po wejściu pionek zostaje przy sklepie, reszta oczek przepada, kategorii pola się nie gra. Sklepikarz wita drużynę.
3. W sklepie drużyna kupuje przedmioty za żetony (przyciski **KUP** na ekranie, klawisze 1–4 albo telefon). W jednej wizycie można kupić kilka.
4. **Wyjdź ze sklepu** (Spacja albo telefon): sklepikarz żegna drużynę i tura przechodzi dalej.

### Przedmioty

| Przedmiot | Cena | Na kogo | Działanie |
|---|---|---|---|
| Gówno | 10 | przeciwnik | przez 3 tury rusza się o 1 pole mniej, niż wyrzuci (z 1 oczka robi się 0) |
| Dzik | 20 | wy | przez 3 tury ruszacie się o 1 pole więcej, niż wyrzucicie |
| Brzezin | 30 | przeciwnik | przy najbliższym wylądowaniu na polu gra Kalambury (pokazywanie), niezależnie od pola |
| Kac Morderca | 100 | przeciwnik | przez 2 tury rusza się tylko o 1 pole (ważniejsze niż Gówno i Dzik) |

- Kupione przedmioty trafiają do **Skrzynki** drużyny (przycisk ze skrzynką obok mapy na telefonie, z licznikiem).
- Przedmiotu używa się w swojej turze, **przed rzutem kostką**. Na przeciwnika wybiera się drużynę na telefonie.
- „Tura” efektu to jeden rzut drużyny, na którą działa. Ten sam przedmiot użyty drugi raz dodaje tury. Gówno i Dzik naraz się znoszą.
- Na ekranie przy drużynach widać liczbę przedmiotów i co na nie działa. Po rzucie pojawia się np. „Wyrzucone 4 → 3 pola (Gówno −1)”.
- Ceny zmienisz w menu → **USTAWIENIA** → Punktacja → „Sklep — ceny przedmiotów”. Nazwy, opisy, długość działania i kategorię Brzezina (`forcedCategoryId`) w `GameConfig` → **Shop Items**.

Imię sklepikarza, napis przy sklepie (`shopSignText`), jego teksty (przy przejściu, wejściu, zakupie i wyjściu) oraz czas wyświetlania dymka zmienisz w `GameConfig` → **Shop**. Tekst losuje się z puli przy każdej akcji.

### Znak zapytania (?)

Pole ze znakiem zapytania losuje jedną z przypisanych kategorii, na razie tylko Wyzwanie. Na ekranie widać, co wypadło, i tura toczy się dalej według zasad tej kategorii. Listę kategorii do losowania zmienisz w `GameConfig` → **Question Mark Tile**.

### Przebieg tury w Kalamburach, Tabu i Znanych osobach

1. Pionek staje na polu kategorii. Na ekranie widać kategorię i punktację.
2. Drużyna losuje kartę Party Time z tej kategorii.
3. Gdy drużyna jest gotowa, mistrz gry klika **START** (albo Spacja / Enter) i rusza odliczanie.
4. Po upływie czasu runda się kończy. Jeśli drużyna odgadnie wszystkie hasła wcześniej, MG może zakończyć czas klawiszem Enter.
5. MG klika liczbę odgadniętych haseł (0–8) albo wciska cyfrę. Drużyna dostaje *liczba haseł × punkty za hasło*.

## Kategorie wspólne (między rundami)

Po ruchu wszystkich drużyn losują się 2 z kategorii: Kto więcej, Familiada, Piosenki, Black Jack, Poker, Aktorzy, Reżyserzy, The Floor. Black Jack i Poker nigdy nie wypadają razem w jednym wyborze (lista takich kategorii: `GameConfig` → `commonExclusiveIds`). Wybiera drużyna z najmniejszą liczbą żetonów. Przy remisie wybiera ta, której pionek jest najbliżej startu, a przy dalszym remisie losowo. Kategoria z poprzedniej rundy nie wypada w losowaniu.

### Kto więcej

1. Gra losuje kategorię, np. Marki aut (bez powtórki z poprzedniego razu).
2. Drużyny licytują się przy stole, która wymieni więcej rzeczy z tej kategorii w 30 sekund.
3. MG wybiera drużynę, która wygrała licytację i wymienia (kliknięcie albo 1–4), a potem klika **START** (Spacja).
4. Po 30 sekundach (albo wcześniej, Enter) MG klika **WYKONALI** (T): +30 żetonów, albo **NIE** (N): −30 żetonów dla tej drużyny.
5. Spacja przechodzi do następnej rundy.

Kategorie, czas i punkty zmienisz w `GameConfig` → **Kto więcej (common)**.

### Familiada

1. MG prowadzi Familiadę poza grą. Jest 5 odpowiedzi, każda warta 10 pkt.
2. Drużyna, która wygra, bierze wszystkie punkty z rundy, niezależnie od tego, kto odpowiadał.
3. MG wybiera w grze zwycięską drużynę (kliknięcie albo 1–4) i liczbę punktów: 0–50 (kliknięcie albo cyfra 0–5 = liczba odpowiedzi).
4. Spacja przechodzi do następnej rundy.

Punkty i liczbę odpowiedzi zmienisz w `GameConfig` → **Common Award Rules**.

### Piosenki

1. MG puszcza piosenkę poza grą. Drużyny zgłaszają się, żeby podać tytuł i wykonawcę.
2. MG klika drużynę, która zgadła (albo 1–4), albo **NIKT** (0). Ta drużyna dostaje 10 pkt.
3. Gra się 4 piosenki. Punkty może zdobyć każda drużyna, max 40 pkt dla jednej.
4. Po 4 piosenkach Spacja przechodzi do następnej rundy.

Liczbę piosenek i punkty zmienisz w `GameConfig` → **Common Items Rules**.

### Black Jack i Poker (między rundami)

1. Drużyny grają w Black Jacka (1–3 rundy) albo w Pokera przy stole, obstawiając swoje punkty.
2. MG klika drużynę, wpisuje zysk albo stratę (z minusem) i zatwierdza. Można wpisać wynik dla kilku drużyn po kolei.
3. **ZAKOŃCZ RUNDĘ** przechodzi do następnej rundy.

### Aktorzy, Reżyserzy, The Floor

**The Floor:** po wybraniu The Floor ta sama drużyna (najmniej żetonów) wybiera 1 z 2 losowych kategorii: E-sportowcy, Gry, Aktorzy, Bajki, Miasta, Wiedźmin (na telefonie, kliknięciem albo cyfrą). Potem drużyny na zmianę wymieniają rzeczy z tej kategorii, a MG klika zwycięzcę. Listę kategorii zmienisz w `GameConfig` → **Floor Topics**.


1. MG prowadzi rundę poza grą.
2. MG klika drużynę, która dostaje 40 pkt (albo 1–4), albo **NIKT** (0).
3. Spacja przechodzi do następnej rundy.

Punkty zmienisz w `GameConfig` → **Common Award Rules**.

