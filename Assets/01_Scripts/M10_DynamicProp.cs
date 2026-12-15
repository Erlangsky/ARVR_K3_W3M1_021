using UnityEngine;

/// <summary>
/// Objek dinamis (non-static) untuk Latihan M10.
/// Objek bergerak bolak-balik di area Safety sehingga pencahayaan langsung
/// berasal dari Mixed Light (realtime) dan indirect-nya dari Light Probe Group.
/// Objek ini sengaja TIDAK ditandai static / Contribute GI.
/// </summary>
public class M10_DynamicProp : MonoBehaviour
{
    [Header("Jalur Gerak (world space)")]
    public Vector3 pointA;
    public Vector3 pointB;

    [Header("Pengaturan")]
    public float speed = 0.35f;
    public float bobHeight = 0.03f;
    public float turnSpeed = 35f;

    private float phase;

    private void Start()
    {
        phase = 0f;
        if (pointB == Vector3.zero) pointB = transform.position + Vector3.right * 2f;
        if (pointA == Vector3.zero) pointA = transform.position;
    }

    private void Update()
    {
        phase += Time.deltaTime * speed;
        float t = Mathf.Sin(phase) * 0.5f + 0.5f;
        Vector3 pos = Vector3.Lerp(pointA, pointB, t);
        pos.y += Mathf.Abs(Mathf.Sin(phase * 2f)) * bobHeight;
        transform.position = pos;

        // Hadapkan objek ke arah gerak + sedikit rotasi agar bayangan ikut berubah.
        Vector3 dir = (pointB - pointA).normalized;
        if (Mathf.Cos(phase) < 0f) dir = -dir;
        if (dir.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 2f);
        }
        transform.Rotate(Vector3.up, turnSpeed * Time.deltaTime, Space.World);
    }
}
