using UnityEngine;
using System.Collections.Generic;
using System;
using UnityEditor.Rendering;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField]
    private TileLayout Map;

    [SerializeField]
    private MenuHelper Description;

    private SpecialTiles Elevator;
    private List<Vector3> PlayerPositions = new List<Vector3>();
    private List<Vector3> FormerPlayerPositions = new List<Vector3>();
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    public void UpdatePositions(List<Vector3> Positions)
    {  
        FormerPlayerPositions = new List<Vector3>(PlayerPositions);
        PlayerPositions.Clear();
        for(int i = 0; i < Positions.Count; i++)
        {
            Vector3 Position = Positions[i];
            int PosX = Mathf.RoundToInt(Position.x);
            int PosY = Mathf.RoundToInt(Position.y);
            PlayerPositions.Add(new Vector3(PosX,PosY,0));
        }
    }

    public bool CheckPositions()
    {  
        for(int i = 0; i < PlayerPositions.Count; i++)
        {
            bool Match = false;
            print("Player Is At :" + PlayerPositions[i]);
            for(int j = 0; j < FormerPlayerPositions.Count; j++)
            {
                if(PlayerPositions[i] == FormerPlayerPositions[j])
                {
                    Match = true;
                }
                print("Player Was At :" + FormerPlayerPositions[j]);
            } 
            
            if(Match == false)
            {
                print("PlayerMovement Detected");
                int PosX = Mathf.RoundToInt(PlayerPositions[i].x);
                int PosY = Mathf.RoundToInt(PlayerPositions[i].y);
                Description.GetSetLastTileData(PosX, PosY);
                Elevator.CheckForElevator(PosX, PosY);
                return true;
            }
        }
        return false;
    }
}
