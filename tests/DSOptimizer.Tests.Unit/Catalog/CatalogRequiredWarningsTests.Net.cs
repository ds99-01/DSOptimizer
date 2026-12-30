using System.Collections.Generic;

namespace DSOptimizer.Tests.Unit.Catalog;

public partial class CatalogRequiredWarningsTests
{
    private static IEnumerable<(string Id, string Polish, string English)> NetRows()
    {
        yield return ("net.ipv6-disable", "Microsoft nie zaleca wyłączania IPv6", "Microsoft doesn't recommend turning off IPv6");
        yield return ("net.smb-guest-access", "Microsoft odradza", "Microsoft advises against");
        yield return ("net.smb-guest-access", "przejąć połączenie", "take over the connection");
        yield return ("net.smb-guest-access", "nie są szyfrowane", "isn't encrypted");
        yield return ("net.smb-signing-client-off", "Microsoft odradza", "Microsoft advises against");
        yield return ("net.smb-harden", "mogą przestać się łączyć", "may stop connecting");
        yield return ("net.smb-harden", "zdejmie to zabezpieczenie", "removes this protection");
        yield return ("net.network-private", "osłabia ochronę komputera", "weakens the computer's protection");
    }
}
