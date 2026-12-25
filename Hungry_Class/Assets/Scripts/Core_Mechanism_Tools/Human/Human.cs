using UnityEngine;
using UnityEngine.UI;

/* A student in the classroom.

   - Starts with a random amount of energy (0 = starving, 100 = full).
   - Loses energy over time. If it reaches 0, the game is lost.
   - Gains energy by eating.
   - Goal "fill to full": at 100 the student is satisfied and stops getting hungry.
     When every student is satisfied, the GameManager ends the game with a win.
   - Goal "keep alive": the student keeps getting hungry until the time is up. */

public class Human : MonoBehaviour
{
    private const float Full_Energy = 100f;

    [Header("Energy settings (0 to 100)")]
    [SerializeField] private float minStartEnergy = 30f;
    [SerializeField] private float maxStartEnergy = 60f;
    [SerializeField] private float energyLostPerSecond = 2f;

    [Header("UI")]
    public Slider Hunger_Food; // the energy bar above the student
    public Slider Eating_Bar;  // above the energy bar, only visible while eating

    [Header("Current state (changed by the game)")]
    public bool is_eating = false; // the teacher's sensor checks this
    public bool had_food;          // true while food is touching the student
    [SerializeField] private float energy;

    public bool IsSatisfied { get; private set; }

    // A student eats one food at a time, and refuses food once satisfied
    public bool CanEat
    {
        get { return !IsSatisfied && !is_eating; }
    }

    private void Awake()
    {
        SetEnergy(Random.Range(minStartEnergy, maxStartEnergy));
        Debug.Log(name + " starts with " + energy.ToString("0") + " energy");
    }

    // Used by LevelManager: makes the student ready for a new level
    public void Setup(float minStart, float maxStart, float lostPerSecond)
    {
        minStartEnergy = minStart;
        maxStartEnergy = maxStart;
        energyLostPerSecond = lostPerSecond;

        IsSatisfied = false;
        is_eating = false;
        had_food = false;
        Eating_Bar.gameObject.SetActive(false);
        SetEnergy(Random.Range(minStartEnergy, maxStartEnergy));
    }

    private void Update()
    {
        if (IsSatisfied) return;

        SetEnergy(energy - energyLostPerSecond * Time.deltaTime);

        if (energy <= 0)
            GameManager._instance.SetGameState(GameState.GAME_OVER);
    }

    // Eating step 1: called by Food_Item when the student starts eating
    public void StartEating()
    {
        is_eating = true;
        ShowEatingProgress(0);
        Eating_Bar.gameObject.SetActive(true);
    }

    // Eating step 2: called every frame while eating (0 = just started, 1 = finished)
    public void ShowEatingProgress(float progress)
    {
        Eating_Bar.value = progress;
    }

    // Eating step 3: called by Food_Item when the student finishes eating
    public void Eaten(int foodEnergy)
    {
        is_eating = false;
        Eating_Bar.gameObject.SetActive(false);

        if (IsSatisfied) return;

        SetEnergy(energy + foodEnergy);
        Debug.Log(name + " ate " + foodEnergy + " energy and now has " + energy.ToString("0"));

        if (GameManager._instance.Goal == GameGoal.FillToFull && energy >= Full_Energy)
            BecomeSatisfied();
    }

    private void BecomeSatisfied()
    {
        IsSatisfied = true;
        GameManager._instance.StudentSatisfied();
    }

    // The only place energy changes, so the bar always matches the value
    private void SetEnergy(float newEnergy)
    {
        energy = Mathf.Clamp(newEnergy, 0, Full_Energy);
        Hunger_Food.value = energy / Full_Energy; // the bar goes from 0 to 1
    }
}
