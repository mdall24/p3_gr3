using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class TileGenerator : MonoBehaviour
{
    public List<TileData> Tiles;
    public TileData[] StartingTiles;
    public GameObject TilePrefap;
    public GameObject LastPlaced;
    public TileData LastPlacedData;
    public bool WaitingForPlacement = false;

    public GameObject GhostPrefap;
    private GameObject GhostTile;
    private float GhostTimer;
    private float GhostCooldown = 0.2f;

    public List<List<TileData>> Mapping = new List<List<TileData>>();
    public int GridOffset = 50;
    public int GridSize = 100;

    private Color Softgreen = new Color(0.4f, 0.8f, 0.4f, 1f);
    private Color Softred = new Color(0.9f, 0.4f, 0.4f, 1f);
   
    private void Start()
    {   
        MakeTheMap();
        GenerateStartingTiles();
        GenerateGhostTile();    
    }
    public void Update()
    {
        Vector3 MousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        MousePos.z = 0;
        int PosX = Mathf.RoundToInt(MousePos.x);
        int PosY = Mathf.RoundToInt(MousePos.y);

        Vector3 MousePosition = new Vector3(PosX, PosY, 0);
        bool IsOccupied = Occupied(PosX,PosY);

        if (WaitingForPlacement)
        {   
            GhostTile.SetActive(false);

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                if(IsPendingAt(PosX,PosY))
                {
                    Rotate();
                }
            }

            if (Mouse.current.rightButton.wasPressedThisFrame)
            {
                ConfirmPlacement();
            }

        } 
        else 
        {
            if (IsOccupied)
            {
                GhostTile.SetActive(false);
            }
            else
            {
                GhostTile.SetActive(true);
                GhostTile.transform.position = MousePosition;
            }
        
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsOccupied)
            {
                ChechForRotation(MousePosition);
                return;
            }
        
            GenerateRandomTile(PosX, PosY);
        }

        UpdateGhostCycle();
        }
    }
    
    public void MakeTheMap()
    {   
        for (int x = 0; x < GridSize; x++)
        {
            List<TileData> Column = new List<TileData>();
            for (int y = 0; y < GridSize; y++)
            {
                Column.Add(null);
            }
            Mapping.Add(Column);
        }
    } 
    public void SetTileAt(int x, int y, TileData Tile)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        Mapping[PosX][PosY] = Tile;
    }
    public TileData GetTileAt(int x, int y)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        if (PosX < 0 || PosX >= GridSize ||
            PosY < 0 || PosY >= GridSize)
        {
            return null;
        }

        return Mapping[PosX][PosY];

    }
    public TileData.Core CalculateFloor(int x, int y)
    {
        TileData North = GetTileAt(x, y + 1);
        TileData East = GetTileAt(x + 1, y);
        TileData South = GetTileAt(x, y - 1);
        TileData West = GetTileAt(x - 1, y);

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

    public bool HasDoorOnSide(TileData Tile, int Side, int Rotation)
    {   
        int OriginalRotation = (Side - Rotation + 4) % 4;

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
        TileData North = GetTileAt(x, y + 1);
        TileData East = GetTileAt(x + 1, y);
        TileData South = GetTileAt(x, y - 1);
        TileData West = GetTileAt(x - 1, y);

        if (North != null &&
        HasDoorOnSide(North, 2, North.Rotation))
        {
            return true;
        }
        if (East != null &&
        HasDoorOnSide(East, 3, East.Rotation))
        {
            return true;
        }
        if (South != null &&
        HasDoorOnSide(South, 0, South.Rotation))
        {
            return true;
        }
        if (West != null &&
        HasDoorOnSide(West, 1, West.Rotation))
        {
            return true;
        }

        return false;
    }
    public bool DoorConnection(TileData Tile, int x, int y, int Rotation)
    {
        TileData North = GetTileAt(x, y + 1);
        TileData East = GetTileAt(x + 1, y);
        TileData South = GetTileAt(x, y - 1);
        TileData West = GetTileAt(x - 1, y);

        if (North != null &&
        HasDoorOnSide(North, 2, North.Rotation) &&
        HasDoorOnSide(Tile, 0, Rotation))
        {
            return true;
        }
        if (East != null &&
        HasDoorOnSide(East, 3, East.Rotation) &&
        HasDoorOnSide(Tile, 1, Rotation))
        {
            return true;
        }
        if (South != null &&
        HasDoorOnSide(South, 0, South.Rotation) &&
        HasDoorOnSide(Tile, 2, Rotation))
        {
            return true;
        }
        if (West != null &&
        HasDoorOnSide(West, 1, West.Rotation) &&
        HasDoorOnSide(Tile, 3, Rotation))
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

        Tiles.Remove(LastPlacedData);
        SetTileAt(x,y, LastPlacedData);

        LastPlaced.GetComponent<SpriteRenderer>().color = Color.white;
        print("Generated Tile:" + LastPlacedData.Id + " At position: (" + x + ", " + y + ")");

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
    
    public void GenerateStartingTiles()
    {
        for (int i = 0; i < StartingTiles.Length; i++){
            TileData StartTile = StartingTiles[i];
            GameObject NewTile = Instantiate(TilePrefap);

            SpriteRenderer Renderer = NewTile.GetComponent<SpriteRenderer>();
            Renderer.sprite = StartTile.Sprite;
            
            switch(StartTile.Id){
                case "Tile_005":
                    NewTile.transform.position = new Vector3(6,2,0);
                    break;

                case "Tile_019a":
                    NewTile.transform.position = new Vector3(1,-2,0);
                    break;

                case "Tile_019b":
                    NewTile.transform.position = new Vector3(0,-2,0);
                    break;
                
                case "Tile_019c":
                    NewTile.transform.position = new Vector3(-1,-2,0);
                    break;

                case "Tile_019d":
                    NewTile.transform.position = new Vector3(2,-2,0);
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
            SetTileAt(PosX, PosY, StartTile);
        }
    }
    public void GenerateRandomTile(int x, int y)
    {
        if(WaitingForPlacement)
        {
            print("You dont have the braincells for multitasking....Finish your other task first");
            return;
        }

        if(Tiles.Count <= 0)
        {
            print("All tiles have been placed inside the house.... or there was no to begin with");
            return;
        }

        TileData.Core Floor = CalculateFloor(x,y);

        if(Floor == TileData.Core.Unknown)
        {
            print("You little shit.. trying to place me outside a floor");
            return;
        }

        if(HasNeighborDoor(x,y) == false)
        {
            print("THERE IS NO DOORWAY");
            return;
        }

        List<TileData> ValidTiles = new List<TileData>();

        foreach (TileData Tile in Tiles)
        {
            if (CanPlaceHere(Tile, Floor))
            {
                ValidTiles.Add(Tile);

            }   
        }

        if (ValidTiles.Count == 0)
        {
            print("This floor is so fat that i ran out of possible tiles to generate here");
            return;
        }

        int RandomIndex = Random.Range(0, ValidTiles.Count);
        TileData SelectedTile = ValidTiles[RandomIndex];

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

        UpdatePlacementColor(x,y);
    }
    
    public void GenerateGhostTile()
    {
        if (GhostPrefap == null)
        {
            print("boooo im a spooky ghost....nvm you didnt add me...stupid");
            return;
        }
        GhostTile = Instantiate(GhostPrefap);
    }
    public void UpdateGhostCycle()
    {
        GhostTimer += Time.deltaTime;

        if(GhostTimer >= GhostCooldown)
        {
            GhostTimer = 0;
            
            if(Tiles.Count != 0)
            {
                int RandomIndex = Random.Range(0, Tiles.Count);
                TileData SelectedTile = Tiles[RandomIndex];
                SpriteRenderer Renderer = GhostTile.GetComponent<SpriteRenderer>();
                Renderer.sprite = SelectedTile.Sprite;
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
    public bool Occupied(int x, int y)
    {
        if(GetTileAt(x,y) != null)
        {
            return true;
        }
        return false;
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
        LastPlaced.transform.Rotate(0,0,-90,Space.Self);
        LastPlacedData.Rotation = (LastPlacedData.Rotation + 1) % 4;

        int x = Mathf.RoundToInt(LastPlaced.transform.position.x);
        int y = Mathf.RoundToInt(LastPlaced.transform.position.y);

        UpdatePlacementColor(x,y);

        print("Tile is rotating to ccorrect oriantation");
    }
    public void UpdatePlacementColor(int x, int y)
    {
        SpriteRenderer Renderer = LastPlaced.GetComponent<SpriteRenderer>();

        bool Valid = ValidRotation(x,y,LastPlacedData);

        if(Valid == true)
        {
            Renderer.color = Softgreen;
        } else {
            Renderer.color = Softred;
        }

    }
    public bool CanPlaceHere(TileData Tile, TileData.Core Floor)
    {
        switch (Floor)
        {
            case TileData.Core.Unknown:
                return false;

            case TileData.Core.BasementCore:
                return Tile.Basement;

            case TileData.Core.GroundFloorCore:
                return Tile.GroundFloor;

            case TileData.Core.UpperFloorCore:
                return Tile.UpperFloor;
        }

    return false;
    }
}
