# 3DVoxelchess
3d voxelové šachy.

Šachy podle standardních pravidel (rošáda, braní mimochodem, proměna pěšce, mat, pat, remízy), vykreslené v 3D z voxelů. Hra pro dva hráče na jednom počítači.

## Požadavky
- .NET SDK 10 nebo novější
- OpenGL (MonoGame DesktopGL)

## Spuštění
```
dotnet run --project src/VoxelChess.Game
```

## Testy
```
dotnet test tests/VoxelChess.Tests
```

## Ovládání
| Akce | Ovládání |
|------|----------|
| Výběr figury / tah | levé tlačítko myši |
| Otáčení kamery | pravé tlačítko myši + tah, nebo šipky |
| Zoom | kolečko myši |
| Zpět tah / nová hra | `U` / `R` |
| Podproměna pěšce | při kliknutí držet `N` (jezdec), `B` (střelec), `R` (věž); jinak dáma |
| Konec | `Esc` |

Stav hry (na tahu, šach, mat, remíza) se zobrazuje v titulku okna.

## Struktura
- `src/VoxelChess.Core` – šachová pravidla bez závislosti na grafice
- `src/VoxelChess.Game` – MonoGame 3D voxelové vykreslování a vstup
- `tests/VoxelChess.Tests` – xUnit testy (včetně perft)
