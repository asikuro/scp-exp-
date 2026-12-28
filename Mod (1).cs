using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Il2CppAdminToys;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(SCP0966.Client.Mod), "SCP-966", "1.0.0", "SCP-966", null)]
[assembly: MelonGame("Northwood", "SCPSL")]

namespace SCP0966.Client
{
    /// <summary>
    /// Szuka niewidzialnego znacznika z wtyczki serwerowej i pokazuje w jego miejscu model SCP-966.
    /// Znacznik: Scale = (3.0966, stan, 3.0966), stan = 1 + numer ataku + 0.5, gdy postac jest w walce.
    /// </summary>
    public sealed class Mod : MelonMod
    {
        public const float Mark = 3.0966f;
        private static ModelData _data;
        private readonly List<Actor> _actors = new List<Actor>();
        private float _next;

        public override void OnInitializeMelon()
        {
            using (Stream s = typeof(Mod).Assembly.GetManifestResourceStream("model.bin")) _data = ModelData.Read(s);
            MelonLogger.Msg("SCP-966: model gotowy, " + _data.Count + " wierzcholkow.");
        }

        public override void OnLateUpdate()
        {
            if (_data == null) return;
            if (Time.time >= _next || Time.time < _next - 5f)
            {
                _next = Time.time + 1f;
                try { Search(); } catch (Exception e) { MelonLogger.Error("SCP-966: " + e); _next = Time.time + 15f; }
            }
            for (int i = _actors.Count - 1; i >= 0; i--)
            {
                bool alive;
                try { alive = _actors[i].Update(); } catch (Exception e) { MelonLogger.Error("SCP-966: " + e); alive = false; }
                if (!alive) { _actors[i].Dispose(); _actors.RemoveAt(i); }
            }
        }

        private void Search()
        {
            foreach (PrimitiveObjectToy toy in UnityEngine.Object.FindObjectsOfType<PrimitiveObjectToy>())
            {
                Vector3 s = toy.Scale;
                if (Math.Abs(s.x - Mark) > 0.0005f || Math.Abs(s.z - Mark) > 0.0005f) continue;
                int id = toy.GetInstanceID();
                if (_actors.Exists(a => a.Id == id)) continue;
                _actors.Add(new Actor(_data, toy, id));
                MelonLogger.Msg("SCP-966: pokazuje model.");
            }
        }
    }

    internal sealed class Actor
    {
        private static Mesh _mesh; private static Material[] _materials; private static bool _cpu;
        private readonly Mesh _own; private readonly float[] _pos, _nrm;
        public readonly int Id;
        private readonly ModelData _d; private readonly PrimitiveObjectToy _toy; private readonly Animator966 _anim;
        private readonly GameObject _root; private readonly Transform _rootT; private readonly Transform[] _bones;
        private readonly int _hips; private readonly Vector3 _hipsPos;
        private Vector3 _last; private int _attack;

        public Actor(ModelData d, PrimitiveObjectToy toy, int id)
        {
            _d = d; _toy = toy; Id = id; _anim = new Animator966(d);
            if (_mesh == null) Build(d);
            _root = new GameObject("SCP-966"); _rootT = _root.transform;
            _bones = new Transform[d.Bones.Length];
            for (int i = 0; i < _bones.Length; i++) _bones[i] = new GameObject(d.Bones[i].Name).transform;
            for (int i = 0; i < _bones.Length; i++)
            {
                ModelData.Bone b = d.Bones[i];
                _bones[i].SetParent(b.Parent < 0 ? _rootT : _bones[b.Parent], false);
                _bones[i].localPosition = new Vector3(b.Pos[0], b.Pos[1], b.Pos[2]);
                _bones[i].localRotation = new Quaternion(b.Rot[0], b.Rot[1], b.Rot[2], b.Rot[3]);
                if (b.Name == "Hips") { _hips = i; _hipsPos = _bones[i].localPosition; }
            }
            GameObject body = new GameObject("Model"); body.transform.SetParent(_rootT, false);
            if (_cpu)
            {
                _own = NewMesh(d); _pos = new float[d.Count * 3]; _nrm = new float[d.Count * 3];
                body.AddComponent<MeshFilter>().sharedMesh = _own;
                body.AddComponent<MeshRenderer>().sharedMaterials = new Il2CppReferenceArray<Material>(_materials);
            }
            else
            {
                SkinnedMeshRenderer r = body.AddComponent<SkinnedMeshRenderer>();
                r.sharedMesh = _mesh; r.bones = new Il2CppReferenceArray<Transform>(_bones); r.rootBone = _rootT;
                r.sharedMaterials = new Il2CppReferenceArray<Material>(_materials);
                r.localBounds = Box();
            }
            _last = toy.transform.position; _attack = (int)(toy.Scale.y + 0.01f);
        }

        public bool Update()
        {
            if (_toy == null || _root == null) return false;
            float dt = Time.deltaTime;
            Transform t = _toy.transform;
            Vector3 pos = t.position;
            _rootT.SetPositionAndRotation(pos, t.rotation);
            if (dt <= 0f) return true;
            Vector3 v = _rootT.InverseTransformDirection(new Vector3((pos.x - _last.x) / dt, 0f, (pos.z - _last.z) / dt));
            _last = pos;
            float state = _toy.Scale.y + 0.01f; int attack = (int)state;
            if (attack != _attack) { _attack = attack; _anim.Attack(attack - 1); }
            _anim.Step(dt, v.x, v.z, state - attack > 0.4f);
            if (_cpu)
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

        public void Dispose() { if (_root != null) UnityEngine.Object.Destroy(_root); if (_own != null) UnityEngine.Object.Destroy(_own); }

        private static void Build(ModelData d)
        {
            Mesh mesh = NewMesh(d);
            try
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
            catch (Exception e) { _cpu = true; MelonLogger.Warning("SCP-966: animacja liczona przez procesor (" + e.Message + ")"); }

            Texture2D[] tex = new Texture2D[d.Textures.Length];
            for (int i = 0; i < tex.Length; i++) tex[i] = Load(d.Textures[i], i);
            Shader shader = Shader.Find("HDRP/Lit");
            if (shader == null) throw new InvalidOperationException("Brak shadera HDRP/Lit.");
            Material[] mats = new Material[d.Mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                ModelData.Mat a = d.Mats[i]; Material m = new Material(shader); m.name = a.Name; m.hideFlags = HideFlags.DontUnloadUnusedAsset;
                Texture2D t = a.Texture >= 0 ? tex[a.Texture] : null;
                m.SetColor("_BaseColor", t != null ? new Color(1f, 1f, 1f, 1f) : a.Texture >= 0 ? new Color(0.45f, 0.44f, 0.45f, 1f) : new Color(a.R, a.G, a.B, 1f));
                if (t != null) m.SetTexture("_BaseColorMap", t);
                m.SetFloat("_Metallic", a.Metal); m.SetFloat("_Smoothness", a.Smooth);
                if (a.Glow) m.SetColor("_EmissiveColor", new Color(6f, 0.4f, 0.2f, 1f));
                mats[i] = m;
            }
            _materials = mats; _mesh = mesh;
        }

        private static Mesh NewMesh(ModelData d)
        {
            Mesh mesh = new Mesh(); mesh.name = "SCP-966"; mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            mesh.vertices = Il2Cpp<Vector3>(Bytes(d.Position), d.Count); mesh.normals = Il2Cpp<Vector3>(Bytes(d.Normal), d.Count); mesh.uv = Il2Cpp<Vector2>(Bytes(d.Uv), d.Count);
            mesh.subMeshCount = d.Mats.Length;
            for (int i = 0; i < d.Mats.Length; i++) mesh.SetTriangles(new Il2CppStructArray<int>(d.Mats[i].Triangles), i);
            mesh.bounds = Box();
            return mesh;
        }
        private static Bounds Box() { return new Bounds(new Vector3(0f, 1f, 0f), new Vector3(5f, 5f, 5f)); }
        private static byte[] Bytes(float[] a) { byte[] b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }

        /// <summary>Kopiuje surowe dane do tablicy IL2CPP (dane zaczynaja sie po 4 wskaznikach naglowka).</summary>
        private static Il2CppStructArray<T> Il2Cpp<T>(byte[] data, int count) where T : unmanaged
        {
            Il2CppStructArray<T> a = new Il2CppStructArray<T>((long)count);
            Marshal.Copy(data, 0, IntPtr.Add(a.Pointer, 4 * IntPtr.Size), data.Length);
            return a;
        }

        private static Texture2D Load(ModelData.Tex d, int index)
        {
            try
            {
                Texture2D t = new Texture2D(d.Width, d.Height, TextureFormat.DXT1, false);
                t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                t.LoadRawTextureData(new Il2CppStructArray<byte>(d.Dxt1)); t.Apply(false, true);
                return t;
            }
            catch (Exception e) { MelonLogger.Warning("SCP-966: tekstura " + index + ", druga metoda (" + e.Message + ")"); }
            try
            {
                Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                t.hideFlags = HideFlags.DontUnloadUnusedAsset;
                if (ImageConversion.LoadImage(t, new Il2CppStructArray<byte>(d.Jpg))) return t;
            }
            catch (Exception e) { MelonLogger.Error("SCP-966: tekstura " + index + " nie dziala: " + e.Message); }
            return null;
        }
    }
}
