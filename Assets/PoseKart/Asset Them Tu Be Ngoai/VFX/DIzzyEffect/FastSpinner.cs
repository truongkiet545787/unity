using UnityEngine;

public class FastSpinner : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Degrees per second. Use 1000+ for a superfast spin.")]
    public float spinSpeed = 2500f;

    [Tooltip("Check to spin relative to the world, uncheck for local object orientation.")]
    public bool useWorldSpace = false;

    void Update()
    {
        // Calculate rotation for this frame
        float rotationAmount = spinSpeed * Time.deltaTime;

        // Apply rotation around the Y-axis
        Space relativeTo = useWorldSpace ? Space.World : Space.Self;
        transform.Rotate(0f, rotationAmount, 0f, relativeTo);
    }
}
