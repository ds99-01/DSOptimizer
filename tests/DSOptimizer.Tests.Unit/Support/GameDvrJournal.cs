using DSOptimizer.Core.Journal;
using DSOptimizer.Core.Model;
using DSOptimizer.Tests.Unit.Engine;

namespace DSOptimizer.Tests.Unit.Support;

/// <summary>
/// Journal po <c>--apply ux.game-dvr-policy</c> w wydaniach 4.0.0–4.0.9 i odpowiadający mu stan atrapy rejestru. To zamrożony tekst pliku,
/// który ludzie mają na dysku: nie buduj go z bieżących klas, bo test ma wykryć zmianę formatu.
/// </summary>
internal static class GameDvrJournal
{
    public const string Id = "ux.game-dvr-policy";
    public const string Alias = "ux_gamedvr";
    public const string ParentPath = @"HKLM\SOFTWARE\Policies\Microsoft\Windows";
    public const string Path = ParentPath + @"\GameDVR";
    public const string Name = "AllowGameDVR";

    /// <summary>Wartości ani klucza GameDVR nie było przed zmianą.</summary>
    public const string NoValueBefore = """
        {
          "schemaVersion": 1,
          "machine": "TEST-PC",
          "entries": [
            {
              "entryId": "1d5c2544-07eb-416b-8992-9240e38d714c",
              "tweakId": "ux.game-dvr-policy",
              "userSid": "S-1-5-21-1000",
              "status": "Active",
              "appliedAt": "2026-10-16T10:00:00+00:00",
              "catalogHash": "sha256:test",
              "baseline": [
                {
                  "op": "Registry",
                  "path": "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR",
                  "name": "AllowGameDVR",
                  "value": {
                    "type": "String",
                    "value": "<RemoveEntry>"
                  },
                  "serviceExisted": false,
                  "wasRunning": false,
                  "createdKeyRoot": "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR"
                }
              ],
              "events": [
                {
                  "at": "2026-10-16T10:00:00+00:00",
                  "action": "apply",
                  "outcome": "Started"
                },
                {
                  "at": "2026-10-16T10:00:00+00:00",
                  "action": "apply",
                  "outcome": "Applied"
                }
              ]
            }
          ]
        }
        """;

    /// <summary>Przed zmianą była wartość DWORD 1, więc klucz istniał.</summary>
    public const string OneBefore = """
        {
          "schemaVersion": 1,
          "machine": "TEST-PC",
          "entries": [
            {
              "entryId": "5f0f8f0e-3b5c-4a52-8d3e-0a4d1c9b7a11",
              "tweakId": "ux.game-dvr-policy",
              "userSid": "S-1-5-21-1000",
              "status": "Active",
              "appliedAt": "2026-10-16T10:00:00+00:00",
              "catalogHash": "sha256:test",
              "baseline": [
                {
                  "op": "Registry",
                  "path": "HKLM\\SOFTWARE\\Policies\\Microsoft\\Windows\\GameDVR",
                  "name": "AllowGameDVR",
                  "value": {
                    "type": "DWord",
                    "value": 1
                  },
                  "serviceExisted": false,
                  "wasRunning": false
                }
              ],
              "events": [
                {
                  "at": "2026-10-16T10:00:00+00:00",
                  "action": "apply",
                  "outcome": "Applied"
                }
              ]
            }
          ]
        }
        """;

    /// <summary>Komputer po zastosowaniu pozycji starym wydaniem: wpis w journalu i wartość 0 w atrapie rejestru.</summary>
    public static EngineFixture Applied(string journal = NoValueBefore)
    {
        var f = new EngineFixture();
        f.Journal.Save(JournalSerializer.Deserialize(journal));
        f.Registry.Set(Path, Name, RegValue.FromDWord(0));
        return f;
    }
}
