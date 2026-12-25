using UnityEngine;

/* Tap controls: tap a food to pick it, then tap a student to feed them.

   - The picked food looks bigger. Tap it again to put it back, or tap another food to swap.
   - If the student can't eat right now, the food stays picked so you can tap someone else.
   - Does nothing in Drag mode. Dragging is handled in Food_Item. */

public class TapToFeed : MonoBehaviour
{
    private Food_Item pickedFood; // null when nothing is picked

    private void Update()
    {
        if (ControlSettings.Mode != ControlMode.Tap)
        {
            PickFood(null); // the player switched to dragging
            return;
        }

        bool gameIsFrozen = Time.timeScale == 0; // paused, won or lost
        if (gameIsFrozen) return;

        if (Input.GetMouseButtonDown(0)) // also true for a finger tap
            HandleTap(Input.mousePosition);
    }

    public void HandleTap(Vector3 screenPosition)
    {
        FindTapped(screenPosition, out Food_Item food, out Human student);

        if (food != null)
            TapFood(food);
        else if (student != null)
            TapStudent(student);
    }

    // Used by LevelManager before a new level starts
    public void PutFoodBack()
    {
        PickFood(null);
    }

    private void TapFood(Food_Item food)
    {
        if (food.Being_Eaten) return;

        if (food == pickedFood)
            PickFood(null);
        else
            PickFood(food);
    }

    private void TapStudent(Human student)
    {
        if (pickedFood == null || !student.CanEat) return;

        Food_Item food = pickedFood;
        PickFood(null);
        food.FeedTo(student);
    }

    private void PickFood(Food_Item food)
    {
        if (pickedFood != null) pickedFood.ShowPicked(false);
        pickedFood = food;
        if (pickedFood != null) pickedFood.ShowPicked(true);
    }

    // Finds the closest food or student under the finger.
    // Everything else is ignored, so the teacher's invisible sensor can't block a tap.
    private void FindTapped(Vector3 screenPosition, out Food_Item food, out Human student)
    {
        food = null;
        student = null;
        float closestDistance = Mathf.Infinity;

        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        foreach (RaycastHit hit in Physics.RaycastAll(ray))
        {
            Food_Item hitFood = hit.collider.GetComponentInParent<Food_Item>();
            Human hitStudent = hit.collider.GetComponentInParent<Human>();

            bool isFoodOrStudent = hitFood != null || hitStudent != null;
            if (!isFoodOrStudent || hit.distance >= closestDistance) continue;

            closestDistance = hit.distance;
            food = hitFood;
            student = hitStudent;
        }
    }
}
