using UnityEngine;
using UnityEngine.Rendering;

namespace PenguinDash
{
    /// <summary>
    /// 어떤 씬에서 Play를 눌러도 게임이 뜨게 하는 안전장치.
    /// 씬에 PenguinDashGame이 없으면(예: 템플릿 SampleScene) 기존 카메라·조명·볼륨을 끄고 게임을 만듭니다.
    /// 정식 빌드는 Tools > Penguin Dash > 1. 씬 만들기로 만든 씬을 씁니다.
    /// </summary>
    public static class AutoBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureGame()
        {
            if (Object.FindAnyObjectByType<PenguinDashGame>() != null) return;

            foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude)) c.gameObject.SetActive(false);
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) l.gameObject.SetActive(false);
            foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Exclude)) v.gameObject.SetActive(false);

            new GameObject("PenguinDash (auto)").AddComponent<PenguinDashGame>();
            Debug.Log("[PenguinDash] 씬에 게임이 없어 자동으로 만들었습니다. 정식 씬은 Tools > Penguin Dash > 1. 씬 만들기로 만드세요.");
        }
    }
}
