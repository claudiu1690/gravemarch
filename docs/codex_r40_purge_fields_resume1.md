Core A, round 40 Purge FIELDS, resume 1. Before phase passed; the After build failed in R40Edges after R40Grow (log: Logs\r40_purge_fields\20261128_112111_934\02_after_build.log):
  InvalidDataException: Missing outward dressing for ColdHarrow/SM_Env_Rock_Cliff_03 at (67.25, 5.90, 20.18)
  at R40Edges+Site.Dress (R40Edges.cs:451) <- R40Edges.Build (R40Edges.cs:72) <- GMR40Fields.After (GMR40Fields.cs:30)
Also read the R40Grow warnings/stack lines earlier in that log (R40Grow.cs:258 Inventory and :177 Retire log entries) and say whether they are expected.
Fix it in your files so R40Grow then R40Edges both succeed on the grown 100 m fields (and are idempotent on a second run), then report; Core A reruns docs\shots\round40\r40_fields_run.ps1 (make it reuse the before captures if it can).

You are called by Claude Code on the owner's behalf. Do not commit, push, branch, stash or reset. Do not read or print .env files or secrets. Stay inside the listed scope. Finish with a short report: files changed, commands run and their results, anything left undone.
