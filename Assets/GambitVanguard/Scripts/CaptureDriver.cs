// Capture driver: only active with `-gambit-capture <dir>` on the
// player command line. Plays the real game with scripted legal moves
// (board moves, capture duel, perk pick) and writes one PNG per frame
// for proof video assembly. Normal play is untouched.
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace GambitVanguard
{
    public sealed class CaptureDriver : MonoBehaviour
    {
        private string outDir;
        private int frame;
        private float t;
        private float nextAction = 1.2f;
        private float duelStart = -1f;
        private float endAt = -1f;
        private GambitGame game;
        private static readonly BindingFlags F =
            BindingFlags.NonPublic | BindingFlags.Instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-gambit-capture")
                {
                    var go = new GameObject("CaptureDriver");
                    DontDestroyOnLoad(go);
                    go.AddComponent<CaptureDriver>().outDir = args[i + 1];
                    return;
                }
        }

        private RenderTexture rt;
        private Texture2D tex;
        private void CaptureFrame()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (rt == null)
            {
                rt = new RenderTexture(960, 540, 24);
                tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            }
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(
                Path.Combine(outDir, string.Format("frame_{0:D05}.jpg", frame++)),
                tex.EncodeToJPG(82));
        }

        private void Start()
        {
            Directory.CreateDirectory(outDir);
            Screen.SetResolution(1280, 720, false);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
            Time.captureDeltaTime = 1f / 30f;
            game = FindObjectOfType<GambitGame>();
        }

        private object Get(string name)
        { return typeof(GambitGame).GetField(name, F).GetValue(game); }
        private void Set(string name, object v)
        { typeof(GambitGame).GetField(name, F).SetValue(game, v); }
        private void Call(string name, params object[] a)
        { typeof(GambitGame).GetMethod(name, F).Invoke(game, a); }

        private void LateUpdate()
        {
            if (game == null) { game = FindObjectOfType<GambitGame>(); return; }
            t += Time.deltaTime;
            var match = (Match)Get("match");
            if (match == null) return;

            if (match.Phase == Phase.Board && t >= nextAction
                && !(bool)Get("aiTurnPending"))
            {
                nextAction = t + 1.6f;
                // Prefer any legal capture; else advance a pawn/queen.
                Move? chosen = null;
                foreach (var u in match.Units)
                {
                    if (!u.Alive || u.Side != 0) continue;
                    foreach (var m in match.LegalMoves(u))
                        if (m.CaptureId != null) { chosen = m; break; }
                    if (chosen != null) break;
                }
                if (chosen == null)
                {
                    foreach (var u in match.Units)
                    {
                        if (!u.Alive || u.Side != 0 || u.Kind != PieceKind.Pawn) continue;
                        foreach (var m in match.LegalMoves(u))
                            if (m.Row <= u.Row - 2) { chosen = m; break; }
                        if (chosen != null) break;
                    }
                }
                if (chosen == null)
                {
                    foreach (var u in match.Units)
                    {
                        if (!u.Alive || u.Side != 0) continue;
                        var moves = match.LegalMoves(u);
                        if (moves.Count > 0) { chosen = moves[0]; break; }
                    }
                }
                if (chosen != null) Call("Declare", chosen.Value);
            }
            else if (match.Phase == Phase.Duel)
            {
                if (duelStart < 0f) duelStart = t;
                var player = (GameObject)Get("playerObj");
                var enemy = (GameObject)Get("enemyObj");
                if (player != null && enemy != null)
                {
                    Vector3 pp = player.transform.localPosition;
                    Vector3 ep = enemy.transform.localPosition + new Vector3(0, 1.1f, 0);
                    Vector3 d = ep - pp;
                    // Game convention: dir = (cos yaw, tan pitch, -sin yaw)
                    float yaw = Mathf.Atan2(-d.z, d.x);
                    float pitch = Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude);
                    Set("yaw", yaw);
                    Set("pitch", Mathf.Clamp(pitch, -0.6f, 0.6f));
                    float dist = new Vector2(d.x, d.z).magnitude;
                    Set("walkVec", new Vector2(Mathf.Sin(t * 1.7f) * 0.8f,
                                               dist > 6f ? 1f : 0.2f));
                    Set("fireHeld", true);
                    if (Mathf.Sin(t * 0.9f) > 0.92f) Set("dashQueued", true);
                }
                if (t - duelStart > 25f && endAt < 0f) endAt = t + 1f;
            }
            else if (match.Phase == Phase.Perk && t >= nextAction)
            {
                nextAction = t + 2.5f;
                if (match.PerkChoices.Count > 0)
                {
                    match.PickPerk(match.PerkChoices[0].Id);
                    Set("status", match.Log[match.Log.Count - 1]);
                    Set("aiTurnPending", true);
                    Set("aiDelay", 0.7f);
                    if (endAt < 0f) endAt = t + 4f;
                }
            }
            if (t > 55f && endAt < 0f) endAt = t + 0.5f;

            CaptureFrame();
            if (endAt > 0f && t >= endAt)
            {
                Debug.Log("GAMBIT_CAPTURE_DONE frames=" + frame);
                Application.Quit(0);
            }
        }
    }
}
