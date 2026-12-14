using Forest.UI.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public static class InstallForrestMatchUI
{
    private const string ScenePath = "Assets/Scenes/KidGame.unity";
    private const string UxmlPath = "Assets/UI/ForrestGame/ForrestGameScreen.uxml";
    private const string PanelPath = "Assets/UI/ForrestGame/ForrestPanelSettings.asset";

    [MenuItem("Forest/Install Match UI Toolkit Screen")]
    public static void Install()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new System.InvalidOperationException("Open Assets/Scenes/KidGame.unity before installing the match screen.");

        var tree = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(UxmlPath);
        if (tree == null) throw new System.InvalidOperationException($"Could not load {UxmlPath}.");

        var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
        if (panel == null)
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            var serialized = new SerializedObject(panel);
            var scaleMode = serialized.FindProperty("m_ScaleMode");
            if (scaleMode != null) scaleMode.intValue = (int)PanelScaleMode.ScaleWithScreenSize;
            var resolution = serialized.FindProperty("m_ReferenceResolution");
            if (resolution != null) resolution.vector2IntValue = new Vector2Int(307, 677);
            var match = serialized.FindProperty("m_Match");
            if (match != null) match.floatValue = 1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(panel, PanelPath);
        }

        var screen = GameObject.Find("ForrestMatchScreen");
        if (screen == null) screen = new GameObject("ForrestMatchScreen");
        var document = screen.GetComponent<UIDocument>() ?? screen.AddComponent<UIDocument>();
        document.panelSettings = panel;
        document.visualTreeAsset = tree;
        document.sortingOrder = 10;
        if (screen.GetComponent<ForrestGameScreen>() == null) screen.AddComponent<ForrestGameScreen>();

        var previousCanvas = GameObject.Find("AICanvas");
        if (previousCanvas != null) previousCanvas.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
