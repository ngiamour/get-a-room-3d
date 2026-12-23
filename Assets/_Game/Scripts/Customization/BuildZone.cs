using UnityEngine;

public class BuildZone : MonoBehaviour
{
    [SerializeField] private Vector2 size =
        new Vector2(10f, 10f);

    public Rect WorldRect
    {
        get
        {
            Vector3 center = transform.position;

            return new Rect(
                center.x - size.x * 0.5f,
                center.z - size.y * 0.5f,
                size.x,
                size.y
            );
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireCube(
            transform.position,
            new Vector3(size.x, 0.05f, size.y)
        );
    }
}