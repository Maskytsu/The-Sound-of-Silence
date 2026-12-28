using UnityEngine;

public static class MathUtils
{
    /// <summary>
    /// Determines whether a random value falls below the specified chance.
    /// </summary>
    /// <param name="chance">Probability value between 0 and 1.</param>
    public static bool RandomChance(float chance)
    {
        return Random.Range(0f, 1f) <= chance;
    }
}