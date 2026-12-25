using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace SaucerGates;

public sealed class GateWindow : Window
{
    // How far to look for picked GATEs before giving up.
    private const int MaxSlotsAhead = 3 * 24 * 7;

    private readonly Plugin plugin;

    public GateWindow(Plugin plugin)
        : base("Gold Saucer GATEs###SaucerGates")
    {
        this.plugin = plugin;
        Size = new Vector2(340, 420);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    private Configuration Config => plugin.Config;

    public override void Draw()
    {
        var now = Plugin.Now();
        var current = GateSchedule.SlotStart(now);

        if (plugin.LiveCheck.Mismatches > 0)
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudRed);
            ImGui.TextWrapped("The game ran a different GATE than predicted. A patch may have changed the schedule, so don't rely on this list.");
        }

        ImGui.Text($"Since {Plugin.LocalTime(current)}: {GateSchedule.Predict(current).DisplayName()}");
        ImGui.Separator();

        DrawUpcoming(now, current + GateSchedule.SlotSeconds);

        if (ImGui.CollapsingHeader("Settings"))
            DrawSettings();

        DrawCheckStatus();
    }

    private void DrawUpcoming(long now, long firstSlot)
    {
        if (Config.OnlyShowPicked && Config.Picked.Count == 0)
        {
            ImGui.TextWrapped("No GATEs picked yet. Pick some under Settings.");
            return;
        }

        using var table = ImRaii.Table("upcoming", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp);
        if (!table)
            return;

        ImGui.TableSetupColumn("Time");
        ImGui.TableSetupColumn("GATE");
        ImGui.TableSetupColumn("Starts in");
        ImGui.TableHeadersRow();

        foreach (var (slot, gate) in Upcoming(firstSlot))
        {
            using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.ParsedGold, Config.Picked.Contains(gate));
            ImGui.TableNextColumn();
            ImGui.Text(Plugin.LocalTime(slot));
            ImGui.TableNextColumn();
            ImGui.Text(gate.DisplayName());
            ImGui.TableNextColumn();
            ImGui.Text(Plugin.Countdown(slot - now));
        }
    }

    private IEnumerable<(long Slot, Gate Gate)> Upcoming(long firstSlot) => Enumerable.Range(0, MaxSlotsAhead)
        .Select(i => firstSlot + ((long)i * GateSchedule.SlotSeconds))
        .Select(slot => (Slot: slot, Gate: GateSchedule.Predict(slot)))
        .Where(entry => !Config.OnlyShowPicked || Config.Picked.Contains(entry.Gate))
        .Take(Config.RowCount);

    private void DrawSettings()
    {
        ImGui.Text("Highlight and alert me for:");
        foreach (var gate in GateSchedule.AllGates)
        {
            var picked = Config.Picked.Contains(gate);
            if (!ImGui.Checkbox(gate.DisplayName(), ref picked))
                continue;

            if (picked)
                Config.Picked.Add(gate);
            else
                Config.Picked.Remove(gate);
            Config.Save();
        }

        ImGui.Separator();

        var popup = Config.AlertPopup;
        if (ImGui.Checkbox("Pop-up alert", ref popup))
        {
            Config.AlertPopup = popup;
            Config.Save();
        }

        var chat = Config.AlertChat;
        if (ImGui.Checkbox("Chat alert", ref chat))
        {
            Config.AlertChat = chat;
            Config.Save();
        }

        var minutes = Config.AlertMinutes;
        if (ImGui.SliderInt("Minutes before", ref minutes, 1, 15, flags: ImGuiSliderFlags.AlwaysClamp))
            Config.AlertMinutes = minutes;
        SaveAfterDrag();

        ImGui.Separator();

        var serverBar = Config.ShowInServerBar;
        if (ImGui.Checkbox("Show next GATE in the server info bar", ref serverBar))
        {
            Config.ShowInServerBar = serverBar;
            Config.Save();
        }

        var onlyPicked = Config.OnlyShowPicked;
        if (ImGui.Checkbox("Only list the GATEs I picked", ref onlyPicked))
        {
            Config.OnlyShowPicked = onlyPicked;
            Config.Save();
        }

        var rows = Config.RowCount;
        if (ImGui.SliderInt("Rows", ref rows, 3, 72, flags: ImGuiSliderFlags.AlwaysClamp))
            Config.RowCount = rows;
        SaveAfterDrag();
    }

    private void SaveAfterDrag()
    {
        if (ImGui.IsItemDeactivatedAfterEdit())
            Config.Save();
    }

    private void DrawCheckStatus()
    {
        var check = plugin.LiveCheck;
        var total = check.Matches + check.Mismatches;
        using var color = ImRaii.PushColor(ImGuiCol.Text, ImGuiColors.DalamudGrey);
        ImGui.TextWrapped(total == 0
            ? "Not checked against the game yet. Be in the Gold Saucer when a GATE starts."
            : $"Checked against the game this session: {check.Matches} of {total} correct.");
    }
}
