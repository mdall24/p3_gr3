using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public MessageReceiver PlayerDetection;
    public TileGenerator TileGeneration;
    private List<Vector3> Positions = new List<Vector3>();
    private float RotationTargetLow;
    private float RotationTargetHigh;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        Positions.Clear();
        foreach (var kv in PlayerDetection.bodies)
        {
            var PlayerPosition = kv.Value.position;
            Positions.Add(PlayerPosition);
            TileGeneration.Action(Positions);
        }
        float Angle = PlayerDetection.RotationAngle;
        if(Angle < RotationTargetLow || Angle > RotationTargetHigh)
        {
            TileGeneration.Rotate();
            RotationTargetHigh = Angle + 20;
            RotationTargetLow = Angle - 20;
        }
    }
}
