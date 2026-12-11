using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GameManager : MonoBehaviour
{
    public MessageReceiver PlayerDetection;
    public TileGenerator TileGeneration;
    public PlayerMovement PlayerMovement;

    public TileLayout Map;
    private List<Vector3> Positions = new List<Vector3>();

    private float RotationTargetLow;
    private float RotationTargetHigh;

    private bool MoveMode = false;
    private Vector3 OldPos;
    private Vector3 NewPos;
    private TileData.Core Floor;
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        
    }

    void Update()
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
            RotationTargetHigh = Angle + 90;
            RotationTargetLow = Angle - 90;
        }
        PlayerMovement.UpdatePositions(Positions);
        PlayerMovement.CheckPositions();


        if(MoveMode == true)
        {
            Move();
        }

        if(PlayerDetection.SwichedMode == true)
        {
            if(PlayerDetection.lastMode == "move")
            {
                EnterMoveMode();
            }

            if(PlayerDetection.lastMode == "play")
            {
                ExitMoveMode();
            }
        }
    }

    private void EnterMoveMode()
    {
        int PosX = Mathf.RoundToInt(PlayerDetection.MovePosition.x);
        int PosY = Mathf.RoundToInt(PlayerDetection.MovePosition.y);
        PosY = PosY * -1;


        if(TileGeneration.WaitingForPlacement)
        {
            print("You dont have the braincells for multitasking....Finish your other task first");
            return;
        }

        if(Map.GetTileAt(PosX,PosY) == null){
            return;
        }

        Floor = Map.GetTileAt(PosX,PosY).FloorPosition;
        OldPos = new Vector3(PosX,PosY,0);
        MoveMode = true;
        TileGeneration.MoveMode = MoveMode;
    }

    private void ExitMoveMode()
    {
        if(MoveMode == true)
        {
            MoveMode = false;
            TileGeneration.MoveMode = MoveMode;
            return;
        }
    }

    public void Move()
    {
        int PosX = Mathf.RoundToInt(PlayerDetection.MovePosition.x);
        int PosY = Mathf.RoundToInt(PlayerDetection.MovePosition.y);

        NewPos = new Vector3(PosX,PosY,0);
        if(NewPos != OldPos)
        {
            Map.MoveFloor((int)NewPos.x - (int)OldPos.x, (int)NewPos.y - (int)OldPos.y, Floor);
        }
        OldPos = NewPos;
    }
}
