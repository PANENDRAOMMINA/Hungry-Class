using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/* Shows extra information in the Scene view: the teacher's route and view, the foods on the stall,
   and where something new will be placed. These are only drawings, not objects in the scene. */

public static class SandboxDrawing
{
    private static readonly Color Route_Color = new Color(0.15f, 0.35f, 0.9f);
    private static readonly Color View_Color = new Color(1f, 0f, 0f, 0.2f);
    private static readonly Color Good_Color = new Color(0.2f, 0.9f, 0.2f);
    private static readonly Color Bad_Color = new Color(1f, 0.2f, 0.2f);

    private const float Point_Size = 0.55f;
    private const float Drawing_Height = SandboxScene.Floor_Height + 0.05f;

    // the same places where the game puts them (see Stall.cs)
    private const float Tray_Height = 1.35f;
    private const float Food_Height = 2.5f;
    private const float Stall_Z = -9.5f;

    private static GUIStyle labelStyle;

    public static void Draw(LevelSettings settings)
    {
        if (Event.current.type != EventType.Repaint) return;

        DrawTeacherView(settings);
        DrawRoute(settings.toAndFro);
        DrawStartEnergies();
        DrawFoodAmounts(settings);
        DrawPlacePreview();
    }

    // ---------- Teacher ----------

    // Shows what the teacher sees at the selected patrol point, or at the first one
    private static void DrawTeacherView(LevelSettings settings)
    {
        List<Transform> points = SandboxScene.FindPatrolPoints();
        if (points.Count == 0) return;

        Transform point = points.Find(candidate => candidate == Selection.activeTransform);
        if (point == null) point = points[0];

        Vector2 position = SandboxScene.FlatPosition(point);
        Vector2 direction = SandboxScene.FindClassCentre() - position;
        if (direction == Vector2.zero) return;

        // the lighter part is the wider view when the teacher stops
        if (settings.extendedView) DrawCone(position, direction, settings.extendedAngle, settings.viewDistance);
        DrawCone(position, direction, settings.normalAngle, settings.viewDistance);
    }

    private static void DrawCone(Vector2 position, Vector2 direction, float angle, float distance)
    {
        Vector3 forward = new Vector3(direction.x, 0, direction.y).normalized;
        Vector3 leftEdge = Quaternion.Euler(0, -angle / 2, 0) * forward;

        Handles.color = View_Color;
        Handles.DrawSolidArc(OnFloor(position), Vector3.up, leftEdge, angle, distance);
    }

    private static void DrawRoute(bool toAndFro)
    {
        List<Transform> points = SandboxScene.FindPatrolPoints();

        for (int i = 0; i < points.Count; i++)
        {
            Vector3 from = OnFloor(SandboxScene.FlatPosition(points[i]));
            Vector3 to = OnFloor(SandboxScene.FlatPosition(points[(i + 1) % points.Count]));

            // to and fro turns around at the last point, so there is no line back to the first one
            bool isLastPoint = i == points.Count - 1;

            Handles.color = Route_Color;
            if (!toAndFro || !isLastPoint) Handles.DrawAAPolyLine(6, from, to);
            Handles.DrawSolidDisc(from, Vector3.up, Point_Size);

            if (points[i] == Selection.activeTransform)
            {
                Handles.color = Color.yellow;
                Handles.DrawWireDisc(from, Vector3.up, Point_Size + 0.15f, 5);
            }

            DrawLabel(from, (i + 1).ToString());
            DrawLabel(from + Vector3.back * 0.9f, SandboxScene.FindWaitTime(points[i]).ToString("0.#") + "s", Color.blue);
        }
    }

    // ---------- Students ----------

    // Shows the starting energy on every bench, for example "50" or "30-60"
    private static void DrawStartEnergies()
    {
        foreach (Transform student in SandboxScene.FindStudents())
        {
            Vector2 energy = SandboxScene.FindStartEnergy(student);
            string text = energy.x == energy.y ? energy.x.ToString("0") : energy.x.ToString("0") + "-" + energy.y.ToString("0");
            DrawLabel(student.position + new Vector3(0, -0.5f, -2.1f), text, Color.black);
        }
    }

    // ---------- Foods ----------

    private static void DrawFoodAmounts(LevelSettings settings)
    {
        for (int i = 0; i < settings.foods.Count; i++)
            DrawLabel(new Vector3(Stall.FindFoodX(i, settings.foods.Count), Tray_Height, Stall_Z - 1.2f), "x" + settings.foods[i].amount);
    }

    // Shows the trays and foods. Called for every camera, just before it makes its picture.
    public static void DrawFoodModels(Camera camera, Stall stall)
    {
        foreach (Food_Item_Spawn food in stall.Food_Item_Spawn)
        {
            DrawModel(stall.Food_Object_Tray, new Vector3(food.Basket_Position_Left, Tray_Height, Stall_Z), camera);
            DrawModel(food.Food_Item, new Vector3(food.Basket_Position_Left, Food_Height, Stall_Z), camera);
        }
    }

    private static void DrawModel(GameObject prefab, Vector3 position, Camera camera)
    {
        if (prefab == null) return;

        // the game places the prefab without any rotation, but with its own size
        Matrix4x4 place = Matrix4x4.TRS(position, Quaternion.identity, prefab.transform.localScale) * prefab.transform.worldToLocalMatrix;

        foreach (MeshRenderer renderer in prefab.GetComponentsInChildren<MeshRenderer>())
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;

            Matrix4x4 matrix = place * renderer.transform.localToWorldMatrix;
            int parts = Mathf.Min(filter.sharedMesh.subMeshCount, renderer.sharedMaterials.Length);
            for (int part = 0; part < parts; part++)
                Graphics.DrawMesh(filter.sharedMesh, matrix, renderer.sharedMaterials[part], 0, camera, part);
        }
    }

    // ---------- Preview under the mouse ----------

    // Green: it can be placed here. Red: it can't.
    private static void DrawPlacePreview()
    {
        if (SandboxPlacer.CurrentTool == SandboxPlacer.Tool.Off) return;

        Transform dragged = SandboxPlacer.DraggedItem;
        Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);
        if (dragged == null && SandboxPlacer.FindItem(ray) != null) return; // the mouse is on something that can be dragged

        Vector2 position = dragged != null ? SandboxScene.FlatPosition(dragged) : SandboxPlacer.FloorPosition(ray);
        if (Mathf.Abs(position.x) > 8 || Mathf.Abs(position.y) > 11) return; // outside the classroom

        Handles.color = SandboxPlacer.FindProblem(position, dragged) == null ? Good_Color : Bad_Color;

        if (SandboxPlacer.CurrentTool == SandboxPlacer.Tool.Students)
            Handles.DrawWireCube(OnFloor(position) + new Vector3(0, 1.1f, -0.9f), new Vector3(2.4f, 2.2f, 2.4f));
        else
            Handles.DrawWireDisc(OnFloor(position), Vector3.up, Point_Size, 5);
    }

    // ---------- Helpers ----------

    private static Vector3 OnFloor(Vector2 position)
    {
        return new Vector3(position.x, Drawing_Height, position.y);
    }

    private static void DrawLabel(Vector3 position, string text)
    {
        DrawLabel(position, text, Color.white);
    }

    private static void DrawLabel(Vector3 position, string text, Color color)
    {
        if (labelStyle == null)
            labelStyle = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };

        labelStyle.normal.textColor = color;
        Handles.Label(position, text, labelStyle);
    }
}
