using UnityEngine;

public class PlacementSurface : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float minimumUpwardNormal = 0.98f;

    public bool CanPlace(Vector3 surfaceNormal)
    {
        return Vector3.Dot(surfaceNormal,
            Vector3.up) >= minimumUpwardNormal;
    }
}
