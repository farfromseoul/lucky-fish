using System.IO;
using UnityEditor;

namespace DeepCast.EditorTools
{
    /// <summary>
    /// 에디터가 켜져 있을 때 바깥(터미널·자동화)에서 빌드를 시키는 통로.
    /// 프로젝트 폴더에 Builds/dc_build_request 파일이 생기면 지우고 iOS 빌드를 한 번 돌립니다.
    /// 결과는 Builds/iOS/dc_build_result.txt. (배치 모드는 에디터를 닫아야 해서 이 방식을 둠)
    /// </summary>
    [InitializeOnLoad]
    static class DeepCastBuildWatcher
    {
        const string Request = "Builds/dc_build_request";
        static double _next;

        static DeepCastBuildWatcher() { EditorApplication.update += Poll; }

        static void Poll()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            File.Delete(Request);
            EditorApplication.delayCall += () => DeepCastSetup.DoBuildIos();
        }
    }
}
