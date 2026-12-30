# .NET Framework 3.5 (`tools.netfx35`) bez sieci

Włączanie składnika `NetFx3` na maszynie wirtualnej bez sieci. Kod zwrócony przez DISM `/Enable-Feature`:

| Data | Build | Edycja | Kod |
|---|---|---|---|
| 2026-12-28 | 26300.10251 | Pro (angielski Windows) i Home (polski Windows) | `0x80240438` |
| 2026-12-30 | 26300.9457 | Home i Pro (angielski Windows) | `0x8024402C` |
| 2026-12-30 | 26300.10251 | Pro (angielski Windows) | `0x8024402C` |

- Na obu buildach zmierzono oba kody (26300.9457, Home, 2026-12-27/28: `0x80240438`, `2026-12-28-v4-0-9-pomiary.md`), więc kod
  nie zależy od samego builda. Od czego zależy, nie ustalono.
- Po dodaniu `0x8024402C` do rozpoznawanych kodów automatyczny test bez sieci przeszedł 2026-12-30 na Home (26300.9457) i Pro
  (26300.10251): wynik `Failed`, komunikat o połączeniu z internetem, składnik bez zmian.
- Wydanie 4.0.9 nie zna `0x8024402C` i pokazuje surowy kod DISM zamiast komunikatu o połączeniu z internetem.
- Znaczenie: `0x8024402C` = `WU_E_PT_WINHTTP_NAME_NOT_RESOLVED`, „Same as ERROR_WINHTTP_NAME_NOT_RESOLVED - the proxy server
  or target server name can't be resolved.” https://learn.microsoft.com/en-us/windows/deployment/update/windows-update-error-reference (dostęp 2026-12-30).
