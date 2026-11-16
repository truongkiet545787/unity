using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ProjectileController : MonoBehaviour
{
    [SerializeField] private Projectile _Projectile;
    [SerializeField] private List<Transform> _ProjectilePoints = new();

    private void Update()
    {
        Mouse mouse = Mouse.current;

        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
            return;

        Camera mainCamera = Camera.main;
        if (mainCamera == null || _Projectile == null ||
            _ProjectilePoints == null || _ProjectilePoints.Count == 0)
            return;

        Vector2 mousePosition = mouse.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePosition);

        if (!Physics.Raycast(ray, out RaycastHit hit))
            return;

        Transform point = _ProjectilePoints[
            Random.Range(0, _ProjectilePoints.Count)];

        if (point == null)
            return;

        Projectile projectile = Instantiate(
            _Projectile, point.position, Quaternion.identity);

        Vector3 direction = hit.point - point.position;
        if (direction.sqrMagnitude > 0.0001f)
            projectile.transform.forward = direction.normalized;
    }
}