// 

using System;
using AutoHitCounter.Utilities;
using static AutoHitCounter.Games.DSR.DSRVersion;

namespace AutoHitCounter.Games.DSR;

public static class DSROffsets
{
    private static DSRVersion? _version;

    public static DSRVersion Version => _version
                                        ?? Version1_0_3_0;

    public static void Initialize(long fileSize, nint moduleBase)
    {
        _version = fileSize switch
        {
            74186240 => Version1_0_1_0,
            75245056 => Version1_0_1_1,
            56756736 => Version1_0_1_2,
            57067008 => Version1_0_3_0,
            50286344 => Version1_0_3_1,
            _ => null
        };

        if (!_version.HasValue)
        {
            MsgBox.Show(
                $@"Unknown patch version (file size: {fileSize}), please report it on GitHub",
                "Unknown patch version");
            return;
        }


        InitializeBaseAddresses(moduleBase);
    }

    public static class WorldChrMan
    {
        public static nint Base;

        public const int PlayerIns = 0x68;
    }

    public static class ChrIns
    {
        private static bool IsOldLayout => Version is Version1_0_1_0 or Version1_0_1_1 or Version1_0_1_2;

        public static int ChrCtrl => IsOldLayout ? 0x48 : 0x68;
        public static int NpcParamId => IsOldLayout ? 0xA8 : 0xC8;
        public static int NoDamageFlag => IsOldLayout ? 0x287 : 0x2A7;
        public static int Health => IsOldLayout ? 0x3D8 : 0x3E8;
        public static int ThrowNode => IsOldLayout ? 0x438 : 0x448;
        public static int AuxProcFlags => IsOldLayout ? 0x918 : 0x948;
    }

    public static class GameDataMan
    {
        public static nint Base;

        public const int Igt = 0xA4;
    }

    public static nint AuxDeathRetAddr;
    
    
    
    public static class Hooks
    {
        public static nint ProcessHit;
        public static nint ApplyHealthDelta;
        public static nint KillBox;
        public static nint ApplySpEffectAndProcessStatus;
        public static nint SetEvent;
        public static nint StartNewGame;
        public static nint FallHeight;
    }

    public static class Functions
    {
        public static nint ProcessHit;
        public static nint ApplySpEffectAndProcessStatus;
        public static nint FallDamage;
        public static nint KillBox;
        public static nint GetHitFilter;
    }

    public static class Patches
    {
        public static nint NoLogo;
    }

    private static void InitializeBaseAddresses(nint moduleBase)
    {
        WorldChrMan.Base = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x1CEE830,
            Version1_0_1_1 => 0x1C7E820,
            Version1_0_1_2 => 0x1D01FC0,
            Version1_0_3_0 => 0x1D151B0,
            Version1_0_3_1 => 0x1C77E50,
            _ => 0
        };
        
        GameDataMan.Base = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x1D00F50,
            Version1_0_1_1 => 0x1C90F40,
            Version1_0_1_2 => 0x1D146E0,
            Version1_0_3_0 => 0x1D278F0,
            Version1_0_3_1 => 0x1C8A530,
            _ => 0
        };


        AuxDeathRetAddr = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x324224,
            Version1_0_1_1 => 0x323F24,
            Version1_0_1_2 => 0x327444,
            Version1_0_3_0 => 0x32D384,
            Version1_0_3_1 => 0x32f594,
            _ => 0
        };
        
        
        Patches.NoLogo = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x7F3352,
            Version1_0_1_1 => 0x7F31D2,
            Version1_0_1_2 => 0x7F8DF2,
            Version1_0_3_0 => 0x7FEA22,
            Version1_0_3_1 => 0x803342,
            _ => 0
        };

        Hooks.ProcessHit = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x1314C98,
            Version1_0_1_1 => 0x1314B98,
            Version1_0_1_2 => 0x1319E68,
            Version1_0_3_0 => 0x1321D40,
            Version1_0_3_1 => 0x1325658,
            _ => 0
        };

        Hooks.ApplyHealthDelta = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x31754C,
            Version1_0_1_1 => 0x31724C,
            Version1_0_1_2 => 0x31A76C,
            Version1_0_3_0 => 0x32071C,
            Version1_0_3_1 => 0x32296C,
            _ => 0
        };
        
        Hooks.KillBox = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x2B47AF,
            Version1_0_1_1 => 0x2B44AF,
            Version1_0_1_2 => 0x2B78FF,
            Version1_0_3_0 => 0x2BBF3F,
            Version1_0_3_1 => 0x2BDA3F,
            _ => 0
        };
        
        Hooks.ApplySpEffectAndProcessStatus = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x1314C28,
            Version1_0_1_1 => 0x1314B28,
            Version1_0_1_2 => 0x1319DF8,
            Version1_0_3_0 => 0x1321CD0,
            Version1_0_3_1 => 0x13255E8,
            _ => 0
        };
        
        
        Hooks.SetEvent = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x4E7490,
            Version1_0_1_1 => 0x4E7240,
            Version1_0_1_2 => 0x4EA770,
            Version1_0_3_0 => 0x4F1470,
            Version1_0_3_1 => 0x4F22B0,
            _ => 0
        };

        Hooks.StartNewGame = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x279259,
            Version1_0_1_1 => 0x278F59,
            Version1_0_1_2 => 0x27C3A9,
            Version1_0_3_0 => 0x2809E9,
            Version1_0_3_1 => 0x282299,
            _ => 0
        };
        
        Hooks.FallHeight = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x37344A,
            Version1_0_1_1 => 0x37314A,
            Version1_0_1_2 => 0x37666A,
            Version1_0_3_0 => 0x37CB2A,
            Version1_0_3_1 => 0x37C1EA,
            _ => 0
        };

        Functions.ProcessHit = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x31D0B0,
            Version1_0_1_1 => 0x31CDB0,
            Version1_0_1_2 => 0x3202D0,
            Version1_0_3_0 => 0x326220,
            Version1_0_3_1 => 0x3283D0,
            _ => 0
        };

        Functions.ApplySpEffectAndProcessStatus = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x318DF0,
            Version1_0_1_1 => 0x318AF0,
            Version1_0_1_2 => 0x31C010,
            Version1_0_3_0 => 0x321FC0,
            Version1_0_3_1 => 0x324210,
            _ => 0
        };

        Functions.FallDamage = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x31CE10,
            Version1_0_1_1 => 0x31CB10,
            Version1_0_1_2 => 0x320030,
            Version1_0_3_0 => 0x325F80,
            Version1_0_3_1 => 0x328130,
            _ => 0
        };

        Functions.KillBox = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x31BE50,
            Version1_0_1_1 => 0x31BB50,
            Version1_0_1_2 => 0x31F070,
            Version1_0_3_0 => 0x325020,
            Version1_0_3_1 => 0x3271D0,
            _ => 0
        };

        Functions.GetHitFilter = moduleBase + Version switch
        {
            Version1_0_1_0 => 0x3D9520,
            Version1_0_1_1 => 0x3D92D0,
            Version1_0_1_2 => 0x3DC800,
            Version1_0_3_0 => 0x3E30F0,
            Version1_0_3_1 => 0x3E2700,
            _ => 0
        };






#if DEBUG
        _baseAddr = moduleBase;
        Console.WriteLine("--- Globals ---");
        PrintOffset("WorldChrMan", WorldChrMan.Base);

        PrintOffset("AuxDeathRetAddr", AuxDeathRetAddr);

        Console.WriteLine("\n--- Hooks ---");
        PrintOffset("ProcessHit", Hooks.ProcessHit);
        PrintOffset("ApplyHealthDelta", Hooks.ApplyHealthDelta);
        PrintOffset("KillBox", Hooks.KillBox);
        PrintOffset("ApplySpEffectAndProcessStatus", Hooks.ApplySpEffectAndProcessStatus);
        PrintOffset("SetEvent", Hooks.SetEvent);
        PrintOffset("StartNewGame", Hooks.StartNewGame);
        PrintOffset("FallHeight", Hooks.FallHeight);
      


        Console.WriteLine("\n--- Functions ---");
        PrintOffset("ProcessHit", Functions.ProcessHit);
        PrintOffset("ApplySpEffectAndProcessStatus", Functions.ApplySpEffectAndProcessStatus);
        PrintOffset("FallDamage", Functions.FallDamage);
        PrintOffset("KillBox", Functions.KillBox);
        PrintOffset("GetHitFilter", Functions.GetHitFilter);
        PrintOffset("NoLogo", Patches.NoLogo);


        Console.WriteLine("\n====================================\n");
#endif
    }

#if DEBUG
    private static nint _baseAddr;
    private static void PrintOffset(string name, nint value)
    {
        var rel = value - _baseAddr;
        Console.WriteLine(rel <= 0
            ? $"  {name,-40} *** NOT SET ***"
            : $"  {name,-40} 0x{(long)value:X}  (0x{(long)rel:X})");
    }
#endif
}

