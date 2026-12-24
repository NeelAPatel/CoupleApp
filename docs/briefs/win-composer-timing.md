# Windows: composer slide-in should move with the send flight

File: `windows/LittleHearts/Views/PairedView.xaml.cs` only (AnimateSendAsync, RunComposerEntranceAsync). Do not commit.

Today the message box slides/fades back in only after the connected animation completes, over 220 ms linear, so it trails and feels slow.

Change for SendAnimationSource.MessageBox:
1. Start the entrance right after `TryStart` succeeds, delayed 50 ms (storyboard BeginTime). Don't wait for the flight to complete. Keep the box hidden during the delay.
2. Match the flight's duration and easing (values from the WinUI source). Use splined key frames (KeySpline) for both Y and Opacity:
   - Direct: 200 ms, cubic-bezier(0.1, 0.9, 0.2, 1.0)
   - Gravity and Basic: 300 ms, cubic-bezier(0.8, 0.0, 0.2, 1.0)
3. Keep the existing cancel/revision cleanup (a second send mid-animation must leave the box visible and usable), and the animations-disabled path.
Keep the diff minimal.

Build: `dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64`. Report in 5 lines or fewer.
