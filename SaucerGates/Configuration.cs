using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace SaucerGates;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    /// <summary>The GATEs to highlight and alert for. Empty means no alerts.</summary>
    public HashSet<Gate> Picked { get; set; } = [];

    public bool OnlyShowPicked { get; set; }

    public int RowCount { get; set; } = 9;

    public int AlertMinutes { get; set; } = 3;

    public bool AlertPopup { get; set; } = true;

    public bool AlertChat { get; set; } = true;

    public bool ShowInServerBar { get; set; } = true;

    public void Save() => Plugin.PluginInterface.SavePluginConfig(this);
}
