using System.Collections.Generic;
using UnityEditor;

// 사람마다 켜고 끄는 에디터 도구 하나를 나타낸다.
internal sealed class PersonalTool
{
    // 값은 이 PC의 EditorPrefs에만 남는다. 프로젝트 파일에 두면 취향을 바꿀 때마다 커밋이 생긴다.
    private const string KeyPrefix = "PersonalTool.";

    public static readonly PersonalTool SceneSave = new("SceneSave", "Play할 때 열린 씬 자동 저장", true);
    public static readonly PersonalTool SceneUI = new("SceneUI", "U: 씬 뷰 UI 표시 전환", true);
    public static readonly PersonalTool SelectionHistory = new("SelectionHistory", "Alt+←/→: 선택 기록 이동", true);
    public static readonly PersonalTool BatchRename = new("BatchRename", "Shift+F2: 이름과 번호 한 번에 바꾸기", true);

    public static readonly IReadOnlyList<PersonalTool> All = new[] { SceneSave, SceneUI, SelectionHistory, BatchRename };

    private readonly string _key;
    private readonly bool _isOnByDefault;

    public string Label { get; }

    public bool IsEnabled
    {
        get => EditorPrefs.GetBool(_key, _isOnByDefault);
        set => EditorPrefs.SetBool(_key, value);
    }

    private PersonalTool(string name, string label, bool isOnByDefault)
    {
        _key = KeyPrefix + name;
        Label = label;
        _isOnByDefault = isOnByDefault;
    }
}
