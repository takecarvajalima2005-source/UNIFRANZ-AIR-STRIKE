using System.Collections;
using Eflatun.SceneReference;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shmup {
    public static class Loader {
        static readonly SceneReference loadingScene = new (SceneGuidToPathMapProvider.ScenePathToGuidMap["Assets/_Project/Scenes/Loading.unity"]);
        static SceneReference targetScene;
        static CoroutineRunner runner;

        static CoroutineRunner Runner {
            get {
                if (runner == null) {
                    var go = new GameObject("LoaderRunner");
                    Object.DontDestroyOnLoad(go);
                    runner = go.AddComponent<CoroutineRunner>();
                }
                return runner;
            }
        }

        public static void Load(SceneReference scene) {
            targetScene = scene;
            Debug.Log("Loader: loading target " + scene.Name);

            SceneManager.LoadScene(loadingScene.Name);
            Runner.StartCoroutine(LoadTargetScene());
        }

        static IEnumerator LoadTargetScene() {
            yield return null;
            Debug.Log("Loader: target scene " + targetScene.Name);
            SceneManager.LoadScene(targetScene.Name);
        }

        class CoroutineRunner : MonoBehaviour { }
    }
}