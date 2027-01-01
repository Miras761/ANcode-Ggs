using UnityEngine;

public static class AISoundManager
{
    // Tells every neighbor within the radius that something loud happened here.
    public static void MakeSound(Vector3 position, float radius)
    {
        foreach (var enemy in Object.FindObjectsByType<node_AIMovement>(FindObjectsSortMode.None))
        {
            if (Vector3.Distance(enemy.transform.position, position) <= radius)
                enemy.HearNoise(position);
        }
    }
}
