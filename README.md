# Summer Gems Access

Summer Gems Access is a mod that makes Summer Gems, the short game about three summer days on the beach by 3 of Cups, playable without sight. It reads the letters, the gems and all menus, describes the places, the people and the silent scenes, tells you what's around you on the beach, and guides you there with sound and speech.

It speaks through NVDA, JAWS and other Windows screen readers, and falls back to Windows' built-in voices if no screen reader is running.

- Join the Discord to chat, get help or report problems: <https://discord.gg/KNDXhztGGK>
- Support shaysters on Patreon: <https://patreon.com/ShayMods626>

You can play the whole game with the keyboard or a controller. You never need a mouse. The game itself has no controller support; the mod adds it. The mod is new, and so far it has mostly been tested by Claude in silent runs, so if something goes wrong, please say so on the Discord. Controllers were only tested with simulated button presses, not by hand.

## Requirements

- Summer Gems for Windows, from the developers' [itch.io page](https://3ofcupsgames.itch.io/summer-gems). That's the version the mod was made and tested with. The mod doesn't need any store to run, so a copy from Steam, Epic, GOG, the Xbox app or elsewhere should work too, but the game doesn't seem to be sold there, so none was available for testing.
- A screen reader such as NVDA or JAWS (optional; without one, the mod uses Windows' built-in speech).

## Installing

1. Unpack the game, if you haven't yet: extract `SummerGems.zip` to a folder of your choice. Close the game if it's running.
2. Download **SummerGemsAccessInstaller.exe** from the [latest release](https://github.com/shaysters/summer-gems-access/releases/latest).
3. Run it. It finds the game by itself if you installed it with the itch app or from another store, such as Steam, Epic, GOG or the Xbox app, or if you unpacked it in your Downloads, Desktop or Documents folder or in a folder called Games. If it says the game directory wasn't found, use the Browse button and choose the folder that contains `SummerGems.exe`. The zip has a folder inside it, so that's usually `SummerGems` inside the folder you unpacked to.
4. Choose **Install**. You're asked which key layout you want: standard, or laptop for keyboards without Page Up and Page Down.
5. Start the game as usual. You hear "Summer Gems" and what the title screen looks like.

If the installer won't start and mentions `VCRUNTIME140.dll`, install the [Microsoft Visual C++ Redistributable (x64)](https://aka.ms/vs/17/release/vc_redist.x64.exe) and try again.

### Updating and uninstalling

You only ever download the installer once. When there's a new version, the mod says so on the title screen. Close the game, run the installer you already have, and choose **Update**. It always gets the newest version by itself, and offers to update itself too. The mod's settings stay as they are. To uninstall, run the installer and choose **Uninstall**. The mod loader, BepInEx, stays in the game folder, where it does nothing by itself.

### Installing by hand

If you'd rather not use the installer, first extract [BepInEx 5.4.23.5 for Windows x64](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.5) (`BepInEx_win_x64_5.4.23.5.zip`) into the game folder, the one that contains `SummerGems.exe`. Then extract **SummerGemsAccess.zip** from the mod's release into the same folder. To uninstall a manual install, delete the folder `BepInEx\plugins\SummerGemsAccess`.

The mod doesn't change any of the game's own files.

## Playing

You are Mara, an octopus girl, and you meet Leo, a frog boy, on holiday. Each day has the same parts.

- **The beach:** find three gems. When you pick one up, you hear what it looks like and what Mara thinks of it.
  - Page Down: go through the gems. It says how far away they are and in which direction.
  - g: the guide leads you to the one you heard last.
  - Space: pick up a gem that is in reach.
- **Your favourite:** after the third gem, choose the one you want to keep.
- **A short film:** it plays by itself and is described.
- **The letter:** Mara writes to Leo. Twice, you choose between two moods, and hear what she writes. Then choose Done.
- **The night:** Mara and Leo chat in picture bubbles, which are read out. Then your letter appears, and you decide whether to give it to Leo. If you do, he has one for you, too.

After three days, the end screen holds Leo's letters and your gems.

The game is short, and it doesn't save: if you quit, you start again from the first day.

### Finding your way

- **The guide** tells you which way to push: "Forward and right", for example. The view turns after you by itself, so the direction changes as you walk, and soon you're walking forward. Mara always walks as the game made her: the guide only speaks and sounds. It says "Nearly there" shortly before a gem, so you can slow down. If you run past it anyway, it says so and leads you back; Backspace stops it. Press r to hear how far the next turn is and which way it goes. A beacon sounds from the direction of the way, and ticks high while forward is right.
- **Changing your mind:** choose something else in the list and press g or Shift+g again, and it leads there instead. If you pick up a gem on the way, the guide goes on afterwards.
- **If something is in the way,** you hear a thud and what it is. The guide finds another way and says so.
- **Auto-walk** (Shift+g) goes there by itself. Start walking yourself to take over at any time; the guide then goes on leading you.
- **The list tells you where the way begins** when that isn't the direction the thing itself lies in: "38 metres, ahead. The way there starts to the left."
- **Groups:** besides the gems, the list has people, places, and things out of reach, such as the lighthouse, which you can hear about but not walk to. Houses are measured to the nearest wall. The houses are only to look at. The game stops you a few metres before some of them, on what looks like open sand, and the mod tells you when that's as close as you can get. End and Home change the group.

## Keys

| Key | What it does |
|---|---|
| Arrow keys, or w, a, s and d | Walk. In lists: the arrow keys move, and left and right change the volume. |
| Space or Enter | Pick up, or choose. |
| Backspace | Stop the guide, or go back. |
| Page Down and Page Up | What's around you, next and previous. |
| End and Home | Next and previous group. |
| g | Guide to it, on or off. |
| Shift+g | Auto-walk there, or stop. |
| k | Describe it. |
| l | Describe where you are. |
| v | Where am I. |
| i | What's left to do. |
| r | Repeat, or the next step of the way. |
| m | The mod's settings and the sound glossary. |
| h | Hear the list of keys. |
| Escape | The game's menu, with volume and quit. |

**Laptop layout:** apostrophe and semicolon go through what's around you, and the right and left bracket change the group. You choose the layout in the installer or in the settings. The last choice counts, and all the keys work in both.

You never need the mouse, but it still works as in the original game.

### Controller

The names are those of Xbox and PlayStation controllers. PlayStation 4 and 5 controllers work directly, without Steam or another program.

| Button | What it does |
|---|---|
| Left stick | Walk. |
| Control pad down and up | What's around you, next and previous. In lists: move. |
| Control pad right and left | Next and previous group. In lists: change the volume or a setting. |
| A or cross | Pick up, or choose. |
| B or circle | Stop the guide, or go back. |
| Y or triangle | Guide to it, on or off. |
| LT with Y, or L2 with triangle | Auto-walk there, or stop. |
| X or square | Describe it. |
| Press the right stick | Describe where you are. |
| RT or R2 | Where am I. |
| RB or R1 | What's left to do. |
| LB or L1 | Repeat, or the next step of the way. |
| View, Create or Share | The mod's settings and the sound glossary. |
| Menu or Options | The game's menu, with volume and quit. |
| Press the left stick | Hear the list of buttons. |

## Settings

Press m to open the settings. The game is paused meanwhile.

- Up and Down: choose a setting.
- Left and Right: change it.
- Escape: close the list.

- **Describe what's seen when a scene or place begins:** on or off.
- **Say the pictures in Mara and Leo's speech bubbles:** on or off.
- **Say when you come to a gem or a landmark:** on or off.
- **Walking into something:** nothing, a sound, or a sound and what it is.
- **Directions:** words, clock or compass.
- **Guide directions:** said each time they change, or only when you press r.
- **Guide beacon volume:** off, quiet, medium or loud.
- **Keep the screen reader talking while you hold a walking key:** on or off. NVDA stops speaking each time a held key repeats, so while the game is in front, only the first press of an arrow key, W, A, S or D reaches other programs. No other keys are touched, and nothing is recorded.
- **At night, your letter to Leo:** it waits until you choose. In the original game it fades away after about six seconds unless the mouse is on it, and you can have it that way, too.
- **Key layout:** standard or laptop.
- **Controller button names:** automatic, Xbox or PlayStation.
- **Look for a new version of the mod when the game starts:** on or off. Only the newest version's number is fetched from GitHub; nothing about you is sent.
- **Sound glossary:** hear each of the mod's sounds and what it means.

## Sounds

You can hear these in the sound glossary in the settings.

| Sound | What it means |
|---|---|
| Bright double tone, left or right | The way goes on that side. The beeps come faster as you get closer. |
| Short, high tick | Keep walking forward. If it leans to one side, the way drifts a little to that side. |
| Low, dull beep, left or right | The way is behind you, on that side. |
| Two quick notes going up | You reached a point on the way, and the beacon now leads to the next one. |
| Three notes going up | You've arrived. Let go of the walking keys, or you'll run past. |
| Two soft notes, low then high | A gem is in reach, or you've come to a landmark. |
| Low thud | You're walking against something. |

## Languages

The game is only in English, and so is the mod.

## Good to know

- **Playing again:** in the original game, playing a second time without closing it mixes up the gems and letters and breaks the end screen. With the mod, a new first day starts fresh.
- **Leo's letters:** some of Leo's replies are never shown, because of a mistake in the game itself. The mod leaves that as it is.

## Troubleshooting

- **No speech at all:** make sure `winhttp.dll` and the folder `BepInEx` are in the same folder as `SummerGems.exe`. If they are, start the game again.
- **Something goes wrong:** include the log when you report it. It's `BepInEx\LogOutput.log` in the game folder.

To report a problem or suggest something, ask on the Discord or open an issue on the [GitHub page](https://github.com/shaysters/summer-gems-access/issues).

## Thank you

Thank you to everyone who supports shaysters on [Patreon](https://patreon.com/ShayMods626). You help make these mods possible. Special thanks to:

- Minionslayer
- Haru
- Bradley Renshaw
- Shisha Shaf

## Credits

This project was developed by [Shaysters](https://github.com/shaysters) with Claude Code, Anthropic's AI coding assistant, which wrote the code and the descriptions.

Speech is provided by [Prism](https://github.com/ethindp/prism) by Ethin Probst, under the MPL-2.0 license. The license files are in `BepInEx\plugins\SummerGemsAccess\Prism`. The mod is loaded by [BepInEx](https://github.com/BepInEx/BepInEx).

The list of what's around you follows the scanner of [Darkvision](https://github.com/bradjrenshaw/darkvision-wotr) by [Bradley Renshaw](https://github.com/bradjrenshaw). The installer is built with his [Loadstone](https://github.com/bradjrenshaw/loadstone), with an addition that finds games from itch.io and any other store.

Summer Gems is made by 3 of Cups. This mod isn't affiliated with or endorsed by them, and contains none of the game's files.

The mod is under the [MIT license](https://github.com/shaysters/summer-gems-access/blob/main/LICENSE): you may use, change and share it, as long as the copyright notice and the license stay with it. Parts made by other people, such as Prism, keep their own licenses.

## For developers

How the mod works and how to build it is in [DEVELOPING.md](https://github.com/shaysters/summer-gems-access/blob/main/DEVELOPING.md).
