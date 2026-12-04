Implemented the Sorcerer in the main game on `round37`. New game now offers Knight or Sorcerer. The Sorcerer enters the march with Staff Bolt, earns the twelve Domain spells through level-up cards, and has two staff rune sockets and four looks. Continue restores the selected hero. Each hero keeps a separate campaign, and the Knight retains the existing appearance-creation flow.

All five C# configurations compiled with **zero errors**. All ten Sorcerer shader stages passed. Offline progression checks also passed for six upgrades, Mastery, evolution, and the staff unlocks at 1, 3, and 5 lord wins.

**Player validation remains pending.** Per the brief, I did not launch Unity or either player. The lead’s proof runs cover checkpoint continuation, picker text fit at both resolutions, the three-spell battle capture, and the Look 16 comparison.

[Port report and changed files](</E:/Projects/Gravemarch/docs/briefs/codex_sorc_main_port_last.md>) · [Exact build and capture commands](</E:/Projects/Gravemarch/docs/sorcerer_lane/sorc_commands.md>)