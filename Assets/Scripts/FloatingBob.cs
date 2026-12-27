using UnityEngine;

/// <summary>
/// Gentle floating bob & optional rotation animation for pickups, quest markers, and portals.
/// </summary>
public class FloatingBob : MonoBehaviour
{
    public float amplitude = 0.12f;
    public float frequency = 2.6f;
    public float rotateSpeed = 0f;
    public bool randomizePhase = true;

    private Vector3 baseLocalPos;
    private float phaseOffset;

    private void Start()
    {
        baseLocalPos = transform.localPosition;
        phaseOffset = randomizePhase ? Random.Range(0f, Mathf.PI * 2f) : 0f;
    }

    private void Update()
    {
        float yOffset = Mathf.Sin(Time.time * frequency + phaseOffset) * amplitude;
        transform.localPosition = baseLocalPos + new Vector3(0f, yOffset, 0f);
        if (Mathf.Abs(rotateSpeed) > 0.01f)
        {
            transform.Rotate(0f, 0f, rotateSpeed * Time.deltaTime);
        }
    }
}
