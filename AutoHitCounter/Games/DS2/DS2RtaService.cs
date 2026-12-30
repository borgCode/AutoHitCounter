// 

using System;
using System.Diagnostics;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DS2.DS2CustomCodeOffsets;
using static AutoHitCounter.Games.DS2.DS2Offsets;

namespace AutoHitCounter.Games.DS2;

public class DS2RtaService(IMemoryService memoryService, HookManager hookManager)
{
    private const string Kernel32 = "kernel32.dll";
    private const string QueryPerformanceCounter = "QueryPerformanceCounter";

    private readonly nint _loadStartTime = Base + LoadStartTime;
    private readonly nint _loadEndTime = Base + LoadEndTime;
    private readonly nint _loadTotalTime = Base + LoadTotalTime;

    private long _startTime;
    private long _elapsedAtStart;
    private long _loadTimeAtStart;

    public bool IsEnabled { get; private set; }
    public bool IsRunning { get; private set; }

    public long ElapsedMilliseconds
    {
        get
        {
            if (!IsRunning) return 0;

            var now = Stopwatch.GetTimestamp();
            var elapsed = now - _startTime - (GetLoadTime(now) - _loadTimeAtStart);
            return _elapsedAtStart + Math.Max(0, elapsed) * 1000 / Stopwatch.Frequency;
        }
    }

    public void Enable()
    {
        if (IsEnabled) return;

        memoryService.Write(_loadTotalTime, 0L);
        memoryService.Write(_loadStartTime, IsLoadingScreen() ? Stopwatch.GetTimestamp() : 0L);

        if (IsScholar) InstallScholarHooks();
        else InstallVanillaHooks();

        IsEnabled = true;
    }

    public void Disable()
    {
        if (!IsEnabled) return;

        hookManager.UninstallHook(Base + LoadStartCode);
        hookManager.UninstallHook(Base + LoadEndCode);
        hookManager.UninstallHook(Base + LoadTeardownCode);

        IsEnabled = false;
        IsRunning = false;
    }

    public void StartRun(long runStartTime)
    {
        if (!IsEnabled) return;

        Start(runStartTime == 0 ? Stopwatch.GetTimestamp() : runStartTime, elapsedMilliseconds: 0);
    }

    public void Resume(long elapsedMilliseconds)
    {
        if (!IsEnabled || elapsedMilliseconds <= 0) return;
        Start(Stopwatch.GetTimestamp(), elapsedMilliseconds);
    }

    public void Stop() => IsRunning = false;

    private void Start(long startTime, long elapsedMilliseconds)
    {
        _startTime = startTime;
        _elapsedAtStart = elapsedMilliseconds;
        _loadTimeAtStart = GetLoadTime(startTime);
        IsRunning = true;
    }

    private long GetLoadTime(long until)
    {
        var times = memoryService.ReadBytes(_loadStartTime, 0x18);
        var currentLoadStart = BitConverter.ToInt64(times, 0);
        var finishedLoads = BitConverter.ToInt64(times, LoadTotalTime - LoadStartTime);

        var isLoading = currentLoadStart != 0 && currentLoadStart < until;
        if (!isLoading) return finishedLoads;

        var currentLoad = until - currentLoadStart;
        return finishedLoads + currentLoad;
    }

    private bool IsLoadingScreen()
    {
        var gameMan = IsScholar
            ? memoryService.Read<nint>(GameManagerImp.Base)
            : memoryService.Read<int>(GameManagerImp.Base);
        return memoryService.Read<int>(gameMan + GameManagerImp.LoadingScreen) != 0;
    }

    #region Scholar

    private void InstallScholarHooks()
    {
        InstallScholarLoadStartHook();
        InstallScholarLoadEndHook(AsmScript.ScholarLoadEnd, Base + LoadEndCode, Hooks.LoadEnd,
            [0xC7, 0x03, 0x00, 0x00, 0x00, 0x00]);
        InstallScholarLoadEndHook(AsmScript.ScholarLoadTeardown, Base + LoadTeardownCode, Hooks.LoadTeardown,
            [0x48, 0x89, 0xAB, 0xBC, 0x24, 0x00, 0x00]);
    }

    private void InstallScholarLoadStartHook()
    {
        var code = Base + LoadStartCode;
        var hook = Hooks.LoadStart;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.ScholarLoadStart);

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, _loadStartTime, 7, 0x6 + 3),
            (code + 0x19, hook + 6, 5, 0x19 + 1)
        ]);
        AsmHelper.WriteAbsoluteAddress(bytes, GetQueryPerformanceCounter(), 0xD + 2);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, hook, [0xC7, 0x03, 0x01, 0x00, 0x00, 0x00]);
    }

    private void InstallScholarLoadEndHook(AsmScript script, nint code, nint hook, byte[] originalBytes)
    {
        var bytes = AsmLoader.GetAsmBytes(script);
        var start = originalBytes.Length;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + start, _loadStartTime, 8, start + 3),
            (code + start + 0xA, _loadEndTime, 7, start + 0xA + 3),
            (code + start + 0x1D, _loadEndTime, 7, start + 0x1D + 3),
            (code + start + 0x24, _loadStartTime, 7, start + 0x24 + 3),
            (code + start + 0x2B, _loadTotalTime, 7, start + 0x2B + 3),
            (code + start + 0x32, _loadStartTime, 11, start + 0x32 + 3),
            (code + start + 0x3D, hook + start, 5, start + 0x3D + 1)
        ]);
        AsmHelper.WriteAbsoluteAddress(bytes, GetQueryPerformanceCounter(), start + 0x11 + 2);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, hook, originalBytes);
    }

    private nint GetQueryPerformanceCounter() =>
        memoryService.GetProcAddress(Kernel32, QueryPerformanceCounter);

    #endregion

    #region Vanilla

    private void InstallVanillaHooks()
    {
        InstallVanillaLoadStartHook();
        InstallVanillaLoadEndHook(AsmScript.VanillaLoadEnd, Base + LoadEndCode, Hooks.LoadEnd,
            [0xC7, 0x06, 0x00, 0x00, 0x00, 0x00]);
        InstallVanillaLoadEndHook(AsmScript.VanillaLoadTeardown, Base + LoadTeardownCode, Hooks.LoadTeardown,
            [0x89, 0x9E, 0xFC, 0x0D, 0x00, 0x00]);
    }

    private void InstallVanillaLoadStartHook()
    {
        var code = Base + LoadStartCode;
        var hook = Hooks.LoadStart;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.VanillaLoadStart);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)_loadStartTime, 0x6 + 1),
            ((int)QueryPerformanceCounterImport, 0xB + 2)
        ]);
        AsmHelper.WriteRelativeOffset(bytes, code + 0x11, hook + 6, 5, 0x11 + 1);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, hook, [0xC7, 0x06, 0x01, 0x00, 0x00, 0x00]);
    }

    private void InstallVanillaLoadEndHook(AsmScript script, nint code, nint hook, byte[] originalBytes)
    {
        var bytes = AsmLoader.GetAsmBytes(script);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)_loadStartTime, 0x6 + 1),
            ((int)_loadStartTime + 4, 0xB + 2),
            ((int)_loadEndTime, 0x13 + 1),
            ((int)QueryPerformanceCounterImport, 0x18 + 2),
            ((int)_loadEndTime, 0x1E + 1),
            ((int)_loadEndTime + 4, 0x23 + 2),
            ((int)_loadStartTime, 0x29 + 2),
            ((int)_loadStartTime + 4, 0x2F + 2),
            ((int)_loadTotalTime, 0x35 + 2),
            ((int)_loadTotalTime + 4, 0x3B + 2),
            ((int)_loadStartTime, 0x41 + 2),
            ((int)_loadStartTime + 4, 0x4B + 2)
        ]);
        AsmHelper.WriteRelativeOffset(bytes, code + 0x55, hook + 6, 5, 0x55 + 1);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, hook, originalBytes);
    }

    #endregion
}
