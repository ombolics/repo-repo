using System;
using UnityEngine;

namespace MonsterKit;

/// <summary>
/// The thing the monster hurls: a placeholder barrel (a plain cylinder, there is no barrel model here) on a ballistic arc that
/// goes off when it hits something or when its fuse runs out. What "going off" means is up to whoever launched it: on the host
/// it explodes, on the other machines the barrel is only for show and the host says where the explosion is.
/// </summary>
internal sealed class ThrownBarrel : MonoBehaviour
{
    // Ignore the first instants so that leaving the monster's hand does not count as a hit.
    private const float ArmDelay = 0.1f;

    private float _fuse;
    private float _age;
    private bool _exploded;
    private Action<Vector3>? _onExplode;

    /// <summary>Creates the barrel at <paramref name="from"/> and launches it so that it reaches <paramref name="to"/> after <paramref name="flightTime"/> seconds.</summary>
    public static void Launch(Vector3 from, Vector3 to, float flightTime, Action<Vector3>? onExplode)
    {
        float time = Mathf.Max(0.2f, flightTime);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "MonsterKit barrel";
        body.transform.position = from;
        body.transform.localScale = new Vector3(0.5f, 0.45f, 0.5f);
        Paint(body.GetComponent<Renderer>());

        Rigidbody rb = body.AddComponent<Rigidbody>();
        rb.mass = 5f;

        // Solve the arc: displacement = v * t + gravity * t^2 / 2.
        Vector3 velocity = ((to - from) - (Physics.gravity * (0.5f * time * time))) / time;
        rb.AddForce(velocity, ForceMode.VelocityChange); // same effect as setting the velocity, on every Unity version
        rb.angularVelocity = new Vector3(UnityEngine.Random.Range(-6f, 6f), 0f, UnityEngine.Random.Range(-6f, 6f));

        ThrownBarrel barrel = body.AddComponent<ThrownBarrel>();
        barrel._fuse = time + 0.3f;
        barrel._onExplode = onExplode;
    }

    private static void Paint(Renderer renderer)
    {
        // A runtime-created material needs a shader the game build kept; try a few and fall back to whatever the primitive has.
        foreach (string name in new[] { "Standard", "Unlit/Color", "Sprites/Default" })
        {
            Shader? shader = Shader.Find(name);
            if (shader != null && shader.isSupported)
            {
                renderer.material = new Material(shader) { color = new Color(0.75f, 0.12f, 0.08f) };
                return;
            }
        }
    }

    private void Update()
    {
        _age += Time.deltaTime;
        if (_age >= _fuse)
        {
            Explode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_age >= ArmDelay)
        {
            Explode();
        }
    }

    private void Explode()
    {
        if (_exploded)
        {
            return;
        }

        _exploded = true;
        try
        {
            _onExplode?.Invoke(transform.position);
        }
        catch (Exception e)
        {
            MonsterHost.Log.LogError($"Barrel explosion failed: {e}");
        }

        Destroy(gameObject);
    }
}
