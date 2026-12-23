# Changelog

## 1.2.1

New:

- Police traffic stops are back (beta, off by default). A police car follows a car, pulls it over and the officer
  walks to the driver
- Some drivers run. Two more police cars come to help, but if they can't stop the car in 60 seconds it gets away
- With traffic stops on, traffic police stations keep up to 5 cars on patrol
- Warning before an accident (off by default): a yellow icon shows the car that is about to crash. Click it to watch
- New mod window, with a list of what's happening in the city. Click a line to go there
- New look for the options, and the guide now opens inside the game
- Works with UnifiedUI
- Paramedics bring a stretcher

Pull-over (beta):

- Emergency vehicles have priority at junctions and roundabouts
- Cars stopped at a red light can cross it if an emergency vehicle is stuck behind them. With TM:PE it depends on its
  rules
- New option: vehicles going to an accident have priority over other emergency calls

Fixed:

- Emergency vehicles parking on top of other cars, or on the grass
- Emergency vehicles stuck at a junction on the way to an accident. After 3 seconds they pass through the cars

## 1.2.0

- New option "Police on patrol can respond" (off by default): the nearest police car on patrol answers the accident
  when it is closer than a station with a free car, so accidents still get police when every station has its cars
  out on patrol. With traffic police stations ticked, only their cars are called. Cars returning to the station,
  carrying criminals or on an emergency call are left alone.
- Fixed: police cars from traffic police stations went on regular patrol after an accident was cleared. They now go
  back to their station.
- Fixed: service buildings turned off with their on/off button still sent vehicles to accidents.
- Options now show short names only, and an "Instructions" button below the language opens the full guide.

## 1.1.9

- New accident scenes: emergency vehicles park in fixed spots around the wrecks, with space between them. Fire trucks
  stay closest to the wrecks, ambulances in the middle and police cars at both ends closing the road. Each road type
  has its own layout: highway, avenue, two-way street and one-way street. The first vehicle of each kind takes the
  first spot, so smaller responses only use part of the scene.
- Accidents close to a junction move the whole scene back along the road, so the spots ahead of the wrecks no longer
  fall inside the junction and the emergency vehicles still park in their spots instead of lining up behind each other.
- Accidents only happen on public roads: no longer in parking lots, on roads that are part of a building or asset,
  or on other networks such as paths.
- BETA pull-over: cars now steer like real cars. They can only move sideways while rolling forward, turning the
  wheel gradually, so they no longer slide, drift or jump into place. A stopped car creeps forward slowly (up to 5 m)
  to make room; on a fast road the lane change is long and gentle.
- BETA pull-over: cars in the emergency vehicle's lane (and oncoming cars) move to their right, brake to a stop and
  wait there until the emergency vehicles have passed, for at most 10 seconds, so traffic never stays stuck behind an
  emergency vehicle that is not moving. Then they drive on and steer back into their lane within a few metres (1 to
  6 m, different for every car), instead of driving on along the curb.
- BETA pull-over: cars right at the stop line of a junction or traffic light (within 10 m), or already inside one,
  no longer pull over or stop for the emergency vehicle; the rest of the queue still makes room. They keep going with
  the traffic and the emergency vehicle follows them, so cars stopped at the entry of a turn or at a light no longer
  lock up the junction.
- BETA pull-over: smoother movement. Every car reacts, rolls forward and steers at its own pace, eases to a stop
  instead of halting at once, and follows its real speed smoothly instead of in steps.
- BETA pull-over: once a car decides which side to move to, it keeps that choice until the emergency vehicle has
  passed, so cars no longer shake back and forth when several emergency vehicles pass or the road bends.
- BETA pull-over: cars move aside one by one as the emergency vehicle gets close instead of the whole queue at once.
- BETA pull-over: every car moves to its own right (left in left-hand traffic), a little further than before, and
  the emergency vehicle passes on the other side. Cars in a lane to the right of the emergency vehicle also move
  over a bit; cars to its left stay where they are.
- BETA pull-over: on two-way roads with one lane each way, oncoming cars also slow down and move to their own side,
  so the emergency vehicle can use the middle of the road.
- The pull-over options have their own group in the mod options: "Road Mishaps - Pull-over (BETA)".
- New BETA option "One car at a time" (off by default): only the car right in front of the emergency vehicle pulls
  over; the next one starts once it is aside, and the emergency vehicle waits behind each car until it has made room.
  Oncoming cars and cars in other lanes stay where they are.
- BETA pull-over: cars in the emergency vehicle's way are found by its route (the lane it will take on each road)
  instead of a straight line ahead of it, so traffic also makes way on curves, ramps and junction approaches, where
  emergency vehicles used to get stuck behind cars that never moved.
- BETA pull-over: cars react earlier (about 4 seconds before the emergency vehicle reaches them) and move aside
  faster, so the way is already open when it arrives. The emergency vehicle never drives through them: it brakes a
  little behind a car that is still moving over and passes once the car is aside. Cars that make way are no longer
  slowed to a crawl, so the queue keeps moving.
- BETA pull-over: cars in the other lanes only move aside when a car is in the emergency vehicle's lane ahead. When
  its lane is free, nobody moves.
- Fixed the X button not removing the mod's Chirper messages.
- Fixed the in-game panel and the options menu showing different values: changing a setting in one now updates the
  other right away.
- Crashes send at most 2 ambulances, one for each car. Serious accidents still send the number set in the options.
- A spot that one vehicle could not use stays free for the next one, so the last vehicle of each kind no longer ends
  up without a spot.
- Spots that would overlap a wreck, another emergency vehicle or traffic are moved up to 12 m forward or back, or the
  next spot is used. Spots that would end up off the road are pulled back onto the nearest lane.
- Emergency vehicles start parking about 50 m before the accident, so they can reach the spots behind it, and they may
  pass through the scene while parking.
- Serious accidents close every lane, in both directions on two-way roads. Traffic stops before the last emergency
  vehicle behind the scene instead of a fixed distance, with 12 m to spare, from the moment of the crash.
- On short roads between two junctions, spots may reach up to 12 m into the junction instead of leaving the emergency
  vehicles without a spot.
- Emergency vehicles only start parking once they are on the road of the accident, and only traffic on that road is
  held, so responders no longer stop on a side street or cut through buildings around a corner. When the wrecks block
  the junction into that road, responders within 30 m of it, or stuck in the queue on their way into it, still arrive.
- Emergency vehicles no longer park inside each other: every vehicle already at the scene, however it got there,
  keeps its space, and a spot is only used when nothing is there.
- Crashes and serious accidents close the road: regular traffic stops before the scene, even cars that turn into the
  road close to it.
- Emergency vehicles answering other calls drive through the closed scene and the stopped traffic instead of getting
  stuck. Responders of the accident itself only pass the stopped traffic, then park in their spot.

## 1.1.8

- Police, hospitals and fire stations whose building AI was replaced by another mod are recognised again (their car
  count is read from the building), so they can respond to accidents. This fixes police never responding with the
  Prison Helicopter mod.
- A station is only "busy" when its own police cars, ambulances or fire trucks are all out: other vehicles of the
  building, such as prison vans, no longer count.
- New options: ambulances at crashes and serious accidents, and fire trucks at serious accidents (1 to 4 each, like
  the police cars).
- Traffic police station: police stations have a new "Use only for traffic incidents" checkbox, shown below the
  building panel. While at least one station is marked, only marked stations are sent to accidents, and they stop
  answering crime calls. With no station marked, every station answers as before. The choice is saved with the city.
- Emergency vehicles at the scene keep their emergency lights flashing and their headlights and rear lights on, with
  the siren and engine sound off.
- Accidents no longer happen on roads the emergency services cannot drive to, such as a one-way highway that only
  enters the city: the reachability check now follows the direction of the lanes.
- BETA police traffic stops are turned off for now. The option stays in the menu, greyed out.
- When no vehicle can be sent, the log says why: no capacity (and which building AI), all busy, or no matching
  vehicle.

## 1.1.7

- Emergency vehicles no longer stop on the other side of a divided highway or on a bridge next to the accident: they
  only arrive when their route is about to reach the road of the accident.
- Right of Way: crashed cars and emergency vehicles parked at the scene no longer move aside when another emergency
  vehicle passes.
- Helicopters are no longer sent to accidents on bridges, where they cannot land; the ground responders keep going
  until the deadline.
- Faster station search: hospitals, police and fire stations and helipads are found from the game's list of service
  buildings instead of checking every building in the city.
- Crashed and broken-down cars no longer make engine sounds while they are stopped at the scene.

## 1.1.6

- Crash animation: the cars jolt forward and spin into place instead of appearing already crashed.
- Smoother accident animations: skids, rollovers and responders parking are drawn every frame, without jumps.
- Rollovers are a little slower and the car bounces when it lands.
- Fixed smoke not showing after loading another city without restarting the game.
- BETA pull-over: fixed emergency vehicles that already arrived at the scene still moving aside.
- Emergency vehicles that cannot reach their parking spot next to the accident now drive up their own lane and stop
  just behind the scene (keeping a gap to any vehicle ahead), instead of staying about 30 m away.
- The option to hide the mod button is back.
- Fixed emergency vehicles not finding a route to accidents in tunnels, which made the mod send a helicopter that
  could not land there. Helicopters are no longer sent to tunnels.
- Hazard lights: broken-down and crashed cars flash both turn signals until the scene is cleared (part of the visual
  effects option; only on vehicle models that have turn signal lights).
- Chirper alerts now come from "Emergency Dispatch" instead of a random citizen.
- New option: time to clear the scene after the rescue (default 45 s, each accident varies up to 25%).
- New option: distance where traffic stops before the accident (default 30 m).
- For modders: `RoadMishaps.AccidentEvents.AccidentCleared` (vehicle A, vehicle B, position, level) is raised on the
  simulation thread when an accident closes, before the wrecks are removed. Level: 0 breakdown, 1 crash, 2 serious.

## 1.1.5

- New icons: green for breakdowns, orange for crashes, red for serious accidents, and a new mod button.
- Emergency vehicles show "Responding to accident" as their status.
- Sirens go quiet once the emergency vehicles reach the scene; only the lights keep flashing. Fire trucks keep
  their siren on all the way to the accident.
- Traffic slows down when passing an accident on the same road.
- Sudden lane changes have a 50% chance of causing a crash, at most once every half of the accident interval.
- Crashes in the rain always show the car skidding.
- Overturned cars give off smoke. New option to turn visual effects off.
- If every vehicle is busy, the accident waits for a free one until the deadline. A new option (off by default) sends
  an extra vehicle instead, for 10,000 per vehicle in Simulated mode.
- An emergency vehicle stuck for 20 seconds far from the accident asks for a new route (up to twice). With TM:PE
  Advanced Vehicle AI the new route avoids heavy traffic.
- Fixed vehicles stuck on the road forever: cars held by an accident are saved as free vehicles, so the save stays
  clean even if the mod is removed, and a new vehicle no longer inherits the state of a removed one.
- Crashes caused by rain or by a sudden lane change are not affected by the level chances: they are always a crash or a
  serious accident.
- Works with Vehicle Selector: responders use the vehicles chosen for each station.
- BETA pull-over: cars roll a little forward while moving aside, like a real driver making way, and the emergency
  vehicle moves further to the other side when passing. Emergency vehicles no longer crawl behind cars that are
  moving aside or behind trailers, and never drive through each other.
- BETA traffic stops: the police car first follows the driver with lights on (blue shield) and only then both pull
  over (yellow shield). Click the shield to move the camera there and watch the stop.
- Simpler options: the fire truck, ambulance and police options and most other on/off settings were removed; those
  features are always active.
- New languages: Polish, Russian and Korean.

## 1.1.4

- Accident levels with icon colors: breakdown (yellow, one police car parks right behind), crash (orange, one
  police car and one ambulance) and serious (red, fire truck, ambulance and police).
- New BETA option: police pull over random vehicles, highways included; both park at the road edge, the officer
  walks to the car for 2 seconds and then both drive on.
- Traffic stops show a blue shield icon on the map, have a chance setting (%) and may end with a fine: +1,000 for
  the city in Simulated mode, or nothing found.
- Click an accident icon to show arrows over its emergency vehicles, on their way or on scene: red for fire, blue
  for police, white for ambulance.
- When no vehicle is free, the accident calls again every 10 seconds until the deadline.
- A broken-down car that no police car reached drives on instead of vanishing.
- Rewards and penalties now depend only on the ambulance and fire truck; the police keep the scene open until they
  arrive.
- New options: chance of each accident level and police cars at serious accidents.
- Cars can skid on wet roads before crashing (can be turned off).
- Police positions depend on the road: inclined and in line on streets, V on avenues, further back on highways.
- Parking spots no longer go past a junction.
- Responders park closer to the real crash position on the lane.
- Clearer and shorter log for busy vehicles and missing helicopters.
- The mod button can be dragged anywhere on the screen with the mouse; its position is saved.
- The two "pass through traffic" options were merged into a single "Ghost mode" option.
- New option to turn the mod off in game; active accidents end at once.
- Fixed police never showing up: the scene now waits for the police car before closing.
- The nearest police station that really has a police car responds; prisons and prisoner vans are never sent.
- Removed the "Simulate Cities: Skylines 2" mode.

## 1.1.3

- New BETA option: traffic pulls over and opens an emergency corridor for vehicles with sirens (visual-only shift, no jitter).
- Fixed police cars stuttering while forming the V roadblock.
- Responders now park right behind the wrecks: ambulance, fire and maintenance trucks line up close to the crash,
  with the police V behind them.
- Vehicles without sirens (buses, trucks, service vehicles) also pull over for those with sirens on.
- Removed traffic cones: no props or extra assets are needed anymore (this also fixes the ice cream props).
- Faster vehicle lookups using the game's vehicle grid instead of scanning every vehicle.
- Code cleanup: named Harmony parameters, English log messages, one type per file.

## 1.1.2

- "Simulate Cities: Skylines 2" mode, crews on foot, police V roadblock, emergency corridor on highways,
  opposite-lane bypass, native helicopter landing, 8 languages, TM:PE compatibility.
