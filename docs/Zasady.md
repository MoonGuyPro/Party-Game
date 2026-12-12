# Zasady gry

## Punkty

Punkty zdobyte w kategoriach to żetony drużyny: 1 pkt = 1 żeton. Za żetony drużyny kupują korony.

## Karty fizyczne

Część kategorii korzysta z fizycznych kart z gry **Party Time**. Karty nie są częścią naszej gry: losujecie je fizycznie sami. Gra tylko odmierza czas i zapisuje punkty.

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

### Znak zapytania (?)

Pole ze znakiem zapytania losuje jedną z przypisanych kategorii, na razie Wyzwanie albo Gambling. Na ekranie widać, co wypadło, i tura toczy się dalej według zasad tej kategorii. Listę kategorii do losowania zmienisz w `GameConfig` → **Question Mark Tile**.

### Przebieg tury w Kalamburach, Tabu i Znanych osobach

1. Pionek staje na polu kategorii. Na ekranie widać kategorię i punktację.
2. Drużyna losuje kartę Party Time z tej kategorii.
3. Gdy drużyna jest gotowa, mistrz gry klika **START** (albo Spacja / Enter) i rusza odliczanie.
4. Po upływie czasu runda się kończy. Jeśli drużyna odgadnie wszystkie hasła wcześniej, MG może zakończyć czas klawiszem Enter.
5. MG klika liczbę odgadniętych haseł (0–8) albo wciska cyfrę. Drużyna dostaje *liczba haseł × punkty za hasło*.

## Kategorie wspólne (między rundami)

Po ruchu wszystkich drużyn losują się 2 z kategorii: Kto więcej, Familiada, Piosenki, Gambling, Aktorzy, Reżyserzy, Twórcy gier. Wybiera drużyna z najmniejszą liczbą żetonów. Przy remisie wybiera ta, której pionek jest najbliżej startu, a przy dalszym remisie losowo. Kategoria z poprzedniej rundy nie wypada w losowaniu.

Zasady tych kategorii: do ustalenia.

## Pozostałe kategorie

Wyzwanie (z pola ?): zasady do ustalenia.
