using UnityEditor;

namespace Forest.ReferenceViewer
{
    [InitializeOnLoad]
    internal static class ReferenceViewerPluginSetup
    {
        private const string PluginPath = "Assets/Tools/ReferenceViewer/Editor/Plugins/x86_64/pdfium.dll";

        static ReferenceViewerPluginSetup()
        {
            EditorApplication.delayCall += ConfigurePlugin;
        }

        private static void ConfigurePlugin()
        {
            var importer = AssetImporter.GetAtPath(PluginPath) as PluginImporter;
            if (importer == null) return;
            if (!importer.GetCompatibleWithAnyPlatform() && importer.GetCompatibleWithEditor() && importer.GetEditorData("CPU") == "x86_64") return;
            importer.SetCompatibleWithAnyPlatform(false);
            importer.SetCompatibleWithEditor(true);
            importer.SetEditorData("CPU", "x86_64");
            importer.SaveAndReimport();
        }
    }
}
