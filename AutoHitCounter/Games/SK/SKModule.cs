// 

using System;
using System.Collections.Generic;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Models;
using AutoHitCounter.Services;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.SK.SKCustomCodeOffsets;

namespace AutoHitCounter.Games.SK;

public class SKModule : IGameModule, IDisposable, IVersionedGameModule
{
    private readonly IMemoryService _memoryService;
    private readonly IStateService _stateService;
    private readonly HookManager _hookManager;
    private readonly ITickService _tickService;
    private Dictionary<uint, (string Name, int Required, int Hit)> _events;
    private readonly IHitRulesProvider _rules;

    public string GameVersion => SKOffsets.IsAobFallback ? "Unknown Patch" : SKOffsets.Version.GetDescription();

    private DateTime? _lastHit;
    private SKHitService _hitService;
    private SKEventService _eventService;
    private SKSettingsService _settingsService;
    private EventLogReader _eventLogReader;
    private SKRunStartService _runStartService;

    public event Action OnHit;
    public event Action OnEventSet;
    public event Action<List<EventLogEntry>> OnEventLogEntriesReceived;
    public event Action<long> OnTimeChanged;
    public event Action OnRunStart;
    public event Action OnVersionDetected;

    public SKModule(IMemoryService memoryService, IStateService stateService, HookManager hookManager,
        ITickService tickService, Dictionary<uint, (string Name, int Required, int Hit)> events, IHitRulesProvider rules)
    {
        _memoryService = memoryService;
        _stateService = stateService;
        _hookManager = hookManager;
        _tickService = tickService;
        _events = events;
        _rules = rules;

        rules.OnHitRulesChanged += ApplyRules;

        stateService.Subscribe(State.Attached, Initialize);
        _lastHit = DateTime.Now;
    }

    private void ApplyRules()
    {
        _hitService?.SetRobertoStaggerCounts(_rules.GetRule("should_count_roberto"));
    }

    private void Initialize()
    {
        InitializeOffsets();


        Base = _memoryService.AllocCustomCodeMem();

#if DEBUG
        Console.WriteLine($@"Code cave: 0x{(long)Base:X}");
#endif

        _hitService = new SKHitService(_memoryService, _hookManager);
        _eventService = new SKEventService(_memoryService, _hookManager, _events);
        _settingsService = new SKSettingsService(_memoryService);
        _eventLogReader = new EventLogReader(_memoryService,
            Base + EventLogWriteIdx,
            Base + EventLogBuffer);
        _runStartService = new SKRunStartService(_memoryService, _hookManager);
        _eventLogReader.EntriesReceived += entries => OnEventLogEntriesReceived?.Invoke(entries);

        ApplySettings(onlyEnabled: true);

        _eventService.InstallHook();
        _hitService.InstallHooks();
        _runStartService.InstallHook();
        
        ApplyRules();

        _tickService.RegisterGameTick(Tick);

        OnVersionDetected?.Invoke();
    }

    private void InitializeOffsets()
    {
        if (_memoryService.TargetProcess == null) return;
        var module = _memoryService.TargetProcess.MainModule;
        var fileVersion = module?.FileVersionInfo.FileVersion;
        SKOffsets.Initialize(fileVersion, _memoryService);
        
#if DEBUG
        SKOffsets.Print(_memoryService.BaseAddress);
#endif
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

        _eventLogReader.Poll();

        var igtPtr  = _memoryService.Read<nint>(SKOffsets.GameDataMan.Base) + SKOffsets.GameDataMan.Igt;
        OnTimeChanged?.Invoke(_memoryService.Read<uint>(igtPtr));
    }

    private bool IsLoaded()
    {
        var worldChrMan = _memoryService.Read<nint>(SKOffsets.WorldChrMan.Base);
        return _memoryService.Read<nint>(worldChrMan + SKOffsets.WorldChrMan.PlayerIns) != 0;
    }

    public void Dispose()
    {
        _stateService.Unsubscribe(State.Attached, Initialize);
        _rules.OnHitRulesChanged -= ApplyRules;
        _tickService.UnregisterGameTick();
        OnHit = null;
        OnEventSet = null;
        OnEventLogEntriesReceived = null;
        OnTimeChanged = null;
        OnRunStart = null;
    }

    public void UpdateEvents(Dictionary<uint, (string Name, int Required, int Hit)> events)
    {
        _events = events;
        _eventService?.UpdateEvents(events);
    }

    public void SetEventLogEnabled(bool enabled)
    {
        if (_eventLogReader != null) _eventLogReader.IsEnabled = enabled;
    }

    public void ApplySettings(bool onlyEnabled = false)
    {
        var noLogo = SettingsManager.Default.SKNoLogo;
        if (noLogo || !onlyEnabled) _settingsService.ToggleNoLogo(noLogo);

        var noTutorials = SettingsManager.Default.SKNoTutorials;
        if (noTutorials || !onlyEnabled) _settingsService.ToggleNoTutorials(noTutorials);
    }
}
