Updated [SettingsWindow.xaml](../../windows/LittleHearts/SettingsWindow.xaml) with the three shared-style group headings and renamed General to System. Updated the shared layout and Windows guidance in [settings-reorg.md](../../docs/briefs/settings-reorg.md).

The Debug build succeeded using an alternate output folder because a DLL in the normal output folder was locked by another process. The build also reported that NuGet vulnerability data was unavailable. Core tests passed: **49 passed, 8 skipped**.

The app was not launched, and no changes were committed.

Check: the stopped test copy held the lock. After quitting it, the normal Debug output rebuilt with 0 errors, and a paired throwaway profile showed the three groups. At 560 x 760 the page now scrolls (System partly visible, About below).
