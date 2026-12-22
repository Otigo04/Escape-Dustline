using System.Linq; using System.IO; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using Dustline.Raid;
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
if (EditorSceneManager.GetActiveScene().isDirty) return "DIRTY";
string back = EditorSceneManager.GetActiveScene().path; string dir = "OUTPUT_FOLDER/";
try {
  EditorSceneManager.OpenScene("Assets/_Project/Scenes/Raid_Harvest.unity", OpenSceneMode.Single);
  var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
  var player = roots.SelectMany(r => r.GetComponentsInChildren<Dustline.Player.PlayerController>(true)).First().transform;
  var cam = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First(c => c.name == "Main Camera");
  var off = cam.transform.position - player.position; float size = cam.orthographicSize;
  void Shot(string n, float x, float z, float s, int w = 960, int h = 540) {
    cam.orthographicSize = s; cam.transform.position = new Vector3(x, player.position.y, z) + off - cam.transform.forward * (s > 20 ? 120 : 20); float far = cam.farClipPlane; cam.farClipPlane = 600;
    var rt = new RenderTexture(w, h, 24); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); File.WriteAllBytes(dir + n + ".png", t.EncodeToPNG());
    cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t); cam.farClipPlane = far; }
  Shot("00_all", 0, 0, 82, 1600, 1100);
  foreach (var (n, x, z) in new[]{("fair",-57f,23f),("homestead",-35f,-38f),("roadside",-10f,-68f),("cathedral",6f,56f),("graveyard",63f,3f),("airstrip",-52f,62f),("threshing",58f,58f),("pivot",46f,-46f),("sea",0f,8f),("orchard",-70f,-38f)}) Shot("z_" + n, x, z, 16);
  foreach (var (n, x, z) in new[]{("tent",-60f,14f),("carousel",-44f,9f),("wheel",-66f,37f),("stalls",-50f,27f)}) Shot("c_" + n, x, z, 7);
} finally { EditorSceneManager.OpenScene(back, OpenSceneMode.Single); }
return "ok";
