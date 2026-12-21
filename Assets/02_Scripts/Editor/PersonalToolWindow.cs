using UnityEditor;
using UnityEngine;

// 개인 도구를 켜고 끄는 창을 보여 준다.
internal sealed class PersonalToolWindow : EditorWindow
{
    [MenuItem("Tools/개인 도구 설정")]
    private static void Open()
    {
        GetWindow<PersonalToolWindow>("개인 도구 설정");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("이 PC에만 저장됩니다.", MessageType.Info);
        foreach (PersonalTool tool in PersonalTool.All)
        {
            tool.IsEnabled = EditorGUILayout.ToggleLeft(tool.Label, tool.IsEnabled);
        }
    }
}
