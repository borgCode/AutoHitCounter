using System;
using System.Diagnostics;
using AutoHitCounter.Games.DS2;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using NSubstitute;
using Xunit;

namespace AutoHitCounter.Tests.Games.DS2;

public class DS2RtaServiceTests
{
    private const long ToleranceMs = 500;

    private readonly IMemoryService _memoryService = Substitute.For<IMemoryService>();
    private readonly DS2RtaService _sut;
    private readonly long _now;

    public DS2RtaServiceTests()
    {
        SetLoadTimes();
        _sut = new DS2RtaService(_memoryService, new HookManager(_memoryService));
        _sut.Enable();
        _now = Stopwatch.GetTimestamp();
    }

    private static long Seconds(long seconds) => seconds * Stopwatch.Frequency;

    private void SetLoadTimes(long currentLoadStart = 0, long finishedLoads = 0)
    {
        var times = new byte[0x18];
        BitConverter.GetBytes(currentLoadStart).CopyTo(times, 0);
        BitConverter.GetBytes(finishedLoads).CopyTo(times,
            DS2CustomCodeOffsets.LoadTotalTime - DS2CustomCodeOffsets.LoadStartTime);

        _memoryService.ReadBytes(DS2CustomCodeOffsets.Base + DS2CustomCodeOffsets.LoadStartTime, 0x18)
            .Returns(times);
    }

    private void AssertElapsed(long expectedMs) =>
        Assert.InRange(_sut.ElapsedMilliseconds, expectedMs, expectedMs + ToleranceMs);

    [Fact]
    public void ElapsedMilliseconds_SubtractsFinishedLoads()
    {
        _sut.StartRun(_now - Seconds(10));

        SetLoadTimes(finishedLoads: Seconds(4));

        AssertElapsed(6000);
    }

    [Fact]
    public void ElapsedMilliseconds_FreezesDuringLoad()
    {
        _sut.StartRun(_now - Seconds(10));

        SetLoadTimes(currentLoadStart: _now - Seconds(3));

        Assert.Equal(7000, _sut.ElapsedMilliseconds);
    }

    [Fact]
    public void StartRun_IgnoresLoadsFromBeforeTheRun()
    {
        SetLoadTimes(finishedLoads: Seconds(4));

        _sut.StartRun(_now - Seconds(10));

        AssertElapsed(10000);
    }

    [Fact]
    public void Resume_ContinuesFromSavedTime()
    {
        SetLoadTimes(finishedLoads: Seconds(4));

        _sut.Resume(60000);

        AssertElapsed(60000);
    }

    [Fact]
    public void Stop_ResetsElapsedToZero()
    {
        _sut.StartRun(_now - Seconds(10));

        _sut.Stop();

        Assert.Equal(0, _sut.ElapsedMilliseconds);
    }
}
