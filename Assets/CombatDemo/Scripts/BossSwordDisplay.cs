// Shows the sword, weapon flash and counter ring without adding physics colliders.
using UnityEngine;

internal sealed class BossSwordDisplay
{
    private readonly Transform sword;
    private readonly Material steel, red;
    private readonly LineRenderer ring;

    internal BossSwordDisplay(Transform owner, Transform hand)
    {
        Shader shader = Shader.Find("Sprites/Default");
        steel = new Material(shader) { color = new Color(.69f, .83f, .92f) };
        red = new Material(shader) { color = new Color(1f, .09f, .13f) };
        sword = new GameObject("Boss sword").transform;
        sword.SetParent(hand, false);
        Piece("Blade", new Vector3(0f, 0f, .54f), new Vector3(.09f, .045f, .95f));
        Piece("Guard", new Vector3(0f, 0f, .07f), new Vector3(.28f, .055f, .06f));

        var mark = new GameObject("Counter ring");
        mark.transform.SetParent(owner, false);
        ring = mark.AddComponent<LineRenderer>();
        ring.useWorldSpace = true;
        ring.loop = true;
        ring.positionCount = 40;
        ring.widthMultiplier = .055f;
        ring.sharedMaterial = red;
        ring.enabled = false;
    }

    private void Piece(string name, Vector3 position, Vector3 size)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        Collider collider = piece.GetComponent<Collider>();
        collider.enabled = false;
        Object.Destroy(collider);
        piece.transform.SetParent(sword, false);
        piece.transform.localPosition = position;
        piece.transform.localScale = size;
        piece.GetComponent<Renderer>().sharedMaterial = steel;
    }

    internal void Aim(Vector3 direction) => sword.rotation = Quaternion.LookRotation(direction, Vector3.up);

    internal void SetVisible(bool visible) => sword.gameObject.SetActive(visible);

    internal void Show(bool counter, bool flash)
    {
        steel.color = flash && Mathf.PingPong(Time.time * 8f, 1f) > .35f
            ? new Color(1f, .89f, .31f) : new Color(.69f, .83f, .92f);
        ring.enabled = counter;
        if (!counter) return;
        Vector3 center = ring.transform.position + Vector3.up * .045f;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * (2f * Mathf.PI / ring.positionCount);
            ring.SetPosition(i, center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * .9f);
        }
    }

    internal void Dispose()
    {
        Object.Destroy(sword.gameObject);
        Object.Destroy(ring.gameObject);
        Object.Destroy(steel);
        Object.Destroy(red);
    }
}
