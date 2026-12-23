using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/* Placing things in the sandbox with the mouse, in the Scene view.

   - Click the floor to place a student or a patrol point (depending on the tool).
   - Drag something to move it.
   - Click something to select it. Press Delete to remove it.

   SandboxDrawing shows the route, the teacher's view and the foods. */

public static class SandboxPlacer
{
    public enum Tool { Off, Students, PatrolPoints }

    private const float Point_Click_Size = 0.8f;
    private const float Drag_Start_Distance = 0.2f; // moving less than this counts as a click

    public static Tool CurrentTool { get; private set; }
    public static Transform DraggedItem { get; private set; } // null when nothing is dragged

    private static Transform pressedItem;
    private static Vector2 pressPosition;
    private static Vector2 positionBeforeDrag;

    public static void SetTool(Tool tool)
    {
        CurrentTool = tool;
        pressedItem = null;
        DraggedItem = null;
        Tools.hidden = tool != Tool.Off; // hides Unity's own move arrows, because they get in the way
        SceneView.RepaintAll();
    }

    // ---------- Mouse ----------

    public static void HandleMouse(SceneView view)
    {
        if (CurrentTool == Tool.Off) return;

        Event current = Event.current;
        int id = GUIUtility.GetControlID("SandboxPlacer".GetHashCode(), FocusType.Passive);
        Ray ray = HandleUtility.GUIPointToWorldRay(current.mousePosition);

        switch (current.GetTypeForControl(id))
        {
            case EventType.Layout:
                HandleUtility.AddDefaultControl(id); // clicks go to us, instead of selecting the floor
                break;

            case EventType.MouseDown when current.button == 0 && !current.alt && HandleUtility.nearestControl == id:
                GUIUtility.hotControl = id;
                Press(ray);
                current.Use();
                break;

            case EventType.MouseDrag when GUIUtility.hotControl == id:
                Drag(ray);
                current.Use();
                break;

            case EventType.MouseUp when GUIUtility.hotControl == id:
                GUIUtility.hotControl = 0;
                string problem = Release(ray);
                if (problem != null) view.ShowNotification(new GUIContent(problem), 1.5f);
                current.Use();
                break;

            case EventType.MouseMove:
                view.Repaint(); // the preview follows the mouse
                break;
        }
    }

    public static void Press(Ray ray)
    {
        pressedItem = FindItem(ray);
        pressPosition = FloorPosition(ray);
        if (pressedItem != null) positionBeforeDrag = SandboxScene.FlatPosition(pressedItem);
    }

    public static void Drag(Ray ray)
    {
        if (pressedItem == null) return;

        Vector2 movement = FloorPosition(ray) - pressPosition;
        if (DraggedItem == null && movement.magnitude < Drag_Start_Distance) return;

        if (DraggedItem == null)
        {
            DraggedItem = pressedItem;
            Selection.activeGameObject = DraggedItem.gameObject;
            Undo.RecordObject(DraggedItem, "Move " + DraggedItem.name);
        }

        SandboxScene.MoveTo(DraggedItem, positionBeforeDrag + movement);
        SandboxScene.UpdateRoute();
    }

    // Returns why it couldn't be placed there, or null when everything is fine
    public static string Release(Ray ray)
    {
        if (DraggedItem != null) return FinishDrag();

        if (pressedItem != null)
        {
            Selection.activeGameObject = pressedItem.gameObject;
            return null;
        }

        return PlaceNew(FloorPosition(ray));
    }

    private static string FinishDrag()
    {
        Transform item = DraggedItem;
        DraggedItem = null;

        string problem = FindProblem(SandboxScene.FlatPosition(item), item);
        if (problem != null) SandboxScene.MoveTo(item, positionBeforeDrag); // back to where it was

        PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        SandboxScene.UpdateRoute();
        return problem;
    }

    private static string PlaceNew(Vector2 position)
    {
        string problem = FindProblem(position, null);
        if (problem != null) return problem;

        Transform item = CurrentTool == Tool.Students
            ? SandboxScene.AddStudent(position)
            : SandboxScene.AddPatrolPoint(position);

        Selection.activeGameObject = item.gameObject;
        return null;
    }

    // Returns why the current tool can't put something here, or null when the place is fine.
    // item is the thing being moved, or null for something new.
    public static string FindProblem(Vector2 position, Transform item)
    {
        bool isStudent = CurrentTool == Tool.Students;

        if (item == null)
        {
            int count = isStudent ? SandboxScene.FindStudents().Count : SandboxScene.FindPatrolPoints().Count;
            int maximum = isStudent ? SandboxScene.Max_Students : SandboxScene.Max_Patrol_Points;
            if (count >= maximum) return "The maximum is " + maximum;
        }

        return isStudent
            ? SandboxScene.FindStudentProblem(position, item)
            : SandboxScene.FindPatrolPointProblem(position, item);
    }

    // ---------- What is under the mouse ----------

    // Finds the student or patrol point under the mouse (depending on the tool)
    public static Transform FindItem(Ray ray)
    {
        return CurrentTool == Tool.Students ? FindStudent(ray) : FindPatrolPoint(ray);
    }

    private static Transform FindStudent(Ray ray)
    {
        Transform closest = null;
        float closestDistance = Mathf.Infinity;

        foreach (Transform student in SandboxScene.FindStudents())
        {
            if (!SandboxScene.FindBenchBounds(student).IntersectRay(ray, out float distance)) continue;
            if (distance >= closestDistance) continue;

            closest = student;
            closestDistance = distance;
        }

        return closest;
    }

    private static Transform FindPatrolPoint(Ray ray)
    {
        List<Transform> points = SandboxScene.FindPatrolPoints();
        Vector2 position = FloorPosition(ray);
        return points.Find(point => Vector2.Distance(SandboxScene.FlatPosition(point), position) < Point_Click_Size);
    }

    public static Vector2 FloorPosition(Ray ray)
    {
        Plane floor = new Plane(Vector3.up, new Vector3(0, SandboxScene.Floor_Height, 0));
        if (!floor.Raycast(ray, out float distance)) return new Vector2(1000, 1000); // looking at the sky

        Vector3 position = ray.GetPoint(distance);
        return new Vector2(position.x, position.z);
    }
}
