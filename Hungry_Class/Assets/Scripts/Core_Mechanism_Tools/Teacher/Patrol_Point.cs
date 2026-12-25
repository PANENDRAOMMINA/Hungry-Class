using UnityEngine;

/* A stop on the teacher's route with its own waiting time.
   Points without this script use the wait time of the teacher (see Patrol_Script). */

public class Patrol_Point : MonoBehaviour
{
    public float wait_seconds = 2f;
}
