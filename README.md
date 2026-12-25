# Saucer GATEs

A small Dalamud plugin for FFXIV that shows which Gold Saucer GATE is next.

- `/gates` lists upcoming GATEs in your local time.
- The server info bar shows the next GATE and a countdown. Click it to open the list.
- Tick the GATEs you care about under Settings to get an alert before they start.

It only displays information. It doesn't play anything for you or send anything to the game servers.

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, paste this link, click **+**, then save:

   ```
   https://github.com/azam997/SaucerGates/releases/latest/download/repo.json
   ```

3. Type `/xlplugins`, search for **Saucer GATEs** and install it.

Updates show up in the plugin installer like any other plugin.

## How it works

GATEs aren't really random. Each one is picked from the time it starts, the same way the game picks weather, so the schedule is the same on every world and can be worked out in advance.

A game patch can change the odds. While you're in the Gold Saucer, the plugin compares its prediction with the GATE that is actually running and warns you if they differ. If that happens, the weights in [`GateSchedule.cs`](SaucerGates/GateSchedule.cs) need updating.

## Releasing a new version

Push a tag and GitHub builds and publishes it:

```
git tag v0.2.0
git push origin v0.2.0
```

## Credits

The GATE algorithm and weights were worked out by [rooroodev](https://github.com/rooroodev/ffxivgateschedule).
