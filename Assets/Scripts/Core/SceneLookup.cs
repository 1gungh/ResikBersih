using UnityEngine;

/// <summary>
/// Shared helper for safely locating active or inactive scene objects without picking prefab assets.
/// </summary>
public static class SceneLookup
{
    public static GameObject FindObjectByName(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return null;

        foreach (Transform candidate in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (candidate.name == objectName && candidate.gameObject.scene.IsValid())
                return candidate.gameObject;
        }
        return null;
    }

    public static Transform FindPlayerTransform()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) player = GameObject.Find("Player");
        return player != null ? player.transform : null;
    }
}
