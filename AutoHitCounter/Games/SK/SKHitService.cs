// 

using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.SK.SKCustomCodeOffsets;
using static AutoHitCounter.Games.SK.SKOffsets;

namespace AutoHitCounter.Games.SK;

public class SKHitService(IMemoryService memoryService, HookManager hookManager) : IHitService
{
    private int _lastHitCount;

    public void InstallHooks()
    {
        WritePlayerDeadCheck();
        WriteReadThrowState();

        InstallProcessHitHook();
        InstallLethalFall();
        InstallFadeFall();
        InstallApplyHealthDeltaHook();
        InstallAuxProcHook();
        InstallCheckAuxAttackerHook();
        InstallHkbFireEventHook();
        InstallFadeFallHeightHook();
        InstallDeferredFallCheckHook();
        InstallApplySpEffectDamageHook();
    }

    public bool HasHit()
    {
        var current = memoryService.Read<int>(Base + Hit);
        var newHits = current - _lastHitCount;
        _lastHitCount = current;
        return newHits > 0;
    }

    public void SetRobertoStaggerCounts(bool isEnabled) =>
        memoryService.Write(Base + ShouldCountRobertoStagger, isEnabled);

    private void WritePlayerDeadCheck()
    {
        var code = Base + CheckPlayerDead;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKCheckPlayerDead);
        AsmHelper.WriteRelativeOffset(bytes, code, WorldChrMan.Base, 7, 3);
        memoryService.WriteBytes(code, bytes);
    }

    private void WriteReadThrowState()
    {
        var code = Base + ReadThrowState;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKReadThrowState);
        AsmHelper.WriteRelativeOffset(bytes, code, WorldChrMan.Base, 7, 3);
        memoryService.WriteBytes(code, bytes);
    }

    private void InstallProcessHitHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKProcessHit);
        var code = Base + ProcessHit;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x2D, Base + CheckPlayerDead, 5, 0x2D + 1),
            (code + 0x38, WorldChrMan.Base, 7, 0x38 + 3),
            (code + 0x63, Base + ReadThrowState, 5, 0x63 + 1),
            (code + 0xEA, Base + ShouldCountRobertoStagger, 7, 0xEA + 2),
            (code + 0x101, EventFlagMan.Base, 7, 0x101 + 3),
            (code + 0x10D, Functions.GetEvent, 5, 0x10D + 1),
            (code + 0x19D, Functions.ProcessHit, 5, 0x19D + 1),
            (code + 0x1AD, Base + ReadThrowState, 5, 0x1AD + 1),
            (code + 0x276, WorldChrMan.Base, 7, 0x276 + 3),
            (code + 0x294, Base + Hit, 6, 0x294 + 2),
            (code + 0x29F, WorldChrMan.Base, 7, 0x29F + 3),
            (code + 0x2B4, Functions.HasSpEffectId, 5, 0x2B4 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.ProcessHit, Functions.ProcessHit);
        hookManager.InstallCallHook(code, Hooks.ProcessHit, originalBytes);
    }

    private void InstallLethalFall()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKLethalFall);
        var hit = Base + Hit;
        var code = Base + LethalFall;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, WorldChrMan.Base, 7, 0x1 + 3),
            (code + 0x16, hit, 6, 0x16 + 2),
            (code + 0x24, Hooks.LethalFall + 7, 5, 0x24 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.LethalFall, [0x48, 0x8B, 0x88, 0xF8, 0x1F, 0x00, 0x00]);
    }

    private void InstallFadeFall()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKFadeFall);
        var hit = Base + Hit;
        var code = Base + FadeFall;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, WorldChrMan.Base, 7, 0x1 + 3),
            (code + 0x16, hit, 6, 0x16 + 2),
            (code + 0x24, Hooks.FadeFall + 7, 5, 0x24 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.FadeFall, [0x48, 0x8B, 0x88, 0xF8, 0x1F, 0x00, 0x00]);
    }

    private void InstallApplyHealthDeltaHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKApplyHealthDelta);
        var hit = Base + Hit;
        var deferredFallCheckFlag = Base + DeferredFallCheckFlag;
        var code = Base + ApplyHealthDelta;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, deferredFallCheckFlag, 7, 2),
            (code + 0x9, WorldChrMan.Base, 7, 0x9 + 3),
            (code + 0x44, deferredFallCheckFlag, 7, 0x44 + 2),
            (code + 0x5D, Base + ReadThrowState, 5, 0x5D + 1),
            (code + 0x6C, hit, 6, 0x6C + 2),
            (code + 0x79, Hooks.ApplyHealthDelta + 5, 5, 0x79 + 1),
        ]);

        AsmHelper.WriteAbsoluteAddress(bytes, FallDmgRetAddr, 0x33 + 2);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.ApplyHealthDelta, [0x48, 0x89, 0x5C, 0x24, 0x08]);
    }

    private void InstallAuxProcHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKAuxProc);
        var checkAuxFlag = Base + CheckAuxFlag;
        var hit = Base + Hit;
        var code = Base + CheckAux;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, checkAuxFlag, 7, 0x6 + 2),
            (code + 0xF, hit, 6, 0xF + 2),
            (code + 0x15, Hooks.AuxProc + 6, 5, 0x15 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.AuxProc, [0xD3, 0xE0, 0x41, 0x09, 0x41, 0x4C]);
    }

    private void InstallCheckAuxAttackerHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKCheckAuxAttacker);
        var checkAuxFlag = Base + CheckAuxFlag;
        var code = Base + CheckAuxAttacker;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x8, WorldChrMan.Base, 7, 0x8 + 3),
            (code + 0x25, checkAuxFlag, 7, 0x25 + 2),
            (code + 0x2E, checkAuxFlag, 7, 0x2E + 2),
            (code + 0x36, Hooks.CheckAuxAttacker + 7, 5, 0x36 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.CheckAuxAttacker, [0x49, 0x8B, 0x5D, 0x00, 0x4C, 0x89, 0xE9]);
    }

    private void InstallHkbFireEventHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKHkbFireEvent);
        var hit = Base + Hit;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;
        var code = Base + HkbFireEvent;


        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, checkPlayerDeadFunc, 5, 0x1 + 1),
            (code + 0x9, WorldChrMan.Base, 7, 0x9 + 3),
            (code + 0x29, hit, 6, 0x29 + 2),
            (code + 0x38, Hooks.HkbFireEvent + 7, 5, 0x38 + 1),
        ]);
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.HkbFireEvent, [0x48, 0x8B, 0x5F, 0x20, 0x48, 0x85, 0xDB]);
    }

    private void InstallFadeFallHeightHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKFadeFallHeight);
        var hit = Base + Hit;
        var code = Base + FadeFallHeight;
        
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, WorldChrMan.Base, 7, 0x1 + 3),
            (code + 0x16, hit, 6, 0x16 + 2),
            (code + 0x24, Hooks.FadeFallHeight + 7, 5, 0x24 + 1),
        ]);
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.FadeFallHeight, [0x48, 0x8B, 0x88, 0xF8, 0x1F, 0x00, 0x00]);
    }

    private void InstallDeferredFallCheckHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKDeferredFallCheck);
        var hit = Base + Hit;
        var deferredFallCheckFlag = Base + DeferredFallCheckFlag;
        var code = Base + DeferredFallCheck;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x7, deferredFallCheckFlag, 7, 0x7 + 2),
            (code + 0x10, hit, 6, 0x10 + 2),
            (code + 0x16, Hooks.DeferredFallCheck + 7, 5, 0x16 + 1),
        ]);
        
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.DeferredFallCheck, [0x48, 0x8B, 0x06, 0x41, 0x0F, 0x28, 0xC9]);
    }

    private void InstallApplySpEffectDamageHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.SKApplySpEffectDamage);
        var hit = Base + Hit;
        var code = Base + ApplySpEffectDamage;
        
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x3, WorldChrMan.Base, 7, 0x3 + 3),
            (code + 0x45, Functions.HasSpEffectId, 5, 0x45 + 1),
            (code + 0x56, Functions.HasSpEffectId, 5, 0x56 + 1),
            (code + 0x67, Functions.HasSpEffectId, 5, 0x67 + 1),
            (code + 0x78, Functions.HasSpEffectId, 5, 0x78 + 1),
            (code + 0x89, Functions.HasSpEffectId, 5, 0x89 + 1),
            (code + 0x9A, Functions.HasSpEffectId, 5, 0x9A + 1),
            (code + 0xA3, GameDataMan.Base, 7, 0xA3 + 3),
            (code + 0xB6, hit, 6, 0xB6 + 2),
            (code + 0xC7, Hooks.ApplySpEffectDamage + 7, 5, 0xC7 + 1),
        ]);
        
        memoryService.WriteBytes(code, bytes);
        hookManager.InstallHook(code, Hooks.ApplySpEffectDamage, [0x48, 0x8B, 0x88, 0xF8, 0x1F, 0x00, 0x00]);
    }
}