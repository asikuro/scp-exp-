using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Il2CppAdminToys;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SCP0682.Client.Mod), "SCP-682", "1.1.0", "SCP-682", null)]
[assembly: MelonID("scpmods.scp682")]
[assembly: MelonGame("Northwood", "SCPSL")]

namespace SCP0682.Client
{
    /// <summary>
    /// Szuka niewidzialnego znacznika z wtyczki serwerowej i pokazuje w jego miejscu model SCP-682.
    /// Znacznik: Scale = (3.0682, stan, wielkosc), stan = 1 + numer ataku + 0.5, gdy postac jest w walce.
    /// F8 pokazuje model lokalnie, bez serwera, i odtwarza po kolei wszystkie ruchy.
    /// </summary>
    public sealed class Mod : MelonMod
    {
        public const float Mark = 3.0682f;
        private static ModelData _data;
        private readonly List<Actor> _actors = new List<Actor>();
        private Actor _preview; private Preview _path;
        private float _next; private bool _keyWorks = true;

        public override void OnInitializeMelon()
        {
            using (Stream s = typeof(Mod).Assembly.GetManifestResourceStream("model.bin")) _data = ModelData.Read(s);
            MelonLogger.Msg("SCP-682: model gotowy, " + _data.Count + " wierzcholkow. F8 w grze = podglad.");
        }

        public override void OnLateUpdate()
        {
            if (_data == null) return;
            if (_keyWorks)
            {
                try { if (Key()) Toggle(); }
                catch (Exception e) { _keyWorks = false; MelonLogger.Warning("SCP-682: klawisz F8 nie dziala (" + e.Message + ")"); }
            }
            if (Time.time >= _next || Time.time < _next - 20f)
            {
                _next = Time.time + 1f;
                try { Search(); } catch (Exception e) { MelonLogger.Error("SCP-682: " + e); _next = Time.time + 15f; }
            }
            float dt = Time.deltaTime;
            for (int i = _actors.Count - 1; i >= 0; i--) if (!Step(_actors[i], dt)) _actors.RemoveAt(i);
            if (_preview != null)
            {
                _path.Step(dt);
                bool alive;
                try { alive = _preview.Show(_path.X, _path.Y, _path.Z, _path.Yaw, Preview.Size, _path.State, dt); }
                catch (Exception e) { MelonLogger.Error("SCP-682: " + e); alive = false; }
                if (!alive) { _preview.Dispose(); _preview = null; }
            }
        }

        private static bool Step(Actor a, float dt)
        {
            bool alive;
            try { alive = a.Follow(dt); } catch (Exception e) { MelonLogger.Error("SCP-682: " + e); alive = false; }
            if (!alive) a.Dispose();
            return alive;
        }

        private void Search()
        {
            Il2CppArrayBase<AdminToyBase> toys = UnityEngine.Object.FindObjectsOfType<AdminToyBase>();
            if (toys == null) return;
            for (int i = 0; i < toys.Length; i++)
            {
                AdminToyBase toy = toys[i]; if (toy == null) continue;
                Vector3 s = toy.Scale;
                if (Math.Abs(s.x - Mark) > 0.0005f || s.z < 0.1f || s.z > 3f) continue;
                int id = toy.GetInstanceID();
                if (_actors.Exists(a => a.Id == id)) continue;
                _actors.Add(new Actor(_data, toy, id));
                MelonLogger.Msg("SCP-682: pokazuje model (" + Actor.Way + ").");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)] private static bool Key() { return Input.GetKeyDown(KeyCode.F8); }

        private void Toggle()
        {
            if (_preview != null) { _preview.Dispose(); _preview = null; MelonLogger.Msg("SCP-682: podglad wylaczony."); return; }
            try
            {
                Camera cam = Camera.main;
                if (cam == null) { MelonLogger.Msg("SCP-682: brak kamery, wejdz najpierw do gry."); return; }
                Vector3 p = cam.transform.position; float yaw = cam.transform.eulerAngles.y, r = yaw * 0.0174532924f, floor = p.y - 1.65f;
                try { floor = Floor(p); } catch (Exception) { }
                _path = new Preview(p.x + (float)Math.Sin(r) * 5f, floor, p.z + (float)Math.Cos(r) * 5f, yaw + 180f);
                _preview = new Actor(_data, null, 0);
                MelonLogger.Msg("SCP-682: podglad 5 m przed kamera (" + Actor.Way + "). F8 wylacza.");
            }
            catch (Exception e) { _preview = null; MelonLogger.Error("SCP-682: podglad: " + e); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static float Floor(Vector3 p)
        {
            RaycastHit hit;
            // start 0.9 m pod kamera, zeby nie trafic we wlasna postac od gory
            return Physics.Raycast(new Vector3(p.x, p.y - 0.9f, p.z), new Vector3(0f, -1f, 0f), out hit, 3f) ? hit.point.y : p.y - 1.65f;
        }
    }

    /// <summary>Pokaz wszystkich ruchow w miejscu, bez serwera.</summary>
    internal sealed class Preview
    {
        public const float Size = 0.65f;
        public float X, Y, Z, Yaw; public float State = 1f;
        private float _t; private int _attack, _done = -1;
        // czas trwania, predkosc (m/s), obrot (stopnie/s), walka, atak (0 = brak, 1 ugryzienie, 2 ogon, 3 ryk)
        private static readonly float[,] Plan = {
            { 3f, 0f, 0f, 0f, 0f }, { 6f, 1.0f, 60f, 0f, 0f }, { 1f, 0f, 0f, 0f, 0f }, { 4f, 0f, 90f, 0f, 0f }, { 4f, 5.2f, 180f, 0f, 0f },
            { 3f, 0f, 0f, 1f, 0f }, { 2.2f, 0f, 0f, 1f, 1f }, { 2.4f, 0f, 0f, 1f, 2f }, { 3.6f, 0f, 0f, 1f, 3f } };

        public Preview(float x, float y, float z, float yaw) { X = x; Y = y; Z = z; Yaw = yaw; }

        public void Step(float dt)
        {
            _t += dt; float t = _t; int i = 0, n = Plan.GetLength(0);
            while (t >= Plan[i, 0]) { t -= Plan[i, 0]; if (++i == n) { i = 0; _t = t; _done = -1; } }
            if (i != _done)
            {
                _done = i; int kind = (int)Plan[i, 4];
                if (kind > 0) do { _attack = _attack >= 60 ? 1 : _attack + 1; } while (_attack % 3 != kind % 3);
            }
            Yaw += Plan[i, 2] * dt; float r = Yaw * 0.0174532924f;
            X += (float)Math.Sin(r) * Plan[i, 1] * dt; Z += (float)Math.Cos(r) * Plan[i, 1] * dt;
            State = 1f + _attack + (Plan[i, 3] > 0f ? 0.5f : 0f);
        }
    }

    internal sealed class Actor
    {
        /// <summary>Jak animowany jest model: przez karte graficzna albo procesor.</summary>
        public static string Way { get { return _cpu ? "procesor" : "karta graficzna"; } }
        private static Mesh _mesh; private static Material[] _materials; private static bool _cpu;
        private Mesh _own; private float[] _pos, _nrm;
        public readonly int Id;
        private readonly ModelData _d; private readonly AdminToyBase _toy; private readonly bool _local; private readonly Animator682 _anim;
        private GameObject _root, _body; private Transform _rootT; private Transform[] _bones;
        private int _hips; private Vector3 _hipsPos;
        private bool _first = true; private float _lx, _lz, _lastYaw; private int _attack;

        public Actor(ModelData d, AdminToyBase toy, int id)
        {
            _d = d; _toy = toy; _local = toy == null; Id = id; _anim = new Animator682(d);
            if (_mesh == null || _materials == null) Build(d);
            try
            {
                _root = new GameObject("SCP-682"); _rootT = _root.transform;
                if (!_cpu)
                {
                    try { Gpu(); }
                    catch (Exception e) { _cpu = true; MelonLogger.Warning("SCP-682: animacja przez procesor (" + e.Message + ")"); if (_body != null) UnityEngine.Object.Destroy(_body); }
                }
                if (_cpu) Cpu();
            }
            catch { Dispose(); throw; }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Gpu()
        {
            _bones = new Transform[_d.Bones.Length];
            for (int i = 0; i < _bones.Length; i++) _bones[i] = new GameObject(_d.Bones[i].Name).transform;
            for (int i = 0; i < _bones.Length; i++)
            {
                ModelData.Bone b = _d.Bones[i];
                _bones[i].SetParent(b.Parent < 0 ? _rootT : _bones[b.Parent], false);
                _bones[i].localPosition = new Vector3(b.Pos[0], b.Pos[1], b.Pos[2]);
                _bones[i].localRotation = new Quaternion(b.Rot[0], b.Rot[1], b.Rot[2], b.Rot[3]);
                if (b.Name == "Hips") { _hips = i; _hipsPos = new Vector3(b.Pos[0], b.Pos[1], b.Pos[2]); }
            }
            _body = new GameObject("Model"); _body.transform.SetParent(_rootT, false);
            SkinnedMeshRenderer r = _body.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = _mesh; r.bones = new Il2CppReferenceArray<Transform>(_bones); r.rootBone = _rootT;
            r.sharedMaterials = new Il2CppReferenceArray<Material>(_materials);
            Way1("granice", () => r.localBounds = Box(), () => r.updateWhenOffscreen = true);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Cpu()
        {
            _own = NewMesh(_d); _pos = new float[_d.Count * 3]; _nrm = new float[_d.Count * 3];
            _body = new GameObject("Model"); _body.transform.SetParent(_rootT, false);
            _body.AddComponent<MeshFilter>().sharedMesh = _own;
            _body.AddComponent<MeshRenderer>().sharedMaterials = new Il2CppReferenceArray<Material>(_materials);
        }

        /// <summary>Idzie za znacznikiem z serwera.</summary>
        public bool Follow(float dt)
        {
            if (_toy == null) return false;
            Transform t = _toy.transform; Vector3 p = t.position, s = _toy.Scale;
            return Show(p.x, p.y, p.z, t.eulerAngles.y, s.z, s.y, dt);
        }

        public bool Show(float x, float y, float z, float yaw, float size, float state, float dt)
        {
            if (_root == null) return false;
            float half = yaw * 0.00872664626f;
            _rootT.SetPositionAndRotation(new Vector3(x, y, z), new Quaternion(0f, (float)Math.Sin(half), 0f, (float)Math.Cos(half)));
            _rootT.localScale = new Vector3(size, size, size);
            state += 0.01f; int attack = (int)state;
            if (_first) { _first = false; _lx = x; _lz = z; _lastYaw = yaw; _attack = attack; }
            if (dt <= 0f) return true;
            float vx = (x - _lx) / dt / size, vz = (z - _lz) / dt / size, turn = (yaw - _lastYaw) % 360f;
            _lx = x; _lz = z; _lastYaw = yaw;
            if (turn > 180f) turn -= 360f; else if (turn < -180f) turn += 360f;
            float c = (float)Math.Cos(half * 2f), n = (float)Math.Sin(half * 2f);
            if (attack != _attack) { _attack = attack; if (attack > 1) _anim.Attack(attack - 1); }
            _anim.Step(dt, vx * c - vz * n, vx * n + vz * c, turn / dt, state - attack > 0.4f);
            if (_own != null)
            {
                _anim.Skin(_pos, _nrm);
                _own.vertices = Il2Cpp<Vector3>(Bytes(_pos), _d.Count); _own.normals = Il2Cpp<Vector3>(Bytes(_nrm), _d.Count);
                return true;
            }
            float[] q = _anim.Rot;
            for (int i = 0; i < _bones.Length; i++) _bones[i].localRotation = new Quaternion(q[i * 4], q[i * 4 + 1], q[i * 4 + 2], q[i * 4 + 3]);
            _bones[_hips].localPosition = new Vector3(_hipsPos.x + _anim.Hips[0], _hipsPos.y + _anim.Hips[1], _hipsPos.z + _anim.Hips[2]);
            return true;
        }

        public void Dispose()
        {
            try { if (_root != null) UnityEngine.Object.Destroy(_root); if (_own != null) UnityEngine.Object.Destroy(_own); } catch (Exception) { }
            _root = null; _own = null;
        }

        // ------------------------------------------------------------------ budowa modelu

        /// <summary>
        /// Klient gry ma wyciete czesc funkcji Unity. Kazda proba stoi w osobnej metodzie,
        /// wiec brak jednej funkcji nie zatrzymuje moda, tylko wlacza nastepny sposob.
        /// </summary>
        private static bool Way1(string what, params Action[] ways)
        {
            string why = "";
            for (int i = 0; i < ways.Length; i++)
            {
                try { ways[i](); if (i > 0) MelonLogger.Msg("SCP-682: " + what + ", sposob " + (i + 1) + "."); return true; }
                catch (Exception e) { why = e.GetType().Name + ": " + e.Message; }
            }
            MelonLogger.Warning("SCP-682: " + what + " nie dziala (" + why + ")");
            return false;
        }

        private static void Build(ModelData d)
        {
            Mesh mesh = NewMesh(d);
            if (!_cpu && !Way1("kosci", () => Bones(mesh, d))) _cpu = true;

            Texture2D[] tex = new Texture2D[d.Textures.Length];
            for (int i = 0; i < tex.Length; i++)
            {
                int k = i; ModelData.Tex t = d.Textures[i];
                Way1("tekstura", () => tex[k] = Raw(t), () => tex[k] = Jpg(t), () => tex[k] = Pixels(t));
            }
            Shader shader = Shader.Find("HDRP/Lit");
            if (shader == null) shader = Shader.Find("HDRP/Unlit");
            if (shader == null) throw new InvalidOperationException("Brak shadera HDRP/Lit.");
            Material[] mats = new Material[d.Mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                ModelData.Mat a = d.Mats[i]; Material m = new Material(shader); m.name = a.Name; m.hideFlags = HideFlags.DontUnloadUnusedAsset;
                Texture2D t = a.Texture >= 0 ? tex[a.Texture] : null;
                Color c = t != null ? new Color(1f, 1f, 1f, 1f) : a.Texture >= 0 ? new Color(0.05f, 0.05f, 0.06f, 1f) : new Color(a.R, a.G, a.B, 1f);
                m.SetColor("_BaseColor", c); m.SetColor("_UnlitColor", c);
                if (t != null) { m.SetTexture("_BaseColorMap", t); m.SetTexture("_UnlitColorMap", t); }
                m.SetFloat("_Metallic", a.Metal); m.SetFloat("_Smoothness", a.Smooth);
                mats[i] = m;
            }
            _materials = mats; _mesh = mesh;
        }

        private static void Bones(Mesh mesh, ModelData d)
        {
            // uklad pamieci BoneWeight: 4 x float, 4 x int
            byte[] w = new byte[d.Count * 32]; int[] ix = new int[4];
            for (int i = 0; i < d.Count; i++)
            {
                Buffer.BlockCopy(d.Weight, i * 16, w, i * 32, 16);
                for (int k = 0; k < 4; k++) ix[k] = d.Joint[i * 4 + k];
                Buffer.BlockCopy(ix, 0, w, i * 32 + 16, 16);
            }
            // Matrix4x4 lezy w pamieci kolumnami
            float[] bind = new float[d.Bones.Length * 16];
            for (int i = 0; i < d.Bones.Length; i++) for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++) bind[i * 16 + c * 4 + r] = d.Bones[i].Bind[r * 4 + c];
            mesh.boneWeights = Il2Cpp<BoneWeight>(w, d.Count);
            mesh.bindposes = Il2Cpp<Matrix4x4>(Bytes(bind), d.Bones.Length);
        }

        private static Mesh NewMesh(ModelData d)
        {
            Mesh mesh = new Mesh(); mesh.name = "SCP-682"; mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.vertices = Il2Cpp<Vector3>(Bytes(d.Position), d.Count);
            mesh.normals = Il2Cpp<Vector3>(Bytes(d.Normal), d.Count);
            mesh.uv = Il2Cpp<Vector2>(Bytes(d.Uv), d.Count);
            // model ma mniej niz 65 535 wierzcholkow, wiec wystarczy najprostsza siatka
            bool ok = d.Mats.Length == 1
                ? Way1("trojkaty", () => mesh.triangles = new Il2CppStructArray<int>(d.Mats[0].Triangles), () => Triangles(mesh, d), () => TriangleLists(mesh, d))
                : Way1("trojkaty", () => Triangles(mesh, d), () => TriangleLists(mesh, d));
            if (!ok) throw new InvalidOperationException("Nie moge zbudowac siatki.");
            Way1("granice siatki", () => mesh.bounds = Box(), () => mesh.RecalculateBounds());
            return mesh;
        }
        private static void Triangles(Mesh mesh, ModelData d)
        {
            mesh.subMeshCount = d.Mats.Length;
            for (int i = 0; i < d.Mats.Length; i++) mesh.SetTriangles(new Il2CppStructArray<int>(d.Mats[i].Triangles), i);
        }
        private static void TriangleLists(Mesh mesh, ModelData d)
        {
            mesh.subMeshCount = d.Mats.Length;
            for (int i = 0; i < d.Mats.Length; i++)
            {
                Il2CppSystem.Collections.Generic.List<int> list = new Il2CppSystem.Collections.Generic.List<int>();
                foreach (int t in d.Mats[i].Triangles) list.Add(t);
                mesh.SetTriangles(list, i);
            }
        }
        private static Bounds Box() { return new Bounds(new Vector3(0f, 1f, -1f), new Vector3(18f, 8f, 20f)); }
        private static byte[] Bytes(float[] a) { byte[] b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }

        /// <summary>Kopiuje surowe dane do tablicy IL2CPP (dane zaczynaja sie po 4 wskaznikach naglowka).</summary>
        private static Il2CppStructArray<T> Il2Cpp<T>(byte[] data, int count) where T : unmanaged
        {
            Il2CppStructArray<T> a = new Il2CppStructArray<T>((long)count);
            Marshal.Copy(data, 0, IntPtr.Add(a.Pointer, 4 * IntPtr.Size), data.Length);
            return a;
        }

        private static Texture2D Raw(ModelData.Tex d)
        {
            Texture2D t = new Texture2D(d.Width, d.Height, TextureFormat.DXT1, false); t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            t.LoadRawTextureData(Il2Cpp<byte>(d.Dxt1, d.Dxt1.Length)); t.Apply(false, true);
            return t;
        }
        private static Texture2D Jpg(ModelData.Tex d)
        {
            Texture2D t = new Texture2D(2, 2); t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (!ImageConversion.LoadImage(t, Il2Cpp<byte>(d.Jpg, d.Jpg.Length))) throw new InvalidOperationException("LoadImage");
            return t;
        }
        private static Texture2D Pixels(ModelData.Tex d)
        {
            Texture2D t = new Texture2D(d.Width, d.Height); t.hideFlags = HideFlags.DontUnloadUnusedAsset;
            t.SetPixels32(Il2Cpp<Color32>(ModelData.Rgba(d), d.Width * d.Height)); t.Apply();
            return t;
        }
    }
}
