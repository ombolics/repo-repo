using UnityEngine;

namespace BetterUtilities.Decoy;

/// <summary>A piece of a broken decoy: jumps off, lies around for a moment and shrinks away.</summary>
internal sealed class DecoyDebris : MonoBehaviour
{
    // The game's layer for cart wheels touches the level but neither players nor monsters nor valuables, so nobody trips.
    private const string PhysicsLayer = "CartWheels";
    private const float LifeSeconds = 5f;
    private const float ShrinkSeconds = 0.6f;

    private float _age;

    public static void Release(Transform part, Vector3 centre)
    {
        part.SetParent(null, true);

        // Bounds of the part in its own space; measured before it gets a body and starts to turn.
        var bounds = new Bounds(part.position, Vector3.one * 0.03f);
        foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>())
        {
            bounds.Encapsulate(renderer.bounds);
        }

        // The collider sits on a child of its own: the layer that keeps it out of the way may not be one that cameras draw.
        var hull = new GameObject("Hull");
        int layer = LayerMask.NameToLayer(PhysicsLayer);
        hull.layer = layer >= 0 ? layer : 2; // 2: the engine's "Ignore Raycast"
        hull.transform.SetPositionAndRotation(bounds.center, Quaternion.identity);
        hull.transform.SetParent(part, true);
        hull.AddComponent<BoxCollider>().size = bounds.size * 0.8f;

        var rigidbody = part.gameObject.AddComponent<Rigidbody>();
        rigidbody.mass = 0.3f;
        Vector3 away = (bounds.center - centre).normalized + (Random.insideUnitSphere * 0.6f);
        rigidbody.AddForce((away * 1.8f) + (Vector3.up * Random.Range(1.5f, 3.2f)), ForceMode.VelocityChange);
        rigidbody.AddTorque(Random.insideUnitSphere * 9f, ForceMode.VelocityChange);
        part.gameObject.AddComponent<DecoyDebris>();
    }

    private void Update()
    {
        _age += Time.deltaTime;
        if (_age >= LifeSeconds)
        {
            Destroy(gameObject);
        }
        else if (_age > LifeSeconds - ShrinkSeconds)
        {
            transform.localScale = Vector3.one * Mathf.Max(0.01f, (LifeSeconds - _age) / ShrinkSeconds);
        }
    }
}
