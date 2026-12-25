using System.Collections.Generic;
using UnityEngine;

/* All levels of the game, in playing order. Change the order of the list to change the order of the levels. */

[CreateAssetMenu(menuName = "Hungry Class/Level List")]
public class LevelList : ScriptableObject
{
    public List<LevelData> levels = new List<LevelData>();
}
