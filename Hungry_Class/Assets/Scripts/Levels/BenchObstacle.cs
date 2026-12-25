using UnityEngine;
using UnityEngine.AI;

/* Makes the teacher walk around a student's bench instead of through it. */

public static class BenchObstacle
{
    // The middle and the size of the bench with its student, seen from the student
    public static readonly Vector3 Centre = new Vector3(0, -1f, -0.9f);
    public static readonly Vector3 Size = new Vector3(2.4f, 2.4f, 2.4f);

    public static void AddTo(GameObject student)
    {
        if (student.TryGetComponent(out NavMeshObstacle _)) return; // already has one

        NavMeshObstacle obstacle = student.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = Centre;
        obstacle.size = Size;
        obstacle.carving = true;
    }
}
