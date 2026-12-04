Implemented phase 2 on top of phase 1. All three map layouts now use the revised province card. Rewards show the actual payout, unlock effects appear in hovers, and loss skulls appear only when present. Vaults offer three pieces of **gear**. The Regent can also award a named relic.

Updated the conquest card, map wording, Domain and risk chips, screenshot runners, and [Core A’s runbook](<E:/Projects/Gravemarch_lanes/domains/docs/r40_map_commands.md>). Domain chips use three columns at 1920 and two at 1280, with a 70% font-size floor. The point comparison uses `->`, which all three map fonts support.

**Validation:** Six Roslyn compilations passed with zero errors. `git diff --check` passed. A PowerShell dry run verified all 58 screenshot pairs in the dispatch matrix and byte-for-byte source restoration after simulated build success and failure.

**Pending:** Core A’s visible player runs. The runbook captures the unchanged build first, then generates the 58 comparison pairs and checks every `[MapFit]` receipt at both resolutions. Actual screenshots and rendered text fit remain unverified.