# Representative multilingual GUI acceptance — 0.4.1 ALPHA

Verified 29 November 2026 after `a8035c7`, using Computer Use and the isolated
official Samandarin 0.16 x64 host under `out/multilang-041-20261129/gui-016`.
External plugin SLGs were absent: these cases exercised embedded translations.
Existing user/other-project hosts and configurations were preserved.

| Interface | Live result | F1 |
| --- | --- | --- |
| German | Localized preview, readable captions, three comparison rows | English `results.htm` |
| Japanese (CJK) | Japanese glyphs rendered, roots stayed readable, three rows | English `results.htm` |
| Arabic (RTL) | Joined Arabic text, physical left/right panes and arrows preserved, three rows | English `results.htm` |
| Arabic, corrected build | Corrected one-sided captions, same rows/directions, Preferences inspected | English `settings.htm` |

Each comparison used the existing isolated equal `alpha.txt` pair and left-only /
right-only files. Results had three visible rows and no hidden/blocked rows;
loading never started a comparison automatically. Paths retained their complete
Unicode values. No synchronization or deletion was started. Actual HTML Help
windows exposed the installed `help/english/dirsync.chm` and the expected topic,
rather than an HTML source opened directly. Settings were cancelled unchanged.
The test preview, help and host windows ended normally.

## Corrections and validation

The live comparison exposed context-free machine translations of **Only left**
as “remaining” and **Only right** as “correct”. These were corrected in German,
Japanese and Arabic. Japanese Right folder had the same correctness/direction
ambiguity and was corrected. Related Right name/size/directory strings were
reviewed and corrected in these three languages; Japanese modified-date headers
and Arabic Right is newer were also clarified. Overrides retain the intended
terminology for later imports. English/Czech and SDK/operation code are unchanged.

The rebuilt Arabic preview was compared again: corrected side captions appeared
with the original physical directions. The additional related header/detail
wording changes were subsequently checked against compiled resources and font
metrics; not every corrected string was individually reopened in a live dialog.
All 38,016 independent language/archive checks and 14,508 caption measurements
passed, together with 64 compiler/rebase and 17 module regression checks.
Current-commit cloud CI runs all five x64 suites in Debug/Release and the build
matrix; its result is checked after push. This does not claim ARM64 execution.

Computer Use worked in this campaign through target-specific keyboard navigation
and screenshots. The preceding cache/active-request failures did not recur.
Earlier interrupted attempts retain their separate historical scope.

## Limits and evidence

This is representative dark-mode acceptance on official 0.16, not native-speaker
approval of 31 drafts, every dialog/language, live DPI switching, a 0.17 runtime
test or a fresh legacy external-SLG installation/update campaign. English help
fallback was observed in all three script families. Additional languages and
specialized terminology still need review. Previous EN/CS compatibility evidence
remains valid for its own revision; the expanded package's legacy acceptance is
still separate work before release. No SMB tests or SDK changes were made.

Local evidence: `out/multilang-041-20261129/gui-followup.json`, isolated host
configuration, source fixtures, build logs and resource/layout validation.
The JSON retains accessibility observations for each comparison and actual F1
topic, including the corrected Arabic build. No screenshots of unrelated apps
were saved or treated as evidence. Publication was not part of this task.
