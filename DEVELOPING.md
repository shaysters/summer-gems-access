# Developing Summer Gems Access

## Building

```bash
dotnet build src/SummerGemsAccess -c Release -p:GameDir="C:\path\to\SummerGems"
```

This builds against the game's own DLLs and copies the result into `BepInEx\plugins\SummerGemsAccess` of that copy, where BepInEx 5 x64 is installed. Skip the copy with `-p:SkipDeploy=true`. The test tools are kept in the private development repository.

`scripts/package-release.ps1` builds `dist/SummerGemsAccess.zip`; `.github/workflows/release.yml` adds the installer and publishes. The installer is Loadstone with `installer/loadstone.patch`, which finds copies from the itch app (`detect.itch.gameId`), from every other store (`detect.standalone.searchStores`) and unpacked zips (`detect.standalone.searchDownloads`). The patch raises Loadstone's version, so installers already downloaded update themselves.

## How it works

- `Story.cs`: runs first each frame. Notices new scenes, describes the films and nights by their time, reads the bubbles, picks up gems.
- `World.cs`: the player, the gems, the landmarks, and how directions are said.
- `Ground.cs`: where the player can walk, tried square by square with the game's own ground layers, and routes that keep away from edges.
- `Scanner.cs`: the list of what's around.
- `Guide.cs`: leads along a route with words and a beacon; also auto-walk.
- `Walk.cs`: arrow keys and stick for walking, bumps, landmarks nearby.
- `Menus.cs`: every mouse screen of the game as a list.
- `In.cs`: keys, and the pretend mouse pointer that the game's own code reads in place of Unity's.
- `Controls.cs`: controllers, through XInput and winmm, and the names of keys and buttons.
- `Texts.cs`: all descriptions.
- `Settings.cs`, `Sounds.cs`, `Updates.cs`, `Speech/` (Prism).

## Engine facts

- Unity 2020.3.0, Mono, 64-bit, only the old `Input` class. No saves, no PlayerPrefs, no store code, no translations.
- Each day: gems, film, writing, night. Scene names say the day (`Day02_Night`).
- `cameraHolder` is a Cinemachine camera locked behind the body with damping, so holding "right" walks a curve.
- `GiveLetter`: the letter fades unless the pointer is on it. Resting the pretend pointer there makes it wait.
- `PickedUpGemsManager.GetLetterOption` always returns 0, so Leo's second answers are never shown.
- `PickedUpGemsManager` exists from the first beach on. Starting a test in a writing scene makes the second choice fail.

## Test tools (in the private development repository)

`tools/roam.sh PARTS PART1 PART2 METRES [SCENE1 SCENE2]` (with `SEED=n` for other starting points) walks by the guide's words from a grid over the whole beach. It reports a CIRCLE (back within a metre after walking six), a REPEAT (the same words three times in a row) and BLOCKED (something in the way twice or more), with each step.

`python tools/blind.py N new|listen [SECONDS]|press KEY...|walk "Forward and left" SECONDS` plays by ear only: it gives the words a screen reader would get out before the next key or line cuts them off, and the mod's sounds. Have the whole game played this way by someone who hasn't read the code; it finds what the arriving tests can't, such as names that are never heard to the end.

`HeldKeys.cs`: NVDA stops speaking at every repeat of a held key, so repeats of the arrows, W, A, S and D are dropped while the game is in front. No silent test can prove that; listen with NVDA.
