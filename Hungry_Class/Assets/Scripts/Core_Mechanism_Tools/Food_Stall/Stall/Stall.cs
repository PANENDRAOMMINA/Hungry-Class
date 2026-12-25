using UnityEngine;

/* The food stall. Puts a tray with food on the stall for every food in the list.

   In a scene with one level, the list is filled in the Inspector.
   In the Game scene, LevelManager calls ShowFoods for every level. */

public class Stall : MonoBehaviour
{
    public Food_Item_Spawn[] Food_Item_Spawn;
    public GameObject Food_Object_Tray;

    private const float Space_Between_Foods = 2f;
    private const float Tray_Height = 1.35f;
    private const float Food_Height = 2.5f;
    private const float Stall_Z = -9.5f;

    private ObjectPool pool; // reuses the trays and foods

    private void Awake()
    {
        ShowFoods(Food_Item_Spawn);
    }

    // Replaces everything on the stall
    public void ShowFoods(Food_Item_Spawn[] foods)
    {
        if (pool == null) pool = new ObjectPool(null);
        pool.ReturnAll();
        Food_Item_Spawn = foods;

        foreach (Food_Item_Spawn choice in foods)
        {
            Vector3 trayPosition = new Vector3(choice.Basket_Position_Left, Tray_Height, Stall_Z);
            Vector3 foodPosition = new Vector3(choice.Basket_Position_Left, Food_Height, Stall_Z);

            Tray tray = pool.Take(Food_Object_Tray, trayPosition).GetComponent<Tray>();
            Food_Item food = pool.Take(choice.Food_Item, foodPosition).GetComponent<Food_Item>();

            food.Setup(foodPosition, choice.Number_of_Fooditems);
            tray.Choosen_food_Object = food; // the tray shows how many are left
        }
    }

    // How far left or right a food is, so that all foods are spread evenly around the middle
    public static float FindFoodX(int index, int foodCount)
    {
        return (index - (foodCount - 1) / 2f) * Space_Between_Foods;
    }
}
