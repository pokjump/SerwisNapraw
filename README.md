# SerwisNapraw 2.5

Aplikacja desktopowa (Windows Forms, C#) do obsługi serwisu naprawczego sprzętu elektronicznego - przyjmowanie zleceń, zarządzanie serwisantami, konfiguracja typów sprzętu, rozliczanie napraw oraz statystyki.

Projekt powstał pierwotnie jako zaliczenie na studiach. Od tamtej wersji został znacząco rozbudowany i utwardzony pod kątem realnego użycia (patrz sekcja [Co zmieniło się od wersji zaliczeniowej](#co-zmieniło-się-od-wersji-zaliczeniowej) poniżej).

## Główne funkcjonalności

* **Obsługa zleceń** - rejestracja nowych napraw z walidacją danych (NIP z sumą kontrolną, numer telefonu), obsługa klientów indywidualnych i firmowych, każde zlecenie ma unikalny numer w formacie `NNNN/rok`.
* **Workflow naprawy** - status W toku / Zakończone, rozliczanie kosztów (części + robocizna), weryfikacja wykonanych czynności, edycja zakończonych zleceń.
* **Potwierdzenia PDF** - po przyjęciu zlecenia i po jego zakończeniu aplikacja pyta, czy wygenerować i otworzyć potwierdzenie PDF dla klienta. W konfiguracji można opcjonalnie ustawić nazwę i telefon serwisu, które pojawią się w nagłówku dokumentu.
* **Podgląd w sieci lokalnej** - wbudowany serwer WWW udostępnia listę zleceń w przeglądarce każdemu urządzeniu w tej samej sieci LAN; można też dopisywać notatki do opisu zlecenia bezpośrednio z przeglądarki.
* **Zarządzanie personelem** - przypisywanie zadań do serwisantów na podstawie kwalifikacji i aktualnego obciążenia.
* **Dynamiczna konfiguracja** - dodawanie własnych typów sprzętu i typowych usterek dla każdego z nich, w całości definiowane przez użytkownika (aplikacja nie narzuca żadnych domyślnych typów/serwisantów).
* **Historia i wyszukiwanie** - przeszukiwanie bazy zleceń po modelu, danych klienta lub numerze seryjnym.
* **Moduł raportowy** - wykresy słupkowe (statystyki miesięczne) rysowane od podstaw przy użyciu GDI+, bez gotowych kontrolek wykresów, z eksportem do PNG.
* **Trwałość i bezpieczeństwo danych** - atomowy zapis do JSON, wykrywanie uszkodzenia bazy z automatyczną kopią, logowanie błędów do pliku.

## Technologie

* C# / .NET, Windows Forms
* `System.Text.Json` - persystencja danych (`baza.json`, `konfiguracja.json` w `%AppData%\SerwisNapraw`)
* `System.Drawing` (GDI+) - własny silnik renderujący wykresy
* `System.Net.Sockets` - własny, minimalny serwer HTTP dla podglądu sieciowego (bez zależności od `HttpListener`/http.sys, więc nie wymaga uprawnień administratora)
* [PDFsharp](https://www.pdfsharp.net/) (MIT) - generowanie potwierdzeń PDF

## Architektura

Ścisły podział odpowiedzialności: **Formularze** (widok) → **Kontrolery** → **Logika biznesowa** → **Modele**.

* `Formularze/` - okna WinForms, wyłącznie interakcja z użytkownikiem.
* `Kontrolery/` - pośredniczą między widokiem a logiką biznesową.
* `Logika/` - `ZarzadzanieSerwisem` (fasada i logika biznesowa), `KonfiguracjaSystemu` (typy sprzętu, usterki, serwisanci, dane serwisu), `ObslugaDanych` (odczyt/zapis JSON), `GeneratorPdf`, `SerwerWww`, `Ustawienia` (opcjonalny `ustawienia.ini`), `WykresRenderer`/`WykresPresenter` (silnik wykresów), `Logger`.
* `Modele/` - klasy danych (`Naprawa`, `Klient`, `Serwisant`, `Sprzet` i pochodne).

Komunikacja logiki z widokiem odbywa się przez zdarzenia (`ZglosKomunikat`, `ZglosBlad`, `ZadajPytanie`, `ZmianaDanych`...), co odseparowuje logikę biznesową od WinForms.

## Instalacja i uruchomienie

Najprościej pobrać gotową wersję z zakładki [Releases](../../releases):

* **Instalator** (`SerwisNapraw-Setup-vX.Y.exe`) - klasyczny kreator instalacji z opcją wyboru lokalizacji danych oraz włączenia/wyłączenia serwera WWW podglądu sieciowego.
* **Wersja standalone** (`SerwisNapraw-vX.Y-standalone.exe`) - pojedynczy plik .exe, nie wymaga instalacji ani zainstalowanego środowiska .NET, wystarczy pobrać i uruchomić.

Instalator i wersja standalone budowane są ze skryptu `Installer/SerwisNapraw.iss` (Inno Setup) i publikacji self-contained (`dotnet publish -r win-x64 --self-contained true -p:PublishSingleFile=true`).

### Budowanie ze źródeł

1. Sklonuj repozytorium.
2. Otwórz `SerwisNapraw.slnx` w Visual Studio (wymagany .NET SDK z obsługą Windows Forms).
3. Zbuduj i uruchom projekt (F5).

Przy pierwszym uruchomieniu aplikacja tworzy pliki danych w `%AppData%\SerwisNapraw`. Baza startuje pusta - typy sprzętu, typowe usterki i serwisantów definiuje się samodzielnie w oknie Konfiguracja.

Ścieżkę danych i to, czy ma się uruchamiać serwer WWW, można też nadpisać ręcznie, tworząc plik `ustawienia.ini` obok pliku .exe:

```ini
SciezkaDanych=D:\DaneSerwisu
SerwerWww=false
```

## Co zmieniło się od wersji zaliczeniowej

Wersja zaliczeniowa działała, ale miała problemy typowe dla projektu pisanego pod jeden przebieg na studiach: zapis danych nie był atomowy (przerwanie zapisu = utrata bazy), niestandardowe typy sprzętu potrafiły wywrócić serializację, konfiguracja (typy/usterki/serwisanci) znikała po każdym restarcie, brakowało logowania i globalnej obsługi wyjątków, a w statystykach był błąd liczący aktywne naprawy jako zakończone.

Zmiany wprowadzone od tamtej wersji:

**Utwardzenie i poprawki błędów**
- Atomowy zapis bazy danych (plik tymczasowy + podmiana) z kopią zapasową i wykrywaniem uszkodzenia pliku.
- Naprawiony błąd serializacji JSON dla niestandardowych typów sprzętu.
- Trwała konfiguracja - typy sprzętu, usterki i serwisanci zapisywani na dysku i wczytywani przy starcie.
- Globalna obsługa nieobsłużonych wyjątków oraz logowanie błędów do pliku.
- Poprawiona walidacja NIP (suma kontrolna) i numeru telefonu.
- Inteligentniejsze przypisywanie serwisanta do zlecenia (kwalifikacje + aktualne obciążenie zamiast pierwszego z listy).
- Naprawiony błąd w statystykach liczący aktywne naprawy jako zakończone.
- Usunięte wycieki uchwytów GDI w silniku wykresów oraz wycieki subskrypcji zdarzeń w oknach dialogowych.
- Pełne oznaczenia nullable, zestaw testów jednostkowych.

**Nowe funkcje**
- Edycja zakończonych zleceń.
- Podgląd zleceń w przeglądarce w sieci lokalnej, z możliwością dopisywania notatek do opisu.
- Generowanie potwierdzeń PDF (przyjęcie zlecenia i zakończenie naprawy) z automatycznym otwarciem pliku.
- Unikalny numer każdego zlecenia w formacie `NNNN/rok`.
- Usunięcie przykładowych/testowych danych (serwisanci, typy sprzętu, usterki) - aplikacja startuje pusta i jest w całości konfigurowana przez użytkownika.
- Opcjonalna konfiguracja danych serwisu (nazwa, telefon kontaktowy) widoczna w nagłówku PDF-ów.
- Instalator Windows (Inno Setup) z możliwością wyboru lokalizacji danych i włączenia/wyłączenia serwera WWW, oraz osobna wersja standalone (pojedynczy plik .exe, bez wymaganego .NET).
- Uporządkowana struktura repozytorium (płaska, bez zagnieżdżonych folderów), `.gitignore`, licencja.

## Licencja

Projekt jest dostępny na licencji MIT - zobacz plik [LICENSE](LICENSE).
