# Localization restart, unload and fallback acceptance — 0.4.1 ALPHA

Verification started on **28 November 2026**, following prototype commit `fcede0c9a34ea2ac887ede10319ac6e02dc16bc9`. This report completes the focused loader follow-up from the [embedded-localization prototype](directory-sync-plugin-embedded-localization-041.md). The plugin remains unreleased ALPHA software; data-loss/no-warranty warnings and the published 0.4.0 assets are unchanged.

## Scope and test isolation

Computer Use controlled the existing official portable x64 installations of Samandarin **0.16** and **0.15.1** from the prototype campaign. Their input ZIP URLs and verified SHA-256 values are recorded in that report. Both used Czech host UI and private file-backed configurations; the user's installed `Pictures` host remained open and was not changed.

The tested pristine Release SPL is **891,904 bytes**, SHA-256 `3888b1f7aaf6fb6452b94bcc963e85a5dbec3c3119c8742dd8b14f931783aa9e`. Source, pinned SDK, host executables and production build outputs were not modified. No comparison, synchronization, file deletion, SMB access or host-API change was performed. Normal idle unloading is covered here; forced unloading during active file operations is not a new claim of this campaign.

All test inputs and observations are local under ignored directories:

- Existing hosts: `out/embedded-l10n-041-20261128/{016-czech,0151-czech}/host`.
- Follow-up evidence: `out/l10n-followup-041-20261128/`, including GUI accessibility/topic observations, module snapshots, configuration backups and fixture descriptions.
- A local `Set-Fixture.ps1` modifies only those test plugin copies, refusing mutation while the target SPL is mapped. It restores pristine production modules before preparing each case. For embedded faults it either removes `LP_CZECH_DIRSYNC` or replaces only that RCDATA payload with three non-PE bytes. External faults rename Czech SLG away from `*.slg` or replace it with a small text file. None of these deliberately damaged modules is a distributable build.

## Restart and actual unloading

| Host | Restart result | Normal Manager unload | Reload in the same process |
| --- | --- | --- | --- |
| 0.16, Czech, external plugin SLGs absent | Existing registration opens the Czech preview; Czech comparison F1 passes | Manager shows zero loaded plugins; SPL and extracted plugin SLG disappear from PID 1728 | Configure reloads Czech Preferences and a new extracted language module; Czech Settings F1 passes |
| 0.15.1, Czech, external plugin SLGs present | Existing registration opens the Czech preview; Czech comparison F1 passes | Manager shows zero loaded plugins; SPL and plugin `lang/czech.slg` disappear from PID 12852 | Configure reloads Czech Preferences and the external Czech SLG; Czech Settings F1 passes |

The host's own language module remains loaded, as expected. In 0.16, the plugin translation changed from temporary `slg50F3.slg` before unloading to `slgEBB9.slg` after reloading. Shell module inspection was read-only and independently confirmed the GUI's loaded count. A disappeared preview alone was not counted as unloading.

The additional English-fallback case on 0.16 also passed normal unload/reload in PID 6720. Before unloading, the plugin used embedded English in its SPL without a separate plugin SLG. After unloading, only the host language remained mapped; subsequent Configure opened English Preferences successfully. Thus the case where the language handle is the plugin module itself also works without double-unloading or leaving the SPL mapped.

## Missing and invalid translation cases

| Host / fixture | Observed result |
| --- | --- |
| 0.15.1: Czech SLG missing; English SLG valid | Host displays its missing/invalid-language warning. After OK, the only valid language is automatically selected: English Preferences and external `lang/english.slg`. English Settings F1 passes. |
| 0.15.1: Czech SLG is invalid text; remembered English remains valid | Invalid Czech is rejected; the previously selected English SLG loads without another warning. No invalid module is mapped. |
| 0.15.1: both external SLGs missing | Host reports the missing previous language, then no available language modules, then plugin load failure. Manager remains at zero loaded plugins; neither SPL nor plugin SLG stays mapped. The host remains responsive. |
| 0.16: embedded Czech is invalid; external Czech SLG valid | Loader rejects the bad embedded payload and loads external `lang/czech.slg`; Czech Preferences opens without a language warning. |
| 0.16: embedded Czech removed; external plugin SLGs absent | Host displays its missing/invalid-language warning. After OK, embedded English is automatically selected; English Preferences and English Settings F1 pass without a separate plugin language module. |
| 0.16: embedded and external Czech both invalid; remembered English valid | Both bad Czech sources are bypassed/rejected and embedded English opens without another warning. Only SPL and the host language are mapped. |

The invalid-language cases deliberately follow an already successful English fallback. They verify remembered fallback behavior; they are not presented as fresh-configuration warning tests. The missing-language cases exercise the initial warning and automatic choice when exactly one usable language remains. Multi-language selection among several valid alternatives, wrong-version SLGs and executable-bearing malicious modules were not additional cases.

After restoring pristine Czech resources, both hosts immediately returned to Czech on the next load in the same process, rather than remaining stuck in English. The 0.16 restoration used the original embedded payload with external SLGs absent; the 0.15.1 restoration used the original external SLGs.

The [0.16 entry-point policy](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.16/src/plugins1.cpp) first tries the host's current language, then a remembered alternate, and finally the host language selector. Its [resource loader](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.16/src/langpack.cpp) tries plugin-embedded translations, the host pack and legacy SLGs; English with the embedded marker returns the SPL itself. The [0.15.1 entry point](https://github.com/KRtkovo-eu-AI/salamander/blob/5.0-samandarin-0.15.1/src/plugins1.cpp) uses validated external SLGs. The observed differences match these host policies. The plugin should continue delegating to the existing SDK call rather than implementing a parallel fallback selector.

## F1, restoration and checks

**Six additional F1 checks passed:** Czech comparison after restart and Czech Settings after reload on each host, plus English Settings after missing-Czech fallback on each host. The observed HTML Help URIs end in the corresponding local `help/{czech,english}/dirsync.chm::/hh/dirsync/{comparison,settings}.htm`. In particular, help follows the plugin's actual fallback language even while the host UI remains Czech.

Both test hosts closed normally. The fixture SPL hashes were restored to the pristine SHA-256 above; 0.15.1's two SLGs match the production outputs and 0.16 again has no external `*.slg` plugin modules. Fault-session configurations were retained as evidence, then the private pre-fault configuration backups were restored. The original three untracked local research reports were preserved byte-for-byte.

Post-test validation:

- `tools/test-localization.ps1`: **69 checks PASS** against the unmodified Release x64 output.
- `tools/test-help.ps1`: **848 checks PASS**.
- Production source/build/help/SDK diff: empty before writing this documentation.
- Documentation-only follow-up: no local repetition of the unrelated file-operation fault campaign. Current-commit CI still builds the matrix, runs all five x64 suites in Debug/Release, packages and runs CodeQL.

No production bug was found and no code change was needed. The previously documented 0.16 host-created temporary-SLG residue remains a separate host-loader observation, not a promise of cleanup fixed by this plugin.

## Remaining work

The requested normal restart/unload and representative missing/invalid-translation follow-up is complete. Full clean installation/update from 0.4.0 with settings/profiles retained remains release acceptance. Translation-authoring `.slt`/Translator round-trip work and additional languages remain separate planned work. This report does not authorize publication, SDK changes or SMB tests.
