# Windows: Animations section in Settings

Edit only `windows/LittleHearts/SettingsWindow.xaml` (and its .cs only if a build needs it). Do not touch Mac code. Do not commit.

1. Move the two cards "Send animation" and "Send animation starts from" out of Appearance into a new section titled **Animations**, placed right after Appearance. Same header TextBlock style and margin as the other sections.
2. Rename the card headers, and their AutomationProperties.Name: "Message sent" and "Sent animation starts from".
3. Keep x:Name, event handlers, option order and option text (Direct, Gravity, Basic; Message box, Typed text), so saved choices carry over.
4. Nothing else changes. No "Message received" entry.

Build: `dotnet build windows/LittleHearts/LittleHearts.csproj -p:Platform=x64`. Report in 5 lines or fewer: what changed and the build result.
