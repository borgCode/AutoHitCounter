//

using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DS.DSCustomCodeOffsets;
using static AutoHitCounter.Games.DS.DSOffsets;

namespace AutoHitCounter.Games.DS;

public class DSHitService(IMemoryService memoryService, HookManager hookManager) : IHitService
{
    private int _lastHitCount;

    public void InstallHooks()
    {
        InstallProcessHitHook();
        InstallEnvDamageHook();
        InstallApplySpEffectAndProcessStatusHook();
        InstallFallDamageHook();
        InstallFallHeightHook();
        InstallSpEffectHpCheckHook();
        InstallKillBoxHook();
    }

    public bool HasHit()
    {
        var current = memoryService.Read<int>(Base + Hit);
        var newHits = current - _lastHitCount;
        _lastHitCount = current;
        return newHits > 0;
    }

    private void InstallProcessHitHook()
    {
        var code = Base + ProcessHit;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSProcessHit);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0xD + 1),
            ((int)hit, 0x108 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0xCD, Functions.ProcessHit, 5, 0xCD + 1);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.ProcessHit, Functions.ProcessHit);
        hookManager.InstallCallHook(code, Hooks.ProcessHit, originalBytes);
    }

    private void InstallEnvDamageHook()
    {
        var code = Base + EnvDamage;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSEnvDamage);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0x18 + 1),
            ((int)hit, 0x4E + 2)
        ]);

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x5E, Functions.SetHp, 5, 0x5E + 1),
            (code + 0x64, Functions.ApplyHpDelta, 5, 0x64 + 1)
        ]);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.EnvDamage, Functions.ApplyHpDelta);
        hookManager.InstallCallHook(code, Hooks.EnvDamage, originalBytes);
    }

    private void InstallApplySpEffectAndProcessStatusHook()
    {
        var code = Base + ApplySpEffectAndProcessStatus;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSApplySpEffectAndProcessStatus);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0x0 + 2),
            ((int)hit, 0x6F + 2)
        ]);

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x51, Functions.ApplySpEffectAndProcessStatus, 5, 0x51 + 1),
            (code + 0x78, Functions.ApplySpEffectAndProcessStatus, 5, 0x78 + 1)
        ]);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.ApplySpEffectAndProcessStatus, Functions.ApplySpEffectAndProcessStatus);
        hookManager.InstallCallHook(code, Hooks.ApplySpEffectAndProcessStatus, originalBytes);
    }

    private void InstallFallDamageHook()
    {
        var code = Base + FallDamage;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSFallDamage);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0x25 + 2),
            ((int)hit, 0x34 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0x3C, Functions.SetHp, 5, 0x3C + 1);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.FallDamage, Functions.ApplyHpDelta);
        hookManager.InstallCallHook(code, Hooks.FallDamage, originalBytes);
    }

    private void InstallFallHeightHook()
    {
        var code = Base + FallHeight;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSFallHeight);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)hit, 0x0 + 2),
            ((int)hit, 0x10 + 2),
            ((int)WorldChrMan.Base, 0x18 + 2),
            ((int)hit, 0x53 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0xA, Functions.FallDamage, 5, 0xA + 1);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.FallHeight, Functions.FallDamage);
        hookManager.InstallCallHook(code, Hooks.FallHeight, originalBytes);
    }

    private void InstallSpEffectHpCheckHook()
    {
        var code = Base + SpEffectHpCheck;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSSpEffectHpCheck);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0x14 + 1),
            ((int)hit, 0x22 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0x28, Functions.SetHp, 5, 0x28 + 1);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.SpEffectHpCheck, Functions.SetHp);
        hookManager.InstallCallHook(code, Hooks.SpEffectHpCheck, originalBytes);
    }

    private void InstallKillBoxHook()
    {
        var code = Base + KillBox;
        var hit = Base + Hit;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.DSKillBox);

        AsmHelper.WriteImmediateDwords(bytes, [
            ((int)WorldChrMan.Base, 0x4 + 1),
            ((int)hit, 0x45 + 2)
        ]);

        AsmHelper.WriteRelativeOffset(bytes, code + 0x4B, Functions.KillBox, 5, 0x4B + 1);

        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.KillBox, Functions.KillBox);
        hookManager.InstallCallHook(code, Hooks.KillBox, originalBytes);
    }
}
