# Road Mishaps

![Road Mishaps](art/PreviewImage.png)

Traffic accidents for Cities: Skylines (CS1). Cars crash, block the road, and your police, ambulances and
fire trucks have to actually get there through the traffic.

Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3825604568
Versão em português: [README.pt-BR.md](README.pt-BR.md)

## What it does

- Random crashes inside your city. The wrecks stay on the road until the responders are done
- Traffic stops before the crash and squeezes through the free lanes
- Responders come from the nearest station, park around the wrecks, and the crews get out on foot
- Police close the road at both ends of the scene
- A highway corridor keeps one lane free, and on two-way roads responders can use the opposite lane
- If nobody shows up in time, a helicopter lands next to the crash
- Three accident levels: breakdown (green icon), crash (orange) and serious (red), each with its own response
- Traffic police stations: tick a police station and it only answers accidents, no crime calls
- Optional: a police car on patrol can answer the accident if it's closer than the station
- Beta: traffic pulls over for vehicles with sirens on

Works with and without TM:PE. Needs [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2040656402).

If you just want to play, subscribe on the Workshop. This repo is for whoever wants to read the code, build it
or help with bugs.

## Building

You need the .NET SDK and the game installed.

```
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Cities_Skylines"
```

`GameDir` must point to the folder that contains `Cities_Data`. After the build, the dll is copied to
`%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\RoadMishaps`, so you can test right away.

## Where things are

```
src/
  Accidents/     accident lifecycle, picking the car, reachability, money
  Response/      dispatch, crews on foot, helicopters, opposite lane
  Scene/         skid, flip, where each vehicle parks at the scene
  Traffic/       vehicle state, routing, pull-over
  Patches/       Harmony hooks
  UI/            options, in-game panel, icons, Chirper
  Config/        settings
  Localization/  translations (11 languages)
docs/GUIA.md     how everything works in detail (Portuguese)
```

## Notes

- The pull-over is visual only: cars are offset in `Vehicle.RenderInstance`, and the simulation isn't touched.
  This keeps it from jittering or breaking paths. The idea came from
  [Right of Way](https://steamcommunity.com/sharedfiles/filedetails/?id=3808510434) by Simlor. If you use it,
  leave the beta option off.
- Random police traffic stops are in the code (`src/Traffic/TrafficStops.cs`) but turned off for now. It's not
  ready yet.
- Turn on "Write debug log" and look for `[RoadMishaps]` in `output_log.txt`. There's also a button in the
  options to trigger a crash right away.

## Known issues

- On curved or steep roads the parked responders can look a bit off
- With lots of mods that change vehicle AI, weird stuff can happen. Let me know

Bugs and ideas: open an issue here or post in the Workshop bug thread. Pull requests are welcome, just keep it
small and test with and without TM:PE.

## License

MIT
