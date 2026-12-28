# ScpExpansion

Plugin LabAPI do SCP: Secret Laboratory.

- **Grywalne:** SCP-966, SCP-076-2, SCP-682, SCP-973, SCP-610, SCP-835-JP, SCP-1048 i SCP-073 (pasywny)
- **Przedmioty:** SCP-427, SCP-1499, SCP-714, SCP-420-J
- **Na mapie:** automat SCP-294

Wersja 0.14.0, pod LabAPI 1.1.7.

## Jak otrzymać plik DLL

### Windows

Uruchom `build.bat`. Potrzebne są .NET SDK 8 lub nowszy i serwer dedykowany SCP:SL. Gotowy `ScpExpansion.dll` pojawi się obok skryptu.

### GitHub (bez instalowania czegokolwiek)

1. Utwórz repozytorium i wgraj do niego zawartość tego folderu razem z `.github`.
2. Otwórz zakładkę **Actions** i poczekaj na zielony znacznik przy **Build DLL**.
3. Wejdź w ukończone uruchomienie i pobierz artefakt **ScpExpansion**. W środku jest DLL.

Biblioteki gry pochodzą z zestawu, którego używa projekt EXILED. Powinny pasować do wersji Twojego serwera.

### Linux

```bash
export SL_REFERENCES=/sciezka/do/serwera/SCPSL_Data/Managed
dotnet build -c Release
```

## Instalacja

Skopiuj `ScpExpansion.dll` (na Linuksie z `bin/Release/net48`) do folderu pluginów LabAPI:

- Windows: `%appdata%\SCP Secret Laboratory\LabAPI\plugins\global`
- Linux: `~/.config/SCP Secret Laboratory/LabAPI/plugins/global`

Zrestartuj serwer. Plik `config.yml` utworzy się sam w folderze `LabAPI/configs`.

## Sterowanie

- Zdolność grywalnego SCP: klawisz noclip (domyślnie lewy Alt).
- Teleport SCP-835-JP: klawisz „Druga zdolność SCP” z ustawień serwera (sugerowany PPM, każdy gracz przypisuje go raz u siebie) albo T z ostrzem w ręce.
- Przedmioty SCP leżą w pojemnikach otwieranych kartą.
- SCP-1499 i SCP-714: użyj przedmiotu (LPM), aby założyć lub zdjąć.
- SCP-420-J: użyj jak leku.
- SCP-427: działa sam z ekwipunku i nie da się go wyrzucić. Na ziemi ma model 3D, a na ekranie grafiki 2D. Zastępuje osobny plugin Locket427, więc nie używaj obu naraz.
- SCP-294: stań obok i wpisz w konsoli gracza (~) `.294 kawa`. Dwa razy **E** daje losowy napój. Moneta nie jest potrzebna.

Rozpoznawane napoje: kawa, herbata, woda, kubek joe, cola, wódka, kwas, trucizna, ciekły azot, historia mojego życia, najlepszy napój, idealny napój, wiedza medyczna, zaskocz mnie. Reszta to OUT OF RANGE.

## Komendy Remote Admin

Wymagają uprawnienia `PlayersManagement`. Bez ID gracza działają na Tobie.

| Komenda | Działanie |
|---|---|
| `scpx list` | aktywne SCP z pluginu |
| `scpx spawn <id> [gracz] [here]` | 966, 076, 682, 973, 610, 835, 1048, 073; `here` stawia obok Ciebie |
| `scpx item <id> [gracz]` | 427, 1499, 714, 420-j |
| `scpx 294` | stawia automat przed Tobą |
| `scpx remove [gracz]` | przenosi gracza do obserwatorów |

## Lista testów

1. **682:** jest wolniejszy od 939, każda broń zadaje mu co najmniej 15% mniej; mieści się w drzwiach.
2. **073:** strzał w niego rani strzelca; inne SCP go nie ranią; Alt pokazuje wszystkich żywych graczy według stref.
3. **973:** przyspiesza, gdy ktoś biegnie, i ładuje pasek; Alt przy pełnym zatrzymuje biegnącego; gdy wszyscy staną, sam pojawia się za ofiarą.
4. **1048:** atakuje ludzi, a SCP i on nie mogą się ranić; Alt przy ciele wskrzesza gracza jako kopię z połową HP i obrażeń; najwyżej dwie kopie.
5. **610:** cios zakaża, po czasie ofiara wstaje jako 610; SCP-500 leczy; Alt zakorzenia.
6. **835:** niewidoczny w ciemności; Alt gasi światła wszędzie i wzmacnia ciosy; PPM lub T teleportuje po HCZ, a podczas zaciemnienia (10 s) do każdej strefy; nie rani Klasy D.
7. **294:** stoi przy ścianie w LCZ, napis jest czytelny, działa bez monety.
8. **1499:** przenosi do krainy z wieżami, istoty ruszają po 15 s; zdjęcie maski wraca w to samo miejsce.
9. **714:** spowalnia, 096 nie wpada przez noszącego w szał; po 150 s noszenia gracz zasypia.
10. **420-J:** osłabia zmęczenie, spowalnia i pokazuje teksty.
11. **Przedmioty:** każdy jest w pojemniku na kartę (pozycje są w konsoli serwera).
12. **427:** model 3D nad leżącym medalionem; grafika 2D po podniesieniu, przy próbie wyjęcia i przy ok. 300 HP. Rozmiar: `picture_size` i `picture_line_height`.
13. **966, model:** bez gogli nic nie widać. W goglach, jako SCP i jako obserwator widać animowany model, a pod nim nie prześwituje zombie. Sam gracz nie ma brył przed oczami.
14. **682, model:** idzie, biegnie, obraca się, gryzie i ryczy (Alt); stoi na podłodze, a nie w niej; spod modelu nie wystaje SCP-939.
15. Zrestartuj rundę i sprawdź jeszcze raz 294, 1499 i 1048.

## Modele SCP-966 i SCP-682

Widać oryginalne modele: te same siatki, tekstury i szkielety. Do tego potrzebne są:

- serwer w Offline Mode (`online_mode: false`) z Anomaly.Server,
- u każdego gracza Anomaly oraz `SCP0966.Client.dll` i `SCP0682.Client.dll`.

Instrukcja: `Klient/INSTALACJA.txt`. Znajomi dostają gotową paczkę `ScpExpansion-Gracze.zip`. Offline Mode działa normalnie przez internet, tylko bez oficjalnego logowania.

`appearance_size` w sekcji `scp682` zmienia wielkość gada, a `use_model: false` przywraca wygląd z gry.

## Licencja treści

Model SCP-682 (`SCP0682.Client.dll`) powstał na podstawie SCP-682 autorstwa Dr Gears, CC BY-SA 3.0. Zmiany: lżejsza siatka, tekstura, szkielet, animacje.

Model SCP-966 (`SCP0966.Client.dll`) to adaptacja SCP-966 autorstwa Enma Ai, CC BY-SA 3.0. Zmiany: lżejsza siatka, tekstura, szkielet i animacje.

Postacie pochodzą z SCP Wiki i są dostępne na licencji CC BY-SA 3.0. Przy publikacji pluginu podaj autorów (są na stronach artykułów) i zachowaj tę licencję dla treści opartych na SCP:

- https://scp-wiki.wikidot.com/scp-966
- https://scp-wiki.wikidot.com/scp-076
- https://scp-wiki.wikidot.com/scp-427
- https://scp-wiki.wikidot.com/scp-682
- https://scp-wiki.wikidot.com/scp-073
- https://scp-wiki.wikidot.com/scp-973
- https://scp-wiki.wikidot.com/scp-1048
- https://scp-wiki.wikidot.com/scp-610
- https://scp-wiki.wikidot.com/scp-294
- https://scp-wiki.wikidot.com/scp-1499
- https://scp-wiki.wikidot.com/scp-714
- https://scp-wiki.wikidot.com/scp-420-j
- http://scp-jp.wikidot.com/scp-835-jp
