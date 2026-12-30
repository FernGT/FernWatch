# FernWatch

a watch for gorilla tag that u can actually use :) no menu or anything, just a watch

https://github.com/user-attachments/assets/5899cc3b-9cb9-4404-8c2b-439132f7be27

![what the watch looks like](art/preview.png)

## what's on it

- **music** - shows what's playing on ur pc, and u can pause, skip and all that
- **timer** - a stopwatch, and how long u last without getting tagged
- **lobby** - the code, who's tagged, and an arrow to the closest person
- **leaderboard** - tap the player count on the lobby page to see everyone, and tap a name if u need to report them. the speaker next to a name goes green when they talk, and tapping it mutes them
- **join by code** - when ur not in a lobby, tap JOIN on the lobby page and type the code
- **stats** - fps, ping, speed, ur tags and the region
- **settings** - how big it is, and what alerts u get
- **stump tv** - the message of the day board in the stump shows what's new, and plays ur own videos. there's a little tv on the desk u can take with u too
- **custom computer** - every normal computer in the game turns into an old windows one with a touchscreen
- **the shork** - a shark that sits on top of the computer. u can carry him around and throw him

it also tells u when someone joins or leaves, when u get tagged, and when the lobby master changes

## how to get it

u need gorilla tag on steam with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) already on it

1. close the game
2. download `FernWatch.dll` from [releases](https://github.com/FernGT/FernWatch/releases)
3. put it in `Gorilla Tag\BepInEx\plugins`
4. open the game and look at ur left wrist!!

## how to use it

- hold **X** on ur left controller and tap the watch with ur other hand
- tap the **fern** text to go to the next page

on pc:

- hold **Z** to see the watch on ur screen
- hold **X** too and click stuff with ur mouse

that's it. it also tells u this the first time u use it

## stump tv

![the board in the stump](art/board.png)

put videos in `Gorilla Tag\FernWatch\videos` (normal mp4s work best), go to the message of the day board in the stump and hit **VIDEOS >>**

- press the buttons with either hand, or hold **X** and click them on pc
- the list button shows all ur videos so u can just pick one (folders work too, so u can have youtube, songs, movies and so on), and the loop button plays the same one forever
- it plays mp4, mkv, mov, webm, avi, wmv, mpg, mpeg, m4v, ts, mts, m2ts, 3gp, 3g2, f4v and asf. if one won't play, the tv fixes it by itself with [ffmpeg](https://ffmpeg.org/download.html). if u don't have that, put `ffmpeg.exe` in `Gorilla Tag\FernWatch`
- fixed copies go in `Gorilla Tag\FernWatch\converted`, ur own videos never get changed. copies u haven't watched for 2 weeks get deleted
- only u can see and hear it
- don't want it? set `Enabled = false` under `[Board]` in the config and the normal board comes back

### the little tv

![the little tv](art/portable.png)

it sits on the desk next to the computer, and u can take it to any map

- **vr:** put ur hand on it and hold grip, let go to drop it
- **pc:** hold **X** and click it to pick it up, hold **X** and click again to put it down
- it falls and sits on the ground, and has all the same buttons
- lost it? go to the stump and hit **BRING IT BACK**

## the computer

![the computer](art/computer.png)

it's the game's own computer with all its normal pages, just with a new look and some extra stuff. tap it with ur finger, or hold **X** and click it on pc. the real keys still work too

- **colors** - change ur monke's color
- **screen** - pick the wallpaper, bar color and font. put a picture called `screen.png` in `Gorilla Tag\FernWatch` to use ur own wallpaper
- **commands** - type stuff like `JOIN FERN123`, `SETCOLOR 9 0 0` or `SKIP`. type `HELP` to see them all
- **details** and **mods** - stuff about ur lobby, and what mods u have
- the **Keyboard** button opens a keyboard on the screen, and **Start**, **File**, **View**, **Music** and **Help** all work
- don't want it? set `Enabled = false` under `[Computer]` in the config (the shork's station goes away with it)

## the shork

![the shork on top of the computer](art/shork.png)

- **vr:** put ur hand on him and hold grip. he gets twice as big, and u can throw him like a ball
- **pc:** hold **X** and click him to pick him up, hold **X** and click again to put him down
- lost him? hit **bring him back** on top of any computer, or let go of him near it to put him back
- only u can see him
- don't want him? set `Enabled = false` under `[Shork]` in the config

## updates

when the game starts, the watch asks github if there's a new version. if there is, it asks if u want to update:

- **yes** opens this page and closes the game, then u just swap the `FernWatch.dll` for the new one
- **no** lets u keep using the one u have (it asks again next time u open the game)

## good to know

- it's a mod so use it at ur own risk
- reports are real, it's the same as reporting on the game's own leaderboard, so only do it if they deserve it
- some songs or apps don't say how long the song is, so it just shows `-:--`
- ur settings are in `Gorilla Tag\FernWatch\config.cfg`
- not made by or connected to Another Axiom (the people who make gorilla tag)

## need help?

make an issue on here or email me at [fernGT@pm.me](mailto:fernGT@pm.me)

## credits

made with [Claude AI](https://claude.ai)

the watch part is based on code from [ii Reborn](https://github.com/iimenu/project) (changed december 2026), so thank u to them!!

- Portions Copyright (C) 2025-2026 Goldentrophy Software
- Portions Copyright (C) 2026 The iiMenu Contributors

the computer has ideas from [ComputerInterface](https://github.com/ToniMacaroni/ComputerInterface) by ToniMacaroni, so thank u to them too

the shark is ["The Shork"](https://sketchfab.com/3d-models/the-shork-c7ab406a4832481b9de2e8abbedfd5e0) by [Yoha :3](https://sketchfab.com/miyoha), licensed under [CC BY 4.0](http://creativecommons.org/licenses/by/4.0/). i changed its size and format and added simple shading

it uses the same license they do, GPL-3.0. u can use and change the code, just share urs too if u put it out. the full thing is in [LICENSE](LICENSE)
