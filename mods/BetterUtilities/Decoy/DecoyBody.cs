using System;
using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>
/// A decoy in the level: flies and bounces as a physical object, stands up, makes its racket and falls apart. It only shows and
/// moves; when it wakes and when it ends is decided on the host (<c>DecoyLife</c>). On the other machines it follows the
/// host's position once it has landed there.
/// </summary>
internal sealed class DecoyBody : MonoBehaviour
{
    private const float FollowSpeed = 12f;
    private const float StandUpSpeed = 9f;
    private const float BounceKeep = 0.2f;
    private const float RollBrake = 4f;

    private Rigidbody _rigidbody = null!;
    private DecoyModel _model = null!;
    private IDecoySounds _sounds = null!;
    private Quaternion _upright = Quaternion.identity;
    private Vector3 _followTarget;
    private bool _following;
    private bool _awake;
    private bool _finished;
    private float _awakeFor;
    private float _talkFor;
    private float _nextTalk;
    private float _lastClank = float.NegativeInfinity;

    /// <summary>The sounds of a decoy; an interface so that the body can be tried out without the game.</summary>
    internal interface IDecoySounds
    {
        void Throw(Vector3 position);

        void Clank(Vector3 position, float strength);

        void WindUp(Transform decoy);

        /// <summary>Returns the length of the babble in seconds.</summary>
        float Babble(Transform decoy);

        void Break(Vector3 position);
    }

    /// <summary>It lies on something.</summary>
    public bool Landed { get; private set; }

    public Vector3 Position => _rigidbody.position;

    public static DecoyBody Launch(Vector3 position, Vector3 velocity, IDecoySounds sounds, Collider[] ignored)
    {
        var body = new GameObject("Decoy");
        body.transform.SetPositionAndRotation(position, Facing(velocity));

        // The origin is the middle of the round foot: it spins and stands up around its weight.
        var collider = body.AddComponent<CapsuleCollider>();
        collider.radius = DecoyModel.Radius;
        collider.height = DecoyModel.Height;
        collider.center = new Vector3(0f, (DecoyModel.Height / 2f) - DecoyModel.Radius, 0f);
        foreach (Collider other in ignored)
        {
            if (other)
            {
                Physics.IgnoreCollision(collider, other);
            }
        }

        var rigidbody = body.AddComponent<Rigidbody>();
        rigidbody.mass = 2f;
        rigidbody.centerOfMass = Vector3.zero;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rigidbody.AddForce(velocity, ForceMode.VelocityChange);
        rigidbody.AddTorque(body.transform.right * 7f, ForceMode.VelocityChange);

        var decoy = body.AddComponent<DecoyBody>();
        decoy._rigidbody = rigidbody;
        decoy._sounds = sounds;
        decoy._model = DecoyModel.Create(body.transform);
        decoy._model.Root.localPosition = new Vector3(0f, -DecoyModel.Radius, 0f);
        sounds.Throw(position);
        return decoy;
    }

    /// <summary>The host says where it lies.</summary>
    public void Follow(Vector3 position)
    {
        _followTarget = position;
        if (!_following)
        {
            _following = true;
            _rigidbody.interpolation = RigidbodyInterpolation.None;
            _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; // the kind kinematic bodies support
            _rigidbody.isKinematic = true;
        }
    }

    /// <summary>Stand up and make noise.</summary>
    public void Wake()
    {
        if (_awake || _finished)
        {
            return;
        }

        _awake = true;
        _upright = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        _rigidbody.constraints = RigidbodyConstraints.FreezeRotation;
        _nextTalk = 0.6f; // after the wind-up sound
        _sounds.WindUp(transform);
    }

    /// <summary>Falls apart.</summary>
    public void Break()
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        Vector3 centre = _rigidbody.position;
        _sounds.Break(centre);
        foreach (Transform part in _model.LooseParts)
        {
            DecoyDebris.Release(part, centre);
        }

        // What is left tips over as one piece.
        _model.Glow(0f);
        _model.Root.gameObject.name = "Decoy wreck";
        DecoyDebris.Release(_model.Root, centre);
        Destroy(gameObject);
    }

    /// <summary>Gone without a trace.</summary>
    public void Vanish()
    {
        _finished = true;
        Destroy(gameObject);
    }

    private static Quaternion Facing(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction) : Quaternion.identity;
    }

    private void FixedUpdate()
    {
        if (_following)
        {
            _rigidbody.MovePosition(Vector3.Lerp(_rigidbody.position, _followTarget, FollowSpeed * Time.fixedDeltaTime));
        }

        else if (Landed)
        {
            Vector3 rolling = _rigidbody.GetPointVelocity(_rigidbody.worldCenterOfMass);
            rolling.y = 0f;
            _rigidbody.AddForce(-rolling * RollBrake, ForceMode.Acceleration);
        }

        if (_awake)
        {
            _rigidbody.MoveRotation(Quaternion.Slerp(_rigidbody.rotation, _upright, StandUpSpeed * Time.fixedDeltaTime));
        }
    }

    private void Update()
    {
        if (!_awake)
        {
            return;
        }

        float delta = Time.deltaTime;
        _awakeFor += delta;
        _talkFor -= delta;
        _nextTalk -= delta;
        if (_nextTalk <= 0f)
        {
            _talkFor = _sounds.Babble(transform);
            _nextTalk = _talkFor + UnityEngine.Random.Range(0.1f, 0.45f);
        }

        Animate(_awakeFor, Mathf.Min(1f, _awakeFor / 0.6f), _talkFor > 0f);
    }

    private void Animate(float time, float strength, bool talking)
    {
        // Hops from foot to foot, waving, like a toy that wants to be picked.
        float beat = time * 11f;
        float hop = Mathf.Abs(Mathf.Sin(beat)) * 0.055f * strength;
        _model.Root.localPosition = new Vector3(0f, hop - DecoyModel.Radius, 0f);
        _model.Root.localRotation = Quaternion.Euler(0f, Mathf.Sin(time * 2.3f) * 35f * strength, Mathf.Sin(beat) * 9f * strength);

        float mouth = talking ? 8f + (22f * Mathf.Abs(Mathf.Sin(time * 24f))) : 0f;
        _model.Jaw.localRotation = Quaternion.Slerp(_model.Jaw.localRotation, Quaternion.Euler(-mouth, 0f, 0f), 30f * Time.deltaTime);
        _model.LeftArm.localRotation = Quaternion.Euler(0f, 0f, 35f - ((55f + (40f * Mathf.Sin(beat))) * strength));
        _model.RightArm.localRotation = Quaternion.Euler(0f, 0f, -35f + ((55f - (40f * Mathf.Sin(beat))) * strength));
        _model.Key.localRotation = Quaternion.Euler(0f, 0f, time * 300f);
        _model.Antenna.localRotation = Quaternion.Euler(Mathf.Sin(beat * 1.7f) * 14f, 0f, Mathf.Cos(beat * 1.3f) * 14f);
        _model.Glow(strength * (0.25f + (0.75f * Mathf.Clamp01(Mathf.Sin(time * 9f) * 3f))));
    }

    private void OnCollisionEnter(Collision collision)
    {
        Touch(collision);
        float speed = collision.relativeVelocity.magnitude;
        if (speed > 1f && Time.time - _lastClank > 0.12f)
        {
            _lastClank = Time.time;
            _sounds.Clank(_rigidbody.position, Mathf.Clamp01(speed / 8f));
        }

        if (!_rigidbody.isKinematic && !_awake)
        {
            // It should stay where it was aimed instead of rolling through the room.
            Vector3 velocity = _rigidbody.GetPointVelocity(_rigidbody.worldCenterOfMass);
            _rigidbody.AddForce(velocity * (BounceKeep - 1f), ForceMode.VelocityChange);
            _rigidbody.AddTorque(_rigidbody.angularVelocity * (BounceKeep - 1f), ForceMode.VelocityChange);
        }
    }

    private void OnCollisionStay(Collision collision) => Touch(collision);

    // Walls do not count as landing.
    private void Touch(Collision collision)
    {
        for (int i = 0; !Landed && i < collision.contactCount; i++)
        {
            Landed = collision.GetContact(i).normal.y > 0.5f;
        }
    }
}
