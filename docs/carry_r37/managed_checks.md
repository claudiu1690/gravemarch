# Managed carry checks

Executed locally using the copied player compiler inputs and the Unity Mono distribution.
Only presentation of rolled cards and Unity native JSON serialization were substituted. The test copy omits card views and calls Newtonsoft on the same save fields.
The standalone runtime reported a missing native Application.isPlaying binding while resolving gear persistence. The autotest flag suppresses that path. Both processes exited 0.
Raw output: docs/carry_r37/managed_checks_raw.log. No Unity player ran these checks.

~~~text
Managed progression checks; oldthreat=False
PASS fresh attack with six empty slots
PASS 160 integer and half-level thresholds; 20 battles total 96 picks
PASS 100 one-XP kills pay 100, 120, 140, 160 XP at depths 1 through 4
PASS all 20 fixed budgets from carried entries, partial XP preserved, no second payout; March within 1 XP
PASS recorded depth-1 XP 3614 buys 12 picks, remainder 104
PASS recorded depth-1 XP 3814 buys 12 picks, remainder 304
PASS 80 three-card bare Home hands; 80 eligible Bone first hands included Grave Spikes
PASS start resets transients, preserves full carry
PASS mid-battle save writes entry checkpoint (test JSON adapter)
PASS loss restores skills, runes, all tracks, attack, mastery, capstone, evolution, stat counts and keystone
PASS committed win survives file reload (test JSON adapter)
PASS v1 fixture resets carry and retains conquest and hero (test JSON adapter)
PASS only held AND selected Domains, plus Bulwark, yield new skills
PASS 512 six-slot hands plus stale apply, no seventh skill
PASS out-of-domain upgrade, mastery, capstone and evolution all drawn
Managed progression checks; oldthreat=True
PASS fresh attack with six empty slots
PASS 160 integer and half-level thresholds; 20 battles total 96 picks
PASS 100 one-XP kills pay 100, 120, 140, 160 XP at depths 1 through 4
PASS all 20 fixed budgets from carried entries, partial XP preserved, no second payout; March within 1 XP
PASS start resets transients, preserves full carry
PASS mid-battle save writes entry checkpoint (test JSON adapter)
PASS loss restores skills, runes, all tracks, attack, mastery, capstone, evolution, stat counts and keystone
PASS committed win survives file reload (test JSON adapter)
PASS v1 fixture resets carry and retains conquest and hero (test JSON adapter)
PASS only held AND selected Domains, plus Bulwark, yield new skills
PASS 512 six-slot hands plus stale apply, no seventh skill
~~~
