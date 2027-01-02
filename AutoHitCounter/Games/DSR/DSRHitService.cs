// 

using System.Collections.Generic;
using System.Linq;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DSR.DSRCustomCodeOffsets;
using static AutoHitCounter.Games.DSR.DSROffsets;

namespace AutoHitCounter.Games.DSR;

public class DSRHitService(IMemoryService memoryService, HookManager hookManager) : IHitService
{
    private int _lastHitCount;
    private readonly HashSet<nint> _hooks = [];

    public void InstallHooks()
    {
        InstallProcessHitHook();
        InstallApplyHealthDeltaHook();
        InstallKillBoxHook();
        InstallApplySpEffectAndProcessStatusHook();
        InstallFallHeightHook();
    }

    public bool HasHit()
    {
        var current = memoryService.Read<int>(Base + Hit);
        var newHits = current - _lastHitCount;
        _lastHitCount = current;
        return newHits > 0;
    }

    public void EnsureHooksInstalled()
    {
        if (_hooks.Any(code => !hookManager.IsHookInstalled(code)))
            InstallHooks();
    }

    private void InstallHook(nint code, nint hookAddr, byte[] originalBytes)
    {
        hookManager.InstallHook(code, hookAddr, originalBytes);
        _hooks.Add(code);
    }

    private void InstallCallHook(nint code, nint hookAddr, byte[] originalBytes)
    {
        hookManager.InstallCallHook(code, hookAddr, originalBytes);
        _hooks.Add(code);
    }

    private void InstallPointerHook(nint code, nint pointerAddr, nint originalTarget)
    {
        hookManager.InstallPointerHook(code, pointerAddr, originalTarget);
        _hooks.Add(code);
    }

    private void InstallProcessHitHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRProcessHit);
        var code = Base + ProcessHit;
        var hit = Base + Hit;
        var countLethalFlag = Base + CountLethalFlag;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x10, WorldChrMan.Base, 7, 0x10 + 3),
            (code + 0xE0, Functions.ProcessHit, 5, 0xE0 + 1),
            (code + 0x119, hit, 6, 0x119 + 2),
            (code + 0x125, countLethalFlag, 7, 0x125 + 2),
            (code + 0x12C, Functions.ProcessHit, 5, 0x12C + 1),
            (code + 0x131, countLethalFlag, 7, 0x131 + 2)
        ]);

        AsmHelper.WriteImmediateDwords(bytes, [
            (ChrIns.Health, 0x33 + 2),
            (ChrIns.ThrowNode, 0x65 + 3),
            (ChrIns.ChrCtrl, 0x77 + 3),
            (ChrIns.NpcParamId, 0xAF + 2),
            (ChrIns.ThrowNode, 0xEC + 3),
            (ChrIns.ChrCtrl, 0x105 + 3)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallPointerHook(code, Hooks.ProcessHit, Functions.ProcessHit);
    }

    private void InstallApplyHealthDeltaHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRApplyHealthDelta);
        var hit = Base + Hit;
        var countLethalFlag = Base + CountLethalFlag;
        var code = Base + ApplyHealthDelta;


        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, countLethalFlag, 7, 0x6 + 2),
            (code + 0x20, WorldChrMan.Base, 7, 0x20 + 3),
            (code + 0x32, hit, 6, 0x32 + 2),
            (code + 0x39, Hooks.ApplyHealthDelta + 5, 5, 0x39 + 1),
        ]);

        AsmHelper.WriteAbsoluteAddress(bytes, AuxDeathRetAddr, 0xF + 2);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.ApplyHealthDelta, [0x48, 0x89, 0x7C, 0x24, 0x40]);
    }

    private void InstallKillBoxHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRKillBox);
        var code = Base + KillBox;
        var hit = Base + Hit;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x11, WorldChrMan.Base, 7, 0x11 + 3),
            (code + 0x30, Functions.GetHitFilter, 5, 0x30 + 1),
            (code + 0x39, hit, 6, 0x39 + 2),
            (code + 0x4B, Functions.KillBox, 5, 0x4B + 1)
        ]);

        AsmHelper.WriteImmediateDword(bytes, ChrIns.Health, 0x23 + 2);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.KillBox, Functions.KillBox);
        InstallCallHook(code, Hooks.KillBox, originalBytes);
    }

    private void InstallApplySpEffectAndProcessStatusHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRApplySpEffectAndProcessStatus);
        var code = Base + ApplySpEffectAndProcessStatus;
        var hit = Base + Hit;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, WorldChrMan.Base, 7, 3),
            (code + 0x8A, Functions.ApplySpEffectAndProcessStatus, 5, 0x8A + 1),
            (code + 0xAA, hit, 6, 0xAA + 2),
            (code + 0xB6, Functions.ApplySpEffectAndProcessStatus, 5, 0xB6 + 1)
        ]);

        AsmHelper.WriteImmediateDwords(bytes, [
            (ChrIns.NpcParamId, 0x2C + 3),
            (ChrIns.Health, 0x39 + 2),
            (ChrIns.ThrowNode, 0x42 + 3),
            (ChrIns.ThrowNode, 0x8F + 3),
            (ChrIns.AuxProcFlags, 0xA1 + 2)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallPointerHook(code, Hooks.ApplySpEffectAndProcessStatus, Functions.ApplySpEffectAndProcessStatus);
    }

    private void InstallFallHeightHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSRFallHeight);
        var code = Base + FallHeight;
        var hit = Base + Hit;
        var countLethalFlag = Base + CountLethalFlag;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x8, WorldChrMan.Base, 7, 0x8 + 3),
            (code + 0x1A, countLethalFlag, 7, 0x1A + 2),
            (code + 0x21, Functions.FallDamage, 5, 0x21 + 1),
            (code + 0x26, countLethalFlag, 7, 0x26 + 2),
            (code + 0x5D, hit, 6, 0x5D + 2),
            (code + 0x69, Functions.FallDamage, 5, 0x69 + 1)
        ]);

        AsmHelper.WriteImmediateDwords(bytes, [
            (ChrIns.Health, 0x2D + 2),
            (ChrIns.NoDamageFlag, 0x49 + 2)
        ]);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.FallHeight, Functions.FallDamage);
        InstallCallHook(code, Hooks.FallHeight, originalBytes);
    }
}