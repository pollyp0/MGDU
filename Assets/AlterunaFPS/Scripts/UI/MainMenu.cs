using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AlterunaFPS
{
	public class MainMenu : MonoBehaviour
	{
		public void LoadScene(int sceneIndex)
		{
			FinalProjectServices.Instance.TrackMenuAction("load_scene", sceneIndex.ToString());
			SceneManager.LoadScene(sceneIndex);
		}
		
		public void LoadScene(string sceneName)
		{
			FinalProjectServices.Instance.TrackMenuAction("load_scene", sceneName);
			SceneManager.LoadScene(sceneName);
		}
		
		public void Quit()
		{
			FinalProjectServices.Instance.TrackMenuAction("quit", "application");
#if UNITY_EDITOR
			EditorApplication.ExitPlaymode();
#else
			Application.Quit();
#endif
		}

		private void Awake()
		{
			Cursor.visible = true;
			Cursor.lockState = CursorLockMode.None;
		}
	}
}
