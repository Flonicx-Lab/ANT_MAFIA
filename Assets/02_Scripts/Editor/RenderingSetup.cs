using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// 프로젝트에 URP 에셋과 TMP 기본 리소스가 없을 때 만들어 연결한다.
[InitializeOnLoad]
internal static class RenderingSetup
{
    private const string RequestPath = "Library/RenderingSetup.request";
    private const string Folder = "Assets/08_Settings/Rendering";
    private const string PackagePath = "Packages/com.unity.render-pipelines.universal";

    // setup.bat이 에디터 밖에서 실행되므로 요청 파일로 전달받는다. 에셋 작업은 로드가 끝난 뒤에만 안전하다.
    static RenderingSetup()
    {
        if (File.Exists(RequestPath))
        {
            EditorApplication.delayCall += RunRequest;
        }
    }

    private static void RunRequest()
    {
        File.Delete(RequestPath);
        Apply();
    }

    [MenuItem("Tools/프로젝트 셋업/URP·TMP 적용")]
    private static void Apply()
    {
        if (!HasPipeline())
        {
            GraphicsSettings.defaultRenderPipeline = CreatePipeline();
        }

        AssetDatabase.SaveAssets();

        if (AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length == 0)
        {
            TMP_PackageResourceImporter.ImportResources(true, false, false);
        }
    }

    // 품질 단계에 에셋이 없으면 기본 파이프라인을 쓰므로, 기본값이 비었어도 모든 단계가 채워져 있으면 정상이다.
    private static bool HasPipeline()
    {
        return GraphicsSettings.defaultRenderPipeline != null
            || Enumerable.Range(0, QualitySettings.count).All(level => QualitySettings.GetRenderPipelineAssetAt(level) != null);
    }

    private static UniversalRenderPipelineAsset CreatePipeline()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();

        bool is2D = EditorSettings.defaultBehaviorMode == EditorBehaviorMode.Mode2D;
        ScriptableRendererData renderer = is2D
            ? ScriptableObject.CreateInstance<Renderer2DData>()
            : ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(renderer, Folder + "/UniversalRP_Renderer.asset");
        ResourceReloader.ReloadAllNullIn(renderer, PackagePath);
        ConnectPostProcessData(renderer, is2D ? "m_PostProcessData" : "postProcessData");

        var pipeline = UniversalRenderPipelineAsset.Create(renderer);
        AssetDatabase.CreateAsset(pipeline, Folder + "/UniversalRP.asset");
        return pipeline;
    }

    // 비어 있으면 후처리가 조용히 꺼진다. 2D 렌더러는 속성이 internal이라 직렬화 필드로 넣는다.
    private static void ConnectPostProcessData(ScriptableRendererData renderer, string fieldName)
    {
        var serialized = new SerializedObject(renderer);
        serialized.FindProperty(fieldName).objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<PostProcessData>(PackagePath + "/Runtime/Data/PostProcessData.asset");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
