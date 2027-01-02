# Zasady gry

## Punkty

Punkty zdobyte w kategoriach to żetony drużyny: 1 pkt = 1 żeton. Za żetony drużyny kupują korony. **Wygrywa drużyna, która pierwsza ma 3 korony.**

Drużyna zaczyna z **50 żetonami**, a cena korony rośnie w trakcie gry: **pierwsza 150, druga 200, trzecia 250, czwarta i piąta po 300**. Cena jest **wspólna dla obu drużyn**: liczy się, ile koron kupiono w całej grze, a nie kto je kupił. Kradzież korony nie zmienia ceny. Ceny zmienisz w menu → **USTAWIENIA** → Punktacja → „Korony”, a liczbę koron potrzebnych do wygranej w `GameConfig` → **Crowns To Win**.

Gra kończy się od razu, gdy drużyna zdobędzie trzecią koronę (kupioną albo ukradzioną). Pojawia się ekran podsumowania ze statystykami i przyciskiem **NOWA GRA**. W konsoli (~) komenda `podsumowanie` pokazuje ten ekran z przykładowymi danymi, a `statystyki` z danymi trwającej gry. Część **Hazard** pokazuje osobno Black Jacka, Pokera i Ruletkę: bilans żetonów, gry wygrane–zremisowane–przegrane (W–R–P), najlepszą i najgorszą grę, a pod spodem **RAZEM**, czyli ile drużyna jest na plusie albo minusie. Liczą się rundy wspólne i kasyno.

| Za co | Punkty | Najwięcej |
|---|---|---|
| **Kalambury** | 7 za hasło | 56 |
| **Znane osoby** | 8 za hasło z karty Party Time, 5 za hasło losowane przez grę | 64 / 40 |
| **Quiz 2026** | 10 za dobrze ułożone zdjęcie | 30 |
| **Hitster** | 6 za piosenkę | 24 |
| **Film** | 12 za film | 24 |
| **Tabu** | 3 za hasło | 24 |
| **Pole „?”** | jak kategoria, którą wybiorą przeciwnicy | 64 |
| **Familiada** (wspólna) | 30 dla jednej drużyny | 30 |
| **The Floor** (wspólna) | 30 dla zwycięzcy | 30 |
| **Piosenki** (wspólna) | 9 za piosenkę | 36 |
| **Kto więcej** (wspólna) | +30 albo −30 | 30 |
| **Ruletka, Black Jack, Poker** (wspólne i w kasynie) | zależnie od stawki, można stracić | bez limitu |

## Karty fizyczne

Część kategorii korzysta z fizycznych kart z gry **Party Time**. Karty nie są częścią naszej gry: losujecie je fizycznie sami. Gra tylko odmierza czas i zapisuje punkty.

## Ustawienia w menu

Punkty, liczbę pytań i czasy każdej kategorii oraz procentowy udział kategorii na planszy zmienisz w grze: menu → **USTAWIENIA**. Domyślnie Quiz 2026 ma 22%, Kalambury, Znane osoby i Hitster po 17%, Tabu 15%, a Film 12%. Część tych pól zakrywa „?”, więc Quizu widać około 18. W zakładce **Kategorie** włączysz i wyłączysz każdą kategorię, także wspólną. Pola wyłączonej kategorii przejmują pozostałe. Wyłączony Black Jack, Poker albo Ruletka znika też z kasyna, a bez Kalamburów w sklepie nie ma Brzezina. W każdej grupie musi zostać co najmniej jedna kategoria. **Domyślnie wyłączone są The Floor, Pub quiz i Wyzwanie.** Wartości z menu mają pierwszeństwo przed `GameConfig`. Listy (tematy, wyzwania, kategorie wspólne) dalej edytuje się w `GameConfig`.

## Ruch

Pionki chodzą w obie strony. Na początku gry każda drużyna przy pierwszym rzucie wybiera kierunek ze startu. Na każdym rozwidleniu drużyna wybiera dowolną drogę oprócz tej, z której przyszła, a na zwykłych polach idzie dalej przed siebie. Na telefonie przy każdej drodze widać kategorię pola, na którym pionek się zatrzyma (przy drugim rozwidleniu po drodze: obie możliwości). Pionek nigdy nie zawraca. Kierunek zostaje między turami.

### Bez powtórek

Pytania w Familiadzie, zdjęcia w Quizie 2026 i The Floor, losowane hasła w Znanych osobach, filmy i tematy Kto więcej nie powtarzają się, dopóki nie przejdzie cała lista. Gra pamięta je także po wyłączeniu. W konsoli (~) `pytania` pokazuje, ile czego zostało, a `nowe pytania` przywraca wszystko do puli (np. po testach albo dla nowej ekipy).

## Kategorie na planszy

| Kategoria | Karta | Czas | Punkty za hasło | Max |
|---|---|---|---|---|
| Kalambury | Party Time – pokazywanie | 60 s | 7 pkt | 56 pkt (8 haseł) |
| Tabu | Party Time – tabu (8 haseł na karcie) | 45 s | 3 pkt | 24 pkt (8 haseł) |
| Znane osoby | Party Time – znane osoby albo hasła z gry | 60 s | 8 pkt (z gry 5 pkt) | 64 pkt (z gry 40 pkt) |

### Pub quiz

**Na razie wyłączony: nie ma go na planszy.** Można go odpalić tylko w konsoli (~, `pub quiz`). Żeby wrócił na pola, w `tools/generate_board.py` zmień przy `pubQuiz` `"off"` na `"category"`, dopisz mu liczbę pól w `TILE_COUNTS` (razem musi być 100) i uruchom skrypt.

1. Pionek staje na polu Pub quiz. Na ekranie pojawiają się przyciski z kategoriami pytań.
2. Drużyna wybiera kategorię (kliknięcie albo cyfra 1–9).
3. MG czyta drużynie 5 pytań z tej kategorii ręcznie, poza grą.
4. MG klika liczbę poprawnych odpowiedzi (0–5) albo wciska cyfrę. Za każdą poprawną odpowiedź drużyna dostaje 5 pkt, max 25 pkt.

Kategorie pytań wpisuje się w Unity: `Assets/_Game/Config/GameConfig` → Inspector → **Category Rules** → element `pubQuiz` → lista **Topics**.

### Hitster

Karty i piosenki obsługujecie sami przy stole, gra tylko liczy punkty.

1. Losujecie 5 kart Hitstera i układacie je według dat.
2. Losujecie 4 piosenki. MG puszcza je po kolei, a drużyna wskazuje, w którym miejscu między kartami powinna leżeć każda z nich.
3. Na koniec MG klika, ile piosenek drużyna ułożyła dobrze (0–4), albo wciska cyfrę: 6 pkt za piosenkę, max 24 pkt.

Punkty i liczbę piosenek zmienisz w menu → **USTAWIENIA** → Punktacja → Hitster.

### Quiz 2026

Gra tylko drużyna, która stanęła na polu. Układa na osi czasu wydarzenia z 2026 roku.

1. Gra losuje pierwsze zdjęcie. Nie trzeba go zgadywać, od niego zaczyna się oś czasu. Drużyna klika **START**.
2. Pojawia się kolejne zdjęcie z podpisem. Drużyna klika na telefonie **PRZED** albo **PO** (drugie kliknięcie zatwierdza).
3. Dobra odpowiedź: 10 pkt i zdjęcie trafia na oś. Następne zdjęcia ustawia się względem wszystkich odkrytych, więc miejsc do wyboru jest coraz więcej.
4. Zła odpowiedź: gra pokazuje miesiąc, zdjęcie odpada i nie ma za nie punktów (nic się też nie traci).
5. Drużyna dostaje tylko 3 zdjęcia do ułożenia, więc maksymalnie 30 pkt. Na koniec na osi pokazują się miesiące.

W jednej grze z każdego miesiąca jest najwyżej jedno zdjęcie. Zdjęcia nie powtarzają się, dopóki nie przejdą wszystkie. MG może klikać za drużynę: Spacja = dalej, cyfry = miejsce na osi.

Wydarzenia (podpis, miesiąc, plik) zmienisz w `GameConfig` → **Quiz Events**, a zdjęcia leżą w `Assets/StreamingAssets/Quiz2026/`. Punkty i liczbę zdjęć zmienisz w menu → **USTAWIENIA**. Miesiące w trakcie gry włącza **Quiz Show Months**.

### Film

1. Pionek staje na polu Film. Gra losuje 2 filmy albo bajki z tej samej platformy (Netflix, Prime Video, Disney+ albo HBO Max).
2. Tytuły i platforma pokazują się tylko na telefonie **drużyny przeciwnej**. To ona włącza filmy.
3. Drużyna zgadująca mówi, na której minucie i sekundzie zatrzymać film. Przeciwnicy zatrzymują go w tym miejscu, a drużyna zgaduje tytuł.
4. Tak samo z drugim filmem. MG klika, ile filmów drużyna zgadła (0–2): 12 pkt za film, max 24 pkt.
5. Po przyznaniu punktów tytuły pokazują się na ekranie.

Filmy nie powtarzają się, dopóki nie przejdzie cała lista. Gdy filmu nie ma już na platformie, przeciwnicy klikają na telefonie **Losuj inne**. Listę filmów i platform zmienisz w `GameConfig` → **Films** (dostępność w Polsce sprawdzona 23.12.2026).

### Wyzwanie

**Na razie wyłączone: nie wypada w grze.** Można je odpalić tylko w konsoli (~, `wyzwanie`).

1. Gra losuje wyzwanie z listy i pokazuje je na ekranie.
2. Drużyna może wymienić wyzwanie na inne, pijąc kieliszek (**WYMIEŃ** albo R). Wymieniać można wielokrotnie.
3. MG klika **PODOŁALI** (T): +20 żetonów, albo **NIE** (N): −20 żetonów. Żetony nie spadną poniżej 0.

Listę wyzwań i liczbę punktów zmienisz w `GameConfig` → **Challenge**.

### Kasyno

Na planszy stoją 3 kasyna, po jednym na każdej bocznej odnodze (pola 72, 85 i 94). Żeby do nich dojść, trzeba na rozwidleniu wybrać odnogę z kasynem.

1. Gdy pionek przechodzi przez pole kasyna albo na nim staje, drużyna decyduje: **wchodzimy** albo **idziemy dalej** (klawisze T / N albo przyciski na telefonie).
2. Po wejściu pionek zostaje na polu kasyna, a reszta oczek przepada. Kategorii tego pola się nie gra.
3. Drużyna wybiera grę: **Ruletka**, **Black Jack** albo **Poker** (kliknięcie, cyfra albo telefon). W ruletkę gra na telefonie (zasady niżej, w kategoriach wspólnych), a w Black Jacka i Pokera przy stole, obstawiając swoje żetony. Listę gier zmienisz w `GameConfig` → **Casino Game Ids**.
4. MG wpisuje, ile drużyna zyskała, albo z minusem, ile straciła (np. `30` albo `-20`), i zatwierdza (**ZATWIERDŹ** albo Enter). Żetony nie spadną poniżej 0.
5. Drużyna bez żetonów nie może wejść, kasyno jest wtedy pomijane.

### Sklep

Na głównej pętli stoją 4 sklepy (pola 13, 27, 45 i 63), podpisane na ziemi „Sklep Pana Wiesia”. Przy każdym stoi sklepikarz (Pan Wiesiu).

1. Gdy pionek przechodzi przez pole sklepu albo na nim staje, sklepikarz rzuca tekstem, a drużyna decyduje: **wchodzimy** albo **idziemy dalej** (T / N albo telefon).
2. Po wejściu pionek zostaje przy sklepie, reszta oczek przepada, kategorii pola się nie gra. Sklepikarz wita drużynę.
3. W sklepie drużyna kupuje przedmioty za żetony (przyciski **KUP** na ekranie, klawisze 1–9 albo telefon). W jednej wizycie można kupić kilka.
4. **Wyjdź ze sklepu** (Spacja albo telefon): sklepikarz żegna drużynę i tura przechodzi dalej.

### Przedmioty

| Przedmiot | Cena | Na kogo | Działanie |
|---|---|---|---|
| Gówno | 20 | przeciwnik | przez 3 tury rusza się o 1 pole mniej, niż wyrzuci (z 1 oczka robi się 0) |
| Dzik | 30 | wy | przez 3 tury ruszacie się o 1 pole więcej, niż wyrzucicie |
| Brzezin | 30 | przeciwnik | przy najbliższym wylądowaniu na polu gra Kalambury (pokazywanie), niezależnie od pola |
| Kac Morderca | 100 | przeciwnik | przez 2 tury rusza się tylko o 1 pole (ważniejsze niż Gówno i Dzik) |
| Wymiana | 10 | wy | po wylądowaniu na polu zamienia kategorię na inną, losową |
| Zamiana miejscami | 100 | przeciwnik | wasze pionki zamieniają się miejscami, potem normalnie rzucacie kostką |
| Płaszcz Cygana | 50 | przeciwnik | **na 3 użycia** (udane albo nie): 40 żetonów przeciwnika przechodzi do was, gdy przechodzicie obok niego |
| Złodziej korony | 200 | przeciwnik | **jednorazowy**: kradzież 1 korony, gdy przechodzicie obok przeciwnika |
| Po angielsku | 20 | przeciwnik | w kategorii, którą ma zacząć, mówi tylko po angielsku; start zablokowany na 10 s |

- Kupione przedmioty trafiają do **Skrzynki** drużyny (przycisk ze skrzynką obok mapy na telefonie, z licznikiem).
- Przedmiotu używa się w swojej turze, **przed rzutem kostką** (wyjątki: Wymiana, kradzieże i Po angielsku). Na przeciwnika wybiera się drużynę na telefonie.
- **Wymiany** używa się po wylądowaniu, zanim drużyna zacznie grać (przed startem czasu, przed wpisaniem wyniku w Hitsterze, przed START w Quizie 2026, przed wynikiem w Filmie, wtedy filmy przepadają). Przycisk jest na telefonie i na ekranie (klawisz X). Losuje się spośród kategorii, które są na planszy, oprócz obecnej. Działa też na kategorię z pola „?” i na Kalambury po Brzezinie, ale nie w kasynie, sklepie ani w rundzie wspólnej. Mając kilka sztuk, można wymieniać kilka razy.
- **Kradzież (Płaszcz Cygana, Złodziej korony):** gdy pionek wejdzie na pole, na którym stoi przeciwnik (także na koniec ruchu), zatrzymuje się obok niego, a na telefonie pojawia się wybór: kraść albo iść dalej. Przy próbie kradzieży obie drużyny rzucają kośćmi i złodzieje muszą wygrać z drużyną, którą okradają. MG klika, czy się udało (**T** / **N** albo przyciski), i pionek idzie dalej tyle pól, ile mu zostało. Złodziej korony zużywa się także po nieudanej próbie. Płaszcz Cygana działa 3 razy, a nieudana próba też się liczy. Rezygnacja z kradzieży nie zabiera użycia. Następny można kupić dopiero po zużyciu poprzedniego. Liczbę użyć zmienisz w menu → **USTAWIENIA** → Punktacja → „Sklep — ceny przedmiotów”. Przy jednym spotkaniu można spróbować raz. Gdy przeciwnik nie ma żetonów albo koron, gra nie proponuje kradzieży. Jeśli ma mniej żetonów, niż kradnie Płaszcz Cygana, traci wszystkie.
- **Zamiana miejscami** nie uruchamia pola, na które trafia pionek. Każdy pionek idzie dalej w tę stronę, w którą szedł ten, którego miejsce zajął. Nie można jej użyć, gdy obie drużyny stoją na tym samym polu.
- **Po angielsku** można rzucić **w dowolnym momencie**, także w turze przeciwnika, dopóki nie zaczął on swojej kategorii. Jeśli przeciwnik stoi już na kategorii, działa od razu. Jeśli nie, czeka na jego najbliższą kategorię z planszy (każdą, bez sklepu, kasyna i rund wspólnych). Na ekranie pojawia się wtedy duży komunikat i przez **10 sekund** nie da się wystartować (w Filmie i Hitsterze: wpisać wyniku). W tej kategorii drużyna mówi tylko po angielsku, także gdy użyje Wymiany. Na jedną kategorię działa jeden taki przedmiot. Czas blokady zmienisz w `GameConfig` → **English Lock Seconds**.
- „Tura” efektu to jeden rzut drużyny, na którą działa. Ten sam przedmiot użyty drugi raz dodaje tury. Gówno i Dzik naraz się znoszą.
- Na ekranie przy drużynach widać liczbę przedmiotów i co na nie działa. Po rzucie pojawia się np. „Wyrzucone 4 → 3 pola (Gówno −1)”.
- Ceny zmienisz w menu → **USTAWIENIA** → Punktacja → „Sklep — ceny przedmiotów”. Nazwy, opisy, długość działania i kategorię Brzezina (`forcedCategoryId`) w `GameConfig` → **Shop Items**.

Imię sklepikarza, napis przy sklepie (`shopSignText`), jego teksty (przy przejściu, wejściu, zakupie i wyjściu) oraz czas wyświetlania dymka zmienisz w `GameConfig` → **Shop**. Tekst losuje się z puli przy każdej akcji.

### Rozstawienie pól

Kategorie losują się na polach od nowa przy każdym uruchomieniu gry i po **NOWA GRA**. Na starcie i na każdym rozwidleniu ta sama liczba kroków w różne strony prowadzi do różnych kategorii (do 7 kroków, czyli szóstka z Dzikiem). Takie same pola nie stoją też obok siebie. Ile jest pól każdej kategorii, zmienisz w menu → **USTAWIENIA**.

### Znak zapytania (?)

Na planszy jest zawsze **20 pól „?”**:

- wszystkie pola do 5 pól od cokołu z koroną (w każdą stronę, także na odnogach),
- reszta w losowych miejscach planszy, tak żeby razem było 20.

Pola oddalone od korony o 6 i 7 nigdy nie są „?”, więc te przy koronie wyraźnie się odcinają. Gdy korona przeleci na inny cokół, „?” losują się od nowa, a pozostałe pola odzyskują swoje kategorie. Start się nie zmienia. Liczby zmienisz w `GameConfig` → **Crown** (Crown Mystery Distance, Crown Mystery Gap, Mystery Tiles).

Gdy drużyna stanie na „?”, kategorię wybiera jej **drużyna przeciwna na swoim telefonie**, spośród wszystkich kategorii z planszy. MG może wybrać za nią na ekranie (kliknięcie albo cyfra). Potem tura toczy się dalej według zasad tej kategorii, a gra ją drużyna, która stanęła na polu. Po wyborze może jeszcze użyć Wymiany. Jeśli działa na nią Brzezin, gra Kalambury i wyboru nie ma.

### Przebieg tury w Kalamburach, Tabu i Znanych osobach

1. Pionek staje na polu kategorii. Na ekranie widać kategorię i punktację.
2. Drużyna losuje kartę Party Time z tej kategorii.
3. Gdy drużyna jest gotowa, mistrz gry klika **START** (albo Spacja / Enter) i rusza odliczanie.
4. Po upływie czasu runda się kończy. Jeśli drużyna odgadnie wszystkie hasła wcześniej, MG może zakończyć czas klawiszem Enter.
5. MG klika liczbę odgadniętych haseł (0–8) albo wciska cyfrę. Drużyna dostaje *liczba haseł × punkty za hasło*.

**Znane osoby — skąd hasła:** drużyna najpierw wybiera (na telefonie, kliknięciem albo cyfrą 1 / 2):

- **Losowane hasła (5 pkt za hasło):** wybiera je na telefonie osoba, która tłumaczy. Od razu widzi na nim 8 wylosowanych haseł i może je spokojnie przeczytać. Czas rusza dopiero po **START** na telefonie (albo Spacja MG). Na innych telefonach i na ekranie haseł nie widać. Jeśli hasła wybrał MG na ekranie, osoba tłumacząca klika na telefonie **Tłumaczę ja, pokaż tutaj**. Hasła nie powtarzają się, dopóki nie wypadną wszystkie z listy.
- **Karta Party Time (8 pkt za hasło):** jak wyżej, z kartą i przyciskiem START.

Po czasie MG w obu przypadkach wpisuje liczbę odgadniętych haseł. Listę haseł zmienisz w `GameConfig` → **Drawn Words**.

### Koniec tury

Wynik tury widać przez 5 sekund, potem gra sama przechodzi do następnej drużyny. Spacja przechodzi od razu, a korekta żetonów (+/−) liczy 5 sekund od nowa. Czas zmienisz w `GameConfig` → **Turn End Seconds** (0 = czekaj na MG).

## Kategorie wspólne (między rundami)

Po ruchu wszystkich drużyn losują się 3 z włączonych kategorii: Kto więcej, Familiada, Piosenki, Black Jack, Poker, The Floor, Ruletka. Z gier hazardowych (Black Jack, Poker, Ruletka) w jednym wyborze jest najwyżej jedna, a może nie być żadnej (lista takich kategorii: `GameConfig` → `commonExclusiveIds`). Wybiera drużyna z najmniejszą liczbą żetonów. Przy remisie wybiera ta, której pionek jest najbliżej startu, a przy dalszym remisie losowo. Kategoria z poprzedniej rundy nie wypada w losowaniu.

### Kto więcej

1. Gra losuje kategorię, np. Marki aut (bez powtórki z poprzedniego razu).
2. Drużyny licytują się przy stole, która wymieni więcej rzeczy z tej kategorii w 30 sekund.
3. MG wybiera drużynę, która wygrała licytację i wymienia (kliknięcie albo 1–2), a potem klika **START** (Spacja).
4. Po 30 sekundach (albo wcześniej, Enter) MG klika **WYKONALI** (T): +30 żetonów, albo **NIE** (N): −30 żetonów dla tej drużyny.
5. Spacja przechodzi do następnej rundy.

Kategorie, czas i punkty zmienisz w `GameConfig` → **Kto więcej (common)**.

### Familiada

1. Gra losuje pytanie (bez powtórek, dopóki nie wyjdą wszystkie). Po kliknięciu **START** (Spacja) pytanie i zakryta tablica pokazują się na ekranie.
2. MG wybiera drużynę, która zaczyna (kliknięcie albo 1–2).
3. MG wpisuje odpowiedź drużyny i zatwierdza Enterem. Gra sama sprawdza, czy jest na tablicy. Nie przeszkadza jedna brakująca albo inna litera (w dłuższych słowach nawet 2–3), brak polskich znaków, błędy ortograficzne i inne końcówki. Zaliczane są też synonimy i podobne sformułowania, np. „dać sobie w mordę” za „Dać sobie po ryju”.
4. Dobra odpowiedź odsłania się na tablicy, zła daje błąd **X**. Powtórzenie odsłoniętej odpowiedzi nie jest błędem.
5. Trzy błędy eliminują drużynę i pytanie przechodzi na następną w kolejności, która też ma 3 błędy.
6. Pytanie kończy się, gdy odsłonięte są wszystkie odpowiedzi, odpadną wszystkie drużyny albo MG kliknie **Zakończ pytanie**. Nieodgadnięte odpowiedzi pokazują się na szaro.
7. MG wybiera jedną drużynę, która dostaje stałe 30 pkt (albo 0 = nikt), niezależnie od liczby odsłoniętych odpowiedzi.

Gdy gra źle oceni odpowiedź, MG klika **Cofnij błąd**, a potem zakrytą odpowiedź na tablicy, żeby ją uznać.

Tablica ma najwyżej 5 pól. Gdy pytanie ma więcej odpowiedzi („Cecha prawdziwego mężczyzny” ma 9), liczy się każda z nich i zajmuje kolejne wolne pole. Kliknięcie zakrytego pola uznaje wtedy ostatnią odrzuconą odpowiedź.

Pytania zmienisz w `GameConfig` → **Familiada Questions**. W polu **Also** są inne sformułowania, które też gra zalicza. Ogólne grupy synonimów (ryj = morda = twarz) są w `FamiliadaSynonyms.cs`. Liczbę błędów następnych drużyn (1 = jedna szansa, jak w telewizji) zmienisz w **Familiada Next Team Errors**, a punkty w menu → **USTAWIENIA** → Punktacja.

### Piosenki

1. MG skanuje kartę z Hitstera i puszcza piosenkę. Wygrywa drużyna, która pierwsza zgadnie tytuł (wykonawca nie jest potrzebny).
2. MG klika drużynę, która zgadła (albo 1–2), albo **NIKT** (0). Ta drużyna dostaje 9 pkt.
3. Gra się 4 karty. Punkty może zdobyć każda drużyna, max 36 pkt dla jednej.
4. Po 4 piosenkach Spacja przechodzi do następnej rundy.

Liczbę piosenek i punkty zmienisz w `GameConfig` → **Common Items Rules**.

### Black Jack i Poker (między rundami)

1. Drużyny grają w Black Jacka (1–3 rundy) albo w Pokera przy stole, obstawiając swoje punkty.
2. MG klika drużynę, wpisuje zysk albo stratę (z minusem) i zatwierdza. Można wpisać wynik dla kilku drużyn po kolei.
3. **ZAKOŃCZ RUNDĘ** przechodzi do następnej rundy.

### Ruletka (między rundami i w kasynie)

Ruletka europejska z numerami 0–36. Między rundami grają wszystkie drużyny, w kasynie tylko drużyna, która do niego weszła.

1. Każda drużyna obstawia na swoim telefonie: wybiera wysokość żetonu (1, 5, 10, 25, 50 albo reszta) i dotyka pola na stole. Zakładów może być dowolnie dużo, do wysokości posiadanych żetonów.
2. Zakłady na 2–6 numerów stawia się po przełączeniu na **Linie**, dotykając kropki między numerami.
3. **Gotowe** zatwierdza zakłady, a bez zakładów **Nie gramy** pomija losowanie. Do startu kulki można jeszcze kliknąć **Zmień zakłady**.
4. Kulka rusza, gdy wszystkie drużyny z żetonami są gotowe. MG może ją puścić wcześniej (Spacja albo **ZAKRĘĆ**).
5. Gra zabiera stawki i wypłaca wygrane. Spacja przechodzi dalej.

| Zakład | Wypłata |
|---|---|
| 1 numer | 35:1 |
| 2 numery | 17:1 |
| 3 numery | 11:1 |
| 4 numery | 8:1 |
| 6 numerów | 5:1 |
| tuzin, kolumna | 2:1 |
| czerwone / czarne, parzyste / nieparzyste, 1–18 / 19–36 | 1:1 |

Wygrany zakład oddaje też stawkę. Przy zerze przegrywają wszystkie zakłady, które go nie obejmują (kolory, tuziny itd.). Gdy żadna drużyna nie ma żetonów, ruletka nie wypada w losowaniu.

Liczbę losowań w jednej grze (domyślnie 1) zmienisz w menu → **USTAWIENIA** → Punktacja → Ruletka, a czas kręcenia w `GameConfig` → **Roulette Spin Seconds**.

### The Floor

Po wybraniu The Floor ta sama drużyna (najmniej żetonów) wybiera 1 z 2 losowych kategorii: Aktorzy, Postacie z bajek, YouTuberzy, Makijaż, Harry Potter, Rasy psów (na telefonie, kliknięciem albo cyfrą). Listę kategorii zmienisz w `GameConfig` → **Floor Topics**.

**Kategorie ze zdjęciami (wszystkie obecne):**

1. Zaczyna drużyna, która wybrała kategorię. MG klika **START** (Spacja) i pokazuje się pierwsze zdjęcie.
2. Każda drużyna ma własny zegar 30 sekund. Czas leci tylko tej, która zgaduje.
3. Gdy drużyna zgadnie, klika **ZGADLIŚMY** na telefonie (albo MG Spację). Jej czas staje, a przeciwnikom rusza z nowym zdjęciem. Przeciwnicy widzą na swoim telefonie poprawną odpowiedź do obecnego zdjęcia i sprawdzają, czy drużyna dobrze zgadła. Poprzednia odpowiedź pokazuje się też pod zdjęciem.
4. **PAS** (telefon albo P) pokazuje odpowiedź na 3 sekundy. Czas dalej leci, potem jest następne zdjęcie dla tej samej drużyny.
5. Zła odpowiedź nic nie kosztuje.
6. Przegrywa drużyna, której skończy się czas. Druga dostaje 30 pkt.

Zdjęcia leżą w `Assets/StreamingAssets/TheFloor/<nazwa kategorii>/`. Nazwa pliku (jpg albo png) to odpowiedź. Kategoria losuje się w grze, gdy ma co najmniej 3 zdjęcia. Czas zmienisz w menu → **USTAWIENIA** → Punktacja → The Floor. Źródła zdjęć: [Zdjecia.md](Zdjecia.md).

**Kategorie bez zdjęć:** drużyny na zmianę wymieniają rzeczy z tej kategorii.

1. MG prowadzi rundę poza grą.
2. MG klika drużynę, która dostaje 30 pkt (albo 1–2), albo **NIKT** (0).
3. Spacja przechodzi do następnej rundy.

Punkty zmienisz w `GameConfig` → **Common Award Rules**.

