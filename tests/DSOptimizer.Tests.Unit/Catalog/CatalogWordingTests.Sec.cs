using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> SecRows()
    {
        yield return new object[]
        {
            "sec.bitlocker-prevent-auto", "summary",
            "Według opisu Microsoftu Windows nie szyfruje wtedy dysku sam przy pierwszym uruchomieniu. Dysk już zaszyfrowany zostaje bez zmian.",
            "According to Microsoft, Windows then doesn't encrypt the drive by itself during its first start. An already encrypted drive stays as it is.",
        };
        yield return new object[]
        {
            "sec.bitlocker-prevent-auto", "warning",
            "Microsoft w poradniku dla producentów komputerów nazywa to naruszeniem licencji Windows i odradza przy funkcji Recall.",
            "Microsoft's guide for computer manufacturers calls this a Windows license violation and advises against it on devices with Recall.",
        };
        yield return new object[]
        {
            "sec.bitlocker-prevent-auto", "note",
            "Microsoft nie opisuje, czy blokada działa w systemie, którego już używasz.",
            "Microsoft doesn't describe whether the block works on a system you already use.",
        };
        yield return new object[]
        {
            "sec.bitlocker-decrypt-c", "warning",
            "Odszyfrowany dysk nie chroni danych po kradzieży komputera.",
            "A decrypted drive doesn't protect your data if the computer is stolen.",
        };
        yield return new object[]
        {
            "sec.bitlocker-decrypt-c", "warning",
            "DSOptimizer tego nie cofnie. Szyfrowanie włączysz ponownie w Ustawieniach Windows.",
            "DSOptimizer can't undo this. You turn encryption back on in Windows Settings.",
        };
        yield return new object[]
        {
            "sec.bitlocker-decrypt-c", "note",
            "Windows może zaszyfrować dysk ponownie, np. gdy wymaga tego firma lub szkoła.",
            "Windows may encrypt the drive again, for example if your company or school requires it.",
        };
        yield return new object[]
        {
            "sec.take-ownership-menu", "warning",
            "Użycie wpisu zdejmuje ochronę pliku. Na plikach systemowych i w WindowsApps może zepsuć aktualizacje i aplikacje.",
            "Using the entry removes the file's protection. On system files and in WindowsApps it can break updates and apps.",
        };
        yield return new object[]
        {
            "sec.take-ownership-menu", "warning",
            "Inne konta, także system, mogą stracić dostęp do plików. Cofnięcie nie przywraca właścicieli ani uprawnień.",
            "Other accounts, including the system, can lose access to the files. Undo doesn't restore owners or permissions.",
        };
    }
}
