using System;
using System.IO;
using System.Text;

namespace SCP0682.Client
{
    /// <summary>Dane z model.bin (SCP-682-SL): zwykle tablice, bez typow gry.</summary>
    public sealed class ModelData
    {
        public sealed class Bone { public string Name; public int Parent; public float[] Pos, Rot, Bind; }
        public sealed class Mat { public string Name; public int Texture; public float R, G, B, Metal, Smooth; public bool Glow; public int[] Triangles; }
        public sealed class Tex { public int Width, Height; public byte[] Dxt1, Jpg; }
        public sealed class Clip { public string Name; public float Length; public int Frames; public short[] Rot; public float[] Hips; }

        public int Count;
        public float[] Position, Normal, Uv, Weight;
        public byte[] Joint;
        public Bone[] Bones; public Mat[] Mats; public Tex[] Textures; public Clip[] Clips;

        public static ModelData Read(Stream stream)
        {
            using (BinaryReader r = new BinaryReader(stream))
            {
                if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "ABL1") throw new InvalidDataException("Zly plik modelu.");
                ModelData m = new ModelData { Count = r.ReadInt32() };
                m.Position = Floats(r, m.Count * 3); m.Normal = Floats(r, m.Count * 3); m.Uv = Floats(r, m.Count * 2); m.Weight = Floats(r, m.Count * 4);
                m.Joint = r.ReadBytes(m.Count * 4);
                m.Bones = new Bone[r.ReadInt32()];
                for (int i = 0; i < m.Bones.Length; i++) m.Bones[i] = new Bone { Name = Text(r), Parent = r.ReadInt32(), Pos = Floats(r, 3), Rot = Floats(r, 4), Bind = Floats(r, 16) };
                m.Mats = new Mat[r.ReadInt32()];
                for (int i = 0; i < m.Mats.Length; i++)
                {
                    Mat a = m.Mats[i] = new Mat { Name = Text(r), Texture = r.ReadInt32(), R = r.ReadSingle(), G = r.ReadSingle(), B = r.ReadSingle(), Metal = r.ReadSingle(), Smooth = r.ReadSingle(), Glow = r.ReadInt32() == 1 };
                    a.Triangles = new int[r.ReadInt32()];
                    Buffer.BlockCopy(r.ReadBytes(a.Triangles.Length * 4), 0, a.Triangles, 0, a.Triangles.Length * 4);
                }
                m.Textures = new Tex[r.ReadInt32()];
                for (int i = 0; i < m.Textures.Length; i++) m.Textures[i] = new Tex { Width = r.ReadInt32(), Height = r.ReadInt32(), Dxt1 = r.ReadBytes(r.ReadInt32()), Jpg = r.ReadBytes(r.ReadInt32()) };
                m.Clips = new Clip[r.ReadInt32()];
                for (int i = 0; i < m.Clips.Length; i++)
                {
                    Clip c = m.Clips[i] = new Clip { Name = Text(r), Length = r.ReadSingle(), Frames = r.ReadInt32() };
                    int n = m.Bones.Length * 4; c.Rot = new short[c.Frames * n]; c.Hips = new float[c.Frames * 3];
                    for (int f = 0; f < c.Frames; f++) { Buffer.BlockCopy(r.ReadBytes(n * 2), 0, c.Rot, f * n * 2, n * 2); for (int k = 0; k < 3; k++) c.Hips[f * 3 + k] = r.ReadSingle(); }
                }
                return m;
            }
        }
        /// <summary>Rozpakowuje DXT1 do RGBA (sposob zapasowy).</summary>
        public static byte[] Rgba(Tex d)
        {
            byte[] o = new byte[d.Width * d.Height * 4], s = d.Dxt1; int[] c = new int[12];
            for (int by = 0, p = 0; by < d.Height; by += 4) for (int bx = 0; bx < d.Width; bx += 4, p += 8)
            {
                int a = s[p] | s[p + 1] << 8, b = s[p + 2] | s[p + 3] << 8;
                for (int k = 0; k < 2; k++) { int v = k == 0 ? a : b; c[k * 3] = (v >> 11) * 255 / 31; c[k * 3 + 1] = (v >> 5 & 63) * 255 / 63; c[k * 3 + 2] = (v & 31) * 255 / 31; }
                for (int k = 0; k < 3; k++) { c[6 + k] = a > b ? (2 * c[k] + c[3 + k]) / 3 : (c[k] + c[3 + k]) / 2; c[9 + k] = a > b ? (c[k] + 2 * c[3 + k]) / 3 : 0; }
                for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
                {
                    int i = (s[p + 4 + y] >> (x * 2) & 3) * 3, q = ((by + y) * d.Width + bx + x) * 4;
                    o[q] = (byte)c[i]; o[q + 1] = (byte)c[i + 1]; o[q + 2] = (byte)c[i + 2]; o[q + 3] = 255;
                }
            }
            return o;
        }
        private static float[] Floats(BinaryReader r, int n) { float[] a = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; }
        private static string Text(BinaryReader r) { return Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())); }
    }

    /// <summary>Miesza klipy: 8 kierunkow chodu (360 stopni), galop, obrot w miejscu, postawe bojowa, ugryzienie, ogon i ryk.</summary>
    public sealed class Animator682
    {
        private const int Idle = 0, Walk = 1, Sprint = 9, Combat = 10, Slash1 = 11, Turn = 14;
        private const float TurnCycle = 50f;   // stopni obrotu na jeden cykl krokow
        private readonly ModelData _m;
        public readonly float[] Rot;     // x,y,z,w dla kazdej kosci, lokalnie
        public readonly float[] Hips = new float[3];
        private float _total, _walk, _sprint, _combat, _clock, _cycle, _vx, _vz, _dx, _dz = 1f, _slashTime = -1f;
        private int _slash = Slash1, _turnClip = Turn;
        private float _turn, _turnPhase, _rate;

        public Animator682(ModelData m) { _m = m; Rot = new float[m.Bones.Length * 4]; }

        /// <param name="number">Numer ataku z serwera: reszta z dzielenia przez 3: 1 = ugryzienie, 2 = ogon, 0 = ryk.</param>
        public void Attack(int number) { _slash = Slash1 + (number + 2) % 3; _slashTime = 0f; }

        /// <summary>vx, vz: predkosc wzgledem przodu postaci w skali modelu (m/s), rate: obrot (stopnie/s, dodatni w prawo).</summary>
        public void Step(float dt, float vx, float vz, float rate, bool combat)
        {
            float k = 1f - (float)Math.Exp(-dt * 10f);
            if (vx * vx + vz * vz > 900f) { vx = 0f; vz = 0f; } // teleport
            _vx += (vx - _vx) * k; _vz += (vz - _vz) * k;
            float speed = (float)Math.Sqrt(_vx * _vx + _vz * _vz);
            if (speed > 0.1f) { _dx = _vx / speed; _dz = _vz / speed; }
            _walk += (Clamp(speed / 1.1f) - _walk) * k;
            _sprint += (Clamp((speed - 3.8f) / 1.8f) * Math.Max(0f, _dz) - _sprint) * k;
            _combat += ((combat ? 1f : 0f) - _combat) * k;
            _clock += dt;
            // dlugosc cyklu: chod 1,80 m (na boki 0,99 m), galop 3,88 m, wiec lapy sie nie slizgaja
            float step = 1.797f * (1f - 0.45f * Math.Abs(_dx));
            _cycle = (_cycle + speed * dt / (step + (3.875f - step) * _sprint)) % 1f;
            if (Math.Abs(rate) > 720f) rate = 0f;
            _rate += (rate - _rate) * k;
            if (Math.Abs(_rate) > 3f) _turnClip = _rate > 0f ? Turn : Turn + 1;
            _turn += (Clamp((Math.Abs(_rate) - 4f) / 20f) - _turn) * k;
            _turnPhase = (_turnPhase + Math.Abs(_rate) * dt / TurnCycle) % 1f;
            float w = 0f;
            if (_slashTime >= 0f)
            {
                _slashTime += dt;
                float len = _m.Clips[_slash].Length;
                if (_slashTime >= len) _slashTime = -1f; else w = Math.Min(1f, Math.Min(_slashTime / 0.12f, (len - _slashTime) / 0.15f));
            }
            Mix(_walk, _sprint, _combat, _turn, _turnClip, _turnPhase, _dx, _dz, _cycle, _clock, _slash, Math.Max(0f, _slashTime), w);
        }

        public void Mix(float walk, float sprint, float combat, float turn, int turnClip, float turnPhase, float dx, float dz, float cycle, float clock, int slashClip, float slashTime, float slash)
        {
            Array.Clear(Rot, 0, Rot.Length); Hips[0] = Hips[1] = Hips[2] = 0f; _total = 0f;
            float rest = 1f - slash, sector = (float)(Math.Atan2(dx, dz) / Math.PI * 4.0);
            if (sector < 0f) sector += 8f;
            int i = (int)sector; float f = sector - i;
            Add(Idle, clock / _m.Clips[Idle].Length % 1f, rest * (1f - walk) * (1f - turn) * (1f - combat));
            Add(Combat, clock / _m.Clips[Combat].Length % 1f, rest * (1f - walk) * (1f - turn) * combat);
            Add(turnClip, turnPhase, rest * (1f - walk) * turn);
            Add(Walk + i % 8, cycle, rest * walk * (1f - sprint) * (1f - f));
            Add(Walk + (i + 1) % 8, cycle, rest * walk * (1f - sprint) * f);
            Add(Sprint, cycle, rest * walk * sprint);
            Add(slashClip, slashTime / _m.Clips[slashClip].Length, slash);
            for (int b = 0; b < Rot.Length; b += 4)
            {
                float n = (float)Math.Sqrt(Rot[b] * Rot[b] + Rot[b + 1] * Rot[b + 1] + Rot[b + 2] * Rot[b + 2] + Rot[b + 3] * Rot[b + 3]);
                if (n < 1e-6f) { Rot[b + 3] = 1f; continue; }
                Rot[b] /= n; Rot[b + 1] /= n; Rot[b + 2] /= n; Rot[b + 3] /= n;
            }
            if (_total > 0f) for (int k = 0; k < 3; k++) Hips[k] /= _total;
        }

        private void Add(int index, float phase, float weight)
        {
            if (weight <= 0.0005f) return;
            ModelData.Clip c = _m.Clips[index];
            float at = Clamp(phase) * (c.Frames - 1); int a = Math.Min((int)at, c.Frames - 2); float u = at - a;
            int p = a * Rot.Length, n = p + Rot.Length;
            for (int b = 0; b < Rot.Length; b += 4)
            {
                float x = Get(c, p + b, n + b, u), y = Get(c, p + b + 1, n + b + 1, u), z = Get(c, p + b + 2, n + b + 2, u), w = Get(c, p + b + 3, n + b + 3, u);
                float s = Rot[b] * x + Rot[b + 1] * y + Rot[b + 2] * z + Rot[b + 3] * w < 0f ? -weight : weight;
                Rot[b] += x * s; Rot[b + 1] += y * s; Rot[b + 2] += z * s; Rot[b + 3] += w * s;
            }
            for (int k = 0; k < 3; k++) Hips[k] += (c.Hips[a * 3 + k] + (c.Hips[a * 3 + 3 + k] - c.Hips[a * 3 + k]) * u) * weight;
            _total += weight;
        }
        /// <summary>Liczy siatke bez karty graficznej: pozycje i normalne w ukladzie postaci (droga zapasowa).</summary>
        public void Skin(float[] pos, float[] nrm)
        {
            int n = _m.Bones.Length;
            if (_world == null) { _world = new float[n * 12]; _skin = new float[n * 12]; }
            for (int b = 0; b < n; b++)
            {
                ModelData.Bone o = _m.Bones[b]; int q = b * 4, w = b * 12;
                float x = Rot[q], y = Rot[q + 1], z = Rot[q + 2], c = Rot[q + 3];
                float a0 = 1 - 2 * (y * y + z * z), a1 = 2 * (x * y - z * c), a2 = 2 * (x * z + y * c), a3 = o.Pos[0] + (o.Name == "Hips" ? Hips[0] : 0f);
                float b0 = 2 * (x * y + z * c), b1 = 1 - 2 * (x * x + z * z), b2 = 2 * (y * z - x * c), b3 = o.Pos[1] + (o.Name == "Hips" ? Hips[1] : 0f);
                float c0 = 2 * (x * z - y * c), c1 = 2 * (y * z + x * c), c2 = 1 - 2 * (x * x + y * y), c3 = o.Pos[2] + (o.Name == "Hips" ? Hips[2] : 0f);
                for (int k = 0; k < 3; k++)
                {
                    float p0 = k == 0 ? 1 : 0, p1 = k == 1 ? 1 : 0, p2 = k == 2 ? 1 : 0, p3 = 0;
                    if (o.Parent >= 0) { int p = o.Parent * 12 + k * 4; p0 = _world[p]; p1 = _world[p + 1]; p2 = _world[p + 2]; p3 = _world[p + 3]; }
                    float m0 = p0 * a0 + p1 * b0 + p2 * c0, m1 = p0 * a1 + p1 * b1 + p2 * c1, m2 = p0 * a2 + p1 * b2 + p2 * c2, m3 = p0 * a3 + p1 * b3 + p2 * c3 + p3;
                    int d = w + k * 4; _world[d] = m0; _world[d + 1] = m1; _world[d + 2] = m2; _world[d + 3] = m3;
                    float[] i = o.Bind;
                    _skin[d] = m0 * i[0] + m1 * i[4] + m2 * i[8]; _skin[d + 1] = m0 * i[1] + m1 * i[5] + m2 * i[9]; _skin[d + 2] = m0 * i[2] + m1 * i[6] + m2 * i[10];
                    _skin[d + 3] = m0 * i[3] + m1 * i[7] + m2 * i[11] + m3;
                }
            }
            for (int v = 0; v < _m.Count; v++)
            {
                int t = v * 3; float x = _m.Position[t], y = _m.Position[t + 1], z = _m.Position[t + 2], nx = _m.Normal[t], ny = _m.Normal[t + 1], nz = _m.Normal[t + 2];
                for (int k = 0; k < 3; k++)
                {
                    float r = 0f, h = 0f;
                    for (int j = 0; j < 4; j++)
                    {
                        float g = _m.Weight[v * 4 + j]; if (g <= 0f) continue;
                        int d = _m.Joint[v * 4 + j] * 12 + k * 4;
                        r += g * (_skin[d] * x + _skin[d + 1] * y + _skin[d + 2] * z + _skin[d + 3]); h += g * (_skin[d] * nx + _skin[d + 1] * ny + _skin[d + 2] * nz);
                    }
                    pos[t + k] = r; nrm[t + k] = h;
                }
            }
        }
        private float[] _world, _skin;
        private static float Get(ModelData.Clip c, int p, int n, float u) { return (c.Rot[p] + (c.Rot[n] - c.Rot[p]) * u) / 32767f; }
        private static float Clamp(float v) { return v < 0f ? 0f : v > 1f ? 1f : v; }
    }
}
