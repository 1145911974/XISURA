# Candidate journal entry safety

Added two MSTest cases for the candidate journal parser: a file symlink and root/ancestor directory junctions must throw `IOException`, while target journal bytes remain unchanged.

Fixtures use only `C:\Users\Administrator\AppData\Local\Temp\XisuraCandidateSafety-*`. Cleanup removes only recorded test links, files, and empty directories; junctions are deleted without recursive traversal. If Windows denies file symlink creation, that case is inconclusive; the directory junction cases remain runnable.

No `dotnet` command was run; integration verification is left to the main agent.
