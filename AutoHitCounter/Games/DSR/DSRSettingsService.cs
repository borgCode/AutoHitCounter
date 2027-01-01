//

using AutoHitCounter.Interfaces;
using static AutoHitCounter.Games.DSR.DSROffsets;

namespace AutoHitCounter.Games.DSR;

public class DSRSettingsService(IMemoryService memoryService)
{
    public void ToggleNoLogo(bool isEnabled) =>
        memoryService.WriteBytes(Patches.NoLogo,
            isEnabled ? [0xEB, 0x0B] : [0xBA, 0x01]);
}
