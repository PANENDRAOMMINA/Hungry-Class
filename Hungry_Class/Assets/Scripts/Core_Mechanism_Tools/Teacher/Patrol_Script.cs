using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/* Moves the teacher around the class.

   The teacher repeats two steps forever:
   1. WalkTo     - walk to the next patrol point.
   2. WatchClass - stop there, turn to the students and look with a wider view.

   Catching students is done by Ai_Sensor. Drawing the red cone is done by Vision_Cone. */

public class Patrol_Script : MonoBehaviour
{
    [Header("Walking")]
    public GameObject[] patrol_points; // visited in this order
    [Tooltip("Off = full shape: A B C, A B C...   On = to and fro: A B C, B A...")]
    [SerializeField] private bool to_and_fro = false;
    [SerializeField] private float walk_speed = 2f;

    [Header("Stopping at a point")]
    public float wait_time = 2f; // seconds the teacher stays at each point (a Patrol_Point can have its own time)
    [SerializeField] private float turn_speed = 240f; // degrees per second

    [Header("View (angle of the red cone in degrees)")]
    [SerializeField] private bool extended_view = true; // untick to keep the normal view while stopped
    [SerializeField, Range(10, 170)] private float normal_angle = 60f;
    [SerializeField, Range(10, 170)] private float extended_angle = 90f;
    [SerializeField] private float view_change_time = 0.5f; // seconds to widen, and to narrow again

    [Header("Current state (changed by the game)")]
    public bool Stop; // set by Ai_Sensor when a student is caught

    private const float Arrive_Distance = 0.2f;

    private NavMeshAgent agent;
    private Vision_Cone cone;
    private Vector3 classCentre;
    private float currentAngle;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        cone = GetComponentInChildren<Vision_Cone>();
    }

    // In the Game scene there are no points yet, there LevelManager calls Setup for every level
    private void Start()
    {
        if (patrol_points.Length > 0) StartPatrol();
    }

    // Used by LevelManager: makes the teacher ready for a new level
    public void Setup(LevelData level, GameObject[] points)
    {
        patrol_points = points;
        to_and_fro = level.toAndFro;
        walk_speed = level.walkSpeed;
        extended_view = level.extendedView;
        normal_angle = level.normalAngle;
        extended_angle = level.extendedAngle;
        cone.SetDistance(level.viewDistance);

        agent.Warp(points[0].transform.position);
        StartPatrol();
    }

    private void StartPatrol()
    {
        StopAllCoroutines();
        Stop = false;

        agent.speed = walk_speed;
        currentAngle = normal_angle;
        cone.SetAngle(currentAngle);
        classCentre = FindClassCentre();

        StartCoroutine(Patrol());
    }

    private IEnumerator Patrol()
    {
        int pointIndex = 0;
        int direction = 1; // 1 = forwards through the points, -1 = backwards (only used by to and fro)

        while (!Stop)
        {
            yield return WalkTo(patrol_points[pointIndex].transform.position);
            yield return WatchClass(FindWaitTime(patrol_points[pointIndex]));

            if (to_and_fro)
            {
                direction = FindDirection(pointIndex, direction);
                pointIndex += direction;
            }
            else
            {
                pointIndex = (pointIndex + 1) % patrol_points.Length; // back to 0 after the last point
            }
        }
    }

    private float FindWaitTime(GameObject point)
    {
        return point.TryGetComponent(out Patrol_Point stop) ? stop.wait_seconds : wait_time;
    }

    // Used by to and fro: turns around at the last point and at the first point
    private int FindDirection(int pointIndex, int direction)
    {
        if (patrol_points.Length < 2) return 0; // nowhere else to go
        if (pointIndex == patrol_points.Length - 1) return -1;
        if (pointIndex == 0) return 1;
        return direction;
    }

    private IEnumerator WalkTo(Vector3 point)
    {
        agent.SetDestination(point);

        while (agent.pathPending || agent.remainingDistance > Arrive_Distance)
            yield return null;

        // wait until the teacher has really stopped, not just slowed down
        while (agent.velocity.magnitude > 0.05f)
            yield return null;
    }

    private IEnumerator WatchClass(float seconds)
    {
        for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
        {
            TurnTowards(classCentre);

            // narrow the view again just before walking on
            bool almostLeaving = elapsed > seconds - view_change_time;
            ChangeViewTowards(extended_view && !almostLeaving ? extended_angle : normal_angle);

            yield return null;
        }

        currentAngle = normal_angle;
        cone.SetAngle(currentAngle);
    }

    private void TurnTowards(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        direction.y = 0; // only turn left and right
        if (direction == Vector3.zero) return;

        Quaternion facingTarget = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, facingTarget, turn_speed * Time.deltaTime);
    }

    // Moves the view a little closer to the wanted angle each frame, so the player sees it coming
    private void ChangeViewTowards(float wantedAngle)
    {
        if (currentAngle == wantedAngle) return;

        float degreesPerSecond = Mathf.Abs(extended_angle - normal_angle) / Mathf.Max(view_change_time, 0.01f);
        currentAngle = Mathf.MoveTowards(currentAngle, wantedAngle, degreesPerSecond * Time.deltaTime);
        cone.SetAngle(currentAngle);
    }

    // The middle of all the students, so adding or moving students needs no extra setup
    private Vector3 FindClassCentre()
    {
        Human[] students = FindObjectsByType<Human>(FindObjectsSortMode.None);
        if (students.Length == 0) return transform.position;

        Vector3 total = Vector3.zero;
        foreach (Human student in students)
            total += student.transform.position;

        return total / students.Length;
    }
}
