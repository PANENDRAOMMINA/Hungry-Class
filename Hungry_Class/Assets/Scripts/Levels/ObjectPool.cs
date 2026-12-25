using System.Collections.Generic;
using UnityEngine;

/* Reuses objects instead of creating and destroying them for every level.

   - Take      gives an object: one that isn't used right now, or a new one if there is none.
   - ReturnAll switches all objects off, so the next level can use them again.

   A reused object still remembers its last level, so always set it up again after Take. */

public class ObjectPool
{
    private readonly Transform parent;
    private readonly Dictionary<GameObject, List<GameObject>> objectsOfPrefab = new Dictionary<GameObject, List<GameObject>>();

    public ObjectPool(Transform parent)
    {
        this.parent = parent;
    }

    public GameObject Take(GameObject prefab, Vector3 position)
    {
        GameObject item = FindUnused(prefab);

        if (item == null)
        {
            item = Object.Instantiate(prefab, position, Quaternion.identity, parent);
            objectsOfPrefab[prefab].Add(item);
        }

        item.transform.SetPositionAndRotation(position, Quaternion.identity);
        item.SetActive(true);
        return item;
    }

    public void ReturnAll()
    {
        foreach (List<GameObject> objects in objectsOfPrefab.Values)
            foreach (GameObject item in objects)
                item.SetActive(false);
    }

    private GameObject FindUnused(GameObject prefab)
    {
        if (!objectsOfPrefab.ContainsKey(prefab))
            objectsOfPrefab[prefab] = new List<GameObject>();

        return objectsOfPrefab[prefab].Find(item => !item.activeSelf);
    }
}
