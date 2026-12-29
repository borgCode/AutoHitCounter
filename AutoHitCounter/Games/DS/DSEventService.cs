//

using System.Collections.Generic;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Services;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DS.DSCustomCodeOffsets;
using static AutoHitCounter.Games.DS.DSOffsets;

namespace AutoHitCounter.Games.DS;

public class DSEventService(
    IMemoryService memoryService,
    HookManager hookManager,
    Dictionary<uint, (string Name, int Required, int Hit)> events)
    : EventServiceBase(memoryService, hookManager, events, Base + EventLogWriteIdx, Base + EventLogBuffer)
{
    public override void InstallHook()
    {
        var code = Base + EventLogCode;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSEventLog);
        var writeIndex = Base + EventLogWriteIdx;
        var buffer = Base + EventLogBuffer;
        var hookLoc = Hooks.SetEvent;
        byte[] originalBytes = [0x80, 0xB8, 0x14, 0x01, 0x00, 0x00, 0x00];

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)writeIndex, 0x2 + 1),
            ((int)buffer, 0xE + 2),
            ((int)buffer + 4, 0x19 + 3),
            ((int)writeIndex, 0x26 + 1)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0x34, hookLoc + originalBytes.Length, 5, 0x34 + 1);

        MemoryService.WriteBytes(code, bytes);
        HookManager.InstallHook(code, hookLoc, originalBytes);
    }
}
