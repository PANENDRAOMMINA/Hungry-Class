using UnityEngine;

/* Turns the student's head.

   - Hungry: looks left and right for food (the HEAD ROTATION animation).
   - Food in the player's hand: follows it with the eyes.
   - Eating or satisfied: looks straight ahead. */

public class Student_Head : MonoBehaviour
{
    [SerializeField] private Human student;
    [SerializeField] private Animator animator; // plays the looking around animation
    [SerializeField] private Transform head;    // the head bone of the model

    [SerializeField] private float looking_around_speed = 0.5f; // 1 = as fast as the animation was made
    [SerializeField] private float turn_speed = 6f;             // higher = the head reacts faster
    [SerializeField, Range(0, 90)] private float max_turn_angle = 70f;

    private Quaternion currentRotation;

    private void Start()
    {
        currentRotation = head.localRotation;
        animator.keepAnimatorStateOnDisable = true; // students are switched off and on between levels

        // start at a random moment, so the students don't all move together
        animator.speed = looking_around_speed;
        animator.Play(0, 0, Random.value);
    }

    // LateUpdate runs after the animation has moved the head, so we can change the result
    private void LateUpdate()
    {
        Quaternion wantedRotation = FindWantedRotation();
        currentRotation = Quaternion.Slerp(currentRotation, wantedRotation, turn_speed * Time.deltaTime);
        head.localRotation = currentRotation;
    }

    private Quaternion FindWantedRotation()
    {
        Quaternion straightAhead = Quaternion.identity;
        Quaternion lookingAround = head.localRotation; // set by the animation this frame

        if (!student.CanEat) return straightAhead;
        if (Food_Item.InHand == null) return lookingAround;

        // turn towards the food, but never further than a neck can
        Vector3 direction = Food_Item.InHand.transform.position - head.position;
        Quaternion towardsFood = Quaternion.Inverse(head.parent.rotation) * Quaternion.LookRotation(direction);
        return Quaternion.RotateTowards(straightAhead, towardsFood, max_turn_angle);
    }
}
