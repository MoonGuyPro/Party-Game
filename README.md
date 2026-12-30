# Party Game — prototyp

Projekt Unity: `Party Game/` (Unity 6000.3.6f1, URP). Specyfikacja: „Gra imprezowa — specyfikacja dla Unity”.

## Uruchomienie
Otwórz scenę `Assets/_Game/Scenes/Board.unity` i wciśnij Play.
Na starcie jest menu: **START** (od razu zaczyna grę na 2 drużyny), **USTAWIENIA** i **WYJŚCIE**. Esc wraca do menu głównego.

**Ustawienia** mają dwie zakładki:
- **Punktacja**: punkty, liczba pytań i czas dla każdej kategorii (także wspólnych). Przy nazwie kategorii widać maksimum punktów.
- **Plansza**: jaki procent pól ma mieć każda kategoria i ile to pól. Start się nie liczy. Suma musi wynosić 100%
  (przycisk „Wyrównaj do 100%”). Po zapisaniu plansza układa się od nowa.

**Domyślne** przywraca wartości z `GameConfig` i z pliku planszy. Zapisane ustawienia są w pliku `settings.json`
w folderze danych gry (`%USERPROFILE%\AppData\LocalLow\DefaultCompany\Party Game`); jego usunięcie też przywraca domyślne.
Menu nie zmienia pliku `GameConfig.asset`.

| Klawisz | Działanie |
|---|---|
| **Spacja** | rzut kostką; po wyniku — następna drużyna |
| **Strzałki** | wybór ścieżki na rozwidleniu (strzałka nad polem pokazuje, którą wcisnąć) |
| **T / Enter**, **N / Esc** | kup koronę / nie kupuj |
| **0–5** | (mistrz gry, tymczasowo) ile poprawnych odpowiedzi w kategorii → ×10 żetonów |
| **+ / −** | (mistrz gry) korekta żetonów aktywnej drużyny o 10 |
| **W A S D** | przesuwanie kamery po mapie (Shift — szybciej) |
| **F** | powrót kamery do pionka |
| **Scroll myszy** | przybliżanie / oddalanie |
| **Tab** | widok całej planszy / kamera za pionkiem, przywraca bazowy zoom |
| **X** | użyj przedmiotu Wymiana po wylądowaniu na polu |
| **Q** | pokaż / schowaj panel z kodami QR dla telefonów |
| **~** | konsola debug: nazwa kategorii odpala ją od razu (`familiada`, `familiada 5` = pytanie nr 5, `aktorzy` = The Floor z tą kategorią, `kalambury`, `kasyno`…), liczba rusza pionek o tyle pól; Enter wykonuje, ~ lub Esc zamyka |

Zasady kategorii i punktacji: [docs/Zasady.md](docs/Zasady.md).

## Telefony
- Po starcie gry na środku ekranu jest panel z kodem QR dla każdej drużyny. Drużyna skanuje swój kod i w przeglądarce
  telefonu otwiera się kontroler (bez instalowania aplikacji). Pod kodem widać, czy telefon jest połączony. **Q** chowa panel.
- Z telefonu drużyna w swojej turze: rzuca kostką (**RZUĆ**), wybiera drogę na rozwidleniu (strzałka i kolor pola jak na ekranie)
  i decyduje o kupnie korony oraz wejściu do kasyna i sklepu. W sklepie kupuje przedmioty, a w **Skrzynce** (przycisk obok mapy)
  używa ich przed rzutem kostką.
- Przycisk mapy w górnym pasku telefonu otwiera aktualną mapę: wszystkie pola z kategoriami, pionki drużyn (własny pulsuje),
  koronę i kasyna. Mapę można przybliżać dwoma palcami i przesuwać; „Mój pionek” przybliża do własnego pionka. Po rundzie drużyna, która wybiera kategorię wspólną, robi to na swoim telefonie. Poza swoją turą widzi, kto teraz gra. Klawiatura dalej działa jako sterowanie mistrza gry.
- Komputer i telefony muszą być w tej samej sieci Wi-Fi. Przy pierwszym uruchomieniu Windows może zapytać o dostęp do sieci:
  trzeba zezwolić (sieć prywatna). Jeśli sieć Wi-Fi jest oznaczona w Windows jako publiczna, zapora może blokować telefony.
- Ustawienia w `GameConfig` → **Phones**: `phonesEnabled`, `phonePort` (domyślnie 8080), `phoneHostOverride`
  (ręczny adres IP komputera, gdy wykryty jest zły; puste = automatycznie).
- Strona kontrolera: `Assets/StreamingAssets/Phone/index.html`, serwer: `PhoneServer.cs`, kody QR: `QrCode.cs`.

## Plansza
- 101 pól: pętla główna + 3 odnogi (skrót przez środek, trasa zachodnia, pętla widokowa), rozwidlenia na polach 8, 30, 34, 40, 56 i 66.
- Ruch w obie strony: na starcie gry drużyna wybiera kierunek, a na każdym rozwidleniu wybiera dowolną drogę oprócz tej, z której przyszła. Pionek nie zawraca.
- 7 rodzajów pól (6 kategorii i pole ?) + start. 3 kasyna przy polach 72, 85 i 94 (boczne odnogi). 4 sklepy przy polach 13, 27, 45 i 63 (główna pętla).
- 7 cokołów na koronę (złota obręcz ze słupkami). Na jednym z nich unosi się korona ze snopem światła.
- Kształt planszy (pola, drogi, cokoły, kasyna, sklepy) jest w `Assets/StreamingAssets/Content/board.json`, generowany przez `tools/generate_board.py`.
- Kategorie na polach gra rozkłada sama przy starcie (`GameSettings.AssignTileTypes`): każda kategoria jest rozłożona równo wzdłuż dróg,
  ta sama kategoria wypada zwykle co 5–7 pól, nigdy na sąsiednich polach. Ten sam układ przy tych samych proporcjach.

## Korona i żetony
- Każda drużyna zaczyna z 50 żetonami (spec). Korona kosztuje 150 (menu → USTAWIENIA → Korona).
- Koronę można kupić **przechodząc** przez jej pole, nie trzeba wyrzucić dokładnej liczby oczek
  (spec [PROPOZYCJA], jak kielich w Pummel Party). Wyłącza to `buyCrownWhenPassing` w GameConfig.
- Po zakupie korona przelatuje na losowy cokół oddalony o co najmniej 8 pól (w dowolną stronę) od kupującego.
- Liczby (start, cena, żetony za odpowiedź, odległość) są w `Assets/_Game/Config/GameConfig.asset`.

## Pliki
| Plik | Rola |
|---|---|
| `TurnManager.cs` | Maszyna stanów tury: WaitingForRoll → Rolling → Moving ⇄ ChoosingPath / CrownOffer → Landed → Settled. |
| `Board.cs`, `BoardData.cs` | Budowa planszy z JSON, cokoły, kładki, wyspa i dekoracje. |
| `Crown.cs` | Korona: model, światło, przelot na nowy cokół. |
| `CameraRig.cs` | Kamera za aktywnym pionkiem, podgląd nowej korony, widok całości. |
| `Pawn.cs`, `Mats.cs` | Pionki i materiały. |
| `KeyboardController.cs` | Sterowanie z klawiatury (mistrz gry). |
| `Roulette.cs`, `RouletteView.cs` | Ruletka: zakłady i wypłaty, koło i stół na głównym ekranie. |
| `Familiada.cs`, `FamiliadaView.cs`, `FamiliadaQuestions.cs` | Familiada: przebieg i sprawdzanie odpowiedzi, tablica na ekranie, pytania. |
| `DebugConsole.cs` | Konsola debug (~); komendy obsługuje `TurnManager.DebugCommand`. |
| `TimelineQuiz.cs`, `QuizView.cs` | Quiz 2026: oś czasu ze zdjęciami i ekran. |
| `PhotoCache.cs` | Wczytywanie zdjęć z dysku (The Floor, Quiz 2026). |
| `FloorDuel.cs`, `FloorView.cs` | The Floor na zdjęciach: zegary drużyn i ekran. |
| `TileIcons.cs` | Rysunki kategorii na polach (rysowane w kodzie, też na mapie w telefonie). |
| `PhoneServer.cs`, `QrCode.cs` | Serwer kontrolerów na telefony (HTTP + WebSocket w sieci Wi-Fi) i kody QR. |
| `HudView.cs` | HUD: tura, kostka, żetony i korony drużyn, propozycja kupna, wynik pola. |

## Założenia
- Komendy `RequestRoll`, `ChoosePath`, `BuyCrown`, `EndTurn` przyjmują numer drużyny i sprawdzają, czy to jej tura.
  `team = -1` oznacza hosta. Telefony wołają te same metody ze swoim numerem drużyny.
- Wpisywanie wyniku 0–5 przez mistrza gry jest tymczasowe. Docelowo wynik zwróci moduł kategorii (`ICategoryRound`).
- Pole korony liczy się jako zwykły krok. Kategoria tego pola gra się normalnie, jeśli pionek na nim skończy ruch.
