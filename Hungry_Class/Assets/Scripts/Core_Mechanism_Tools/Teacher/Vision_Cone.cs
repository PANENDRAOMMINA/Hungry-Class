using UnityEngine;

/* The teacher's red cone.

   Builds a flat slice shape for any angle and uses the same shape for drawing and for
   catching, so the player always sees exactly what the teacher sees.
   Patrol_Script decides the angle. Ai_Sensor (on the same object) reacts when it touches a student. */

public class Vision_Cone : MonoBehaviour
{
    [SerializeField] private float view_distance = 7f; // how far the teacher can see

    private const int Slices = 16;         // more slices make a rounder edge
    private const float Thickness = 0.1f;  // the physics needs a shape that isn't completely flat

    private Mesh mesh;
    private MeshCollider meshCollider;

    private void Awake()
    {
        // the model shown in the editor is turned and scaled, but our shape is built at its real size
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        mesh = new Mesh();
        mesh.name = "Vision cone";
        GetComponent<MeshFilter>().mesh = mesh;
        meshCollider = GetComponent<MeshCollider>();
    }

    private void OnDestroy()
    {
        Destroy(mesh);
    }

    // Used by LevelManager. The new distance is visible after the next SetAngle.
    public void SetDistance(float distance)
    {
        view_distance = distance;
    }

    // angle is the full width of the view in degrees, with straight ahead in the middle
    public void SetAngle(float angle)
    {
        int pointsPerSide = Slices + 2; // the tip, then the points along the round edge
        Vector3[] points = new Vector3[pointsPerSide * 2]; // top side first, then the bottom side
        int[] triangles = new int[Slices * 6];

        Vector3 up = Vector3.up * Thickness / 2;
        points[0] = up;
        points[pointsPerSide] = -up;

        for (int i = 0; i <= Slices; i++)
        {
            float degrees = -angle / 2 + angle * i / Slices; // from the left edge to the right edge
            Vector3 edgePoint = Quaternion.Euler(0, degrees, 0) * Vector3.forward * view_distance;
            points[1 + i] = edgePoint + up;
            points[pointsPerSide + 1 + i] = edgePoint - up;
        }

        for (int i = 0; i < Slices; i++)
        {
            // one triangle on top, and one below facing down
            triangles[i * 6] = 0;
            triangles[i * 6 + 1] = 1 + i;
            triangles[i * 6 + 2] = 2 + i;
            triangles[i * 6 + 3] = pointsPerSide;
            triangles[i * 6 + 4] = pointsPerSide + 2 + i;
            triangles[i * 6 + 5] = pointsPerSide + 1 + i;
        }

        mesh.Clear();
        mesh.vertices = points;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        meshCollider.sharedMesh = null; // makes the physics notice the new shape
        meshCollider.sharedMesh = mesh;
    }
}
