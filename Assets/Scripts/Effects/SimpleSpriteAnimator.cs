using UnityEngine;

/// <summary>
/// Lightweight pixel-art sprite frame cycler & optional patrol swimmer (used by swaying trees and river ducks).
/// </summary>
public class SimpleSpriteAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float framesPerSecond = 4.5f;
    public bool swimPatrolVertical;
    public float swimDistance = 1.6f;
    public float swimSpeed = 0.65f;

    private SpriteRenderer sr;
    private float timer;
    private int frameIndex;
    private Vector3 startPos;
    private float swimPhase;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        startPos = transform.position;
        timer = Random.Range(0f, 1f);
        swimPhase = Random.Range(0f, Mathf.PI * 2f);
    }

    public void Configure(Sprite[] animFrames, float fps, bool verticalSwim = false, float distance = 1.5f)
    {
        frames = animFrames;
        framesPerSecond = Mathf.Max(0.5f, fps);
        swimPatrolVertical = verticalSwim;
        swimDistance = distance;
        startPos = transform.position;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0 && sr != null)
        {
            frameIndex = Random.Range(0, frames.Length);
            sr.sprite = frames[frameIndex];
        }
    }

    private void Update()
    {
        if (PauseController.IsGamePaused) return;

        if (frames != null && frames.Length > 1 && sr != null)
        {
            timer += Time.deltaTime * framesPerSecond;
            if (timer >= 1f)
            {
                timer -= 1f;
                frameIndex = (frameIndex + 1) % frames.Length;
                sr.sprite = frames[frameIndex];
            }
        }

        if (swimPatrolVertical)
        {
            swimPhase += Time.deltaTime * swimSpeed;
            float offsetY = Mathf.Sin(swimPhase) * swimDistance;
            float offsetX = Mathf.Cos(swimPhase * 1.7f) * 0.22f;
            transform.position = startPos + new Vector3(offsetX, offsetY, 0f);
            if (sr != null)
                sr.flipX = Mathf.Sin(swimPhase * 1.7f) > 0f;
        }
    }
}
