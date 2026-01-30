using System;

namespace SteamGame.Gameplay;

public sealed class ComplianceScore
{
    public int Value { get; private set; }

    public void ApplyDelta(int delta)
    {
        Value = Math.Clamp(Value + delta, -10, 10);
    }

    public string GetStateLabel()
    {
        if (Value >= 4)
        {
            return "COMPLIANT";
        }

        if (Value <= -4)
        {
            return "DEFIANT";
        }

        return "UNSTABLE";
    }
}
