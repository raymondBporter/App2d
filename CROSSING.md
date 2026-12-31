# The Crossing

Take medicine across the river, build a cabin and trade with other travellers. The number beside `/ 7680` in the HUD gives your position along the road. East is right.

## Start on Windows

Extract the full Windows x64 package. Open **Play The Crossing.cmd** for solo play or **Stampede.cmd** for the separate rescue challenge. Press **Enter** at the briefing.

From the source folder with the .NET 11 SDK installed, choose one command. Replace the example IP with your host's address.

```powershell
dotnet run --project App2d -- --crossing
dotnet run --project App2d -- --host
dotnet run --project App2d -- --join 192.168.1.25
```

## Play together and save

Use identical builds on a trusted private LAN only. There is no authentication. Keep TCP port 37521 off the public internet.

One player opens **Host on LAN.cmd**, starts playing and finds the active adapter's IPv4 address with `ipconfig`. Up to three guests open **Join on LAN.cmd** and enter that address. Use `127.0.0.1` for two windows on one PC. Guests occupy reusable slots. A later guest can inherit a previous traveller's inventory and skills. Opening menus leaves the shared world running. Closing the host ends the session.

Solo and host games save every 12 seconds of play, on exit and with **F8**. Look in `%LOCALAPPDATA%\App2d` for `crossing.json` or `crossing-lan.json`. A custom host port gets a separate save. Guests rely on the host's save.

## First freight run

1. At the striped stall near 320, tap **Y** twice for herbs, then **K** to brew tonic.
2. Walk to the handcart at 460. **Backspace** hitches it for 32 kg more capacity. Heavy loads slow you down.
3. At 2816, take the bridge. If the span breaks, face the river and press **2** to freeze it for nine seconds.
4. At the clinic near 6950, press **I**. An undersupplied clinic pays 20 gold. Bringing the west cart earns 8 extra. **Backspace** parks it after you unload enough.

## Field controls

- **A/D** move, **Space** jump, **Shift** dash. **0** toggles glider form. Hold jump to soar.
- **F/Q** use either hand. **C/V/R/G** cast equipped spells. **F7** opens equipment.
- **Tab** pack, **M** road book and spells, **F9** inspect nearby materials, **P** pause.
- **N** select cargo, **L** drop, **I** gather or interact, **K** craft. **Y/U** buy or sell. **J** steals. Press **I** near a wanted player for a bounty.
- **Z** chops trees, cuts rope or toggles the sluice at 3430. **Insert** spends two timber to repair the bridge near the river or build a moving lift elsewhere.
- **1–9** cast fire, ice, lightning, wind, blast, earth, gravity, slow and pull respectively. Aim with **W/S**.
- Hold **B** to lift a rock and release to throw. **T** triggers rockfall. **H** calls a charge.
- Feed the same grazer twice with **O** using grain or herbs. **X** toggles stay and follow.

## Your cabin

Gather two timber at 1380 and iron ore at 2200. Return to 1020 and press **I** to build. **F10** lists one selected item or reclaims it. Another player can buy it with **Y**. A travelling customer visits in solo play.

For a garden, bring two timber and a hide. Craft a snare from one timber and one ore. Press **I** at 3600 to set it, then again after 12 seconds for a hide.
