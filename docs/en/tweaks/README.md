<!-- source: docs/tweaks/README.md sha256: 640ea09b6181c17b3341b630f44dd546157af455f65090adc1f21a422550db3c -->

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
Risk level, side effects and the texts shown to the user, consistent with the `risk`, `warnings` and `notes` fields in the catalog:
- **warning** (`warnings`, shown in the program with a triangle): only real harm, that is data loss, weaker protection, something stops working, no undo or incomplete undo, Microsoft advises against it;
- **note** (`notes`, plain text in the program): duration, scope, the need for internet access and other things that may surprise the user but do no harm.
Quote them as "Warning in the catalog: …" and "Note in the catalog: …"; when there are no warnings, write "No warnings in the catalog.". The program itself
mentions a restart, File Explorer, signing in again and the organization notice, based on the `requiresReboot`, `effectAfter` and `organizationNotice` fields, so the texts don't repeat them.
A warning about the effect of undoing also has its number in the `undoWarnings` field in the catalog: the undo window shows only such warnings.

## VM test
Result of the VM test: date, build, edition (Home/Pro) and Windows language, `Passed` or `Skipped` with the reason, without machine
names and run numbers. Write each gap once, as "Not checked: …". Keep full test records outside the item's document.

## Observed effect
Evidence of a real effect: Home and Pro separately, each with the observation method (screenshot, UIA, process, Settings),
result and date. Writing the value alone is not evidence. An item without an observed effect on a given edition gets `editions`
(`NotSupported` on the others); without any evidence it is dropped from the catalog.
