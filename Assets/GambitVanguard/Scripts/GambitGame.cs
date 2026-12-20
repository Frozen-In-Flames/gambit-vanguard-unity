
// Gambit Vanguard, Unity rebuild. Developed by Aries Drake Hilton.
// One bootstrap MonoBehaviour builds the whole game procedurally at
// runtime: board, pieces, arena, pillars, projectiles, HUD. Zero
// imported asset files, matching the Polyglot Procedural design.
// White pieces are white, Black pieces are black, board and duel.
// Duel controls: desktop WASD/arrows + mouse drag or Q/E turn,
// click/Space fire, R reload. Touch: WALK stick left, AIM stick
// beside it left of FIRE/Reload, walk+aim+fire simultaneous.
using System.Collections.Generic;
using UnityEngine;

namespace GambitVanguard
{
    public sealed class GambitGame : MonoBehaviour
    {
        private Match match;
        private int chapterIndex;
        private Unit selected;
        private readonly List<Move> highlights = new List<Move>();
        private GameObject boardRoot, arenaRoot, playerObj, enemyObj;
        private Camera cam;
        private string status = "";
        private bool aiTurnPending;
        private float aiDelay;

        // Duel state
        private Unit duelAtk, duelDef, playerUnit, enemyUnit;
        private bool aiMovesNext = true;
        private int lastFromRow = -1, lastFromCol = -1, lastToRow = -1, lastToCol = -1;
        private WeaponDef pWeapon, eWeapon;
        private float pHp, pMaxHp, eHp, eMaxHp, pSpeed, eSpeed;
        private int pAmmo; private float pCooldown, pReload, eCooldown, duelClock;
        private float yaw, pitch;
        private readonly List<Projectile> projectiles = new List<Projectile>();
        private sealed class Projectile
        { public GameObject Obj; public Vector3 Vel; public float Damage; public bool FromPlayer; public float Life; }

        // Touch sticks: each tracks its own fingerId.
        private Vector2 walkVec, aimVec; private int walkFinger = -1, aimFinger = -1;
        private bool fireHeld;
        private AudioSource sfx;
        private readonly System.Collections.Generic.Dictionary<string, AudioClip> clips =
            new System.Collections.Generic.Dictionary<string, AudioClip>();
        private float shake;
        private float dashCooldown, dashTime, invulnTime, sinceHurt, hitmarkTime, hurtFlash, duelIntro;
        private bool dashQueued;
        private int eShots; private float ePause;
        private GameObject healthOrb; private float orbRespawn;
        private Light muzzleLight;
        private static readonly Vector3[] Pillars =
        {
            new Vector3(-6f, 1.5f, -4f), new Vector3(-6f, 1.5f, 4f),
            new Vector3(6f, 1.5f, -4f), new Vector3(6f, 1.5f, 4f),
            new Vector3(0f, 1.5f, -6f), new Vector3(0f, 1.5f, 6f),
            new Vector3(-2.5f, 1.5f, 0f), new Vector3(2.5f, 1.5f, 0f),
        };

        private void Start()
        {
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera"); go.tag = "MainCamera";
                cam = go.AddComponent<Camera>(); go.AddComponent<AudioListener>();
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.10f);
            cam.allowHDR = true;
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.35f; light.color = new Color(1f, 0.92f, 0.82f);
            light.shadows = LightShadows.Soft; light.shadowStrength = 0.75f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            // Rim/fill lights: ice blue and fire orange, Frozen In Flames palette.
            AddPointLight(new Vector3(-9f, 6f, -6f), new Color(0.35f, 0.65f, 1f), 1.1f, 26f);
            AddPointLight(new Vector3(9f, 5f, 7f), new Color(1f, 0.45f, 0.18f), 0.9f, 24f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.38f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.18f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.05f, 0.05f, 0.10f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.16f);
            RenderSettings.fogDensity = 0.012f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false; sfx.volume = 0.8f;
            NewMatch(0);
        }

        private void NewMatch(int chapter)
        {
            chapterIndex = chapter;
            match = new Match(GambitData.Campaign[chapter]);
            selected = null; highlights.Clear(); aiTurnPending = false;
            BuildBoard(); DestroyArena();
            status = match.Chapter.Name + ". Your move, White. Click a piece.";
            PositionBoardCamera();
        }

        private static Material Mat(Renderer r, Color c)
        { return Mat(r, c, 0.15f, 0.55f, 0f); }
        private static Material Mat(Renderer r, Color c, float metallic, float smoothness, float emission)
        {
            var baseMat = Resources.Load<Material>("GambitLit");
            var m = baseMat != null ? new Material(baseMat) : new Material(r.sharedMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            m.color = c;
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smoothness);
            if (emission > 0f && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }
        private static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos,
                                       Vector3 scale, Color color, string name)
        {
            var go = GameObject.CreatePrimitive(t); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var rend = go.GetComponent<Renderer>();
            bool glow = name == "Highlight" || name == "Projectile" || name == "Base"
                        || name == "Crown" || name == "Mitre";
            rend.material = Mat(rend, color, glow ? 0.4f : 0.2f, glow ? 0.8f : 0.5f,
                                glow ? 0.85f : 0f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            rend.receiveShadows = true;
            return go;
        }
        private static Color Hex(string h)
        { Color c; return ColorUtility.TryParseHtmlString(h, out c) ? c : Color.white; }

        private void AddPointLight(Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("AccentLight");
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = color;
            l.intensity = intensity; l.range = range;
        }

        // Procedural audio: synthesized clips, zero audio files.
        private void PlayTone(string key, float f0, float f1, float dur, float vol)
        {
            if (sfx == null) return;
            AudioClip clip;
            if (!clips.TryGetValue(key, out clip))
            {
                int rate = 44100; int n = (int)(rate * dur);
                var data = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float t = (float)i / rate;
                    float f = Mathf.Lerp(f0, f1, (float)i / n);
                    float env = Mathf.Exp(-3.5f * (float)i / n);
                    data[i] = Mathf.Sin(2f * Mathf.PI * f * t) * env
                            + 0.35f * Mathf.Sin(4f * Mathf.PI * f * t) * env;
                }
                clip = AudioClip.Create(key, n, 1, rate, false);
                clip.SetData(data, 0); clips[key] = clip;
            }
            sfx.PlayOneShot(clip, vol);
        }

        // Particle burst, procedural, no assets.
        private void Burst(Vector3 pos, Color color, int count, float speed)
        {
            var go = new GameObject("Burst");
            go.transform.position = arenaRoot != null
                ? arenaRoot.transform.TransformPoint(pos) : pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.5f; main.loop = false;
            main.startLifetime = 0.55f; main.startSpeed = speed;
            main.startSize = 0.09f; main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = ps.emission; emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;
            var rend = go.GetComponent<ParticleSystemRenderer>();
            var baseMat = Resources.Load<Material>("GambitLit");
            if (baseMat != null) { var m = new Material(baseMat); m.color = color; rend.material = m; }
            ps.Play();
        }

        // ---------- Board ----------
        private void BuildBoard()
        {
            if (boardRoot != null) Destroy(boardRoot);
            boardRoot = new GameObject("Board");
            var lightSq = new Color(0.82f, 0.86f, 0.98f); var darkSq = new Color(0.16f, 0.2f, 0.42f);
            for (int r = 0; r < 8; r++) for (int c = 0; c < 8; c++)
            {
                var sq = Prim(PrimitiveType.Cube, boardRoot.transform,
                    new Vector3(c - 3.5f, -0.06f, r - 3.5f), new Vector3(1f, 0.12f, 1f),
                    (r + c) % 2 == 0 ? lightSq : darkSq, "Square_" + r + "_" + c);
                sq.AddComponent<SquareTag>().Init(r, c);
            }
            if (lastToRow >= 0)
                Prim(PrimitiveType.Cube, boardRoot.transform,
                    new Vector3(lastToCol - 3.5f, 0.005f, lastToRow - 3.5f),
                    new Vector3(0.96f, 0.02f, 0.96f), new Color(0.95f, 0.8f, 0.25f), "Highlight");
            foreach (var u in match.Units) if (u.Alive) BuildPiece(u);
            foreach (var m in highlights)
                Prim(PrimitiveType.Cylinder, boardRoot.transform,
                    new Vector3(m.Col - 3.5f, 0.03f, m.Row - 3.5f), new Vector3(0.55f, 0.03f, 0.55f),
                    m.CaptureId != null ? new Color(0.95f, 0.3f, 0.3f) : new Color(0.3f, 0.85f, 0.95f),
                    "Highlight");
        }

        private void BuildPiece(Unit u)
        {
            // White side white, Black side black. Accent ring in weapon color.
            Color body = u.Side == 0 ? new Color(0.96f, 0.96f, 0.98f) : new Color(0.05f, 0.05f, 0.08f);
            Color accent = Hex(GambitData.Weapon(u.Kind).ColorHex);
            var root = new GameObject("Piece_" + u.Id);
            root.transform.SetParent(boardRoot.transform, false);
            root.transform.localPosition = new Vector3(u.Col - 3.5f, 0f, u.Row - 3.5f);
            root.AddComponent<PieceTag>().Init(u.Id);
            Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 0.05f, 0),
                 new Vector3(0.62f, 0.1f, 0.62f), accent, "Base");
            float h = u.Kind == PieceKind.Pawn ? 0.45f : u.Kind == PieceKind.King ? 0.95f
                    : u.Kind == PieceKind.Queen ? 0.88f : 0.7f;
            Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, h * 0.5f, 0),
                 new Vector3(0.34f, h, 0.34f), body, "Body");
            var headType = u.Kind == PieceKind.Knight ? PrimitiveType.Cube
                         : u.Kind == PieceKind.Rook ? PrimitiveType.Cube : PrimitiveType.Sphere;
            Prim(headType, root.transform, new Vector3(0, h + 0.16f, 0),
                 Vector3.one * 0.34f, body, "Head");
            if (u.Kind == PieceKind.King || u.Kind == PieceKind.Queen)
                Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, h + 0.42f, 0),
                     new Vector3(0.1f, 0.28f, 0.1f), accent, "Crown");
            if (u.Kind == PieceKind.Bishop)
                Prim(PrimitiveType.Capsule, root.transform, new Vector3(0, h + 0.3f, 0),
                     new Vector3(0.18f, 0.3f, 0.18f), accent, "Mitre");
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0, 0.5f, 0); col.size = new Vector3(0.8f, 1.1f, 0.8f);
        }

        private void PositionBoardCamera()
        {
            cam.transform.position = new Vector3(0f, 8.5f, 8.5f);
            cam.transform.rotation = Quaternion.Euler(45f, 180f, 0f);
            cam.fieldOfView = 50f;
        }

        private void Update()
        {
            if (match == null) return;
            if (match.Phase == Phase.Board)
            {
                if (aiTurnPending)
                {
                    aiDelay -= Time.deltaTime;
                    if (aiDelay <= 0f) { aiTurnPending = false; AiMove(); }
                }
                else HandleBoardClick();
            }
            else if (match.Phase == Phase.Duel) UpdateDuel();
            AnimateBoard();
        }

        private void AnimateBoard()
        {
            if (boardRoot == null || !boardRoot.activeSelf) return;
            float t = Time.time;
            foreach (Transform child in boardRoot.transform)
            {
                if (child.name.StartsWith("Piece_"))
                {
                    var tag = child.GetComponent<PieceTag>();
                    bool sel = selected != null && tag != null && tag.UnitId == selected.Id;
                    float baseY = 0f;
                    child.localPosition = new Vector3(child.localPosition.x,
                        baseY + (sel ? 0.16f + Mathf.Sin(t * 5f) * 0.05f
                                     : Mathf.Sin(t * 1.6f + child.localPosition.x) * 0.015f),
                        child.localPosition.z);
                    if (sel) child.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 2.5f) * 12f, 0f);
                    else child.localRotation = Quaternion.identity;
                }
                else if (child.name == "Highlight")
                {
                    float s = 0.55f + Mathf.Sin(t * 4f) * 0.07f;
                    child.localScale = new Vector3(s, 0.03f, s);
                }
            }
        }

        private void HandleBoardClick()
        {
            bool clicked = Input.GetMouseButtonDown(0);
            Vector2 pos = Input.mousePosition;
            if (!clicked && Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            { clicked = true; pos = Input.GetTouch(0).position; }
            if (!clicked) return;
            var ray = cam.ScreenPointToRay(pos);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 100f)) return;
            var pt = hit.collider.GetComponent<PieceTag>();
            var st = hit.collider.GetComponent<SquareTag>();
            if (pt != null)
            {
                var u = match.ById(pt.UnitId);
                if (u != null && u.Side == 0)
                {
                    selected = u; highlights.Clear(); highlights.AddRange(match.LegalMoves(u));
                    status = u.Kind + " selected. " + GambitData.Weapon(u.Kind).Name + "."; PlayTone("select", 660f, 880f, 0.12f, 0.5f);
                    BuildBoard(); return;
                }
                if (u != null && selected != null)
                {
                    foreach (var m in highlights)
                        if (m.CaptureId == u.Id) { Declare(m); return; }
                }
            }
            if (st != null && selected != null)
                foreach (var m in highlights)
                    if (m.Row == st.Row && m.Col == st.Col) { Declare(m); return; }
        }

        private void Declare(Move m)
        {
            var mover = match.ById(m.UnitId);
            aiMovesNext = mover != null && mover.Side == 0;
            lastFromRow = mover.Row; lastFromCol = mover.Col;
            lastToRow = m.Row; lastToCol = m.Col;
            selected = null; highlights.Clear();
            bool duel = match.DeclareMove(m);
            if (duel) StartDuel();
            else
            {
                BuildBoard(); status = match.Log[match.Log.Count - 1];
                aiTurnPending = true; aiDelay = 0.7f;
            }
        }

        private void AiMove()
        {
            var m = match.ChooseAiMove();
            if (m == null) { status = "No legal moves. Victory."; return; }
            bool duel = match.DeclareMove(m.Value);
            if (duel) StartDuel();
            else { BuildBoard(); status = match.Log[match.Log.Count - 1] + " Your move, White."; }
        }

        // ---------- Duel ----------
        private void StartDuel()
        {
            duelAtk = match.ById(match.Pending.Value.UnitId);
            duelDef = match.ById(match.Pending.Value.CaptureId);
            // The player always fights as their own White piece, attacker
            // or defender. (v0.2 handed the player the Black attacker on
            // AI-initiated captures.)
            playerUnit = duelAtk.Side == 0 ? duelAtk : duelDef;
            enemyUnit = duelAtk.Side == 0 ? duelDef : duelAtk;
            int hp; float spd;
            match.DuelStats(playerUnit, out pWeapon, out hp, out spd);
            pMaxHp = pHp = hp; pSpeed = spd; pAmmo = pWeapon.AmmoMax;
            match.DuelStats(enemyUnit, out eWeapon, out hp, out spd);
            eMaxHp = eHp = hp; eSpeed = spd;
            pCooldown = pReload = 0f; eCooldown = 0.9f; eShots = 0; ePause = 0f;
            dashCooldown = dashTime = invulnTime = hitmarkTime = hurtFlash = 0f;
            sinceHurt = 99f; duelIntro = 1.6f; orbRespawn = 0f;
            duelClock = GambitData.DuelSeconds;
            yaw = 0f; pitch = 0f; walkVec = aimVec = Vector2.zero;
            walkFinger = aimFinger = -1; fireHeld = false;
            BuildArena();
            status = "Duel: your " + playerUnit.Kind + " (" + (playerUnit == duelAtk ? "attacker" : "defender, hold the square") + ") vs " + enemyUnit.Kind + ". Shift or DASH to dodge.";
        }

        private void BuildArena()
        {
            DestroyArena();
            if (boardRoot != null) boardRoot.SetActive(false);
            arenaRoot = new GameObject("Arena");
            var floor = new Color(0.1f, 0.12f, 0.24f); var wall = new Color(0.2f, 0.24f, 0.45f);
            Prim(PrimitiveType.Cube, arenaRoot.transform, new Vector3(0, -0.1f, 0),
                 new Vector3(30f, 0.2f, 22f), floor, "Floor");
            Prim(PrimitiveType.Cube, arenaRoot.transform, new Vector3(0, 2f, 11f),
                 new Vector3(30f, 4f, 0.5f), wall, "WallN");
            Prim(PrimitiveType.Cube, arenaRoot.transform, new Vector3(0, 2f, -11f),
                 new Vector3(30f, 4f, 0.5f), wall, "WallS");
            Prim(PrimitiveType.Cube, arenaRoot.transform, new Vector3(15f, 2f, 0),
                 new Vector3(0.5f, 4f, 22f), wall, "WallE");
            Prim(PrimitiveType.Cube, arenaRoot.transform, new Vector3(-15f, 2f, 0),
                 new Vector3(0.5f, 4f, 22f), wall, "WallW");
            foreach (var pp in Pillars)
                Prim(PrimitiveType.Cylinder, arenaRoot.transform, pp,
                    new Vector3(1.2f, 3f, 1.2f), new Color(0.3f, 0.35f, 0.6f), "Pillar");
            playerObj = new GameObject("Player");
            playerObj.transform.SetParent(arenaRoot.transform, false);
            playerObj.transform.localPosition = new Vector3(-8f, 1.6f, 0f);
            enemyObj = BuildDuelist(enemyUnit, new Vector3(8f, 0f, 0f));
            healthOrb = Prim(PrimitiveType.Sphere, arenaRoot.transform, new Vector3(0f, 1.1f, 0f), Vector3.one * 0.55f, new Color(0.25f, 0.95f, 0.45f), "Highlight");
            var oc = healthOrb.GetComponent<Collider>(); if (oc != null) Destroy(oc);
        }

        private GameObject BuildDuelist(Unit u, Vector3 pos)
        {
            Color body = u.Side == 0 ? new Color(0.96f, 0.96f, 0.98f) : new Color(0.05f, 0.05f, 0.08f);
            var root = new GameObject("Duelist_" + u.Id);
            root.transform.SetParent(arenaRoot.transform, false); root.transform.localPosition = pos;
            Prim(PrimitiveType.Capsule, root.transform, new Vector3(0, 0.9f, 0),
                 new Vector3(0.7f, 0.9f, 0.7f), body, "Body");
            Prim(PrimitiveType.Sphere, root.transform, new Vector3(0, 1.95f, 0),
                 Vector3.one * 0.45f, body, "Head");
            Prim(PrimitiveType.Cube, root.transform, new Vector3(0.45f, 1.25f, 0),
                 new Vector3(0.9f, 0.14f, 0.14f), Hex(GambitData.Weapon(u.Kind).ColorHex), "Weapon");
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0, 1f, 0); col.radius = 0.45f; col.height = 2.1f;
            return root;
        }

        private void DestroyArena()
        {
            foreach (var p in projectiles) if (p.Obj != null) Destroy(p.Obj);
            projectiles.Clear();
            if (arenaRoot != null) Destroy(arenaRoot);
            arenaRoot = null;
            if (boardRoot != null) boardRoot.SetActive(true);
        }

        private void UpdateDuel()
        {
            float dt = Time.deltaTime;
            duelClock -= dt;
            ReadTouchSticks();
            // Desktop move/turn
            Vector2 move = walkVec;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
            if (Input.GetKey(KeyCode.Q)) yaw -= 1.8f * dt;
            if (Input.GetKey(KeyCode.E)) yaw += 1.8f * dt;
            yaw += aimVec.x * 2.6f * dt;
            pitch = Mathf.Clamp(pitch + aimVec.y * 1.6f * dt, -0.6f, 0.6f);
            if (Input.GetMouseButton(0) && Input.touchCount == 0)
            {
                yaw += Input.GetAxis("Mouse X") * 0.12f;
                pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 0.08f, -0.6f, 0.6f);
            }
            if (move.magnitude > 1f) move = move.normalized;
            dashCooldown -= dt; invulnTime -= dt; hitmarkTime -= dt; hurtFlash -= dt;
            duelIntro -= dt; sinceHurt += dt;
            if (sinceHurt > 4f && pHp > 0f) pHp = Mathf.Min(pMaxHp, pHp + 6f * dt);
            if ((Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift) || dashQueued)
                && dashCooldown <= 0f)
            {
                dashTime = 0.22f; dashCooldown = 2.2f; invulnTime = 0.28f;
                PlayTone("dash", 300f, 900f, 0.18f, 0.55f);
                Burst(playerObj.transform.localPosition, new Color(0.4f, 0.8f, 1f), 14, 2.2f);
            }
            dashQueued = false;
            Vector3 fwd = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
            Vector3 right = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 dashDir = move.magnitude > 0.1f ? (fwd * move.y + right * move.x).normalized : fwd;
            if (dashTime > 0f) dashTime -= dt;
            Vector3 delta = (fwd * move.y + right * move.x) * pSpeed * dt
                            + (dashTime > 0f ? dashDir * pSpeed * 1.6f * dt : Vector3.zero);
            Vector3 pos = playerObj.transform.localPosition + delta;
            pos.x = Mathf.Clamp(pos.x, -14f, 14f); pos.z = Mathf.Clamp(pos.z, -10f, 10f);
            pos = PushOutOfPillars(pos, 0.55f);
            pos.y = 1.6f; playerObj.transform.localPosition = pos;
            // Health orb: +25, respawns after 12s. Contested center.
            if (healthOrb != null)
            {
                if (orbRespawn > 0f) { orbRespawn -= dt; healthOrb.SetActive(orbRespawn <= 0f); }
                else
                {
                    healthOrb.transform.localPosition = new Vector3(0f, 1.1f + Mathf.Sin(Time.time * 2.4f) * 0.15f, 0f);
                    healthOrb.transform.localScale = Vector3.one * (0.55f + Mathf.Sin(Time.time * 3f) * 0.06f);
                    if (Vector3.Distance(pos, healthOrb.transform.localPosition) < 1.1f && pHp < pMaxHp)
                    {
                        pHp = Mathf.Min(pMaxHp, pHp + 25f); orbRespawn = 12f;
                        healthOrb.SetActive(false); PlayTone("pickup", 520f, 1040f, 0.22f, 0.7f);
                        Burst(pos, new Color(0.3f, 1f, 0.5f), 20, 2.6f);
                    }
                }
            }
            shake = Mathf.Max(0f, shake - dt * 1.6f);
            Vector3 shakeOff = shake > 0f
                ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * shake * 0.12f
                : Vector3.zero;
            cam.transform.position = arenaRoot.transform.TransformPoint(pos) + shakeOff;
            cam.transform.rotation = Quaternion.Euler(-pitch * Mathf.Rad2Deg, 90f - yaw * Mathf.Rad2Deg, 0f);
            cam.fieldOfView = dashTime > 0f ? 78f : 70f;

            pCooldown -= dt; eCooldown -= dt;
            if (pReload > 0f) { pReload -= dt; if (pReload <= 0f) pAmmo = pWeapon.AmmoMax; }
            bool firing = fireHeld || Input.GetKey(KeyCode.Space)
                          || (Input.GetMouseButton(0) && Input.touchCount == 0 && Input.GetKey(KeyCode.LeftShift));
            if (Input.GetKeyDown(KeyCode.R)) StartReload();
            if (firing) TryFirePlayer();

            // Enemy AI: strafe, approach, fire with chapter-scaled weapon.
            Vector3 ep = enemyObj.transform.localPosition;
            Vector3 toPlayer = pos - new Vector3(ep.x, 1.6f, ep.z);
            float dist = toPlayer.magnitude;
            Vector3 eMove = Vector3.zero;
            if (dist > 10f) eMove += toPlayer.normalized;
            else if (dist < 5.5f) eMove -= toPlayer.normalized * 0.8f;
            eMove += new Vector3(Mathf.Sin(Time.time * 1.3f), 0f, Mathf.Cos(Time.time * 1.3f)) * 0.6f;
            ep += eMove.normalized * eSpeed * 0.55f * dt;
            ep.x = Mathf.Clamp(ep.x, -14f, 14f); ep.z = Mathf.Clamp(ep.z, -10f, 10f);
            ep = PushOutOfPillars(ep, 0.6f); ep.y = 0f;
            enemyObj.transform.localPosition = ep;
            enemyObj.transform.rotation = Quaternion.LookRotation(
                new Vector3(toPlayer.x, 0f, toPlayer.z), Vector3.up);
            ePause -= dt;
            if (eCooldown <= 0f && ePause <= 0f && dist < 22f)
            {
                eCooldown = 1f / eWeapon.FireRate;
                // Burst discipline: a breathing pause after each magazine
                // worth of shots, so dodging and cover actually pay off.
                if (++eShots >= Mathf.Max(3, eWeapon.AmmoMax / 2)) { eShots = 0; ePause = 0.85f; }
                for (int i = 0; i < eWeapon.ProjectileCount; i++)
                {
                    Vector3 dir = (pos - (ep + new Vector3(0f, 1.3f, 0f))).normalized;
                    dir += new Vector3(Random.Range(-1f, 1f), Random.Range(-0.4f, 0.4f),
                                       Random.Range(-1f, 1f)) * eWeapon.Spread;
                    SpawnProjectile(ep + new Vector3(0f, 1.3f, 0f), dir.normalized,
                        eWeapon.ProjectileSpeed, eWeapon.Damage, false, Hex(eWeapon.ColorHex));
                }
            }
            UpdateProjectiles(dt);
            if (eHp <= 0f) EndDuel(true, false);
            else if (pHp <= 0f) EndDuel(false, false);
            else if (duelClock <= 0f) EndDuel(false, true); // defender holds
        }

        private static Vector3 PushOutOfPillars(Vector3 pos, float radius)
        {
            foreach (var pil in Pillars)
            {
                var d = new Vector2(pos.x - pil.x, pos.z - pil.z);
                float min = 0.62f + radius;
                if (d.magnitude < min && d.magnitude > 0.001f)
                {
                    d = d.normalized * min;
                    pos.x = pil.x + d.x; pos.z = pil.z + d.y;
                }
            }
            return pos;
        }

        private void StartReload()
        { if (pReload <= 0f && pAmmo < pWeapon.AmmoMax) pReload = pWeapon.ReloadTime; }

        private void TryFirePlayer()
        {
            if (pCooldown > 0f || pReload > 0f) return;
            if (pAmmo <= 0) { StartReload(); return; }
            pAmmo--; pCooldown = 1f / pWeapon.FireRate; PlayTone("fire", 880f, 220f, 0.16f, 0.7f); shake = Mathf.Min(shake + 0.12f, 0.3f);
            Burst(playerObj.transform.localPosition + new Vector3(Mathf.Cos(yaw), -0.15f, -Mathf.Sin(yaw)) * 0.8f,
                  Hex(pWeapon.ColorHex), 6, 1.4f);
            Vector3 origin = playerObj.transform.localPosition + new Vector3(0f, -0.15f, 0f);
            for (int i = 0; i < pWeapon.ProjectileCount; i++)
            {
                Vector3 dir = new Vector3(Mathf.Cos(yaw), Mathf.Tan(pitch), -Mathf.Sin(yaw)).normalized;
                dir += new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f))
                       * pWeapon.Spread;
                SpawnProjectile(origin, dir.normalized, pWeapon.ProjectileSpeed,
                                pWeapon.Damage, true, Hex(pWeapon.ColorHex));
            }
            if (pAmmo <= 0) StartReload();
        }

        private void SpawnProjectile(Vector3 origin, Vector3 dir, float speed,
                                     float damage, bool fromPlayer, Color color)
        {
            var go = Prim(PrimitiveType.Sphere, arenaRoot.transform, origin,
                          Vector3.one * 0.16f, color, "Projectile");
            var col = go.GetComponent<Collider>(); if (col != null) Destroy(col);
            projectiles.Add(new Projectile { Obj = go, Vel = dir * speed,
                Damage = damage, FromPlayer = fromPlayer, Life = 2.5f });
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var p = projectiles[i]; p.Life -= dt;
                p.Obj.transform.localPosition += p.Vel * dt;
                Vector3 pp = p.Obj.transform.localPosition;
                bool dead = p.Life <= 0f || Mathf.Abs(pp.x) > 15f || Mathf.Abs(pp.z) > 11f || pp.y < 0f;
                if (!dead) foreach (var pil in Pillars)
                    if (pp.y < 3f && new Vector2(pp.x - pil.x, pp.z - pil.z).magnitude < 0.62f)
                    { dead = true; Burst(pp, new Color(0.7f, 0.75f, 1f), 8, 1.8f); break; }
                if (!dead && p.FromPlayer)
                {
                    Vector3 ep = enemyObj.transform.localPosition + new Vector3(0f, 1.1f, 0f);
                    if (Vector3.Distance(pp, ep) < 0.75f)
                    {
                        eHp -= p.Damage; dead = true; hitmarkTime = 0.18f;
                        Burst(pp, new Color(1f, 0.55f, 0.2f), 22, 3.2f);
                        PlayTone("hit", 320f, 140f, 0.18f, 0.8f);
                        if (playerUnit.Perks.Contains("vampiric_core"))
                            pHp = Mathf.Min(pMaxHp, pHp + 15f);
                    }
                }
                if (!dead && !p.FromPlayer)
                {
                    if (Vector3.Distance(pp, playerObj.transform.localPosition) < 0.7f)
{ dead = true; if (invulnTime > 0f) { /* dashed through it */ }
  else { pHp -= p.Damage; sinceHurt = 0f; hurtFlash = 0.35f; shake = Mathf.Min(shake + 0.25f, 0.5f); }
                      Burst(pp, new Color(0.4f, 0.7f, 1f), 18, 2.6f);
                      PlayTone("hurt", 200f, 90f, 0.22f, 0.8f); }
                }
                if (dead) { Destroy(p.Obj); projectiles.RemoveAt(i); }
            }
        }

        private void EndDuel(bool playerWins, bool timer)
        {
            bool attackerWins = timer ? false : (playerWins == (duelAtk.Side == 0));
            var victor = match.ResolveDuel(attackerWins, timer);
            PlayTone(victor.Side == 0 ? "victory" : "defeat",
                     victor.Side == 0 ? 523f : 330f, victor.Side == 0 ? 1046f : 165f, 0.4f, 0.7f);
            DestroyArena(); BuildBoard(); PositionBoardCamera();
            status = match.Log[match.Log.Count - 1];
            if (match.Phase == Phase.Perk && victor.Side == 1)
            {
                // AI picks its own perk immediately.
                match.PickPerk(match.BestPerkChoice().Id);
                status += " " + match.Log[match.Log.Count - 1];
                if (aiMovesNext) { aiTurnPending = true; aiDelay = 0.7f; }
                else status += " Your move, White.";
            }
            else if (match.Phase == Phase.Board)
            { if (aiMovesNext) { aiTurnPending = true; aiDelay = 0.7f; } }
        }

        // Touch layout mirrors Polyglot v3.38.2: WALK, AIM beside it,
        // then FIRE and Reload. Rects in GUI space (origin top-left).
        private Rect WalkRect() { float s = Mathf.Min(Screen.width, Screen.height) * 0.34f;
            return new Rect(16f, Screen.height - s - 46f, s, s); }
        private Rect AimRect() { var w = WalkRect();
            return new Rect(w.xMax + 10f, w.y, w.width, w.height); }
        private Rect FireRect() { float w = Screen.width * 0.24f;
            return new Rect(Screen.width - w - 16f, Screen.height - 190f, w, 84f); }
        private Rect ReloadRect() { var f = FireRect();
            return new Rect(f.x, f.yMax + 10f, f.width, 64f); }
        private Rect DashRect() { var f = FireRect();
            return new Rect(f.x - f.width - 10f, f.y, f.width, 84f); }

        private void ReadTouchSticks()
        {
            fireHeld = false;
            bool walkSeen = false, aimSeen = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                Vector2 gui = new Vector2(t.position.x, Screen.height - t.position.y);
                if (FireRect().Contains(gui)) { fireHeld = true; continue; }
                if (ReloadRect().Contains(gui))
                { if (t.phase == TouchPhase.Began) StartReload(); continue; }
                if (DashRect().Contains(gui))
                { if (t.phase == TouchPhase.Began) dashQueued = true; continue; }
                if (WalkRect().Contains(gui) && (walkFinger == -1 || walkFinger == t.fingerId))
                { walkFinger = t.fingerId; walkSeen = true; walkVec = StickVec(WalkRect(), gui); }
                else if (AimRect().Contains(gui) && (aimFinger == -1 || aimFinger == t.fingerId))
                { aimFinger = t.fingerId; aimSeen = true; aimVec = StickVec(AimRect(), gui); }
            }
            if (!walkSeen) { walkFinger = -1; walkVec = Vector2.zero; }
            if (!aimSeen) { aimFinger = -1; aimVec = Vector2.zero; }
        }
        private static Vector2 StickVec(Rect r, Vector2 gui)
        {
            Vector2 v = new Vector2((gui.x - r.center.x) / (r.width * 0.5f),
                                    (r.center.y - gui.y) / (r.height * 0.5f));
            if (v.magnitude < 0.12f) return Vector2.zero;
            return v.magnitude > 1f ? v.normalized : v;
        }

        private void OnGUI()
        {
            if (match == null) return;
            var big = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true };
            var btn = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            GUI.Label(new Rect(16, 10, Screen.width - 32, 64), status, big);
            float mw = 0f, mb = 0f;
            foreach (var u in match.Units) if (u.Alive && u.Kind != PieceKind.King)
            { if (u.Side == 0) mw += GambitData.Value(u.Kind); else mb += GambitData.Value(u.Kind); }
            GUI.Label(new Rect(Screen.width - 330, 120, 314, 30),
                "Material  White " + mw.ToString("0") + "  Black " + mb.ToString("0"), big);
            for (int i = 0; i < GambitData.Campaign.Length; i++)
                if (GUI.Button(new Rect(16 + i * 210, 74, 200, 40),
                               GambitData.Campaign[i].Name.Split(':')[0], btn))
                    NewMatch(i);
            if (GUI.Button(new Rect(16, 120, 200, 40), "Restart match", btn)) NewMatch(chapterIndex);

            if (match.Phase == Phase.Duel)
            {
                GUI.Label(new Rect(16, 170, 520, 90),
                    "You " + duelAtk.Kind + " HP " + Mathf.CeilToInt(Mathf.Max(0f, pHp)) + "/" + (int)pMaxHp
                    + "  Ammo " + pAmmo + (pReload > 0f ? " reloading" : "")
                    + "\nEnemy " + duelDef.Kind + " HP " + Mathf.CeilToInt(Mathf.Max(0f, eHp)) + "/" + (int)eMaxHp
                    + "\nClock " + Mathf.CeilToInt(Mathf.Max(0f, duelClock)) + "s  " + pWeapon.Name
                    + (dashCooldown <= 0f ? "  DASH ready" : ""), big);
                DrawStick(WalkRect(), walkVec, "WALK", new Color(0.15f, 0.45f, 0.95f));
                DrawStick(AimRect(), aimVec, "AIM", new Color(0.95f, 0.65f, 0.15f));
                GUI.Button(FireRect(), "FIRE", btn);
                GUI.Button(ReloadRect(), "Reload", btn);
                GUI.Button(DashRect(), dashCooldown <= 0f ? "DASH" : "dash " + dashCooldown.ToString("0.0"), btn);
                Bar(new Rect(16, 262, 320, 16), Mathf.Max(0f, pHp) / pMaxHp, new Color(0.3f, 0.9f, 0.45f));
                Bar(new Rect(16, 284, 320, 16), Mathf.Max(0f, eHp) / eMaxHp, new Color(0.95f, 0.35f, 0.3f));
                if (pReload > 0f) Bar(new Rect(16, 306, 320, 10), 1f - pReload / pWeapon.ReloadTime, new Color(0.95f, 0.8f, 0.3f));
                if (duelIntro > 0f)
                    GUI.Label(new Rect(Screen.width / 2f - 220, Screen.height * 0.3f, 440, 50),
                        playerUnit.Kind + "  vs  " + enemyUnit.Kind, big);
                if (hurtFlash > 0f)
                    GUI.Label(new Rect(Screen.width / 2f - 60, Screen.height * 0.62f, 120, 40), "HIT", big);
                if (pHp < pMaxHp * 0.3f)
                    GUI.Label(new Rect(16, 326, 320, 30), "LOW HP - orb at center, regen after 4s", big);
                // Crosshair
                GUI.Label(new Rect(Screen.width / 2f - 10, Screen.height / 2f - 14, 20, 28), hitmarkTime > 0f ? "X" : "+", big);
            }
            if (match.Phase == Phase.Perk)
            {
                GUI.Label(new Rect(16, 170, Screen.width - 32, 40),
                    "Pick a perk for your " + match.PerkFor.Kind + ":", big);
                for (int i = 0; i < match.PerkChoices.Count; i++)
                {
                    var perk = match.PerkChoices[i];
                    if (GUI.Button(new Rect(16, 220 + i * 70, 560, 60),
                                   perk.Name + " - " + perk.Description, btn))
                    {
                        match.PickPerk(perk.Id);
                        status = match.Log[match.Log.Count - 1];
                        PlayTone("perk", 659f, 1318f, 0.3f, 0.7f);
                        if (aiMovesNext) { aiTurnPending = true; aiDelay = 0.7f; }
                        else status += " Your move, White.";
                    }
                }
            }
            if (match.Phase == Phase.Over)
                GUI.Label(new Rect(16, 170, Screen.width - 32, 60),
                    match.Winner == 0 ? "VICTORY. The enemy King falls." : "DEFEAT. Your King falls.", big);
        }

        private static void Bar(Rect r, float frac, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.Box(r, "");
            GUI.color = c;
            GUI.Box(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(frac), r.height - 4), "");
            GUI.color = old;
        }

        private void DrawStick(Rect r, Vector2 v, string label, Color knob)
        {
            GUI.Box(r, "");
            float ks = r.width * 0.42f;
            var kr = new Rect(r.center.x + v.x * r.width * 0.28f - ks / 2f,
                              r.center.y - v.y * r.height * 0.28f - ks / 2f, ks, ks);
            var old = GUI.color; GUI.color = knob; GUI.Box(kr, ""); GUI.color = old;
            GUI.Label(new Rect(r.x, r.yMax + 2f, r.width, 24f), label);
        }
    }

    public sealed class PieceTag : MonoBehaviour
    { public string UnitId; public void Init(string id) { UnitId = id; } }
    public sealed class SquareTag : MonoBehaviour
    { public int Row, Col; public void Init(int r, int c) { Row = r; Col = c; } }
}
