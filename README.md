# BeatSaberPlus (BS+)

**Discord** https://discord.gg/63ebPMC (**Download, Support, Testing, Early releases** and cool new mods coming soon)
**Patreon** https://www.patreon.com/BeatSaberPlus **if you want to support this project development!**

**[READ THE PATCH NOTES ! 🥖](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Patchnotes)**

Current version : 6.4.4

BeatSaber compatibility : 1.40.0 to 1.40.8 AND 1.42.0 to 1.42.3

**Important:** Most modules are disabled by default. Enable them in BeatSaberPlus -> Settings.
*   If you enable the Chat module, it will open a page in your browser for configuration.
*   To use the Multiplayer+ module, go to BeatSaberPlus -> Multiplayer+ and set it up. Use the **Multiplayer+** button on the left panel instead of the **Online** button.

## Main features
- **Chat:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Chat))
	- Kick/Twitch/Youtube chat support.
	- 7TV/FFZ/BTTV Emotes support
	- See subs, follows, raids, bits and channel redeems
	- Polls, Predictions and HypeTrains.
	- Viewer count.
	- Lots of customization options
- **ChatEmoteRain:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Chat-Emote-Rain))
	- See emotes used in chat raining in-game
	- Support for GIF / APNG / PNG / WEBP files
	- Custom emote rain when someone subs
	- Advanced configuration options
- **ChatIntegrations:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Chat-Integrations))
	- Script and automatize your game with powerfull integrations
	- Control your game and mods
	- Control your OBS instance
	- Interact and control your games
	- Voice commands with VoiceAttack
- **ChatRequest:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Chat-Request))
	- Let the viewers request their favorite map!
	- A powerfull !link command that let your viewers known what map you are playing
	- History and Blacklist support
	- Commands for moderation
	- OBS overlay
- **GameTweaker:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Game-Tweaker))
	- Customize game visuals and effects!
	- Precise reaction time and player height
	- Change the light intensity of any map
	- Improve base game UI
- **MenuMusic:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Menu-Music))
	- Replaces menu ambient sounds with music!
	- Plays any songs from your custom levels or your own selection of music
	- Controllable player interface with songs covers
	- A command for viewers to get info about the current song
- **Multiplayer+:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Multiplayer-Plus))
	- A better multiplayer with custom songs support!
	- BeatLeader and ScoreSaber support!
	- Chroma, Noodle, 360, 90 maps support
	- See players avatar
	- Democracy and FFA mode
- **NoteTweaker:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Note-Tweaker))
	- Complete customisation of the game notes and bombs with multi profile system!
	- Precision dots feature
	- Haptics and Arcs customisation
- **SongChartVisualizer:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Song-Chart-Visualizer))
	- Preview map difficulty with a graph that shows NPS (Notes Per Second) in-game!
	- Supports 90 and 360 levels
	- Lots of customization options
 - **SongOverlay:** ([Documentation](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Song-Overlay))
	- Let your viewers known in real time your progress and score during a map
	- Multiple free OBS overlays made by the community

## **Dependencies & Licenses**
### **[Licenses](https://github.com/hardcpp/BeatSaberPlus/wiki#licenses)**

- SongCore [https://github.com/Kylemc1413/SongCore](https://github.com/Kylemc1413/SongCore)

### **[How to install](https://github.com/hardcpp/BeatSaberPlus/wiki#2---How-to-Install)**
### **[See the FAQ](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-FAQ)**
### **[READ THE PATCH NOTES ! 🥖](https://github.com/hardcpp/BeatSaberPlus/wiki/%5BEN%5D-Patchnotes)**

## Building the public modules for Beat Saber 1.47.0

Use a .NET SDK that supports `.slnx` (tested with .NET 11). Set `BeatSaberDir` to a modded Beat Saber 1.47.0 installation with BSIPA, BeatSaberMarkupLanguage and SongCore. Install Camera2 before building if you want its ChatIntegrations actions.

```sh
git submodule update --init --recursive
dotnet build BeatSaberPlus.Public.slnx -c Release -p:BeatSaberDir="/path/to/Beat Saber" -p:DisableCopyToGame=true -p:DisableZipRelease=true
```

This builds the SDK and nine public modules without installing them. Each project's DLL is in its own `bin/Release/net472` directory. To install, copy `ChatPlexSDK_BS.dll` and the desired `BeatSaberPlus_*.dll` files to `Plugins` with the game closed.

## **Special Thanks**:
- **Vred#0001** For art & documentation
- **Brase#6969** For documentation
- **Crafang#8040** For documentation & translation
- **Lucy#9197** For documentation
- **redegg89#9290** For Documentation syntax/grammar

## **Screenshots**
![](https://puu.sh/GO6tf/81ff167aab.png)
![](https://puu.sh/GKKJJ/7a481941c5.png)
![](https://puu.sh/GKPcD/ecee2e5d86.png)
![](https://puu.sh/GH9Rn/d9d4966a04.png)
![](https://puu.sh/GH9RA/f6dc522cd1.png)
![](https://puu.sh/GL7BX/0e5f12cfce.jpg)
