using System;
using System.Linq;
using Dalamud.Game.Command;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Interface.ImGuiNotification;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.GoldSaucer;
using GameFramework = FFXIVClientStructs.FFXIV.Client.System.Framework.Framework;

namespace SaucerGates;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/gates";
    private const uint GoldSaucerTerritory = 144;

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IDtrBar DtrBar { get; private set; } = null!;
    [PluginService] internal static IChatGui ChatGui { get; private set; } = null!;
    [PluginService] internal static INotificationManager Notifications { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly WindowSystem windowSystem = new("SaucerGates");
    private readonly GateWindow window;
    private readonly IDtrBarEntry serverBar;

    private long lastTick;
    private long alertedSlot;

    public Configuration Config { get; }

    public LiveCheck LiveCheck { get; } = new();

    public Plugin()
    {
        Config = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        window = new GateWindow(this);
        windowSystem.AddWindow(window);

        serverBar = DtrBar.Get("Saucer GATEs");
        serverBar.OnClick = _ => window.Toggle();

        CommandManager.AddHandler(CommandName, new CommandInfo((_, _) => window.Toggle())
        {
            HelpMessage = "Show upcoming Gold Saucer GATEs.",
        });

        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenMainUi += window.Toggle;
        PluginInterface.UiBuilder.OpenConfigUi += window.Toggle;
        Framework.Update += OnUpdate;
    }

    public void Dispose()
    {
        Framework.Update -= OnUpdate;
        PluginInterface.UiBuilder.OpenConfigUi -= window.Toggle;
        PluginInterface.UiBuilder.OpenMainUi -= window.Toggle;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        CommandManager.RemoveHandler(CommandName);
        serverBar.Remove();
        windowSystem.RemoveAllWindows();
    }

    /// <summary>Server time in Unix seconds, or the PC clock before the game has one.</summary>
    public static long Now()
    {
        var server = GameFramework.GetServerTime();
        return server > 0 ? server : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }

    public static string Countdown(long seconds) => seconds >= 3600
        ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
        : $"{seconds / 60}:{seconds % 60:00}";

    public static string LocalTime(long unixSeconds)
    {
        var time = DateTimeOffset.FromUnixTimeSeconds(unixSeconds).ToLocalTime();
        return time.ToString(time.Date == DateTime.Today ? "HH:mm" : "ddd HH:mm");
    }

    private void OnUpdate(IFramework framework)
    {
        var now = Now();
        if (now == lastTick)
            return;
        lastTick = now;

        UpdateServerBar(now);

        if (!ClientState.IsLoggedIn)
            return;

        AlertIfDue(now);
        CheckPrediction(now);
    }

    private void UpdateServerBar(long now)
    {
        serverBar.Shown = Config.ShowInServerBar;
        if (!Config.ShowInServerBar)
            return;

        var next = GateSchedule.SlotStart(now) + GateSchedule.SlotSeconds;
        var doubt = LiveCheck.Mismatches > 0 ? " (?)" : string.Empty;
        serverBar.Text = $"{GateSchedule.Predict(next).DisplayName()}{doubt} in {Countdown(next - now)}";
        serverBar.Tooltip = "Upcoming GATEs\n" + string.Join('\n', Enumerable.Range(0, 4)
            .Select(i => next + (i * GateSchedule.SlotSeconds))
            .Select(slot => $"{LocalTime(slot)}  {GateSchedule.Predict(slot).DisplayName()}"));
    }

    private void AlertIfDue(long now)
    {
        var next = GateSchedule.SlotStart(now) + GateSchedule.SlotSeconds;
        if (next == alertedSlot || next - now > Config.AlertMinutes * 60)
            return;

        var gate = GateSchedule.Predict(next);
        if (!Config.Picked.Contains(gate))
            return;

        alertedSlot = next;
        var message = $"{gate.DisplayName()} starts in {Countdown(next - now)}.";
        if (Config.AlertPopup)
            Notify(message, NotificationType.Info);
        if (Config.AlertChat)
            ChatGui.Print(message, "GATE");
    }

    private void CheckPrediction(long now)
    {
        var live = ReadLiveGate();
        if (!LiveCheck.Update(now, live))
            return;

        var predicted = GateSchedule.Predict(GateSchedule.SlotStart(now)).DisplayName();
        var actual = live!.Value.DisplayName();
        Log.Warning($"Wrong prediction for {LocalTime(GateSchedule.SlotStart(now))}: expected {predicted}, game is running {actual}.");
        if (LiveCheck.Mismatches == 1)
            Notify($"Expected {predicted}, but the game is running {actual}. A patch may have changed the schedule.", NotificationType.Warning);
    }

    private static unsafe Gate? ReadLiveGate()
    {
        if (ClientState.TerritoryType != GoldSaucerTerritory)
            return null;

        var manager = GoldSaucerManager.Instance();
        var director = manager == null ? null : manager->CurrentGFateDirector;
        if (director == null || director->GateType == GateType.None || director->Flags.HasFlag(GFateDirectorFlag.IsFinished))
            return null;

        return (Gate)director->GateType;
    }

    private static void Notify(string message, NotificationType type) => Notifications.AddNotification(new Notification
    {
        Title = "Saucer GATEs",
        Content = message,
        Type = type,
        InitialDuration = TimeSpan.FromSeconds(10),
    });
}
