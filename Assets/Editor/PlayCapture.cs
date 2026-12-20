using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace GambitVanguard.Editor
{
    public static class PlayCapture
    {
        public static void EnterPlay()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.EnterPlaymode();
        }
    }
}
