using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ironclad world & camera confinement across all gameplay chapters:
/// 1. Physical BoxCollider2D perimeter walls + fail-safe player position clamp so the player can NEVER exit the map.
/// 2. Camera orthographic tuning + Cinemachine MapBound sync + post-Cinemachine LateUpdate viewport clamping
///    so the camera NEVER reveals a single pixel outside the map boundaries.
/// </summary>
[DefaultExecutionOrder(500)]
public class MapBoundaryLock : MonoBehaviour
{
    public Rect playableBounds;
    public Rect cameraBounds;
    public float targetOrthoSize = 5.6f;

    private Transform playerTransform;
    private Rigidbody2D playerRb;
    private Camera mainCam;

    public static MapBoundaryLock EnsureForActiveScene()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (scene == "MainMenu" || scene == "splash_screen")
            return null;

        MapBoundaryLock existing = FindFirstObjectByType<MapBoundaryLock>();
        if (existing != null) return existing;

        GameObject go = new GameObject("MapBoundaryLock");
        MapBoundaryLock locker = go.AddComponent<MapBoundaryLock>();
        locker.ConfigureForScene(scene);
        return locker;
    }

    public void ConfigureForScene(string sceneName)
    {
        if (sceneName == "Village (Level1)")
        {
            // Village Ground tilemap is exact X: [-64..-8], Y: [0..34]
            cameraBounds = Rect.MinMaxRect(-63.8f, 0.2f, -8.2f, 33.8f);
            playableBounds = Rect.MinMaxRect(-62.8f, 1.1f, -9.2f, 32.8f);
            targetOrthoSize = 5.3f;
        }
        else if (sceneName == "Level2")
        {
            // Expanded Level 2 Kali Melati is X: [-44..+44], Y: [-25..+25] with outer forest border
            cameraBounds = Rect.MinMaxRect(-43.2f, -24.2f, 43.2f, 24.2f);
            playableBounds = Rect.MinMaxRect(-35.5f, -17.5f, 35.5f, 17.5f);
            targetOrthoSize = 6.2f;
        }
        else if (sceneName == "FinalBoss")
        {
            // FinalBoss ground/water/tree tilemaps span X: [-18..+20], Y: [-11..+10]
            cameraBounds = Rect.MinMaxRect(-17.4f, -10.8f, 19.4f, 9.8f);
            playableBounds = Rect.MinMaxRect(-14.2f, -9.8f, 15.2f, 7.2f);
            targetOrthoSize = 5.6f;
        }
        else
        {
            cameraBounds = Rect.MinMaxRect(-30f, -18f, 30f, 18f);
            playableBounds = Rect.MinMaxRect(-28f, -16f, 28f, 16f);
            targetOrthoSize = 5.6f;
        }

        BuildPerimeterWalls();
        SyncSceneMapBoundAndCamera();
    }

    private void BuildPerimeterWalls()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        const float wallThickness = 3.0f;
        float cx = playableBounds.center.x;
        float cy = playableBounds.center.y;
        float w = playableBounds.width + wallThickness * 2f;
        float h = playableBounds.height + wallThickness * 2f;

        CreateWall("Wall_North", new Vector2(cx, playableBounds.yMax + wallThickness * 0.5f), new Vector2(w, wallThickness));
        CreateWall("Wall_South", new Vector2(cx, playableBounds.yMin - wallThickness * 0.5f), new Vector2(w, wallThickness));
        CreateWall("Wall_West", new Vector2(playableBounds.xMin - wallThickness * 0.5f, cy), new Vector2(wallThickness, h));
        CreateWall("Wall_East", new Vector2(playableBounds.xMax + wallThickness * 0.5f, cy), new Vector2(wallThickness, h));
    }

    private void CreateWall(string name, Vector2 center, Vector2 size)
    {
        GameObject wall = new GameObject(name);
        wall.transform.SetParent(transform, false);
        wall.transform.position = new Vector3(center.x, center.y, 0f);
        BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
        col.size = size;
    }

    private void SyncSceneMapBoundAndCamera()
    {
        mainCam = Camera.main;
        if (mainCam != null && mainCam.orthographic)
            mainCam.orthographicSize = targetOrthoSize;

        // Update MapBound PolygonCollider2D so CinemachineConfiner2D also agrees with exact CameraBounds
        GameObject mapBound = SceneLookup.FindObjectByName("MapBound");
        if (mapBound != null)
        {
            mapBound.transform.position = Vector3.zero;
            PolygonCollider2D poly = mapBound.GetComponent<PolygonCollider2D>();
            if (poly != null)
            {
                poly.isTrigger = true;
                poly.pathCount = 1;
                poly.SetPath(0, new[]
                {
                    new Vector2(cameraBounds.xMin, cameraBounds.yMax),
                    new Vector2(cameraBounds.xMin, cameraBounds.yMin),
                    new Vector2(cameraBounds.xMax, cameraBounds.yMin),
                    new Vector2(cameraBounds.xMax, cameraBounds.yMax)
                });
            }
        }

        // Reflectively tune CinemachineCamera Lens.OrthographicSize & invalidate Confiner2D cache (no hard asmdef coupling needed)
        GameObject vcamGo = SceneLookup.FindObjectByName("CinemachineCamera");
        if (vcamGo != null)
        {
            Component[] comps = vcamGo.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                Component c = comps[i];
                if (c == null) continue;
                Type t = c.GetType();
                if (t.Name == "CinemachineCamera")
                {
                    FieldInfo lensField = t.GetField("Lens", BindingFlags.Public | BindingFlags.Instance);
                    if (lensField != null)
                    {
                        object lensBoxed = lensField.GetValue(c);
                        if (lensBoxed != null)
                        {
                            FieldInfo orthoField = lensBoxed.GetType().GetField("OrthographicSize", BindingFlags.Public | BindingFlags.Instance);
                            if (orthoField != null)
                            {
                                orthoField.SetValue(lensBoxed, targetOrthoSize);
                                lensField.SetValue(c, lensBoxed);
                            }
                        }
                    }
                }
                else if (t.Name == "CinemachineConfiner2D")
                {
                    MethodInfo inv = t.GetMethod("InvalidateBoundingShapeCache", BindingFlags.Public | BindingFlags.Instance);
                    if (inv != null)
                        inv.Invoke(c, null);
                }
            }
        }
    }

    private void FixedUpdate()
    {
        ResolvePlayer();
        if (playerRb != null)
        {
            Vector2 p = playerRb.position;
            Vector2 clamped = new Vector2(
                Mathf.Clamp(p.x, playableBounds.xMin + 0.35f, playableBounds.xMax - 0.35f),
                Mathf.Clamp(p.y, playableBounds.yMin + 0.25f, playableBounds.yMax - 0.45f)
            );
            if ((clamped - p).sqrMagnitude > 0.0001f)
                playerRb.position = clamped;
        }
    }

    private void LateUpdate()
    {
        ResolvePlayer();
        if (playerTransform != null)
        {
            Vector3 p = playerTransform.position;
            float cx = Mathf.Clamp(p.x, playableBounds.xMin + 0.35f, playableBounds.xMax - 0.35f);
            float cy = Mathf.Clamp(p.y, playableBounds.yMin + 0.25f, playableBounds.yMax - 0.45f);
            if (Mathf.Abs(cx - p.x) > 0.001f || Mathf.Abs(cy - p.y) > 0.001f)
                playerTransform.position = new Vector3(cx, cy, p.z);
        }

        // Strict post-Cinemachine viewport clamp so camera NEVER shows outside cameraBounds
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null && mainCam.orthographic)
        {
            float maxAllowedHalfH = cameraBounds.height * 0.48f;
            float maxAllowedHalfW = cameraBounds.width * 0.48f;
            float aspect = Mathf.Max(0.5f, mainCam.aspect);
            float desiredOrtho = Mathf.Min(targetOrthoSize, maxAllowedHalfH, maxAllowedHalfW / aspect);
            if (Mathf.Abs(mainCam.orthographicSize - desiredOrtho) > 0.15f && desiredOrtho < mainCam.orthographicSize)
                mainCam.orthographicSize = desiredOrtho;

            float halfH = mainCam.orthographicSize;
            float halfW = halfH * aspect;

            Vector3 camPos = mainCam.transform.position;
            float minX = cameraBounds.xMin + halfW;
            float maxX = cameraBounds.xMax - halfW;
            float minY = cameraBounds.yMin + halfH;
            float maxY = cameraBounds.yMax - halfH;

            camPos.x = (minX <= maxX) ? Mathf.Clamp(camPos.x, minX, maxX) : cameraBounds.center.x;
            camPos.y = (minY <= maxY) ? Mathf.Clamp(camPos.y, minY, maxY) : cameraBounds.center.y;
            mainCam.transform.position = camPos;
        }
    }

    private void ResolvePlayer()
    {
        if (playerTransform != null) return;
        playerTransform = SceneLookup.FindPlayerTransform();
        if (playerTransform != null)
            playerRb = playerTransform.GetComponent<Rigidbody2D>();
    }
}
