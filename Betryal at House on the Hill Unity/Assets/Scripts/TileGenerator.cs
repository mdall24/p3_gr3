using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;
using Unity.Collections;
using Unity.VisualScripting;

public class TileGenerator : MonoBehaviour
{
    public GameObject TilePrefap;
    public GameObject LastPlaced;
    public TileData LastPlacedData;
    public bool WaitingForPlacement = false;
    public UnityEvent onPlacingTile; // Creates a clickable '+' box in the Unity Inspector

    [SerializeField]
    private GhostTileGeneration GhostTile;

    [SerializeField]
    private TileLayout Map;

    public bool MoveMode = false;

    [SerializeField]
    private float Delay;
    private float Timer;
    private bool HasTriggered = false; 

    [SerializeField]
    private float ResetTimerDelay;
    private float ResetTimer;
    private Color Softwhite = new Color(1f, 1f, 1f, 1f);
    private Color Softred = new Color(0.9f, 0.4f, 0.4f, 1f);
    private Color Softblue = new Color(0.2f, 0.2f, 0.8f, 1f);
   
    private void Start()
    {   
        GenerateStartingTiles();   
        GenerateBorder();
    }
    public void Update()
    {
        if (WaitingForPlacement)
        {   
            GhostTile.Visibility(false);
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Rotate();
            }
        } 

        Vector3 MousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        MousePos.z = 0;
        int PosX = Mathf.RoundToInt(MousePos.x);
        int PosY = Mathf.RoundToInt(MousePos.y);

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (WaitingForPlacement)
            { 
            ConfirmPlacement();
            }
            else
            { 
            GenerateTestTile(PosX,PosY);
            }
        }
    }
    public void Action(List<Vector3> Positions)
    {
        for(int i = 0; i < Positions.Count; i++)
        {
            Vector3 Position = Positions[i];
            int PosX = Mathf.RoundToInt(Position.x);
            int PosY = Mathf.RoundToInt(Position.y);
            
            bool IsOccupied = Map.Occupied(PosX,PosY);
            GhostTile.UpdatePosition(PosX, PosY);
            
            if (IsOccupied || IsPendingAt(PosX,PosY))
            {
                GhostTile.Visibility(false);
            }
            else
            {
                GhostTile.Visibility(true);
                GhostTile.UpdateGhostCycle();
                //print("HasTriggered " + HasTriggered);
                if (TimerDelay() == true)
                {
                    if (WaitingForPlacement)
                    { 
                    ConfirmPlacement();
                    }
                    else
                    { 
                    GenerateTile(PosX, PosY);
                    }
                }
            }
        }
    }
    private bool TimerDelay()
    {
        if(HasTriggered == false){
            HasTriggered = true;
            Timer += Time.deltaTime;
            if (Timer >= Delay)
            {
                print("Timer been confirmed");
                Timer = 0;
                return true;
            }
        }
        return false;
    }
    private void TimerReset()
    {
        ResetTimer += Time.deltaTime;
        if (ResetTimer >= ResetTimerDelay)
        {
            Timer = 0;
            ResetTimer = 0;
            //print("Reset Timer");
        }
    }

    void LateUpdate()
    {
        if (HasTriggered == false) TimerReset();
        if(HasTriggered == true)
        {
            //print("ResettingTriggered");
            HasTriggered = false;
            return;
        }
        
    }
    public TileData.Core CalculateFloor(int x, int y)
    {
        TileData North = Map.GetTileAt(x, y + 1);
        TileData East = Map.GetTileAt(x + 1, y);
        TileData South = Map.GetTileAt(x, y - 1);
        TileData West = Map.GetTileAt(x - 1, y);

        if (North != null && North.FloorPosition != TileData.Core.Unknown)
        {
            return North.FloorPosition;
        }
        if (East != null && East.FloorPosition != TileData.Core.Unknown)
        {
            return East.FloorPosition;
        }
        if (South != null && South.FloorPosition != TileData.Core.Unknown)
        {
            return South.FloorPosition;
        }
        if (West != null && West.FloorPosition != TileData.Core.Unknown)
        {
            return West.FloorPosition;
        }
        
        return TileData.Core.Unknown;
    }
    public bool HasDoorOnSide(TileData Tile, int Side)
    {   
        int OriginalRotation = (Side - Tile.Rotation + 4) % 4;

        switch (OriginalRotation)
        {
            case 0: return Tile.NDoor;
            case 1: return Tile.EDoor;
            case 2: return Tile.SDoor;
            case 3: return Tile.WDoor;
        }
        
        return false;
    }
    public bool HasNeighborDoor(int x, int y)
    {
        TileData North = Map.GetTileAt(x, y + 1);
        TileData East = Map.GetTileAt(x + 1, y);
        TileData South = Map.GetTileAt(x, y - 1);
        TileData West = Map.GetTileAt(x - 1, y);

        if (North != null &&
        HasDoorOnSide(North, 2))
        {
            return true;
        }
        if (East != null &&
        HasDoorOnSide(East, 3))
        {
            return true;
        }
        if (South != null &&
        HasDoorOnSide(South, 0))
        {
            return true;
        }
        if (West != null &&
        HasDoorOnSide(West, 1))
        {
            return true;
        }

        return false;
    }
    public bool DoorConnection(TileData Tile, int x, int y, int Rotation)
    {
        TileData North = Map.GetTileAt(x, y + 1);
        TileData East = Map.GetTileAt(x + 1, y);
        TileData South = Map.GetTileAt(x, y - 1);
        TileData West = Map.GetTileAt(x - 1, y);

        if (North != null &&
        HasDoorOnSide(North, 2) &&
        HasDoorOnSide(Tile, 0))
        {
            return true;
        }
        if (East != null &&
        HasDoorOnSide(East, 3) &&
        HasDoorOnSide(Tile, 1))
        {
            return true;
        }
        if (South != null &&
        HasDoorOnSide(South, 0) &&
        HasDoorOnSide(Tile, 2))
        {
            return true;
        }
        if (West != null &&
        HasDoorOnSide(West, 1) &&
        HasDoorOnSide(Tile, 3))
        {
            return true;
        }

        return false;
    }
    public void ConfirmPlacement()
    {
        if(WaitingForPlacement == false)
        {
            return;
        }

        int x = Mathf.RoundToInt(LastPlaced.transform.position.x);
        int y = Mathf.RoundToInt(LastPlaced.transform.position.y);

        if(DoorConnection(LastPlacedData, x, y, LastPlacedData.Rotation) == false)
        {
            print("That door is going nowhere...just like your future");
            return;     
        }
        Map.SetTileAt(x,y, LastPlacedData, LastPlaced);

        print("Generated Tile:" + LastPlacedData.Id + " At position: (" + (x+Map.GridOffset) + ", " + (y+Map.GridOffset) + ")");

        WaitingForPlacement = false;
        LastPlaced = null;
        LastPlacedData = null;
            
    }
    public bool ValidRotation(int x, int y, TileData Tile)
    {
        if(!DoorConnection(Tile, x, y, Tile.Rotation))
        {
            return false;
        }
        return true;
    }
    public bool SecurityCheck(int x, int y, TileData.Core Floor)
    {
        if(MoveMode == true)
        {
            print("YAWEAWEOAKWEOKWAEO");
            return false;
        }
        if(WaitingForPlacement)
        {
            print("You dont have the braincells for multitasking....Finish your other task first");
            return false;
        }

        if (Map.Tiles.Count <= 0 && Map.ForcedTile == null)
        {
            print("All tiles have been placed inside the house.... or there was no to begin with");
            return false;
        }

        if(Floor == TileData.Core.Unknown)
        {
            print("You little shit.. trying to place me outside a floor");
            return false;
        }

        if(HasNeighborDoor(x,y) == false)
        {
            print("THERE IS NO DOORWAY");
            return false;
        }

        return true;
    }
    public void GenerateStartingTiles()
    {
        for (int i = 0; i < Map.StartingTiles.Count; i++){
            TileData StartTile = Map.StartingTiles[i];
            GameObject NewTile = Instantiate(TilePrefap);

            SpriteRenderer Renderer = NewTile.GetComponent<SpriteRenderer>();
            Renderer.sprite = StartTile.Sprite;
            
            switch(StartTile.Id){
                case "Tile_005":
                    NewTile.transform.position = new Vector3(6,2,0);
                    break;

                case "Tile_019a":
                    NewTile.transform.position = new Vector3(0,-3,0);
                    NewTile.transform.Rotate(0,0,-90,Space.Self);   
                    break;

                case "Tile_019b":
                    NewTile.transform.position = new Vector3(0,-2,0);
                    NewTile.transform.Rotate(0,0,-90,Space.Self);
                    break;
                
                case "Tile_019c":
                    NewTile.transform.position = new Vector3(0,-1,0);
                    NewTile.transform.Rotate(0,0,-90,Space.Self);
                    break;

                case "Tile_019d":
                    NewTile.transform.position = new Vector3(0,-4,0);
                    NewTile.transform.Rotate(0,0,-90,Space.Self);
                    break;

                case "Tile_043":
                    NewTile.transform.position = new Vector3(-6,2,0);
                    
                    break;
                
                default:
                print("Defaulted triggered...Somethings wrong in intinalasation of tiles startup");
                    break;
            } 
            StartTile.pos = NewTile.transform.position;
            
           
            int PosX = Mathf.RoundToInt(NewTile.transform.position.x);
            int PosY = Mathf.RoundToInt(NewTile.transform.position.y);
            Map.SetTileAt(PosX, PosY, StartTile, NewTile);
        }
    }
    public void GenerateTile(int x, int y)
    {
        TileData.Core Floor = CalculateFloor(x,y);

        if(SecurityCheck(x,y,Floor) == false)
        {
            return;
        }

        TileData SelectedTile = null;
        if(x == 1-Map.GridOffset || x == 23-Map.GridOffset || y == 6-Map.GridOffset || y == 18-Map.GridOffset)
        {
            print("Near The Border Detected");
            SelectedTile = Map.RandomNearBorder(Floor);
        }
        else
        {
        SelectedTile = Map.RandomFromList(Floor);
        }

        if(SelectedTile == null)
        {
            return;
        }

        print("Upper Capability: " + SelectedTile.UpperFloor+ "/" + " Ground Capability: " + SelectedTile.GroundFloor + "/" + " Basement Capability: " + SelectedTile.Basement);

        GameObject NewTile = Instantiate(TilePrefap);
        SpriteRenderer Renderer = NewTile.GetComponent<SpriteRenderer>();
        Renderer.sprite = SelectedTile.Sprite;

        Vector3 WorldPos = new Vector3(x,y,0);
        NewTile.transform.position = WorldPos;

        SelectedTile.FloorPosition = Floor;
        SelectedTile.Rotation = 0;
        SelectedTile.pos = WorldPos;

        LastPlaced = NewTile;
        LastPlacedData = SelectedTile;
        WaitingForPlacement = true;

        onPlacingTile?.Invoke(); // the '?' checks if anything is listening

        UpdatePlacementColor(x,y);
    }

    private void GenerateTestTile(int x, int y)
    {
        TileData TestTile = Instantiate(Map.ErrorTiles[2]);
        TestTile.FloorPosition = TileData.Core.GroundFloorCore;

        GameObject NewTile = Instantiate(TilePrefap);
        SpriteRenderer Renderer = NewTile.GetComponent<SpriteRenderer>();
        Renderer.sprite = TestTile.Sprite;

        Map.SetTileAt(x,y,TestTile,NewTile);
        ConfirmPlacement();
    }
    public void GenerateBorder()
    {
        for (int x = 0; x < Map.Mapping.Count; x++)
        {
            for(int y = 0; y < Map.Mapping[x].Colomn.Count; y++)
            {
                if(x == 0 || x == 24 || y == 5 || y == 19)
                {
                    //print(Map.Mapping[x].Colomn.Count);
                    TileData BorderTile = Map.ErrorTiles[0];
                    GameObject NewTile = Instantiate(TilePrefap);
                    SpriteRenderer Renderer = NewTile.GetComponent<SpriteRenderer>();
                    Renderer.sprite = BorderTile.Sprite;
                    NewTile.transform.position = new Vector3(x-12,y-12,0);
                    int PosX = Mathf.RoundToInt(NewTile.transform.position.x);
                    int PosY = Mathf.RoundToInt(NewTile.transform.position.y);
                    Map.SetTileAt(PosX, PosY, BorderTile, NewTile, false);
                }
            }
        }
    }
    public bool IsPendingAt(int x, int y)
    {
        if(WaitingForPlacement == false)
        {
            return false;
        }

        return Mathf.RoundToInt(LastPlaced.transform.position.x) == x &&
               Mathf.RoundToInt(LastPlaced.transform.position.y) == y;

    }
    public void ChechForRotation(Vector3 Position)
    {
        if(LastPlaced != null)
        {
            if(Position == LastPlaced.transform.position)
            {
                Rotate();
            }
        }

    }
    public void Rotate()
    {
        if (WaitingForPlacement)
        {
            LastPlaced.transform.Rotate(0,0,-90,Space.Self);
            LastPlacedData.Rotation = (LastPlacedData.Rotation + 1) % 4;

            int x = Mathf.RoundToInt(LastPlaced.transform.position.x);
            int y = Mathf.RoundToInt(LastPlaced.transform.position.y);

            UpdatePlacementColor(x,y);

            print("Tile is rotating to ccorrect oriantation");
        }
        
    }
    public void UpdatePlacementColor(int x, int y)
    {
        SpriteRenderer Renderer = LastPlaced.GetComponent<SpriteRenderer>();

        bool Valid = ValidRotation(x,y,LastPlacedData);

        if(Valid == true)
        {
            Renderer.color = Softblue;
        } else {
            Renderer.color = Softred;
        }

    }
}
