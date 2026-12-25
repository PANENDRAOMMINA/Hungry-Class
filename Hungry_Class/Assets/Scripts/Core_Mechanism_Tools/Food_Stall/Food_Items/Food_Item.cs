using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Food_Item : MonoBehaviour
{


    //Common parameters for Food_Item
    public int Energy; // how much energy the student gains (100 fills an empty student)
    private Camera mainCamera;
    public bool is_dragging;
    public Vector3 my_place;
    public Human Choosen_Human;
    
    public bool Being_Eaten;
    public int Number_of_Fooditems;
    public int Eating_Time;

    // The food the player is dragging or has picked, or null. The students look at it.
    public static Food_Item InHand { get; private set; }

    private const float Drag_Height = 3f;          // high enough to pass over the desks
    private const float Picked_Size = 1.4f;        // how much bigger a food looks when it is picked by tapping
    private const float Food_To_Student_Gap = 1.5f; // how far in front of the student the food is placed

    private Vector3 normalScale;

    private void Awake() 
    {
        Set_Camera();
        normalScale = transform.localScale;
    }
    

    // Used by Stall: puts the food on its tray, ready for a new round
    public void Setup(Vector3 place, int amount)
    {
        my_place = place;
        Number_of_Fooditems = amount;

        Being_Eaten = false;
        is_dragging = false;
        Choosen_Human = null;
        if (InHand == this) InHand = null;

        transform.localScale = normalScale;
        if (TryGetComponent(out Rigidbody body)) body.linearVelocity = Vector3.zero;
    }

    private void Set_Camera()
    {
        mainCamera = GameObject.Find("Main Camera").GetComponent<Camera>();
    }
    
    
    //dragging the food in the screen (only in Drag mode, tapping is handled in TapToFeed)
    private void OnMouseDrag()
    {
        if (ControlSettings.Mode != ControlMode.Drag) return;
        if (Being_Eaten) return; // food can't be moved while it is being eaten
        Debug.Log("Being Dragged");
        Ray ray=mainCamera.ScreenPointToRay(Input.mousePosition);
        is_dragging=true;
        InHand=this;
        // follow the mouse on a flat plane, so other objects can't get in the way
        Plane dragPlane=new Plane(Vector3.up,new Vector3(0,Drag_Height,0));
        if(dragPlane.Raycast(ray,out float distance))
        {
            transform.position=ray.GetPoint(distance);
        }
    }
    
    private  void OnMouseUp()
    {
        if (Being_Eaten || !is_dragging) return;
        Debug.Log("reset");
        is_dragging = false;
        InHand = null;

        bool droppedOnHuman = Choosen_Human != null && Choosen_Human.had_food;

        if (droppedOnHuman && Choosen_Human.CanEat)
            FeedTo(Choosen_Human);
        else
            Reset_Position(); // missed, or the student is satisfied or already eating
    }

    // Tap mode: makes the food bigger while it is picked
    public void ShowPicked(bool picked)
    {
        transform.localScale = picked ? normalScale * Picked_Size : normalScale;
        InHand = picked ? this : null;
    }

    // Both modes: puts the food in front of the student, who starts eating it
    public void FeedTo(Human student)
    {
        Vector3 studentPosition = student.transform.position;
        Vector3 towardsCamera = (mainCamera.transform.position - studentPosition).normalized;
        transform.position = studentPosition + towardsCamera * Food_To_Student_Gap;

        StartCoroutine(Eating(student, Eating_Time));
    }

    private void Reset_Position()
    {
        // if the number of food items are greater than 0
        if (Number_of_Fooditems > 0) 
            transform.position = my_place;
        else
            this.gameObject.SetActive(false);
    }

    private void OnTriggerStay(Collider other)
    {
        if (Being_Eaten) return;
        //if food object is in contact with the human 
        if(other.gameObject.CompareTag("Human"))
        {
            Choosen_Human=other.gameObject.GetComponent<Human>();
            Choosen_Human.had_food=true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (Being_Eaten) return;
        /*if the food object is not in contact with the human , 
          so the food object chooses the human null ( why because there are
          no humans right ?? )
        */
        
        if(other.gameObject.CompareTag("Human"))
        {
            other.gameObject.GetComponent<Human>().had_food=false;
            Choosen_Human=null;
        }
    }
/* When the human is eating , 
    the human energy will rises
    the human will not have the food anymore since he eats the food
*/
    IEnumerator Eating(Human eater, float time)
   {
        Being_Eaten=true;
        eater.had_food=false;
        Number_of_Fooditems--;
        eater.StartEating();

        // fill the eating bar until the time is up (deltaTime is 0 while the game is paused)
        for (float elapsed = 0; elapsed < time; elapsed += Time.deltaTime)
        {
            eater.ShowEatingProgress(elapsed / time);
            yield return null;
        }

        eater.Eaten(Energy);
        Choosen_Human=null;
        Being_Eaten=false;
        Reset_Position();
   }
    
}
