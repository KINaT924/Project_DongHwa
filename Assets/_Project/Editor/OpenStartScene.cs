using UnityEditor;
using UnityEditor.SceneManagement;

namespace DongHwa.EditorTools
{
    // 에디터를 켤 때마다 게임 첫 씬(Title)을 자동으로 연다.
    // 이유: Unity는 마지막에 연 씬을 다시 여는데, 그 기록이 배치 모드 작업이나 지운 씬 때문에 엉뚱한 씬을 가리킬 수 있다.
    // 에디터 실행당 한 번만 연다(SessionState는 에디터를 끄면 지워진다). 스크립트 재컴파일·배치 모드·플레이 중에는 열지 않는다.
    [InitializeOnLoad]
    static class OpenStartScene
    {
        const string DoneKey = "DongHwa.OpenStartScene.Done";
        const string StartScene = "Assets/_Project/Scenes/Title.unity";

        // [InitializeOnLoad]라 에디터가 켜지거나 스크립트가 다시 컴파일될 때마다 불린다.
        // 에디터 준비가 끝난 뒤(delayCall) Title 씬이 있고 아직 열려 있지 않으면 연다.
        static OpenStartScene()
        {
            if (UnityEngine.Application.isBatchMode || SessionState.GetBool(DoneKey, false)) return;
            SessionState.SetBool(DoneKey, true);
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                for(int i=0;i<EditorSceneManager.sceneCount;i++)
                    if(EditorSceneManager.GetSceneAt(i).isDirty)return;
                if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(StartScene)) return;
                if (EditorSceneManager.GetActiveScene().path == StartScene) return;
                EditorSceneManager.OpenScene(StartScene);
            };
        }
    }
}
