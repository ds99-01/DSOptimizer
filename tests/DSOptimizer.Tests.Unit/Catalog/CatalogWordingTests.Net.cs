using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogWordingTests
{
    private static IEnumerable<object[]> NetRows()
    {
        yield return new object[]
        {
            "net.ipv6-prefer-ipv4", "summary",
            "Windows łączy się najpierw przez IPv4, a IPv6 zostaje włączone. Zysk niepotwierdzony – skutku w ruchu sieciowym nie sprawdzono.",
            "Windows connects over IPv4 first, and IPv6 stays on. The benefit is unconfirmed – the effect on network traffic wasn't checked.",
        };
        yield return new object[]
        {
            "net.smb-guest-access", "warning",
            "Microsoft odradza tę zmianę: fałszywy serwer w sieci może przejąć połączenie bez pytania o hasło.",
            "Microsoft advises against this: a fake server on the network can take over the connection without asking for a password.",
        };
        yield return new object[]
        {
            "net.smb-guest-access", "warning",
            "Dane przesyłane w ten sposób nie są szyfrowane.",
            "Data sent this way isn't encrypted.",
        };
        yield return new object[]
        {
            "net.smb-guest-access", "note",
            "Bez pozycji „Nie wymagaj podpisywania SMB po stronie klienta” Windows zwykle zablokuje gościa.",
            "Without the \"Don't require SMB signing on the client\" item, Windows usually still blocks the guest.",
        };
        yield return new object[]
        {
            "net.smb-signing-client-off", "warning",
            "Microsoft odradza tę zmianę: ktoś w sieci może podszyć się pod serwer lub zmienić przesyłane dane.",
            "Microsoft advises against this: someone on the network can impersonate the server or change the data being sent.",
        };
        yield return new object[]
        {
            "net.network-private", "warning",
            "Tylko w zaufanej sieci domowej lub firmowej. W kawiarni, hotelu i obcej sieci osłabia ochronę komputera.",
            "Only on a trusted home or work network. On café, hotel or other people's networks, it weakens the computer's protection.",
        };
    }
}
