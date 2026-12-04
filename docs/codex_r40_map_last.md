**MAP phase 1 is implemented. Player-build visual verification is pending with Core A.**

- Removed the per-battle level estimate from both card renderers. The surrounding rows reflow, and the hero’s current level stays visible.
- Changed the skull title to **“Reinforced after your loss.”** The tooltip names the loss site, explains the extra captain and two-skull elites, and says when the skulls clear. It uses the actual faction and battle timing.
- Removed **“Next group,” “LB / RB Domains,”** and the focus-dependent Tab captions on All Domains and Ledger. The click action and **Esc Close** now sit together.

Updated eight map UI scripts and added the editor builder, player shot driver, PowerShell launcher, and [Core A runbook](<E:/Projects/Gravemarch_lanes/domains/docs/r40_map_commands.md>). The runbook includes the control-hint audit and exact commands for **30 before/after pairs** across both resolutions. Its Before pass verifies the original presentation sources and restores the working files byte-for-byte.

All six standalone C# compilation checks passed with unchanged warnings. PowerShell parsing, baseline restoration on success and failure, and `git diff --check` also passed. No Unity player was launched here.

Two handoff items remain. After a reload with several possible loss sites, the save supports only “a bordering province.” Core A would need to persist the source per recipient for an exact name. Note 2 remains for the requested resume; its vault string is at [Campaign.cs line 555](<E:/Projects/Gravemarch_lanes/domains/Assets/Gravemarch/Core/Scripts/Campaign.cs:555>).

Temporary compiler diagnostics remain in `Temp\r40_map_static` because automatic approval review blocked recursive cleanup.