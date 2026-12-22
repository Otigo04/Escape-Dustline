if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
if (UnityEditor.EditorPrefs.GetBool("Dustline.FreshStart", false)) return "FRESH";
if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return "DIRTY";
UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
UnityEditor.EditorApplication.EnterPlaymode(); return "entering";
