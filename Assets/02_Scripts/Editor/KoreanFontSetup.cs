using TMPro;
using UnityEditor;

// TMP 기본 글꼴이 처음 값 그대로면 한글 글꼴로 바꾼다.
[InitializeOnLoad]
internal static class KoreanFontSetup
{
    private const string FontPath = "Assets/07_Fonts/NotoSansKR SDF.asset";
    private const string InitialFontName = "LiberationSans SDF";

    // TMP 기본 리소스는 패키지 가져오기로 나중에 생기므로 가져오기가 끝날 때도 확인한다.
    static KoreanFontSetup()
    {
        AssetDatabase.importPackageCompleted += OnPackageImported;
        EditorApplication.delayCall += Apply;
    }

    private static void OnPackageImported(string packageName)
    {
        Apply();
    }

    private static void Apply()
    {
        TMP_FontAsset koreanFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        string[] settingsGuids = AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" });
        if (koreanFont == null || settingsGuids.Length == 0)
        {
            return;
        }

        string settingsPath = AssetDatabase.GUIDToAssetPath(settingsGuids[0]);
        TMP_Settings settings = AssetDatabase.LoadAssetAtPath<TMP_Settings>(settingsPath);
        var serialized = new SerializedObject(settings);
        SerializedProperty defaultFont = serialized.FindProperty("m_defaultFontAsset");

        // 사용자가 다른 글꼴을 골랐으면 그 선택을 유지한다.
        var currentFont = defaultFont.objectReferenceValue as TMP_FontAsset;
        if (currentFont != null && currentFont.name != InitialFontName)
        {
            return;
        }

        defaultFont.objectReferenceValue = koreanFont;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(settings);
    }
}
