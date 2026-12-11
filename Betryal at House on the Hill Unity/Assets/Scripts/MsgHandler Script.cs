using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine.Assertions.Must;


public class MessageReceiver : MonoBehaviour
{
    [Header("Tracked objects")]
    [SerializeField] GameObject objectPrefab;   // needs a SpriteRenderer
    [SerializeField] Camera cam;                // leave empty to use Camera.main
    [SerializeField] float smoothing = 20f;     // higher = snappier
    [SerializeField] float zDepth = 10f;        // distance in front of the camera

    readonly Dictionary<int, GameObject> spawned = new();
    readonly Dictionary<int, Vector3> targets = new();
    public readonly Dictionary<int, Rigidbody2D> bodies = new();

    public float RotationAngle;

    public Vector3 MovePosition;
    [SerializeField] int port = 5066;

    UdpClient client;
    Thread thread;
    volatile bool running;
    readonly ConcurrentQueue<string> queue = new ConcurrentQueue<string>();

    public string lastMode = "";

    public bool SwichedMode;
    float nextPrint;

    void Start()
    {
        Application.runInBackground = true;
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
                HandleObjects(msg);
                HandleMarkers(msg);
            }
        }
        catch (ArgumentException e)
            {
                Debug.LogWarning($"Bad JSON \"{json}\": {e.Message}");
            }
        }
    }

    void HandleMarkers(ObjectsMsg msg)
    {
        float printInterval = 0.2f; // Time between prints
        var m = msg?.marker;
            if (m == null || string.IsNullOrEmpty(m.mode)) return;

            // Print mode when it changes
            if (m.mode != lastMode)
            {
                lastMode = m.mode;
                Debug.Log($"Mode: {m.mode}");
                
                SwichedMode = true;
            }
            else
            {
                SwichedMode = false;
            }

            // Prints marker angle
            if (!m.visible || Time.time < nextPrint) return;

            Vector3 w = cam.ViewportToWorldPoint(new Vector3(m.x, 1f - m.y, zDepth));
            w.z = -1f;


            if (m.mode == "play")
            {
                Debug.Log($"Play angle: {m.angle:F1}");
                RotationAngle = m.angle;
                nextPrint = Time.time + printInterval;
            }
            else if (m.mode == "move")
            {
                //Debug.Log($"Move position: ({m.x:F3}, {m.y:F3})");
                MovePosition = new Vector3(w.x, w.y, 0);
                Debug.Log($"Move position: ({w.x:F3}, {w.y:F3})");
                nextPrint = Time.time + printInterval;
            }

    }
    void HandleObjects(ObjectsMsg msg)
{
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
    foreach (var id in gone) { Destroy(spawned[id]); spawned.Remove(id); targets.Remove(id); bodies.Remove(id);}
    }

Color ColorFor(string name) => name switch
    {
        "red"    => Color.red,
        "green"  => Color.white,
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
        //next = new Vector3(next.x * 1.01f, next.y * 1.05f, next.z);
        next = new Vector3(next.x, next.y, next.z);
        rb.MovePosition(next);
    }
}

    void OnDestroy()
    {
        running = false;
        client?.Close();
        thread?.Join(500);
    }
}  