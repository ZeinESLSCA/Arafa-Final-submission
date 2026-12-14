using UnityEngine;

// Falling-rock hazard: drops rocks from this object's position at a random spot
// between minX and maxX. The rocket has to dodge them; a hit counts as a crash
// because the rocks are Untagged (see CollisionHandler).
public class Dodger : MonoBehaviour
{
    [SerializeField] GameObject rockModel;                       // optional; a plain sphere is used if empty
    [SerializeField] float minX = -6f;
    [SerializeField] float maxX = 6f;
    [SerializeField] float spawnInterval = 1.5f;
    [SerializeField] Vector2 sizeRange = new Vector2(0.8f, 1.6f);
    [SerializeField] float lifetime = 6f;

    float timer;

    void Update()
    {
        timer += Time.deltaTime;   // deltaTime is 0 while paused, so no rocks spawn then
        if (timer < spawnInterval) return;
        timer = 0f;
        SpawnRock();
    }

    void SpawnRock()
    {
        Vector3 position = transform.position + Vector3.right * Random.Range(minX, maxX);
        GameObject rock = rockModel != null
            ? Instantiate(rockModel, position, Random.rotation)
            : GameObject.CreatePrimitive(PrimitiveType.Sphere);
        rock.name = "Falling Rock";
        rock.transform.position = position;

        // Models come in any size: scale so the largest side matches the wanted size.
        float wanted = Random.Range(sizeRange.x, sizeRange.y);
        Renderer rend = rock.GetComponentInChildren<Renderer>();
        float current = rend != null ? Mathf.Max(rend.bounds.size.x, rend.bounds.size.y, rend.bounds.size.z) : 1f;
        if (current > 0f) rock.transform.localScale *= wanted / current;

        if (rock.GetComponentInChildren<Collider>() == null)
        {
            rock.AddComponent<SphereCollider>();
        }

        var rb = rock.AddComponent<Rigidbody>();
        rb.mass = 5f;
        rb.linearDamping = 0.3f;   // a little air resistance so they don't fall like bullets
        rb.constraints = RigidbodyConstraints.FreezePositionZ;   // stay on the rocket's plane
        rb.angularVelocity = Random.insideUnitSphere * 2f;

        Destroy(rock, lifetime);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(transform.position + Vector3.right * minX, transform.position + Vector3.right * maxX);
    }
}
