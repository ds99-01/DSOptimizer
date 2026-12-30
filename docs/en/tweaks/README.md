<!-- source: docs/tweaks/README.md sha256: ed9bda45482c6bf3b77a3ff665c90165e88a54f5cb48a8b4605301fc6b8d61aa -->

# Catalog item documentation

Each catalog item has a file `docs/en/tweaks/<id>.md`, where `<id>` is exactly the `id` from the JSON in `src/DSOptimizer.Catalog/catalog/`
(the `Definitions_HaveDocsFile` test makes sure no item is left without a Polish document; a missing or outdated English one
shows up in `tools/i18n/Get-MissingTranslations.ps1`). The file layout is fixed: the eight sections
below, in this order. This file is the template: copy the headings into a new `<id>.md` and replace the one-line instructions with content.

## Verdict for 26H2
One sentence: whether the item makes sense on Windows 11 26H2 (in the program / not in the program / placebo) and why. For an item that is in the program, start with a sentence such as "In the program as a setting, risk: safe." (kind: setting, action or system panel; risk: safe, caution or experimental).

## What it changes
List exactly what is touched: registry keys (path, name, type, value), services, commands and scripts.
A panel or launcher with a `launch` field: the file and arguments verbatim.

## Sources
URLs with the access date and the source type (MS Learn, manufacturer documentation, test on a 26H2 VM, WinUtil code).

## Defaults on a fresh 26H2
Values read from a clean 26H2 Home and Pro VM, with the reading date (write a missing key explicitly as "none").

## Detection and undo
How the catalog detects the state (`Applied` / `NotApplied`) and how undo works; what is a snapshot and what is only the `original` fallback.

## Risks and warnings
Risk level, side effects and warnings shown to the user (consistent with the `risk` and `warnings` fields in the catalog).

## VM test
Result of the VM test: date, build, edition (Home/Pro) and Windows language, `Passed` or `Skipped` with the reason, without machine
names and run numbers. Write each gap once, as "Not checked: …". Keep full test records outside the item's document.

## Observed effect
Evidence of a real effect: Home and Pro separately, each with the observation method (screenshot, UIA, process, Settings),
result and date. Writing the value alone is not evidence. An item without an observed effect on a given edition gets `editions`
(`NotSupported` on the others); without any evidence it is dropped from the catalog.
