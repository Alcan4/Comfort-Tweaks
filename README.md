# Comfort Tweaks

**See where your comfort comes from, find the best spot to rest, and make the Rested buff work the way you like.**

![Comfort Tweaks. See where your comfort comes from, find the best spot to rest, and make Rested work the way you like.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/title.jpg)

![F6 opens the comfort panel: the pieces that give you comfort, the ones you are missing with the best first, what gets you to your target comfort, and why you can't rest. The pieces glow and a ring shows the range.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/comfort-panel.jpg)

![F7 colours the floor from red to green by the comfort you would get there. A black border means no fire, a white border no roof.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/heatmap.jpg)

![While you hold a piece you see how much comfort it adds here, such as a wolf rug with +2.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/preview.jpg)

![Three potions from the cauldron make you Rested as a home with that much comfort would: Campfire in a Bottle like comfort 1, Bonfire like comfort 6 and Livingroom like comfort 11. How long that lasts depends on your settings. Set their crafting station to Disabled if you don't want them.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/potions.jpg)

![Settings with their defaults: comfort range 10 m, 20 s of resting, Rested for at least 8 minutes and 1 more per comfort level, experience, regeneration, damage, run speed, carry weight and the warning before Rested ends. Also the comfort of every piece, comfort without a roof, travelling, and seasonal pieces all year.](https://raw.githubusercontent.com/Alcan4/Comfort-Tweaks/main/docs/pictures/settings.jpg)

## Installation

Needs [BepInExPack Valheim](https://valheim.hexium.gg/mods/denikson/BepInExPack_Valheim). Install Comfort Tweaks with a mod manager, or by
hand:

1. Extract the archive into a temporary folder, not straight into the Valheim folder.
2. Copy `ComfortTweaks.dll` into `BepInEx/plugins/ComfortTweaks`.
3. **Updating from 3.3.11 or older by hand?** Delete the old `ComfortTweaks.dll` that lies directly in `BepInEx/plugins`, so the mod
   doesn't load twice.

### Multiplayer

Install the same version on the server and on every client. The server's settings then apply to everyone, unless you turn off
**Config Locked**.

## Configuration

Everything is in `BepInEx/config/xyz.alcan.comfortcalc.cfg` after the first start. The panel, heatmap, preview and warning can be changed or
switched off there too.

## Compatibility

All optional:

- **[Jewelcrafting](https://valheim.hexium.gg/mods/Smoothbrain/Jewelcrafting):** comfort gems and jewelry.
- **[Groups](https://valheim.hexium.gg/mods/Smoothbrain/Groups):** bonus comfort when your group rests together. Turn on **Enable Group Buff** first.

<details>
<summary><b>Performance</b></summary>

The panel and the heatmap only work while they're open, and the heatmap spreads its work over many frames.

</details>

<details>
<summary><b>Languages</b></summary>

English, German and Ukrainian.

</details>
