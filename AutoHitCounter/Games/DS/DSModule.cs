//

using System;
using System.Collections.Generic;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Models;
using AutoHitCounter.Services;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DS.DSCustomCodeOffsets;
using static AutoHitCounter.Games.DS.DSOffsets;

namespace AutoHitCounter.Games.DS;

public class DSModule : IGameModule, IDisposable
{
    private readonly IMemoryService _memoryService;
    private readonly IStateService _stateService;
    private readonly HookManager _hookManager;
    private readonly ITickService _tickService;
    private Dictionary<uint, (string Name, int Required, int Hit)> _events;

    private DateTime? _lastHit;
    private DSHitService _hitService;
    private DSEventService _eventService;
    private DSEmevdEventService _emevdEventService;
    private DSRunStartService _runStartService;
    private DSSettingsService _settingsService;
    private EventLogReader _eventLogReader;
    private EventLogReader _emevdEventLogReader;

    public event Action OnHit;
    public event Action OnEventSet;
    public event Action<List<EventLogEntry>> OnEventLogEntriesReceived;
    public event Action<long> OnTimeChanged;
    public event Action OnRunStart;

    public DSModule(IMemoryService memoryService, IStateService stateService, HookManager hookManager,
        ITickService tickService, Dictionary<uint, (string Name, int Required, int Hit)> events)
    {
        _memoryService = memoryService;
        _stateService = stateService;
        _hookManager = hookManager;
        _tickService = tickService;
        _events = events;

        stateService.Subscribe(State.Attached, Initialize);
        _lastHit = DateTime.Now;
    }

    private void Initialize()
    {
        DSOffsets.Initialize(_memoryService.BaseAddress);

        _settingsService = new DSSettingsService(_memoryService);
        ApplySettings(onlyEnabled: true);

        Base = _memoryService.AllocCustomCodeMem();

#if DEBUG
        Console.WriteLine($@"Code cave: 0x{(long)Base:X}");
#endif

        _hitService = new DSHitService(_memoryService, _hookManager);
        _eventService = new DSEventService(_memoryService, _hookManager, _events);
        _runStartService = new DSRunStartService(_memoryService, _hookManager);
        _eventLogReader = new EventLogReader(_memoryService,
            Base + EventLogWriteIdx,
            Base + EventLogBuffer);
        _eventLogReader.EntriesReceived += entries => OnEventLogEntriesReceived?.Invoke(entries);
        _emevdEventService = new DSEmevdEventService(_memoryService, _hookManager, _events);
        _emevdEventLogReader = new EventLogReader(_memoryService,
            Base + EmevdEventLogWriteIdx,
            Base + EmevdEventLogBuffer);
        _emevdEventLogReader.EntriesReceived += entries => OnEventLogEntriesReceived?.Invoke(entries);

        _eventService.InstallHook();
        _emevdEventService.InstallHook();
        _hitService.InstallHooks();
        _runStartService.InstallHook();

        _tickService.RegisterGameTick(Tick);
    }

    private void Tick()
    {
        if (_runStartService.IsNewGameStarted()) OnRunStart?.Invoke();

        if (!IsLoaded()) return;

        if (_hitService.HasHit() && (_lastHit == null || (DateTime.Now - _lastHit.Value).TotalSeconds > 3))
        {
            OnHit?.Invoke();
            _lastHit = DateTime.Now;
        }

        if (_eventService.ShouldSplit())
        {
            OnEventSet?.Invoke();
        }

        if (_emevdEventService.ShouldSplit())
        {
            OnEventSet?.Invoke();
        }

        _eventLogReader.Poll();
        _emevdEventLogReader.Poll();

        var igtPtr = (nint)_memoryService.Read<uint>(GameDataMan.Base) + GameDataMan.Igt;
        OnTimeChanged?.Invoke(_memoryService.Read<uint>(igtPtr));
    }

    private bool IsLoaded()
    {
        var worldChrMan = (nint)_memoryService.Read<uint>(WorldChrMan.Base);
        return _memoryService.Read<uint>(worldChrMan + WorldChrMan.PlayerIns) != 0;
    }

    public void UpdateEvents(Dictionary<uint, (string Name, int Required, int Hit)> events)
    {
        _events = events;
        _eventService?.UpdateEvents(events);
        _emevdEventService?.UpdateEvents(events);
    }

    public void SetEventLogEnabled(bool enabled)
    {
        if (_eventLogReader != null) _eventLogReader.IsEnabled = enabled;
        if (_emevdEventLogReader != null) _emevdEventLogReader.IsEnabled = enabled;
    }

    public void ApplySettings(bool onlyEnabled = false)
    {
        if (_settingsService == null) return;
        var noLogo = SettingsManager.Default.DSNoLogo;
        if (noLogo || !onlyEnabled) _settingsService.ToggleNoLogo(noLogo);
    }

    public void Dispose()
    {
        _stateService.Unsubscribe(State.Attached, Initialize);
        _tickService.UnregisterGameTick();
        OnHit = null;
        OnEventSet = null;
        OnEventLogEntriesReceived = null;
        OnTimeChanged = null;
        OnRunStart = null;
    }
}
