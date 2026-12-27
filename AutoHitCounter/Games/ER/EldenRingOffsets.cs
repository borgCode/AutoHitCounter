// 

using System;
using System.IO;
using AutoHitCounter.Interfaces;
using AutoHitCounter.Memory;
using AutoHitCounter.Memory.Patterns;
using static AutoHitCounter.Games.ER.EldenRingVersion;

namespace AutoHitCounter.Games.ER;

public static class EldenRingOffsets
{
    private static EldenRingVersion? _version;

    private static readonly string FallbackAddressPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AutoHitCounter",
        "fallback_addresses_eldenring.txt");

    public static EldenRingVersion Version => _version
                                              ?? Version2_7_0;

    public static bool IsAobFallback { get; private set; }

    public static Version? DetectedAppVersion { get; private set; }

    public static void Initialize(string fileVersion, IMemoryService memoryService)
    {
        var moduleBase = memoryService.BaseAddress;
        IsAobFallback = false;
        DetectedAppVersion = null;
        AppVersion.ZeroPatchBase = 0;
        AppVersion.WithPatchBase = 0;
        _version = fileVersion switch
        {
            var v when v.StartsWith("1.2.0.") => Version1_2_0,
            var v when v.StartsWith("1.2.1.") => Version1_2_1,
            var v when v.StartsWith("1.2.2.") => Version1_2_2,
            var v when v.StartsWith("1.2.3.") => Version1_2_3,
            var v when v.StartsWith("1.3.0.") => Version1_3_0,
            var v when v.StartsWith("1.3.1.") => Version1_3_1,
            var v when v.StartsWith("1.3.2.") => Version1_3_2,
            var v when v.StartsWith("1.4.0.") => Version1_4_0,
            var v when v.StartsWith("1.4.1.") => Version1_4_1,
            var v when v.StartsWith("1.5.0.") => Version1_5_0,
            var v when v.StartsWith("1.6.0.") => Version1_6_0,
            var v when v.StartsWith("1.7.0.") => Version1_7_0,
            var v when v.StartsWith("1.8.0.") => Version1_8_0,
            var v when v.StartsWith("1.8.1.") => Version1_8_1,
            var v when v.StartsWith("1.9.0.") => Version1_9_0,
            var v when v.StartsWith("1.9.1.") => Version1_9_1,
            var v when v.StartsWith("2.0.0.") => Version2_0_0,
            var v when v.StartsWith("2.0.1.") => Version2_0_1,
            var v when v.StartsWith("2.2.0.") => Version2_2_0,
            var v when v.StartsWith("2.2.3.") => Version2_2_3,
            var v when v.StartsWith("2.3.0.") => Version2_3_0,
            var v when v.StartsWith("2.4.0.") => Version2_4_0,
            var v when v.StartsWith("2.5.0.") => Version2_5_0,
            var v when v.StartsWith("2.6.0.") => Version2_6_0,
            var v when v.StartsWith("2.6.1.") => Version2_6_1,
            var v when v.StartsWith("2.6.2.") => Version2_6_2,
            var v when v.StartsWith("2.7.0.") => Version2_7_0,
            var v when v.StartsWith("2.7.1.") => Version2_7_1,
            _ => null
        };

        if (!_version.HasValue)
        {
            IsAobFallback = true;
            InitializeFallbackAddresses(memoryService);
            return;
        }


        InitializeBaseAddresses(moduleBase);
    }

    public static class WorldChrMan
    {
        public static nint Base;

        public static int PlayerIns => Version switch
        {
            Version1_2_0 or Version1_2_1 or Version1_2_2 or Version1_2_3 or Version1_3_0 or Version1_3_1
                or Version1_3_2
                or Version1_4_0 or Version1_4_1 or Version1_5_0 or Version1_6_0 => 0x18468,
            _ => 0x1E508,
        };
    }

    public static class AppVersion
    {
        public static nint ZeroPatchBase;
        public static nint WithPatchBase;
    }

    public static class GameDataMan
    {
        public static nint Base;

        public const int Igt = 0xA0;
    }

    public static class UserInputManager
    {
        public static nint Base;

        public const int SteamInputEnum = 0x88B;
    }

    public static class CSTrophy
    {
        public static nint Base;

        public const int CSTrophyPlatformImp_forSteam = 0x8;
        public const int IsAwardAchievementEnabled = 0x4C;
    }

    public static class VirtualMemFlag
    {
        public static nint Base;
    }

    public static class Hooks
    {
        public static nint Hit;
        public static nint FallDamage;
        public static nint KillBox;
        public static nint AuxDamageAttacker;
        public static nint AuxProc;
        public static nint SpEffectTickDamage;
        public static nint EndureStagger;
        public static nint EnvKilling;
        public static nint CheckStateInfo;
        public static nint CheckDeflectTear;
        public static nint KillChr;
        public static nint HandleThrow;
        public static nint ClearThrowState;
        public static nint SlideFall;
        public static nint SetEvent;
        public static nint StartNewGame;
    }

    public static class Functions
    {
        public static nint ChrInsByHandle;
        public static nint HasSpEffectId;
        public static nint GetEvent;
        public static nint HasStateInfo;
        public static nint IsNoDeathEnabled;
        public static nint IsTorrent;
        public static nint EnvKillingOriginal;
        public static nint IsSliding;
        public static nint GetFallHeight;
    }

    public static class Patches
    {
        public static nint NoLogo;
    }

    private static void InitializeFallbackAddresses(IMemoryService memoryService)
    {
        var scanner = new AobScanner(memoryService);
        EldenRingPatterns.QueueFallbackPatterns(scanner);
        scanner.Run(FallbackAddressPath);
        DetectedAppVersion = ReadAppVersion(memoryService);
    }

    private static Version? ReadAppVersion(IMemoryService memoryService)
    {
        var zeroPatch = MatchBytes(memoryService, AppVersion.ZeroPatchBase, EldenRingPatterns.AppVersionZeroPatch);
        var withPatch = MatchBytes(memoryService, AppVersion.WithPatchBase, EldenRingPatterns.AppVersionWithPatch);

        var isZeroPatch = zeroPatch != null;
        if (isZeroPatch == (withPatch != null)) return null;

        var bytes = zeroPatch ?? withPatch;
        var major = (sbyte)bytes[isZeroPatch ? 13 : 21];
        var minor = (sbyte)bytes[isZeroPatch ? 9 : 17];
        var patch = isZeroPatch ? 0 : BitConverter.ToInt32(bytes, 10);

        if (major <= 0 || minor < 0 || patch < 0 || major > 99 || minor > 99 || patch > 99) return null;

        return new Version(major, minor, patch);
    }

    private static byte[]? MatchBytes(IMemoryService memoryService, nint address, Pattern pattern)
    {
        var length = pattern.Bytes.Length;
        var offset = address - memoryService.BaseAddress;
        if (offset < 0 || offset + length > memoryService.ModuleMemorySize) return null;

        var bytes = memoryService.ReadBytes(address, length);
        for (var i = 0; i < length; i++)
        {
            if (pattern.Mask[i] != '?' && bytes[i] != pattern.Bytes[i]) return null;
        }

        return bytes;
    }

    private static void InitializeBaseAddresses(nint moduleBase)
    {
        WorldChrMan.Base = moduleBase + Version switch
        {
            Version1_2_0 => 0x3C50268,
            Version1_2_1 => 0x3C50288,
            Version1_2_2 => 0x3C502A8,
            Version1_2_3 => 0x3C532C8,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3C64E38,
            Version1_4_0 or Version1_4_1 => 0x3C080E8,
            Version1_5_0 => 0x3C1FE98,
            Version1_6_0 => 0x3C310B8,
            Version1_7_0 => 0x3C4BA78,
            Version1_8_0 or Version1_8_1 => 0x3CD9998,
            Version1_9_0 or Version1_9_1 or Version2_0_0 or Version2_0_1 => 0x3CDCDD8,
            Version2_2_0 or Version2_4_0 or Version2_5_0
                or Version2_6_0 or Version2_6_1 or Version2_6_2 => 0x3D65F88,
            Version2_2_3 or Version2_3_0 => 0x3D65FA8,
            Version2_7_0 or Version2_7_1 => 0x3D69FF8,
            _ => 0
        };

        GameDataMan.Base = moduleBase + Version switch
        {
            Version1_2_0 => 0x3C481B8,
            Version1_2_1 => 0x3C481D8,
            Version1_2_2 => 0x3C481F8,
            Version1_2_3 => 0x3C4B218,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3C5CD78,
            Version1_4_0 or Version1_4_1 => 0x3C00028,
            Version1_5_0 => 0x3C17EE8,
            Version1_6_0 => 0x3C29108,
            Version1_7_0 => 0x3C43AC8,
            Version1_8_0 or Version1_8_1 => 0x3CD1948,
            Version1_9_0 or Version1_9_1 or Version2_0_0 or Version2_0_1 => 0x3CD4D88,
            Version2_2_0 => 0x3D5DF38,
            Version2_2_3 or Version2_3_0 => 0x3D5DF58,
            Version2_4_0 or Version2_5_0 or Version2_6_0
                or Version2_6_1 or Version2_6_2 => 0x3D5DF38,
            Version2_7_0 or Version2_7_1 => 0x3D61F98,
            _ => 0
        };

        UserInputManager.Base = moduleBase + Version switch
        {
            Version1_2_0 => 0x45255C8,
            Version1_2_1 => 0x45251E8,
            Version1_2_2 => 0x4525208,
            Version1_2_3 => 0x4528228,
            Version1_3_0 => 0x4539DA8,
            Version1_3_1 or Version1_3_2 => 0x4539D98,
            Version1_4_0 or Version1_4_1 => 0x44DD6E8,
            Version1_5_0 => 0x44F5828,
            Version1_6_0 => 0x45075C8,
            Version1_7_0 => 0x4521F88,
            Version1_8_0 or Version1_8_1 => 0x45B1918,
            Version1_9_0 or Version1_9_1 or Version2_0_0 or Version2_0_1 => 0x45B4D48,
            Version2_2_0 => 0x485DB68,
            Version2_2_3 or Version2_3_0 => 0x485DB88,
            Version2_4_0 or Version2_5_0 or Version2_6_0
                or Version2_6_1 or Version2_6_2 => 0x485DC18,
            Version2_7_0 or Version2_7_1 => 0x4861D28,
            _ => 0
        };

        CSTrophy.Base = moduleBase + Version switch
        {
            Version1_2_0 => 0x4472AD8,
            Version1_2_1 => 0x44726F8,
            Version1_2_2 => 0x4472718,
            Version1_2_3 => 0x4475738,
            Version1_3_0 => 0x44872B8,
            Version1_3_1 or Version1_3_2 => 0x44872A8,
            Version1_4_0 or Version1_4_1 => 0x442A4A8,
            Version1_5_0 => 0x44425B8,
            Version1_6_0 => 0x4453838,
            Version1_7_0 => 0x446E1F8,
            Version1_8_0 or Version1_8_1 => 0x44FCC68,
            Version1_9_0 or Version1_9_1 or Version2_0_0 or Version2_0_1 => 0x45000A8,
            Version2_2_0 => 0x4589478,
            Version2_2_3 or Version2_3_0 => 0x4589498,
            Version2_4_0 or Version2_5_0 or Version2_6_0
                or Version2_6_1 or Version2_6_2 => 0x4589478,
            Version2_7_0 or Version2_7_1 => 0x458D4F8,
            _ => 0
        };

        VirtualMemFlag.Base = moduleBase + Version switch
        {
            Version1_2_0 => 0x3C526E8,
            Version1_2_1 => 0x3C52708,
            Version1_2_2 => 0x3C52728,
            Version1_2_3 => 0x3C55748,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3C672A8,
            Version1_4_0 or Version1_4_1 => 0x3C0A538,
            Version1_5_0 => 0x3C222E8,
            Version1_6_0 => 0x3C33508,
            Version1_7_0 => 0x3C4DEC8,
            Version1_8_0 or Version1_8_1 => 0x3CDBDF8,
            Version1_9_0 or Version1_9_1 or Version2_0_0 or Version2_0_1 => 0x3CDF238,
            Version2_2_0 => 0x3D68448,
            Version2_2_3 or Version2_3_0 => 0x3D68468,
            Version2_4_0 or Version2_5_0 or Version2_6_0
                or Version2_6_1 or Version2_6_2 => 0x3D68448,
            Version2_7_0 or Version2_7_1 => 0x3D6C4B8,
            _ => 0
        };

        Hooks.Hit = moduleBase + Version switch
        {
            Version1_2_0 => 0x440250,
            Version1_2_1 or Version1_2_2 => 0x4402C0,
            Version1_2_3 => 0x4403E0,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x441040,
            Version1_4_0 => 0x443860,
            Version1_4_1 => 0x443770,
            Version1_5_0 => 0x443BB0,
            Version1_6_0 => 0x444C10,
            Version1_7_0 => 0x444D60,
            Version1_8_0 or Version1_8_1 => 0x4466F0,
            Version1_9_0 or Version1_9_1 => 0x446830,
            Version2_0_0 or Version2_0_1 => 0x4469D0,
            Version2_2_0 or Version2_2_3 => 0x4497C0,
            Version2_3_0 => 0x4498D0,
            Version2_4_0 or Version2_5_0 => 0x449910,
            Version2_6_0 or Version2_6_1 => 0x4498E0,
            Version2_6_2 => 0x4497D0,
            Version2_7_0 or Version2_7_1 => 0x449D30,
            _ => 0
        };

        Hooks.FallDamage = moduleBase + Version switch
        {
            Version1_2_0 => 0x444DB6,
            Version1_2_1 or Version1_2_2 => 0x444E26,
            Version1_2_3 => 0x444F46,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x445BA6,
            Version1_4_0 => 0x4483C6,
            Version1_4_1 => 0x4482D6,
            Version1_5_0 => 0x448656,
            Version1_6_0 => 0x4496B6,
            Version1_7_0 => 0x449806,
            Version1_8_0 or Version1_8_1 => 0x44B196,
            Version1_9_0 or Version1_9_1 => 0x44B2D6,
            Version2_0_0 or Version2_0_1 => 0x44B476,
            Version2_2_0 or Version2_2_3 => 0x44E266,
            Version2_3_0 => 0x44E376,
            Version2_4_0 or Version2_5_0 => 0x44E3B6,
            Version2_6_0 or Version2_6_1 => 0x44E386,
            Version2_6_2 => 0x44E276,
            Version2_7_0 or Version2_7_1 => 0x44E7D6,
            _ => 0
        };

        Hooks.KillBox = moduleBase + Version switch
        {
            Version1_2_0 => 0x451801,
            Version1_2_1 or Version1_2_2 => 0x451871,
            Version1_2_3 => 0x451991,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4525F1,
            Version1_4_0 => 0x454E11,
            Version1_4_1 => 0x454D21,
            Version1_5_0 => 0x4550A1,
            Version1_6_0 => 0x456101,
            Version1_7_0 => 0x456251,
            Version1_8_0 or Version1_8_1 => 0x457BE1,
            Version1_9_0 or Version1_9_1 => 0x457D21,
            Version2_0_0 or Version2_0_1 => 0x457EC1,
            Version2_2_0 or Version2_2_3 => 0x45ACB1,
            Version2_3_0 => 0x45ADC1,
            Version2_4_0 or Version2_5_0 => 0x45AE01,
            Version2_6_0 or Version2_6_1 => 0x45ADD1,
            Version2_6_2 => 0x45ACC1,
            Version2_7_0 or Version2_7_1 => 0x45B221,
            _ => 0
        };

        Hooks.AuxDamageAttacker = moduleBase + Version switch
        {
            Version1_2_0 => 0x3F2CEE,
            Version1_2_1 or Version1_2_2 => 0x3F2D5E,
            Version1_2_3 => 0x3F2E7E,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3F380E,
            Version1_4_0 or Version1_4_1 => 0x3F5CEE,
            Version1_5_0 => 0x3F60BE,
            Version1_6_0 => 0x3F6E9E,
            Version1_7_0 => 0x3F6F1E,
            Version1_8_0 or Version1_8_1 => 0x3F8602,
            Version1_9_0 or Version1_9_1 => 0x3F8732,
            Version2_0_0 or Version2_0_1 => 0x3F8802,
            Version2_2_0 or Version2_2_3 or Version2_6_0 or Version2_6_1 => 0x3FAF92,
            Version2_3_0 => 0x3FAFA2,
            Version2_4_0 or Version2_5_0 => 0x3FAFC2,
            Version2_6_2 => 0x3FAE92,
            Version2_7_0 or Version2_7_1 => 0x3FB0C2,
            _ => 0
        };

        Hooks.AuxProc = moduleBase + Version switch
        {
            Version1_2_0 => 0x434994,
            Version1_2_1 or Version1_2_2 => 0x434A04,
            Version1_2_3 => 0x434B24,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x435784,
            Version1_4_0 => 0x437E34,
            Version1_4_1 => 0x437E44,
            Version1_5_0 => 0x438284,
            Version1_6_0 => 0x4390C4,
            Version1_7_0 => 0x439144,
            Version1_8_0 or Version1_8_1 => 0x43AAA4,
            Version1_9_0 or Version1_9_1 => 0x43ABE4,
            Version2_0_0 or Version2_0_1 => 0x43AC84,
            Version2_2_0 or Version2_2_3 => 0x43D9E4,
            Version2_3_0 => 0x43DA04,
            Version2_4_0 or Version2_5_0 => 0x43DA44,
            Version2_6_0 or Version2_6_1 => 0x43DA14,
            Version2_6_2 => 0x43D904,
            Version2_7_0 or Version2_7_1 => 0x43DE64,
            _ => 0
        };

        Hooks.SpEffectTickDamage = moduleBase + Version switch
        {
            Version1_2_0 => 0x437F25,
            Version1_2_1 or Version1_2_2 => 0x437F95,
            Version1_2_3 => 0x4380B5,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x438D15,
            Version1_4_0 => 0x43B3C5,
            Version1_4_1 => 0x43B405,
            Version1_5_0 => 0x43B845,
            Version1_6_0 => 0x43C685,
            Version1_7_0 => 0x43C705,
            Version1_8_0 or Version1_8_1 => 0x43E065,
            Version1_9_0 or Version1_9_1 => 0x43E1A5,
            Version2_0_0 or Version2_0_1 => 0x43E248,
            Version2_2_0 or Version2_2_3 => 0x440FA8,
            Version2_3_0 => 0x4410B8,
            Version2_4_0 or Version2_5_0 => 0x4410F8,
            Version2_6_0 or Version2_6_1 => 0x4410C8,
            Version2_6_2 => 0x440FB8,
            Version2_7_0 or Version2_7_1 => 0x441518,
            _ => 0
        };

        Hooks.EndureStagger = moduleBase + Version switch
        {
            Version1_2_0 => 0x43D743,
            Version1_2_1 or Version1_2_2 => 0x43D7B3,
            Version1_2_3 => 0x43D8D3,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x43E4E3,
            Version1_4_0 => 0x440D03,
            Version1_4_1 => 0x440C13,
            Version1_5_0 => 0x441053,
            Version1_6_0 => 0x441E93,
            Version1_7_0 => 0x441F13,
            Version1_8_0 or Version1_8_1 => 0x443873,
            Version1_9_0 or Version1_9_1 => 0x4439B3,
            Version2_0_0 or Version2_0_1 => 0x443A83,
            Version2_2_0 or Version2_2_3 => 0x446853,
            Version2_3_0 => 0x446963,
            Version2_4_0 or Version2_5_0 => 0x4469A3,
            Version2_6_0 or Version2_6_1 => 0x446973,
            Version2_6_2 => 0x446863,
            Version2_7_0 or Version2_7_1 => 0x446DC3,
            _ => 0
        };

        Hooks.EnvKilling = moduleBase + Version switch
        {
            Version1_2_0 => 0x43F33D,
            Version1_2_1 or Version1_2_2 => 0x43F3AD,
            Version1_2_3 => 0x43F4CD,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4400DD,
            Version1_4_0 => 0x4428FE,
            Version1_4_1 => 0x44280E,
            Version1_5_0 => 0x442C4E,
            Version1_6_0 => 0x443A8C,
            Version1_7_0 => 0x443BDC,
            Version1_8_0 or Version1_8_1 => 0x445564,
            Version1_9_0 or Version1_9_1 => 0x4456A4,
            Version2_0_0 or Version2_0_1 => 0x44579B,
            Version2_2_0 or Version2_2_3 => 0x44852B,
            Version2_3_0 => 0x44863B,
            Version2_4_0 or Version2_5_0 => 0x44867B,
            Version2_6_0 or Version2_6_1 => 0x44864B,
            Version2_6_2 => 0x44853B,
            Version2_7_0 or Version2_7_1 => 0x448A9B,
            _ => 0
        };


        Hooks.CheckStateInfo = moduleBase + Version switch
        {
            Version1_2_0 => 0x43F7E3,
            Version1_2_1 or Version1_2_2 => 0x43F853,
            Version1_2_3 => 0x43F973,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x440583,
            Version1_4_0 => 0x442D9B,
            Version1_4_1 => 0x442CAB,
            Version1_5_0 => 0x4430EB,
            Version1_6_0 => 0x444153,
            Version1_7_0 => 0x4442A3,
            Version1_8_0 or Version1_8_1 => 0x445C33,
            Version1_9_0 or Version1_9_1 => 0x445D73,
            Version2_0_0 or Version2_0_1 => 0x445F0B,
            Version2_2_0 or Version2_2_3 => 0x448CFC,
            Version2_3_0 => 0x448E0C,
            Version2_4_0 or Version2_5_0 => 0x448E4C,
            Version2_6_0 or Version2_6_1 => 0x448E1C,
            Version2_6_2 => 0x448D0C,
            Version2_7_0 or Version2_7_1 => 0x44926C,
            _ => 0
        };

        Hooks.CheckDeflectTear = moduleBase + Version switch
        {
            Version1_2_0 => 0x43E948,
            Version1_2_1 or Version1_2_2 => 0x43E9B8,
            Version1_2_3 => 0x43EAD8,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x43F6E8,
            Version1_4_0 => 0x441F00,
            Version1_4_1 => 0x441E10,
            Version1_5_0 => 0x442250,
            Version1_6_0 => 0x443090,
            Version1_7_0 => 0x4431DD,
            Version1_8_0 or Version1_8_1 => 0x444B4D,
            Version1_9_0 or Version1_9_1 => 0x444C8D,
            Version2_0_0 or Version2_0_1 => 0x444D5D,
            Version2_2_0 or Version2_2_3 => 0x447AEC,
            Version2_3_0 => 0x447BFC,
            Version2_4_0 or Version2_5_0 => 0x447C3C,
            Version2_6_0 or Version2_6_1 => 0x447C0C,
            Version2_6_2 => 0x447AFC,
            Version2_7_0 or Version2_7_1 => 0x44805C,
            _ => 0
        };


        Hooks.KillChr = moduleBase + Version switch
        {
            Version1_2_0 => 0x3F46EE,
            Version1_2_1 or Version1_2_2 => 0x3F475E,
            Version1_2_3 => 0x3F487E,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3F534E,
            Version1_4_0 or Version1_4_1 => 0x3F782E,
            Version1_5_0 => 0x3F7BFE,
            Version1_6_0 => 0x3F89DE,
            Version1_7_0 => 0x3F8A5E,
            Version1_8_0 or Version1_8_1 => 0x3FA16E,
            Version1_9_0 or Version1_9_1 => 0x3FA2AE,
            Version2_0_0 or Version2_0_1 => 0x3FA37E,
            Version2_2_0 or Version2_2_3 or Version2_6_0 or Version2_6_1 => 0x3FCC6E,
            Version2_3_0 => 0x3FCC7E,
            Version2_4_0 or Version2_5_0 => 0x3FCC9E,
            Version2_6_2 => 0x3FCB6E,
            Version2_7_0 or Version2_7_1 => 0x3FCD9E,
            _ => 0
        };


        Hooks.HandleThrow = moduleBase + Version switch
        {
            Version1_2_0 => 0x4403E4,
            Version1_2_1 or Version1_2_2 => 0x440454,
            Version1_2_3 => 0x440574,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4411D4,
            Version1_4_0 => 0x4439F4,
            Version1_4_1 => 0x443904,
            Version1_5_0 => 0x443D44,
            Version1_6_0 => 0x444DA4,
            Version1_7_0 => 0x444EF4,
            Version1_8_0 or Version1_8_1 => 0x446884,
            Version1_9_0 or Version1_9_1 => 0x4469C4,
            Version2_0_0 or Version2_0_1 => 0x446B64,
            Version2_2_0 or Version2_2_3 => 0x449954,
            Version2_3_0 => 0x449A64,
            Version2_4_0 or Version2_5_0 => 0x449AA4,
            Version2_6_0 or Version2_6_1 => 0x449A74,
            Version2_6_2 => 0x449964,
            Version2_7_0 or Version2_7_1 => 0x449EC4,
            _ => 0
        };


        Hooks.ClearThrowState = moduleBase + Version switch
        {
            Version1_2_0 => 0x4780B0,
            Version1_2_1 or Version1_2_2 => 0x478120,
            Version1_2_3 => 0x478240,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x478EE0,
            Version1_4_0 => 0x47B710,
            Version1_4_1 => 0x47B620,
            Version1_5_0 => 0x47B9A0,
            Version1_6_0 => 0x47CA00,
            Version1_7_0 => 0x47C920,
            Version1_8_0 or Version1_8_1 => 0x47E2B0,
            Version1_9_0 or Version1_9_1 => 0x47E3F0,
            Version2_0_0 or Version2_0_1 => 0x47E590,
            Version2_2_0 or Version2_2_3 => 0x481470,
            Version2_3_0 => 0x481580,
            Version2_4_0 or Version2_5_0 => 0x4815C0,
            Version2_6_0 or Version2_6_1 => 0x481590,
            Version2_6_2 => 0x481490,
            Version2_7_0 or Version2_7_1 => 0x4819F0,
            _ => 0
        };


        Hooks.SlideFall = moduleBase + Version switch
        {
            Version1_2_0 => 0x444AE7,
            Version1_2_1 or Version1_2_2 => 0x444B57,
            Version1_2_3 => 0x444C77,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4458D7,
            Version1_4_0 => 0x4480F7,
            Version1_4_1 => 0x448007,
            Version1_5_0 => 0x448387,
            Version1_6_0 => 0x4493E7,
            Version1_7_0 => 0x449537,
            Version1_8_0 or Version1_8_1 => 0x44AEC7,
            Version1_9_0 or Version1_9_1 => 0x44B007,
            Version2_0_0 or Version2_0_1 => 0x44B1A7,
            Version2_2_0 or Version2_2_3 => 0x44DF97,
            Version2_3_0 => 0x44E0A7,
            Version2_4_0 or Version2_5_0 => 0x44E0E7,
            Version2_6_0 or Version2_6_1 => 0x44E0B7,
            Version2_6_2 => 0x44DFA7,
            Version2_7_0 or Version2_7_1 => 0x44E507,
            _ => 0
        };


        Hooks.SetEvent = moduleBase + Version switch
        {
            Version1_2_0 => 0x5D9E40,
            Version1_2_1 or Version1_2_2 => 0x5D9EB0,
            Version1_2_3 => 0x5D9FD0,
            Version1_3_0 or Version1_3_1 => 0x5DB060,
            Version1_3_2 => 0x5DB040,
            Version1_4_0 => 0x5DDD40,
            Version1_4_1 => 0x5DDC50,
            Version1_5_0 => 0x5DE730,
            Version1_6_0 => 0x5DFED0,
            Version1_7_0 => 0x5E0D50,
            Version1_8_0 or Version1_8_1 => 0x5ED450,
            Version1_9_0 => 0x5EE170,
            Version1_9_1 => 0x5EE1D0,
            Version2_0_0 or Version2_0_1 => 0x5EE410,
            Version2_2_0 or Version2_2_3 => 0x5F9970,
            Version2_3_0 => 0x5F9AF0,
            Version2_4_0 or Version2_5_0 => 0x5F9B50,
            Version2_6_0 or Version2_6_1 => 0x5F9CD0,
            Version2_6_2 => 0x5F9BF0,
            Version2_7_0 or Version2_7_1 => 0x5FAA40,
            _ => 0
        };

        Hooks.StartNewGame = moduleBase + Version switch
        {
            Version1_2_0 => 0xAAAF7F,
            Version1_2_1 => 0xAAAFFF,
            Version1_2_2 => 0xAAB06F,
            Version1_2_3 => 0xAAB14F,
            Version1_3_0 => 0xAB044F,
            Version1_3_1 => 0xAB045F,
            Version1_3_2 => 0xAB043F,
            Version1_4_0 => 0xA8FD9F,
            Version1_4_1 => 0xA8FCAF,
            Version1_5_0 => 0xA943AF,
            Version1_6_0 => 0xA982AF,
            Version1_7_0 => 0xA9995F,
            Version1_8_0 or Version1_8_1 => 0xADB32F,
            Version1_9_0 => 0xADDEBF,
            Version1_9_1 => 0xADDF1F,
            Version2_0_0 or Version2_0_1 => 0xADE1AF,
            Version2_2_0 or Version2_2_3 => 0xB0BFAF,
            Version2_3_0 => 0xB0C31F,
            Version2_4_0 or Version2_5_0 => 0xB0C49F,
            Version2_6_0 => 0xB0C61F,
            Version2_6_1 => 0xB0C67F,
            Version2_6_2 => 0xB0C58F,
            Version2_7_0 => 0xB0DC2F,
            Version2_7_1 => 0xB0DC9F,
            _ => 0
        };


        Functions.ChrInsByHandle = moduleBase + Version switch
        {
            Version1_2_0 => 0x4F7580,
            Version1_2_1 or Version1_2_2 => 0x4F75F0,
            Version1_2_3 => 0x4F7710,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4F8620,
            Version1_4_0 => 0x4FB430,
            Version1_4_1 => 0x4FB340,
            Version1_5_0 => 0x4FB6D0,
            Version1_6_0 => 0x4FC840,
            Version1_7_0 => 0x4FC7F0,
            Version1_8_0 or Version1_8_1 => 0x503B80,
            Version1_9_0 => 0x503EA0,
            Version1_9_1 => 0x503F00,
            Version2_0_0 or Version2_0_1 => 0x504140,
            Version2_2_0 or Version2_2_3 => 0x507BC0,
            Version2_3_0 => 0x507D40,
            Version2_4_0 or Version2_5_0 => 0x507D80,
            Version2_6_0 or Version2_6_1 => 0x507D50,
            Version2_6_2 => 0x507C80,
            Version2_7_0 or Version2_7_1 => 0x508A50,
            _ => 0
        };

        Functions.HasSpEffectId = moduleBase + Version switch
        {
            Version1_2_0 => 0x4E99C0,
            Version1_2_1 or Version1_2_2 => 0x4E9A30,
            Version1_2_3 => 0x4E9B50,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4EAA20,
            Version1_4_0 => 0x4ED780,
            Version1_4_1 => 0x4ED690,
            Version1_5_0 => 0x4EDA20,
            Version1_6_0 => 0x4EEB90,
            Version1_7_0 => 0x4EEB40,
            Version1_8_0 or Version1_8_1 => 0x4F5E10,
            Version1_9_0 => 0x4F6070,
            Version1_9_1 => 0x4F60A0,
            Version2_0_0 or Version2_0_1 => 0x4F62E0,
            Version2_2_0 or Version2_2_3 => 0x4F9880,
            Version2_3_0 => 0x4F9A00,
            Version2_4_0 or Version2_5_0 => 0x4F9A40,
            Version2_6_0 or Version2_6_1 => 0x4F9A10,
            Version2_6_2 => 0x4F9940,
            Version2_7_0 or Version2_7_1 => 0x4FA710,
            _ => 0
        };

        Functions.GetEvent = moduleBase + Version switch
        {
            Version1_2_0 => 0x5D9650,
            Version1_2_1 or Version1_2_2 => 0x5D96C0,
            Version1_2_3 => 0x5D97E0,
            Version1_3_0 or Version1_3_1 => 0x5DA870,
            Version1_3_2 => 0x5DA850,
            Version1_4_0 => 0x5DD550,
            Version1_4_1 => 0x5DD460,
            Version1_5_0 => 0x5DDF40,
            Version1_6_0 => 0x5DF6E0,
            Version1_7_0 => 0x5E0560,
            Version1_8_0 or Version1_8_1 => 0x5ECC60,
            Version1_9_0 => 0x5ED980,
            Version1_9_1 => 0x5ED9E0,
            Version2_0_0 or Version2_0_1 => 0x5EDC20,
            Version2_2_0 or Version2_2_3 => 0x5F9180,
            Version2_3_0 => 0x5F9300,
            Version2_4_0 or Version2_5_0 => 0x5F9360,
            Version2_6_0 or Version2_6_1 => 0x5F94E0,
            Version2_6_2 => 0x5F9400,
            Version2_7_0 or Version2_7_1 => 0x5FA250,
            _ => 0
        };

        Functions.HasStateInfo = moduleBase + Version switch
        {
            Version1_2_0 => 0x4E9620,
            Version1_2_1 or Version1_2_2 => 0x4E9690,
            Version1_2_3 => 0x4E97B0,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x4EA680,
            Version1_4_0 => 0x4ED3E0,
            Version1_4_1 => 0x4ED2F0,
            Version1_5_0 => 0x4ED680,
            Version1_6_0 => 0x4EE7F0,
            Version1_7_0 => 0x4EE7A0,
            Version1_8_0 or Version1_8_1 => 0x4F5A70,
            Version1_9_0 => 0x4F5CD0,
            Version1_9_1 => 0x4F5D00,
            Version2_0_0 or Version2_0_1 => 0x4F5F40,
            Version2_2_0 or Version2_2_3 => 0x4F94E0,
            Version2_3_0 => 0x4F9660,
            Version2_4_0 or Version2_5_0 => 0x4F96A0,
            Version2_6_0 or Version2_6_1 => 0x4F9670,
            Version2_6_2 => 0x4F95A0,
            Version2_7_0 or Version2_7_1 => 0x4FA370,
            _ => 0
        };


        Functions.IsSliding = moduleBase + Version switch
        {
            Version1_2_0 => 0x3ECAC0,
            Version1_2_1 or Version1_2_2 => 0x3ECB30,
            Version1_2_3 => 0x3ECC50,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3ED430,
            Version1_4_0 => 0x3EF940,
            Version1_4_1 => 0x3EF940,
            Version1_5_0 => 0x3EFD10,
            Version1_6_0 => 0x3F0AF0,
            Version1_7_0 => 0x3F0B40,
            Version1_8_0 or Version1_8_1 => 0x3F2030,
            Version1_9_0 or Version1_9_1 => 0x3F2160,
            Version2_0_0 or Version2_0_1 => 0x3F2230,
            Version2_2_0 or Version2_2_3 => 0x3F48F0,
            Version2_3_0 => 0x3F4900,
            Version2_4_0 or Version2_5_0 => 0x3F4920,
            Version2_6_0 or Version2_6_1 => 0x3F48F0,
            Version2_6_2 => 0x3F47F0,
            Version2_7_0 or Version2_7_1 => 0x3F4A20,
            _ => 0
        };


        Functions.GetFallHeight = moduleBase + Version switch
        {
            Version1_2_0 => 0x444820,
            Version1_2_1 or Version1_2_2 => 0x444890,
            Version1_2_3 => 0x4449B0,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x445610,
            Version1_4_0 => 0x447E30,
            Version1_4_1 => 0x447D40,
            Version1_5_0 => 0x4480C0,
            Version1_6_0 => 0x449120,
            Version1_7_0 => 0x449270,
            Version1_8_0 or Version1_8_1 => 0x44AC00,
            Version1_9_0 or Version1_9_1 => 0x44AD40,
            Version2_0_0 or Version2_0_1 => 0x44AEE0,
            Version2_2_0 or Version2_2_3 => 0x44DCD0,
            Version2_3_0 => 0x44DDE0,
            Version2_4_0 or Version2_5_0 => 0x44DE20,
            Version2_6_0 or Version2_6_1 => 0x44DDF0,
            Version2_6_2 => 0x44DCE0,
            Version2_7_0 or Version2_7_1 => 0x44E240,
            _ => 0
        };


        Functions.IsNoDeathEnabled = moduleBase + Version switch
        {
            Version1_2_0 => 0x42E580,
            Version1_2_1 or Version1_2_2 => 0x42E5F0,
            Version1_2_3 => 0x42E710,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x42F330,
            Version1_4_0 => 0x4319B0,
            Version1_4_1 => 0x4319C0,
            Version1_5_0 => 0x431DF0,
            Version1_6_0 => 0x432C30,
            Version1_7_0 => 0x432CB0,
            Version1_8_0 or Version1_8_1 => 0x434610,
            Version1_9_0 or Version1_9_1 => 0x434750,
            Version2_0_0 or Version2_0_1 => 0x4347F0,
            Version2_2_0 or Version2_2_3 => 0x437550,
            Version2_3_0 => 0x437570,
            Version2_4_0 or Version2_5_0 => 0x4375B0,
            Version2_6_0 or Version2_6_1 => 0x437580,
            Version2_6_2 => 0x437470,
            Version2_7_0 or Version2_7_1 => 0x4379D0,
            _ => 0
        };

        Functions.IsTorrent = moduleBase + Version switch
        {
            Version1_2_0 => 0x3EC2A0,
            Version1_2_1 or Version1_2_2 => 0x3EC310,
            Version1_2_3 => 0x3EC430,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x3ECC00,
            Version1_4_0 or Version1_4_1 => 0x3EF100,
            Version1_5_0 => 0x3EF4D0,
            Version1_6_0 => 0x3F02B0,
            Version1_7_0 => 0x3F0300,
            Version1_8_0 or Version1_8_1 => 0x3F17F0,
            Version1_9_0 or Version1_9_1 => 0x3F1920,
            Version2_0_0 or Version2_0_1 => 0x3F19F0,
            Version2_2_0 or Version2_2_3 or Version2_6_0 or Version2_6_1 => 0x3F40B0,
            Version2_3_0 => 0x3F40C0,
            Version2_4_0 or Version2_5_0 => 0x3F40E0,
            Version2_6_2 => 0x3F3FB0,
            Version2_7_0 or Version2_7_1 => 0x3F41E0,
            _ => 0
        };
        
        Functions.EnvKillingOriginal = moduleBase + Version switch
        {
            Version1_2_0 => 0x42D6B0,
            Version1_2_1 or Version1_2_2 => 0x42D720,
            Version1_2_3 => 0x42D840,
            Version1_3_0 or Version1_3_1 or Version1_3_2 => 0x42E450,
            Version1_4_0 => 0x430AD0,
            Version1_4_1 => 0x430AE0,
            Version1_5_0 => 0x430F10,
            Version1_6_0 => 0x431D50,
            Version1_7_0 => 0x431DD0,
            Version1_8_0 or Version1_8_1 => 0x433730,
            Version1_9_0 or Version1_9_1 => 0x433870,
            Version2_0_0 or Version2_0_1 => 0x433910,
            Version2_2_0 or Version2_2_3 => 0x436670,
            Version2_3_0 => 0x436690,
            Version2_4_0 or Version2_5_0 => 0x4366D0,
            Version2_6_0 or Version2_6_1 => 0x4366A0,
            Version2_6_2 => 0x436590,
            Version2_7_0 or Version2_7_1 => 0x436AE0,
            _ => 0
        };



        Patches.NoLogo = moduleBase + Version switch
        {
            Version1_2_0 => 0xAAAD4A,
            Version1_2_1 => 0xAAADCA,
            Version1_2_2 => 0xAAAE3A,
            Version1_2_3 => 0xAAAF1A,
            Version1_3_0 => 0xAB021D,
            Version1_3_1 => 0xAB022D,
            Version1_3_2 => 0xAB020D,
            Version1_4_0 => 0xA8FB6D,
            Version1_4_1 => 0xA8FA7D,
            Version1_5_0 => 0xA9417D,
            Version1_6_0 => 0xA9807D,
            Version1_7_0 => 0xA9972D,
            Version1_8_0 or Version1_8_1 => 0xADB0FD,
            Version1_9_0 => 0xADDC8D,
            Version1_9_1 => 0xADDCED,
            Version2_0_0 or Version2_0_1 => 0xADDF7D,
            Version2_2_0 or Version2_2_3 => 0xB0BD7D,
            Version2_3_0 => 0xB0C0ED,
            Version2_4_0 or Version2_5_0 => 0xB0C26D,
            Version2_6_0 => 0xB0C3ED,
            Version2_6_1 => 0xB0C44D,
            Version2_6_2 => 0xB0C35D,
            Version2_7_0 => 0xB0D9FD,
            Version2_7_1 => 0xB0DA6D,
            _ => 0
        };
    }

    private static nint _printBaseAddr;

    public static void Print(nint moduleBase)
    {
        _printBaseAddr = moduleBase;
        Console.WriteLine("--- Base Pointers ---");
        PrintOffset("WorldChrMan", WorldChrMan.Base);
        PrintOffset("GameDataMan", GameDataMan.Base);
        PrintOffset("UserInputManager", UserInputManager.Base);
        PrintOffset("CSTrophy", CSTrophy.Base);
        PrintOffset("VirtualMemFlag", VirtualMemFlag.Base);

        Console.WriteLine("\n--- Hooks ---");
        PrintOffset("Hit", Hooks.Hit);
        PrintOffset("FallDamage", Hooks.FallDamage);
        PrintOffset("KillBox", Hooks.KillBox);
        PrintOffset("AuxDamageAttacker", Hooks.AuxDamageAttacker);
        PrintOffset("AuxProc", Hooks.AuxProc);
        PrintOffset("SpEffectTickDamage", Hooks.SpEffectTickDamage);
        PrintOffset("EndureStagger", Hooks.EndureStagger);
        PrintOffset("EnvKilling", Hooks.EnvKilling);
        PrintOffset("CheckStateInfo", Hooks.CheckStateInfo);
        PrintOffset("CheckDeflectTear", Hooks.CheckDeflectTear);
        PrintOffset("KillChr", Hooks.KillChr);
        PrintOffset("HandleThrow", Hooks.HandleThrow);
        PrintOffset("ClearThrowState", Hooks.ClearThrowState);
        PrintOffset("SlideFall", Hooks.SlideFall);
        PrintOffset("SetEvent", Hooks.SetEvent);
        PrintOffset("StartNewGame", Hooks.StartNewGame);


        Console.WriteLine("\n--- Functions ---");
        PrintOffset("ChrInsByHandle", Functions.ChrInsByHandle);
        PrintOffset("HasSpEffectId", Functions.HasSpEffectId);
        PrintOffset("GetEvent", Functions.GetEvent);
        PrintOffset("HasStateInfo", Functions.HasStateInfo);
        PrintOffset("IsNoDeathEnabled", Functions.IsNoDeathEnabled);
        PrintOffset("IsTorrent", Functions.IsTorrent);
        PrintOffset("EnvKillingOriginal", Functions.EnvKillingOriginal);
        PrintOffset("IsSliding", Functions.IsSliding);
        PrintOffset("GetFallHeight", Functions.GetFallHeight);


        Console.WriteLine("\n--- Patches ---");
        PrintOffset("NoLogo", Patches.NoLogo);


        Console.WriteLine("\n====================================\n");
    }

    private static void PrintOffset(string name, nint value)
    {
        var rel = value - _printBaseAddr;
        Console.WriteLine(rel <= 0
            ? $"  {name,-40} *** NOT SET ***"
            : $"  {name,-40} 0x{(long)value:X}  (0x{(long)rel:X})");
    }
}