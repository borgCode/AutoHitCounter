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

public class DSEmevdEventService(
    IMemoryService memoryService,
    HookManager hookManager,
    Dictionary<uint, (string Name, int Required, int Hit)> events)
    : EventServiceBase(memoryService, hookManager, events, Base + EmevdEventLogWriteIdx, Base + EmevdEventLogBuffer)
{
    public override void InstallHook()
    {
        var code = Base + EmevdEventLogCode;
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSEmevdEventLog);
        var writeIndex = Base + EmevdEventLogWriteIdx;
        var buffer = Base + EmevdEventLogBuffer;
        var hookLoc = Hooks.EmevdSetEvent;
        byte[] originalBytes = [0xA1, 0xD4, 0xD7, 0x37, 0x01];

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)writeIndex, 0x0 + 1),
            ((int)buffer, 0x8 + 2),
            ((int)buffer + 4, 0xE + 2),
            ((int)writeIndex, 0x1B + 1),
            ((int)EventFlagMan.Base, 0x20 + 1)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0x25, hookLoc + originalBytes.Length, 5, 0x25 + 1);

        MemoryService.WriteBytes(code, bytes);
        HookManager.InstallHook(code, hookLoc, originalBytes);
    }
}
