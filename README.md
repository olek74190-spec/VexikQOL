# VexikQOL

**Unofficial quality-of-life mod prototype for GILLA on Meta Quest.**

This source is shared for review by the GILLA team. The proposed features include a wrist timer,
an ore calculator, a local rank display, a visual comfort filter and optional OWO feedback.
The [mod entry point](QoL_Plugin/src/QoLMod.cs) and [event interface](QoL_Plugin/src/Abstractions/GameEvents.cs)
show where the HUD would receive data. No GILLA event adapter is included.

**Review status** — The prototype does not run inside GILLA. This project has no official
approval or affiliation with Play Gilla. The repository contains no game binaries or assets.

## O projekcie

VexikQOL to prototyp nieoficjalnego moda do GILLA na Meta Quest, udostępniony do oceny przez twórców gry.
Wersja **0.2.0** zawiera moduł C# dla MelonLoadera oraz aplikację Android napisaną w Kotlinie.

> **Stan projektu**
>
> Instalator kopiuje i sprawdza pliki. Uruchomienie HUD wymaga zgodnego środowiska w aplikacji Unity.
> W przypadku GILLA w wersji 515899 inicjalizacja LemonLoadera 0.6.5.1 kończyła się błędem
> `il2cpp_init`. Menu pod Y i reakcje OWO na zdarzenia w tej grze pozostają nieaktywne.

## Zawartość

| Ścieżka | Zastosowanie |
| --- | --- |
| [QoL_Plugin](QoL_Plugin) | Moduł .NET 8, panele Unity XR, rangi lokalne, kalkulator rud, zegar, filtr efektów i klient OWO |
| [Quest_Loader_App](Quest_Loader_App) | Instalator Android od API 29 z systemowym wyborem katalogu, ustawieniami OWO i sprawdzaniem stanu MelonLoadera |
| [Przygotuj_zaleznosci.ps1](Przygotuj_zaleznosci.ps1) | Pobranie i kontrola bibliotek do kompilacji |
| [Sprawdz_modul.ps1](Sprawdz_modul.ps1) | Testy metadanych DLL, przycisku Y, importu OWO i lokalnych rang |
| [Zbuduj_APK.cmd](Zbuduj_APK.cmd) | Kompilacja obu modułów, testy, Android Lint i porównanie kopii DLL w APK |

## Szybki start na Windows

Do kompilacji modułu potrzebujesz .NET SDK 8 i PowerShell 7.4 lub nowszego.
Do budowania APK potrzebujesz również JDK 17 oraz Android SDK z platformą 34 i Build-Tools 34.0.0.
Ustaw `JAVA_HOME` na katalog JDK oraz `ANDROID_HOME` na katalog SDK.
Repozytorium zawiera Gradle Wrapper 8.9. Pierwsze budowanie wymaga internetu.

W głównym katalogu projektu uruchom w PowerShellu

```powershell
.\Zbuduj_APK.cmd
```

Skrypt tworzy pliki `APK/VexikQOL_debug.apk` i
`QoL_Plugin/bin/Release/net8.0/QoL_Plugin.dll`.
Wariant debug korzysta z lokalnego podpisu debugowania.

### Sam moduł C#

```powershell
pwsh -NoProfile -File .\Przygotuj_zaleznosci.ps1
dotnet build VexikQOL.sln -c Release
pwsh -NoProfile -File .\Sprawdz_modul.ps1
```

Skrypt pobiera `melon_data.zip` z [wydania LemonLoader 0.6.5.1](https://github.com/LemonLoader/MelonLoader/releases/tag/0.6.5.1).
Sprawdza SHA-256 archiwum i trzech bibliotek .NET 8, a następnie zapisuje je w ignorowanym katalogu
`GameLibs`. Jeśli masz już archiwum tego wydania, dodaj do pierwszego polecenia
`-Archive .\melon_data.zip`. Skrypt zachowuje istniejące pliki o innych sumach kontrolnych.

### Wydanie Android

```powershell
.\Zbuduj_APK.cmd release
```

Bez własnego klucza powstaje `APK/VexikQOL_unsigned.apk`. Taki plik wymaga podpisu przed instalacją.
Aby podpisać wydanie, ustaw zmienne środowiskowe `QOL_KEYSTORE` na pełną ścieżkę do swojego magazynu kluczy
i `QOL_KEY_ALIAS` na nazwę klucza, po czym ponów komendę. Narzędzie `apksigner` poprosi o hasło.
Wynik znajdziesz w `APK/VexikQOL_release.apk`. Trzymaj magazyn kluczy poza repozytorium.

## Jak działa moduł

Punktem wejścia jest [QoLMod](QoL_Plugin/src/QoLMod.cs). Wtyczka odczytuje
`CommonUsages.secondaryButton` lewego kontrolera. Do obsługi danych aplikacji służą
[IGameDataProvider](QoL_Plugin/src/Abstractions/IGameDataProvider.cs) i
[GameEvents](QoL_Plugin/src/Abstractions/GameEvents.cs).
Do repozytorium dołączono przykładowy `MockGameProvider` oraz starszy `PluginBehaviour`.
Oba są wykluczone z kompilacji 0.2.0.

Domyślna kompilacja korzysta z referencji Unity z NuGet. Integracja z konkretną aplikacją IL2CPP
wymaga zgodnych bibliotek Unity i adaptera zdarzeń udostępnionego przez aplikację.
Testy lokalne sprawdzają logikę bez renderowania w VR, fizycznego kontrolera i kamizelki.

## Instalator i konfiguracja

W aplikacji **VexikQOL** wybierz obsługiwany pakiet, a następnie wskaż w systemowym oknie Androida
katalog `MelonLoader/<pakiet>`. Grant dostępu do całego katalogu pakietu pozwala zapisywać zarówno
`Mods`, jak i `UserData`. Przy wyborze samego `Mods` zapis ustawień w sąsiednim folderze wymaga
dostępu do pamięci współdzielonej. Instalator wyświetla osobny komunikat przy błędzie inicjalizacji.

| Plik względem folderu pakietu | Zawartość |
| --- | --- |
| `Mods/QoL_Plugin.dll` | Moduł z zasobów APK |
| `UserData/QoLPlugin/owo.json` | Adres, port i ustawienia wykrywania My OWO |
| `UserData/QoLPlugin/config.json` | Ustawienia HUD tworzone przez uruchomiony moduł |
| `UserData/QoLPlugin/progress.json` | Lokalne statystyki służące do wyliczenia rangi od Silver do Sunstone |

Haptyka jest domyślnie wyłączona. Moduł potrzebuje aplikacji [My OWO](https://owogame.com/downloads/),
skalibrowanej kamizelki i zdarzeń z adaptera. Zapisanie samego adresu IP nie uruchamia haptyki.

## Zależności i prywatność

W repozytorium znajdują się źródła i narzędzia budowania. Pliki gier, lokalne biblioteki, logi,
podpisy, konfiguracja urządzenia i gotowe pakiety są pominięte. Przed publikacją zmian sprawdź
`git status` i trzymaj dane prywatne poza drzewem źródeł.

Gradle Wrapper pochodzi z projektu [Gradle](https://github.com/gradle/gradle/tree/v8.9.0).
Pliki [LICENSE](Quest_Loader_App/gradle/wrapper/LICENSE.txt) i [NOTICE](Quest_Loader_App/gradle/wrapper/NOTICE.txt)
dotyczą dystrybucji Gradle. Pozostałe zależności podlegają warunkom ich autorów.
