//

using System;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DS.DSCustomCodeOffsets;
using static AutoHitCounter.Games.DS.DSOffsets;

namespace AutoHitCounter.Games.DS;

public class DSRunStartService(IMemoryService memoryService, HookManager hookManager) : IRunStartService
{
    public void InstallHook()
    {
        var code = Base + RunStartCode;
        var hookLoc = Hooks.StartNewGame;
        byte[] originalBytes = [0x8B, 0x15, 0xDC, 0x86, 0x37, 0x01];

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRunStart);

        Array.Copy(originalBytes, 0, bytes, 0, originalBytes.Length);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)(Base + RunStartFlag), 0x6 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0xD, hookLoc + originalBytes.Length, 5, 0xD + 1);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, hookLoc, originalBytes);
    }

    public bool IsNewGameStarted()
    {
        if (memoryService.Read<byte>(Base + RunStartFlag) != 1)
            return false;
        memoryService.Write(Base + RunStartFlag, false);
        return true;
    }
}
