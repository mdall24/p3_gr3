using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;


public class MessageReceiver : MonoBehaviour
{
    [Header("Tracked objects")]
    [SerializeField] GameObject objectPrefab;   // needs a SpriteRenderer
    [SerializeField] Camera cam;                // leave empty to use Camera.main
    [SerializeField] float smoothing = 20f;     // higher = snappier
    [SerializeField] float zDepth = 10f;        // distance in front of the camera

    [Header("Game marker")]
    [SerializeField] Transform markerTarget;    // the square that should follow the marker's rotation
    [SerializeField] float angleOffset = 0f;    // add if the square's "up" doesn't match the marker's
    [SerializeField] bool invertAngle = false;  // tick if it rotates the wrong way
    [SerializeField] float rotationSmoothing = 20f; // 0 = no smoothing
    public UnityEvent<string> onModeChanged;    // fires with "play" / "move" / "none"

    public string Mode { get; private set; } = "none";

    readonly Dictionary<int, GameObject> spawned = new();
    readonly Dictionary<int, Vector3> targets = new();
    public readonly Dictionary<int, Rigidbody2D> bodies = new();
    [SerializeField] int port = 5066;

    UdpClient client;
    Thread thread;
    volatile bool running;
    readonly ConcurrentQueue<string> queue = new ConcurrentQueue<string>();

    Rigidbody2D markerBody;
    float targetAngle, currentAngle;
    bool hasAngle;

    void Start()
    {
        Application.runInBackground = true;
        if (markerTarget != null) markerTarget.TryGetComponent(out markerBody);
        client = new UdpClient(port);
        running = true;
        thread = new Thread(Loop) { IsBackground = true };
        thread.Start();
    }

    void Loop()
    {
        var remote = new IPEndPoint(IPAddress.Any, 0);
        while (running)
        {
            try { queue.Enqueue(Encoding.UTF8.GetString(client.Receive(ref remote))); }
            catch (SocketException) { }
            catch (ObjectDisposedException) { }
        }
    }

    void Update()
    {
        while (queue.TryDequeue(out var json))
        {
            json = json.Trim();
            if (string.IsNullOrEmpty(json) || json[0] != '{')
            {
                Debug.LogWarning($"Ignoring non-JSON packet: \"{json}\"");
                continue;
            }

            try
            {
                if (json.Contains("\"objects\""))
                {
                    var msg = JsonUtility.FromJson<ObjectsMsg>(json);
                    HandleMarker(msg.marker);
                    HandleObjects(msg);
                }
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"Bad JSON \"{json}\": {e.Message}");
            }
        }

        SmoothMarkerRotation();
    }

    void HandleMarker(MarkerMsg m)
    {
        if (m == null || string.IsNullOrEmpty(m.mode)) return;

        if (m.mode != Mode)
        {
            Mode = m.mode;
            onModeChanged?.Invoke(Mode);
        }

        // Only take the angle while playing and the marker is actually in view
        if (Mode == "play" && m.visible)
        {
            targetAngle = (invertAngle ? -m.angle : m.angle) + angleOffset;
            if (!hasAngle && markerTarget != null)
            {
                currentAngle = markerTarget.eulerAngles.z;   // start from where it is now
                hasAngle = true;
            }
        }
    }

    void SmoothMarkerRotation()
    {
        if (markerTarget == null || !hasAngle) return;

        currentAngle = rotationSmoothing <= 0f
            ? targetAngle
            : Mathf.LerpAngle(currentAngle, targetAngle,
                              1f - Mathf.Exp(-rotationSmoothing * Time.deltaTime));

        // With a Rigidbody2D, rotation is applied in FixedUpdate instead
        if (markerBody == null)
            markerTarget.rotation = Quaternion.Euler(0f, 0f, currentAngle);
    }

    void HandleObjects(ObjectsMsg msg)
    {
        if (msg.objects == null) return;
        if (cam == null) cam = Camera.main;
        var seen = new HashSet<int>();

        foreach (var o in msg.objects)
        {
            seen.Add(o.id);
            Vector3 world = cam.ViewportToWorldPoint(new Vector3(o.x, o.y, zDepth));
            world.z = -1f;

            if (!spawned.TryGetValue(o.id, out var go))
            {
                go = Instantiate(objectPrefab, world, Quaternion.identity);
                bodies[o.id] = go.GetComponent<Rigidbody2D>();
                go.name = $"{o.color}_{o.id}";
                if (go.TryGetComponent<SpriteRenderer>(out var sr))
                    sr.color = ColorFor(o.color);
                spawned[o.id] = go;
            }
            targets[o.id] = world;
        }

        // Remove objects the camera no longer sees
        var gone = new List<int>();
        foreach (var id in spawned.Keys) if (!seen.Contains(id)) gone.Add(id);
        foreach (var id in gone) { Destroy(spawned[id]); spawned.Remove(id); targets.Remove(id); bodies.Remove(id); }
    }

    Color ColorFor(string name) => name switch
    {
        "red"    => Color.red,
        "green"  => Color.green,
        "blue"   => Color.blue,
        "orange" => new Color(1f, 0.5f, 0f),
        "pink"   => new Color(1f, 0.4f, 0.7f),
        _        => Color.white
    };

    void FixedUpdate()
    {
        foreach (var kv in bodies)
        {
            var rb = kv.Value;
            Vector3 next = Vector3.Lerp(rb.position, targets[kv.Key],
                                        1f - Mathf.Exp(-smoothing * Time.fixedDeltaTime));
            rb.MovePosition(next);
        }

        if (markerBody != null && hasAngle)
            markerBody.MoveRotation(currentAngle);
    }

    void OnDestroy()
    {
        running = false;
        client?.Close();
        thread?.Join(500);
    }
}