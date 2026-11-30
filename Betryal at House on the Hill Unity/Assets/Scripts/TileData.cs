using UnityEngine;


[CreateAssetMenu(menuName = "Betryal/Tile Date")]
public class TileData : ScriptableObject
{
    public string Id;
    public Sprite Sprite;
    public bool GroundFloor;
    public bool UpperFloor;
    public bool Basement;
    public int DoorCount;
    public bool NDoor;
    public bool EDoor;
    public bool SDoor;
    public bool WDoor;
    public string Description;
    public enum Core
    {   
        Unknown,
        BasementCore,
        GroundFloorCore,
        UpperFloorCore

    };
    public Core FloorPosition; 
    public Vector3 pos;
    public int Rotation;    

}
