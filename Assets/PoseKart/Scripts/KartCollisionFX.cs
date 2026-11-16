using Unity.Netcode;
using UnityEngine;

public class KartCollisionFX : MonoBehaviour
{
    [Header("References")]
    public GameObject sparkPrefab;

    [Header("Settings")]
    [Tooltip("Tốc độ va chạm theo pháp tuyến tối thiểu để xẹt lửa.")]
    public float collisionForceThreshold = 5f;

    [Tooltip("Độ dốc tối đa. Giá trị từ 0 đến 1. Bằng 0 là nằm ngang tuyệt đối, càng gần 1 càng là va chạm đứng (đáy/bánh xe).")]
    [Range(0f, 1f)]
    public float verticalAngleThreshold = 0.4f;

    [Tooltip("Đẩy tia lửa vào phía trong Collider để tránh hiệu ứng nằm trên lớp vỏ Collider. Tăng nếu Collider lớn hơn mesh visual.")]
    [Range(0f, 0.3f)]
    public float contactSurfaceInset = 0.08f;

    [Tooltip("Thời gian tồn tại của spark one-shot. Spark nằm tại điểm va chạm nên không nên để quá dài.")]
    [Min(0.05f)]
    public float sparkLifetime = 0.45f;

    [Tooltip("Khoảng nghỉ giữa hai spark liên tiếp để tránh spam khi xe cạ vào cây.")]
    [Min(0f)]
    public float sparkCooldown = 0.18f;

    private float nextSparkTime;

    private void OnCollisionEnter(Collision collision)
    {
        if (sparkPrefab == null || collision == null || !HasGameplayAuthority())
            return;

        if (Time.time < nextSparkTime || collision.contactCount == 0)
            return;

        // Chỉ lấy tốc độ đóng theo pháp tuyến. Cạ ngang vào thân cây không
        // được xem là một cú đập đủ mạnh để tạo spark.
        float normalImpactSpeed = 0f;
        for (int index = 0; index < collision.contactCount; index++)
        {
            ContactPoint contact = collision.GetContact(index);
            normalImpactSpeed = Mathf.Max(
                normalImpactSpeed,
                Mathf.Abs(Vector3.Dot(collision.relativeVelocity, contact.normal)));
        }

        if (normalImpactSpeed < collisionForceThreshold)
            return;

        for (int index = 0; index < collision.contactCount; index++)
        {
            ContactPoint contact = collision.GetContact(index);
            // Tính độ song song giữa Pháp tuyến va chạm và Trục Đứng (Up) của xe
            // Kết quả = 0: Va chạm bề ngang hoàn toàn (Hông/Trước/Sau)
            // Kết quả gần = 1: Va chạm theo chiều ngang/đứng (Sàn xe/Bánh xe)
            float verticalImpact = Mathf.Abs(Vector3.Dot(contact.normal, transform.up));

            // Chỉ tạo tia lửa nếu va chạm đến từ BỀ NGANG
            if (verticalImpact >= verticalAngleThreshold)
                continue;

            Vector3 sparkPosition = contact.point -
                contact.normal * Mathf.Max(0f, contactSurfaceInset);
            Quaternion sparkRotation = contact.normal.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(contact.normal)
                : transform.rotation;

            GameObject sparks = Instantiate(sparkPrefab, sparkPosition, sparkRotation);
            Destroy(sparks, Mathf.Max(0.05f, sparkLifetime));
            nextSparkTime = Time.time + Mathf.Max(0f, sparkCooldown);
            break;
        }
    }

    private bool HasGameplayAuthority()
    {
        NetworkObject networkObject = GetComponentInParent<NetworkObject>();
        NetworkManager manager = NetworkManager.Singleton;
        if (networkObject == null || !networkObject.IsSpawned ||
            manager == null || !manager.IsListening)
        {
            return true;
        }

        return networkObject.IsPlayerObject
            ? networkObject.IsOwner
            : manager.IsServer;
    }
}
