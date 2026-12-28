using System.Collections.Generic;
using System.Linq;
using LabApi.Features.Wrappers;
using ScpExpansion.Core;
using UnityEngine;

namespace ScpExpansion.Systems;

/// <summary>Miejsce, do którego prowadzi maska SCP-1499: jałowa równina, czarne wieże i istoty SCP-1499-1.</summary>
public sealed class OtherPlace
{
    private const float HalfSize = 40f;

    // Wysoko ponad mapą, poza zasięgiem wzroku z powierzchni.
    private static readonly Vector3 Center = new(0f, 800f, 0f);
    private static readonly Color Black = new(0.03f, 0.03f, 0.04f);

    private readonly List<Entity> _entities = new();
    private bool _built;

    public void Build()
    {
        if (_built)
            return;

        _built = true;

        // Bez waypointu gra nie potrafi dokładnie przesyłać pozycji tak daleko od placówki.
        WaypointToy waypoint = WaypointToy.Create(Center, null, false);
        waypoint.BoundsSize = Vector3.one * Mathf.Min(120f, WaypointToy.MaxBounds);
        waypoint.Spawn();

        float size = HalfSize * 2f;
        Block(Vector3.down * 0.5f, new Vector3(size, 1f, size), new Color(0.16f, 0.13f, 0.12f));
        foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
        {
            Vector3 scale = side.x == 0f ? new Vector3(size, 14f, 1f) : new Vector3(1f, 14f, size);
            Block((side * HalfSize) + (Vector3.up * 7f), scale, new Color(0.08f, 0.07f, 0.07f));
        }

        for (int i = 0; i < 9; i++)
        {
            float angle = i * 40f * Mathf.Deg2Rad;
            float radius = i % 2 == 0 ? 17f : 29f;
            float height = 18f + (i * 3f);
            Vector3 foot = new(Mathf.Cos(angle) * radius, height / 2f, Mathf.Sin(angle) * radius);
            Block(foot, new Vector3(3.5f, height, 3.5f), Black);
        }

        ToyFactory.Light(Center + (Vector3.up * 16f), new Color(0.75f, 0.35f, 0.3f), 75f, 3f);

        for (int i = 0; i < 4; i++)
        {
            float angle = ((i * 90f) + 45f) * Mathf.Deg2Rad;
            _entities.Add(new Entity(Center + new Vector3(Mathf.Cos(angle) * 34f, 0f, Mathf.Sin(angle) * 34f)));
        }
    }

    /// <summary>Po restarcie rundy scena jest nowa, więc wystarczy zapomnieć o obiektach.</summary>
    public void Forget()
    {
        _built = false;
        _entities.Clear();
    }

    public Vector3 RandomPoint()
    {
        Vector2 offset = Random.insideUnitCircle * 9f;
        return Center + new Vector3(offset.x, 1.2f, offset.y);
    }

    public void MoveEntities(Player[] prey, float step)
    {
        if (prey.Length == 0)
            return;

        foreach (Entity entity in _entities)
        {
            Player target = prey.OrderBy(p => (p.Position - entity.Feet).sqrMagnitude).First();
            entity.MoveTowards(target.Position, step);
        }
    }

    public bool IsTouchingEntity(Vector3 position) =>
        _entities.Any(entity => (entity.Feet + Vector3.up - position).sqrMagnitude < 2f * 2f);

    private static void Block(Vector3 offset, Vector3 scale, Color color) =>
        ToyFactory.Fixed(PrimitiveType.Cube, Center + offset, Quaternion.identity, scale, color, true);

    /// <summary>Wysoka, oblepiona mazią postać z wieloma oczami.</summary>
    private sealed class Entity
    {
        private static readonly Vector3[] EyeOffsets =
        {
            new(0.15f, 2.1f, 0.4f), new(-0.2f, 1.9f, 0.4f), new(0.05f, 1.6f, 0.45f), new(-0.1f, 1.2f, 0.45f),
        };

        private readonly PrimitiveObjectToy _body;
        private readonly PrimitiveObjectToy[] _eyes;

        public Entity(Vector3 feet)
        {
            Feet = feet;
            _body = ToyFactory.Moving(PrimitiveType.Capsule, feet, new Vector3(0.9f, 1.25f, 0.9f), new Color(0.07f, 0.05f, 0.04f));
            _eyes = EyeOffsets.Select(_ => ToyFactory.Moving(PrimitiveType.Sphere, feet, Vector3.one * 0.12f, Color.white)).ToArray();
            Place(Vector3.forward);
        }

        public Vector3 Feet { get; private set; }

        public void MoveTowards(Vector3 target, float step)
        {
            Vector3 direction = target - Feet;
            direction.y = 0f;
            if (direction.magnitude < 1f)
                return;

            direction.Normalize();
            Feet += direction * step;
            Place(direction);
        }

        private void Place(Vector3 forward)
        {
            if (_body.IsDestroyed)
                return;

            _body.Position = Feet + (Vector3.up * 1.25f);
            Quaternion rotation = Quaternion.LookRotation(forward);
            for (int i = 0; i < _eyes.Length; i++)
                _eyes[i].Position = Feet + (rotation * EyeOffsets[i]);
        }
    }
}
