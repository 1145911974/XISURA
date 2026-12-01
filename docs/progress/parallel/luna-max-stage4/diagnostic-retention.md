# Diagnostic export retention

The service builder writes each export to a GUID-named zip, closes it before returning the path, and exposes DeleteAsync(Guid) for explicit cleanup. Existing DiagnosticBundleBuilderTests.Delete_removes_only_the_export_named_by_its_guid already checks that a sibling file survives deletion, so this task does not duplicate it.

Added two tests: one opens the retained zip with a second reader after the builder and request locals have left scope; the other observes an on-disk zip creation, cancels the active write, and checks that no partial archive remains and the sibling file is unchanged. This targets DiagnosticBundleBuilder.BuildAsync cancellation cleanup, distinct from SupportDiagnosticBundleTests.Cancelled_export_does_not_write_an_archive, which only checks an in-memory export.

Fixtures use only C:\Users\Administrator\AppData\Local\Temp\XisuraDiagnosticRetention-* and remove tracked files plus GUID zip outputs individually; directory cleanup is non-recursive. No dotnet command was run; integration verification is left to the main agent.
