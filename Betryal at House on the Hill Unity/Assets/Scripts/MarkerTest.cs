using UnityEngine;

public class MarkerTest : MonoBehaviour
{
volatile string latestJson;

    public void HandlePacket(string json) { latestJson = json; }

    void Update()
    {
        var json = latestJson;
        if (json == null) return;
        latestJson = null;

        var msg = JsonUtility.FromJson<ObjectsMsg>(json);
        if (msg.marker.mode == "play" && msg.marker.visible)
            transform.rotation = Quaternion.Euler(0, 0, msg.marker.angle);
    }

}
