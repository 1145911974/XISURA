# Journal publication tests

Added two deterministic MSTest methods in AtomicJsonStorePublicationTests.cs for the planned AtomicJsonStore(root, fileName, beforePublish) seam:

- Inject publish failure after the hook reads through a second store. Require the hook to see the exact old snapshot, the write to throw, the current bytes to stay unchanged, and the temp file to be removed.
- Perform four writes while an old reader is open with FileShare.Delete. Require current=4, backups .1–.3=3,2,1, and the open handle to retain snapshot 1.

The test source expects the parent’s internal hook constructor and has not been built or run. Under the old rotate-before-publish behavior, test 1 should fail at the hook because current is absent. Fixtures use unique directories under C:\Users\Administrator\AppData\Local\Temp\XisuraJournalPublication-*; cleanup deletes only the known current/backups, matching temp files inside that owned directory, then removes the directory non-recursively. No production files changed.
