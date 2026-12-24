using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BetterUtilities.Core.Decoy;
using HarmonyLib;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// Turns the monsters around a decoy towards it. Host only, because that is where the game's monsters think. Uses what they
/// already have: their hearing (the investigate state) and the switch that blinds them for a moment. What to do with which
/// monster is decided by <see cref="LurePolicy"/>.
/// </summary>
internal sealed class MonsterLure
{
    // Refreshed every tick; long enough to bridge the gap between two ticks.
    private const float BlindSeconds = 0.8f;

    // The head start a player keeps after the decoy is gone.
    private const float ConfusedSeconds = 1.5f;

    private readonly Dictionary<Enemy, Brain?> _brains = new();
    private readonly Dictionary<Enemy, Bait> _baits = new();

    /// <summary>One decoy that is making noise.</summary>
    internal readonly struct Source
    {
        public Source(int id, Vector3 position)
        {
            Id = id;
            Position = position;
        }

        public int Id { get; }

        public Vector3 Position { get; }
    }

    /// <summary>Call a few times a second.</summary>
    /// <returns>Per source: how many monsters are at it.</returns>
    public int[] Tick(IReadOnlyList<Source> sources, float radius)
    {
        var atIt = new int[sources.Count];
        if (sources.Count == 0 || EnemyDirector.instance == null)
        {
            return atIt;
        }

        foreach (EnemyParent parent in EnemyDirector.instance.enemiesSpawned)
        {
            Enemy? enemy = parent ? GameFields.SpawnedEnemy(parent) : null;
            if (enemy == null || enemy.CurrentState == EnemyState.Despawn || enemy.CurrentState == EnemyState.Spawn)
            {
                continue;
            }

            var hearing = enemy.GetComponent<EnemyStateInvestigate>();
            if (!hearing)
            {
                continue; // no such sense: these monsters cannot be lured
            }

            int nearest = Nearest(sources, enemy.transform.position, out float distance);
            if (distance > radius * Mathf.Max(1f, hearing.rangeMultiplier))
            {
                continue;
            }

            if (IsAt(enemy, sources[nearest].Position))
            {
                atIt[nearest]++;
            }

            try
            {
                Lure(enemy, hearing, sources[nearest], distance);
            }
            catch (Exception e)
            {
                // One monster we do not understand must not cost the others.
                Plugin.Log.LogWarning($"{enemy.name} cannot be lured: {e.GetBaseException().Message}");
                _brains[enemy] = null;
            }
        }

        return atIt;
    }

    /// <summary>The decoy is over: its monsters need a moment to get their bearings.</summary>
    public void Release(int sourceId)
    {
        foreach (Enemy enemy in _baits.Where(p => p.Value.Source == sourceId).Select(p => p.Key).ToList())
        {
            _baits.Remove(enemy);
            if (enemy)
            {
                Blind(enemy, ConfusedSeconds);
            }
        }
    }

    /// <summary>New level, new monsters.</summary>
    public void Clear()
    {
        _brains.Clear();
        _baits.Clear();
    }

    private static int Nearest(IReadOnlyList<Source> sources, Vector3 position, out float distance)
    {
        int best = 0;
        distance = float.MaxValue;
        for (int i = 0; i < sources.Count; i++)
        {
            float d = Vector3.Distance(sources[i].Position, position);
            if (d < distance)
            {
                best = i;
                distance = d;
            }
        }

        return best;
    }

    // Some monsters hover, so height counts less than ground distance.
    private static bool IsAt(Enemy enemy, Vector3 decoy)
    {
        Vector3 offset = enemy.transform.position - decoy;
        return Mathf.Abs(offset.y) < 3f && new Vector2(offset.x, offset.z).magnitude <= LurePolicy.Arrived;
    }

    private static void Blind(Enemy enemy, float seconds)
    {
        var vision = enemy.GetComponent<EnemyVision>();
        if (vision)
        {
            vision.DisableVision(seconds);
        }
    }

    private void Lure(Enemy enemy, EnemyStateInvestigate hearing, Source source, float distance)
    {
        // First of all: calling a monster that can see makes it notice a player who stands next to the decoy.
        Blind(enemy, BlindSeconds);

        if (!_baits.TryGetValue(enemy, out Bait bait) || bait.Source != source.Id)
        {
            bait = new Bait(source.Id, float.NegativeInfinity);
            _baits[enemy] = bait;
        }

        if (!_brains.TryGetValue(enemy, out Brain? brain))
        {
            brain = Brain.Find(enemy);
            _brains[enemy] = brain;
        }

        // Without a state machine of its own a monster lives by the shared states.
        BrainKind kind = brain?.Kind ?? BrainKind.Shared;
        string state = brain?.State ?? enemy.CurrentState.ToString();
        LureAction action = LurePolicy.Decide(kind, state, distance, Time.time - bait.CalledAt);
        if (action == LureAction.None)
        {
            return;
        }

        if (action == LureAction.BreakOffAndCall)
        {
            if (brain != null)
            {
                brain.CalmDown();
            }
            else
            {
                enemy.CurrentState = EnemyState.Roaming;
            }
        }

        hearing.Set(source.Position, false);
        _baits[enemy] = new Bait(source.Id, Time.time);
    }

    private readonly struct Bait
    {
        public Bait(int source, float calledAt)
        {
            Source = source;
            CalledAt = calledAt;
        }

        public int Source { get; }

        public float CalledAt { get; }
    }

    /// <summary>
    /// A monster's own state machine. Each monster class has its own <c>State</c> enum and a (mostly private) method to change
    /// it that also tells the other players, so they are found by shape instead of naming thirty classes.
    /// </summary>
    private sealed class Brain
    {
        private static readonly string[] Setters = { "UpdateState", "StateSet", "SetState" };

        private readonly Component _body;
        private readonly FieldInfo _state;
        private readonly MethodInfo _set;
        private readonly object? _calm;

        private Brain(Component body, FieldInfo state, MethodInfo set, BrainKind kind)
        {
            _body = body;
            _state = state;
            _set = set;
            Kind = kind;
            string calm = LurePolicy.CalmState(body.GetType().Name);
            _calm = Enum.IsDefined(state.FieldType, calm) ? Enum.Parse(state.FieldType, calm) : null;
        }

        public BrainKind Kind { get; }

        public string State => _state.GetValue(_body).ToString();

        public static Brain? Find(Enemy enemy)
        {
            foreach (MonoBehaviour body in enemy.GetComponentInParent<EnemyParent>(true).GetComponentsInChildren<MonoBehaviour>(true))
            {
                // Only the monster's main class both has a state and reacts to noises.
                if (body && AccessTools.DeclaredMethod(body.GetType(), "OnInvestigate") != null)
                {
                    return Leader(body) ?? Create(body, BrainKind.Own);
                }
            }

            return null;
        }

        public void CalmDown()
        {
            if (_calm != null)
            {
                _set.Invoke(_body, new[] { _calm });
            }
        }

        // Pack monsters take their orders from a "<Class>Director".
        private static Brain? Leader(MonoBehaviour member)
        {
            Type? type = member.GetType().Assembly.GetType(member.GetType().FullName + "Director");
            return type != null && AccessTools.DeclaredField(type, "instance")?.GetValue(null) is Component leader && leader
                ? Create(leader, BrainKind.Pack)
                : null;
        }

        private static Brain? Create(Component body, BrainKind kind)
        {
            FieldInfo? state = AccessTools.DeclaredField(body.GetType(), "currentState");
            if (state == null || !state.FieldType.IsEnum)
            {
                return null;
            }

            MethodInfo? set = Setters
                .Select(name => AccessTools.DeclaredMethod(body.GetType(), name, new[] { state.FieldType }))
                .FirstOrDefault(m => m != null);
            return set == null ? null : new Brain(body, state, set, kind);
        }
    }
}
