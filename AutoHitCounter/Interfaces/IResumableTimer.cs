// 

namespace AutoHitCounter.Interfaces;

public interface IResumableTimer
{
    void SetElapsed(long milliseconds);
    void ResetTimer();
}
