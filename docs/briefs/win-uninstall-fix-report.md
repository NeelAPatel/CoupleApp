Implemented the Windows uninstall fix.

The cause is **inferred**: uninstall could continue after its five-second mutex wait while an app process was still running, and recursive deletion stopped at the first error. A running client could then recreate files.

Uninstall now waits for other Little Hearts processes from the same install folder and kills any that remain after the grace period. Deletion retries, continues past locked files, and reports if the folder remains. The installer also deletes the data folder after removing app files. The existing trace lines remain in place.

The Windows app build passed. Both new locked-file and retry tests passed. In the broader test run, 76 passed, 19 were skipped, and one existing registry test failed because the sandbox denied creation of its test key. No install or uninstall was performed.