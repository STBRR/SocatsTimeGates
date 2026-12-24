# TimeGates
Set how long the story chapters make you wait in SPT 5.0, for trader responses and for story crafts.

- Settings page: SIC (https://127.0.0.1:6969) -> Mods -> TimeGates
- Or edit `user/mods/TimeGates/config.json`: change `minutes` (0 = no wait), then click "Reload config.json" on the page or restart the server.
- To see how long running story waits still take, switch on "Log time left on running story waits" on the page (`logStoryWaitsEvery2Minutes`). The server console then lists them every 2 minutes.

Build with `dotnet build -c Release`. It copies the mod into the SPT mods folder set by `SptRuntime` in the csproj.
