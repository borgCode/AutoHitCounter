// 

using System.Collections.Generic;
using System.Linq;
using AutoHitCounter.Enums;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.ER.EldenRingCustomCodeOffsets;
using static AutoHitCounter.Games.ER.EldenRingOffsets;

namespace AutoHitCounter.Games.ER;

public class EldenRingHitService(IMemoryService memoryService, HookManager hookManager) : IHitService
{
    private int _lastHitCount;
    private readonly List<nint> _hooks = [];

    public void InstallHooks()
    {
        WritePlayerDeadCheck();
        
        InstallHitHook();
        InstallFallDamageHook();
        InstallKillBoxHook();
        InstallAuxHooks();
        InstallSpEffectTickDamageHook();
        InstallStaggerEndureHook();
        InstallEnvKillingHook();
        InstallCheckStateInfoHook();
        InstallDeflectTearHook();
        InstallKillChrHook();
        InstallHandleThrowHook();
        InstallClearThrowStateHook();
        InstallSlideFallHook();
    }

    public void ResetFlags()
    {
        memoryService.Write(Base + InThrowFlag, false);
        memoryService.Write(Base + HasCountedKillBoxFlag, false);
        memoryService.Write(Base + HasCountedSlideFallFlag, false);
        memoryService.Write(Base + HasCountedDeathblightFlag, false);
    }

    public void EnsureHooksInstalled()
    {
        if (_hooks.Any(h => memoryService.Read<byte>(h) != 0xE9))
            InstallHooks();
    }

    private void InstallHook(nint code, nint hookAddr, byte[] originalBytes)
    {
        hookManager.InstallHook(code, hookAddr, originalBytes);
        if (!_hooks.Contains(hookAddr))
            _hooks.Add(hookAddr);
    }

    public bool HasHit()
    {
        var current = memoryService.Read<int>(Base + Hit);
        var newHits = current - _lastHitCount;
        _lastHitCount = current;
        return newHits > 0;
    }

    private void WritePlayerDeadCheck()
    {
        var code = Base + CheckPlayerDead;

        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingCheckPlayerDead);
        AsmHelper.WriteRelativeOffset(bytes, code, WorldChrMan.Base, 7, 3);
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0xC + 3);
        memoryService.WriteBytes(code, bytes);
    }
    
    private void InstallHitHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingHit);
        var hit = Base + Hit;
        var staggerCheckFlag = Base + StaggerCheckFlag;
        var stateInfoCheckFlag = Base + StateInfoCheckFlag;
        var throwStateFlag = Base + InThrowFlag;
        var deflectTearCheckFlag = Base + DeflectTearCheckFlag;
        var raptorFlag = Base + HasRaptorFlag;
        var throwTransitionFlag = Base + CheckThrowTransitionFlag;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;
        var code = Base + HitCode;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, stateInfoCheckFlag, 7, 2),
            (code + 0x7, deflectTearCheckFlag, 7, 0x7 + 2),
            (code + 0xE, raptorFlag, 7, 0xE + 2),
            (code + 0x15, throwTransitionFlag, 7, 0x15 + 2),
            (code + 0x21, throwStateFlag, 7, 0x21 + 2),
            (code + 0x2F, checkPlayerDeadFunc, 5, 0x2F + 1),
            (code + 0x9D, WorldChrMan.Base, 7, 0x9D + 3),
            (code + 0xE9, Functions.ChrInsByHandle, 5, 0xE9 + 1),
            (code + 0x10C, WorldChrMan.Base, 7, 0x10C + 3),
            (code + 0x126, Functions.HasSpEffectId, 5, 0x126 + 1),
            (code + 0x130, raptorFlag, 7, 0x130 + 2),
            (code + 0x198, deflectTearCheckFlag, 7, 0x198 + 2),
            (code + 0x1BE, staggerCheckFlag, 7, 0x1BE + 2),
            (code + 0x1CF, stateInfoCheckFlag, 7, 0x1CF + 2),
            (code + 0x1E2, throwTransitionFlag, 7, 0x1E2 + 2),
            (code + 0x1F0, GameDataMan.Base, 7, 0x1F0 + 3),
            (code + 0x20F, hit, 6, 0x20F + 2),
            (code + 0x219, Hooks.Hit + 5, 5, 0x219 + 1),
        ]);
        
        AsmHelper.WriteImmediateDwords(bytes, [
            (WorldChrMan.PlayerIns, 0xA4 + 3),
            (WorldChrMan.PlayerIns, 0x113 + 3)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.Hit, [0x48, 0x89, 0x5C, 0x24, 0x08]);
    }

    private void InstallFallDamageHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingFallDamage);
        var hit = Base + Hit;
        var code = Base + FallDamage;
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x7, WorldChrMan.Base, 7, 0x7 + 3),
            (code + 0x3F, Functions.IsTorrent, 5, 0x3F + 1),
            (code + 0x5F, hit, 6, 0x5F + 2),
            (code + 0x67, Hooks.FallDamage + 5, 5, 0x67 + 1),
        ]);
        
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0xE + 3);
        
        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.FallDamage, [0xC6, 0x44, 0x24, 0x30, 0x01]);
    }

    private void InstallKillBoxHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingKillBox);
        var hit = Base + Hit;
        var hasCountedFlag = Base + HasCountedKillBoxFlag;
        var code = Base + KillBox;
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, Functions.IsNoDeathEnabled, 5, 1),
            (code + 0x5, hasCountedFlag, 7, 0x5 + 2),
            (code + 0x13, WorldChrMan.Base, 7, 0x13 + 3),
            (code + 0x41, Functions.HasStateInfo, 5, 0x41 + 1),
            (code + 0x52, VirtualMemFlag.Base, 7, 0x52 + 3),
            (code + 0x5E, Functions.GetEvent, 5, 0x5E + 1),
            (code + 0x67, VirtualMemFlag.Base, 7, 0x67 + 3),
            (code + 0x73, Functions.GetEvent, 5, 0x73 + 1),
            (code + 0x7C, hit, 6, 0x7C + 2),
            (code + 0x82, hasCountedFlag, 7, 0x82 + 2),
            (code + 0x94, Hooks.KillBox + 5, 5, 0x94 + 1),
        ]);

        var originalBytes = memoryService.ReadBytes(Hooks.KillBox, 5);
        
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x1F + 3);
        
        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.KillBox, originalBytes);
    }

    private void InstallAuxHooks()
    {
        var checkAuxFlag = Base + CheckAuxProcFlag;
        InstallAuxDamageAttackerHook(checkAuxFlag);
        InstallAuxProcHook(checkAuxFlag);
    }

    private void InstallAuxDamageAttackerHook(nint checkAuxFlag)
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingAuxDamageAttacker);
        var code = Base + CheckAuxAttacker;
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, WorldChrMan.Base, 7, 0x1 + 3),
            (code + 0x28, checkAuxFlag, 7, 0x28 + 2),
            (code + 0x31, checkAuxFlag, 7, 0x31 + 2),
            (code + 0x40, Hooks.AuxDamageAttacker + 7, 5, 0x40 + 1)
        ]);
        
        AsmHelper.WriteImmediateDwords(bytes, [
            (WorldChrMan.PlayerIns, 0x8 + 3),
            (WorldChrMan.PlayerIns, 0x16 + 3)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.AuxDamageAttacker, [0x48, 0x8B, 0x8B, 0x90, 0x01, 0x00, 0x00]);
    }

    private void InstallAuxProcHook(nint checkAuxFlag)
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingAuxProc);
        var hit = Base + Hit;
        var hasCountedDeathblightFlag = Base + HasCountedDeathblightFlag;
        var code = Base + AuxProc;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, checkAuxFlag, 7, 0x6 + 2),
            (code + 0xF, hit, 6, 0xF + 2),
            (code + 0x2C, Functions.IsNoDeathEnabled, 5, 0x2C + 1),
            (code + 0x39, hasCountedDeathblightFlag, 7, 0x39 + 2),
            (code + 0x40, Hooks.AuxProc + 6, 5, 0x40 + 1)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.AuxProc, [0x09, 0x83, 0xB8, 0x00, 0x00, 0x00]);
    }

    private void InstallSpEffectTickDamageHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingSpEffectTickDamage);
        var hit = Base + Hit;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;

        var code = Base + SpEffectTickDamage;
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x4, checkPlayerDeadFunc, 5, 0x4 + 1),
            (code + 0xF, WorldChrMan.Base, 7, 0xF + 3),
            (code + 0xF6, hit, 6, 0xF6 + 2),
            (code + 0x106, Hooks.SpEffectTickDamage + 6, 5, 0x106 + 1),
        ]);

        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x1F + 3);
        
        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.SpEffectTickDamage, [0xF3, 0x0F, 0x11, 0x44, 0x24, 0x20]);
    }

    private void InstallStaggerEndureHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingStaggerEndure);
        var staggerCheckFlag = Base + StaggerCheckFlag;
        var hit = Base + Hit;
        var code = Base + StaggerEndure;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, staggerCheckFlag, 7, 2),
            (code + 0xD, hit, 6, 0xD + 2),
            (code + 0x13, staggerCheckFlag, 7, 0x13 + 2),
            (code + 0x20, Hooks.EndureStagger + 6, 5, 0x20 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.EndureStagger, [0x45, 0x0F, 0x57, 0xC9, 0x84, 0xC0]);
    }

    private void InstallEnvKillingHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingEnvKilling);
        var hit = Base + Hit;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;

        var code = Base + EnvKilling;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, checkPlayerDeadFunc, 5, 0x1 + 1),
            (code + 0x17, WorldChrMan.Base, 7, 0x17 + 3),
            (code + 0x4D, Functions.IsTorrent, 5, 0x4D + 1),
            (code + 0x5D, hit, 6, 0x5D + 2),
            (code + 0x67, Functions.EnvKillingOriginal, 5, 0x67 + 1),
            (code + 0x6C, Hooks.EnvKilling + 5, 5, 0x6C + 1),
        ]);
        
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x1E + 3);
        
        memoryService.WriteBytes(code, bytes);

        var originalBytes = AsmHelper.BuildNearCall(Hooks.EnvKilling, Functions.EnvKillingOriginal);
        
        InstallHook(code, Hooks.EnvKilling, originalBytes);
    }

    private void InstallCheckStateInfoHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingCheckStateInfo);
        var stateInfoCheckFlag = Base + StateInfoCheckFlag;
        var hit = Base + Hit;
        var code = Base + StateInfoCheck;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, stateInfoCheckFlag, 7, 2),
            (code + 0x12, hit, 6, 0x12 + 2),
            (code + 0x1F, Hooks.CheckStateInfo + 7, 5, 0x1F + 1)
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.CheckStateInfo, [0x0F, 0xB6, 0x81, 0x59, 0x02, 0x00, 0x00]);
    }

    private void InstallDeflectTearHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingDeflectTear);
        var hit = Base + Hit;
        var throwStateFlag = Base + InThrowFlag;
        var raptorFlag = Base + HasRaptorFlag;
        var deflectTearCheckFlag = Base + DeflectTearCheckFlag;
        var code = Base + DeflectTearCheck;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x5, raptorFlag, 7, 0x5 + 2),
            (code + 0xE, throwStateFlag, 7, 0xE + 2),
            (code + 0x17, deflectTearCheckFlag, 7, 0x17 + 2),
            (code + 0x20, deflectTearCheckFlag, 7, 0x20 + 2),
            (code + 0x3E, hit, 6, 0x3E + 2),
            (code + 0x44, Hooks.CheckDeflectTear + 5, 5, 0x44 + 1),
        ]);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.CheckDeflectTear, [0xF3, 0x0F, 0x10, 0x6D, 0xA0]);
    }

    private void InstallKillChrHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingKillChr);
        var hit = Base + Hit;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;
        var hasCountedDeathblightFlag = Base + HasCountedDeathblightFlag;

        var code = Base + KillChr;
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x1, checkPlayerDeadFunc, 5, 0x1 + 1),
            (code + 0x8, WorldChrMan.Base, 7, 0x8 + 3),
            (code + 0x18, hasCountedDeathblightFlag, 7, 0x18 + 2),
            (code + 0x1F, hasCountedDeathblightFlag, 7, 0x1F + 2),
            (code + 0x39, Functions.HasSpEffectId, 5, 0x39 + 1),
            (code + 0x47, hit, 6, 0x47 + 2),
            (code + 0x58, Hooks.KillChr + 10, 5, 0x58 + 1),
        ]);

        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0xF + 3);
        
        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.KillChr, [0x48, 0x89, 0xCB, 0x48, 0x8B, 0x89, 0x90, 0x01, 0x00, 0x00]);
    }

    private void InstallHandleThrowHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingHandleThrow);
        var throwStateFlag = Base + InThrowFlag;
        var throwTransitionFlag = Base + CheckThrowTransitionFlag;
        var hit = Base + Hit;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;
        var code = Base + HandleThrow;
        
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, checkPlayerDeadFunc, 5, 0x6 + 1),
            (code + 0xD, WorldChrMan.Base, 7, 0xD + 3),
            (code + 0x44, throwStateFlag, 7, 0x44 + 2),
            (code + 0x4B, throwTransitionFlag, 7, 0x4B + 2),
            (code + 0x54, throwTransitionFlag, 7, 0x54 + 2),
            (code + 0x5B, hit, 6, 0x5B + 2),
            (code + 0x62, Hooks.HandleThrow + 5, 5, 0x62 + 1),
        ]);
        
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x19 + 3);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.HandleThrow, [0xBF, 0x01, 0x00, 0x00, 0x00]);
    }

    private void InstallClearThrowStateHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingClearThrowState);
        var throwStateFlag = Base + InThrowFlag;
        var code = Base + ClearThrowState;
        
        AsmHelper.WriteRelativeOffsets(bytes, [
            (code + 0x6, WorldChrMan.Base, 7, 0x6 + 3),
            (code + 0x3C, throwStateFlag, 7, 0x3C + 2),
            (code + 0x44, Hooks.ClearThrowState + 6, 5, 0x44 + 1),
        ]);
        
        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x12 + 3);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.ClearThrowState, [0x40, 0x53, 0x48, 0x83, 0xEC, 0x30]);
    }

    private void InstallSlideFallHook()
    {
        var bytes = AsmLoader.GetAsmBytes(AsmScript.EldenRingSlideFall);
        var hit = Base + Hit;
        var hasCountedFlag = Base + HasCountedSlideFallFlag;
        var checkPlayerDeadFunc = Base + CheckPlayerDead;
        var code = Base + SlideFall;

        AsmHelper.WriteRelativeOffsets(bytes, [
            (code, Functions.IsSliding, 5, 1),
            (code + 0xA, WorldChrMan.Base, 7, 0xA + 3),
            (code + 0x21, Functions.GetFallHeight, 5, 0x21 + 1),
            (code + 0x34, hasCountedFlag, 7, 0x34 + 2),
            (code + 0x44, hasCountedFlag, 7, 0x44 + 2),
            (code + 0x5D, Functions.HasStateInfo, 5, 0x5D + 1),
            (code + 0x66, checkPlayerDeadFunc, 5, 0x66 + 1),
            (code + 0x6D, hasCountedFlag, 7, 0x6D + 2),
            (code + 0x74, hit, 6, 0x74 + 2),
            (code + 0x7F, Hooks.SlideFall + 5, 5, 0x7F + 1),
        ]);

        AsmHelper.WriteImmediateDword(bytes, WorldChrMan.PlayerIns, 0x11 + 3);

        memoryService.WriteBytes(code, bytes);
        InstallHook(code, Hooks.SlideFall, AsmHelper.BuildNearCall(Hooks.SlideFall, Functions.IsSliding));
    }
}