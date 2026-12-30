using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> UxRows()
    {
        yield return new object[]
        {
            "ux.file-extensions", "warning",
            "Przy zmianie nazwy zostaw końcówkę po kropce; bez niej Windows nie wie, którym programem otworzyć plik.",
            "When you rename a file, keep the part after the dot, or Windows won't know which program opens it.",
        };
        yield return new object[]
        {
            "ux.hidden-files", "warning",
            "Nie usuwaj ani nie przenoś ukrytych plików i folderów, których nie znasz. Programy trzymają tam ustawienia.",
            "Don't delete or move hidden files and folders you don't recognize. Programs keep their settings there.",
        };
        yield return new object[]
        {
            "ux.taskbar-end-task", "warning",
            "Niezapisane dane w programie zamkniętym przez „Zakończ zadanie” mogą przepaść.",
            "Unsaved data in a program you close with \"End task\" may be lost.",
        };
        yield return new object[]
        {
            "ux.classic-context-menu", "summary",
            "W Eksploratorze i na pulpicie prawy przycisk myszy otwiera menu takie jak w starszych wersjach Windows.",
            "Right-clicking in File Explorer and on the desktop opens a menu like the one in older versions of Windows.",
        };
        yield return new object[]
        {
            "ux.classic-context-menu", "note",
            "Microsoft nie opisuje tego ustawienia; test potwierdził je na pulpicie i na plikach.",
            "Microsoft doesn't document this setting; a test confirmed it on the desktop and on files.",
        };
        yield return new object[]
        {
            "ux.game-dvr-policy", "summary",
            "Wbudowane w Windows nagrywanie i transmisja gier mają przestać działać na wszystkich kontach, ale skutku nie potwierdzono. Pasek gier zostaje.",
            "This is meant to turn off Windows' built-in game recording and broadcasting for all accounts, but the effect isn't confirmed. Game Bar stays.",
        };
        yield return new object[]
        {
            "ux.game-dvr-policy", "note",
            "W Windows 11 i w edycji Home blokada może nie działać.",
            "The block may not work on Windows 11 or on the Home edition.",
        };
    }
}
