// Finds ground that flickers (two surfaces less than 2 mm apart): photographs every place of a map twice, the second time
// with the camera moved along its own axis, and lists where the pictures differ. Roofs, upper storeys and shadows are off.
// Hits on the lowest rows of a picture are tall things cut by the near plane. Pictures: Temp/flick. Nothing is saved.
using System.Linq; using System.IO; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
if (EditorApplication.isPlayingOrWillChangePlaymode) return "PLAYING";
if (EditorSceneManager.GetActiveScene().isDirty) return "DIRTY";
string S = "Temp/", res = ""; Directory.CreateDirectory(S + "flick");
foreach (var map in new[] { "Raid", "Raid_Suburbs", "Raid_Harvest", "Raid_Industrial", "Raid_Depot", "Raid_Forest" }) {
var sc = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + map + ".unity", OpenSceneMode.Single); var roots = sc.GetRootGameObjects();
var cam = roots.SelectMany(r => r.GetComponentsInChildren<Camera>(true)).First(c => c.name == "Main Camera"); var player = roots.SelectMany(r => r.GetComponentsInChildren<Dustline.Player.PlayerController>(true)).First().transform; var off = cam.transform.position - player.position;
foreach (var g in roots) foreach (var t0 in g.GetComponentsInChildren<Transform>()) if (t0 != null && t0.name.IndexOf("Roof", System.StringComparison.OrdinalIgnoreCase) >= 0) foreach (var r in t0.GetComponentsInChildren<Renderer>()) r.enabled = false;
foreach (var g in roots) foreach (var l in g.GetComponentsInChildren<Light>()) l.shadows = LightShadows.None;
foreach (var g in roots) foreach (var t1 in g.GetComponentsInChildren<Transform>()) if (t1 != null && (t1.name == "L1" || t1.name == "L2" || t1.name == "L3")) foreach (var r in t1.GetComponentsInChildren<Renderer>()) r.enabled = false;
const int W = 1200, H = 800; float h = 9f, w = h * W / H; var rt = new RenderTexture(W, H, 24); rt.antiAliasing = 1; cam.targetTexture = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); cam.orthographicSize = h; cam.farClipPlane = 100;
var hits = new System.Collections.Generic.List<(int, string)>(); int total = 0; var a = new Color32[2][];
var right = cam.transform.right; var up = Vector3.ProjectOnPlane(cam.transform.up, Vector3.up).normalized; float du = 2 * h / Mathf.Sin(cam.transform.eulerAngles.x * Mathf.Deg2Rad), dr = 2 * w; float half = 112;
for (int i = -9; i <= 9; i++) for (int j = -9; j <= 9; j++) { var p = right * (i * dr) + up * (j * du); if (Mathf.Abs(p.x) > half || Mathf.Abs(p.z) > half) continue;
  for (int k = 0; k < 2; k++) { cam.transform.position = p + Vector3.up + off + cam.transform.forward * (k * .37f); cam.Render(); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, W, H), 0, 0); a[k] = t.GetPixels32();
    if (k == 0) File.WriteAllBytes(S + "flick/" + map + "_" + i + "_" + j + ".jpg", t.EncodeToJPG(85)); }
  var cell = new int[24, 16]; for (int n = 0; n < W * H; n++) { var c = a[0][n]; var d = a[1][n]; if (Mathf.Abs(c.r - d.r) > 14 || Mathf.Abs(c.g - d.g) > 14 || Mathf.Abs(c.b - d.b) > 14) cell[n % W / 50, n / W / 50]++; }
  for (int x = 0; x < 24; x++) for (int y = 0; y < 16; y++) { total += cell[x, y]; if (cell[x, y] > 40) { var q = p + right * (((x + .5f) * 50 / W - .5f) * dr) + up * (((y + .5f) * 50 / H - .5f) * du); hits.Add((cell[x, y], map + "_" + i + "_" + j + " px " + (x * 50 + 25) + "," + (H - y * 50 - 25) + " world " + q.x.ToString("F1") + "/" + q.z.ToString("F1"))); } } }
cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(t);
res += map + ": " + total + " pixels, " + hits.Count + " cells\n" + string.Join("\n", hits.OrderByDescending(q => q.Item1).Take(25).Select(q => "  " + q.Item1 + " " + q.Item2)) + "\n"; }
EditorSceneManager.OpenScene("Assets/_Project/Scenes/Base.unity", OpenSceneMode.Single); return res;
