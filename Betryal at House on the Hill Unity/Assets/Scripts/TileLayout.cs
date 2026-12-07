using UnityEngine;
using System.Collections.Generic;

public class TileLayout : MonoBehaviour
{
    [System.Serializable]
    public class TileColumn
    {
        public List<TileData> Colomn = new List<TileData>();
    }

    public List<TileColumn> Mapping = new List<TileColumn>();
    
    public class VisualColumn
    {
        
        public List<GameObject> Objects = new List<GameObject>();
    }

    public List<VisualColumn> VisualMapping = new List<VisualColumn>();
    public TileData[] BlueprintTiles;
    public List<TileData> Tiles;
    public TileData[] BlueprintsStartingTiles;
    public List<TileData> StartingTiles;
    public UITilesCount UITiles;
    public TileData[] ErrorTiles;
    public TileData ForcedTile;
    public int GridOffset;
    public int GridSize;



    void Start()
    {
        MakeTheMap();
        DublicateData();
        GernerateInterfaceData();
    }
    void DublicateData()
    {
        for (int x = 0; x < BlueprintTiles.Length; x++)
        {
            Tiles.Add(Instantiate(BlueprintTiles[x]));
        }
        for (int x = 0; x < BlueprintsStartingTiles.Length; x++)
        {
            StartingTiles.Add(Instantiate(BlueprintsStartingTiles[x]));
        }
    }
    public void MakeTheMap()
    {   
        for (int x = 0; x < GridSize; x++)
        {
            
            TileColumn Column = new TileColumn();
            VisualColumn Visual = new VisualColumn();
            for (int y = 0; y < GridSize; y++)
            {
                Column.Colomn.Add(null);
                Visual.Objects.Add(null);
            }
            Mapping.Add(Column);
            VisualMapping.Add(Visual);
        }
    } 
    
    private void GernerateInterfaceData()
    {
        int ValidUpper = 0;
        int ValidGround = 0;
        int ValidBasement = 0;
        foreach (TileData Tile in Tiles)
        {
            if (Tile.UpperFloor)
            {
                ValidUpper++;
            }
            if (Tile.GroundFloor)
            {
                ValidGround++;
            }
            if (Tile.Basement)
            {
                ValidBasement++;
            }

        }
        print( ValidUpper + " " + ValidGround + " " + ValidBasement);
        UITiles.GernerateInterface(Tiles.Count, ValidUpper, ValidGround, ValidBasement);
    }
    public void SetTileAt(int x, int y, TileData Tile, GameObject Visual)
    {
         SetTileAt(x, y, Tile, Visual, true);
    }

    public void SetTileAt(int x, int y, TileData Tile, GameObject Visual, bool UI)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        Mapping[PosX].Colomn[PosY] = Tile;
        VisualMapping[PosX].Objects[PosY] = Visual;
        

        Tile.pos = new Vector3(x, y, 0);

        UpdateVisual(x,y);

        Visual.GetComponent<SpriteRenderer>().color = Color.white;

        if(Tile == ForcedTile)
        {
            ForcedTile = null;
            UI = false;
        }

        Tiles.Remove(Tile);

        if(UI == true){
        UITiles.CalculateInterface(Tile.UpperFloor, Tile.GroundFloor, Tile.Basement);
        }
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

        return Mapping[PosX].Colomn[PosY];

    }

    public void RemoveTile(int x, int y)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        TileData Tile = Mapping[PosX].Colomn[PosY];
        GameObject visual = VisualMapping[PosX].Objects[PosY];

        Destroy(visual);
        Mapping[PosX].Colomn[PosY] = null;
        VisualMapping[PosX].Objects[PosY] = null;
    }

    public void RemoveTile(string Id)
    {
        return;
    }

    public void MoveTile(int OldX, int OldY, int NewX, int NewY)
    {
        TileData Tile = GetTileAt(OldX, OldY);

        if (Tile == null)
        {
            print("i dont know if you have some kind of super power, but its pretty hard to move nothing wouldnt you say?");
        }

        int OldPosX = OldX + GridOffset;
        int OldPosY = OldY + GridOffset;

        GameObject Visual = VisualMapping[OldPosX].Objects[OldPosY];

        RemoveTile(OldX, OldY);
        if (Occupied(NewX, NewY))
        {
            RemoveTile(NewX,NewY);
        }

        SetTileAt(NewX, NewY, Tile, Visual);
    }

    public bool ForceTile(int x, int y)
    {
        TileData Tile = GetTileAt(x, y);

        if (Tile == null || ForcedTile != null)
        {
            return false;
        }

        ForcedTile = Tile;

        RemoveTile(x, y);

        return true;
    }

    public void UpdateVisual(int x, int y)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        TileData Tile = Mapping[PosX].Colomn[PosY];
        GameObject Visual = VisualMapping[PosX].Objects[PosY];

        if (Tile == null || Visual == null)
        {
            return;
        }

        Visual.transform.position = Tile.pos;
        Visual.transform.rotation = Quaternion.Euler(0,0,-90 * Tile.Rotation);

    }

    public void UpdateVisual()
    {
        for (int x = 0; x < GridSize; x++)
        {
            for (int y = 0; x < GridSize; x++)
            {
                if (Mapping[x].Colomn[y] != null)
                {
                    int WorldX = x - GridOffset;
                    int WorldY = y - GridOffset;

                    UpdateVisual(WorldX, WorldY);
                }
                
            }

        }


    }

    public bool Occupied(int x, int y)
    {
        if(GetTileAt(x,y) != null)
        {
            return true;
        }
        return false;
    }
    
    public TileData RandomFromList()
    {

        int RandomIndex = Random.Range(0, Tiles.Count);
        return Tiles[RandomIndex];
    }
    

    public TileData RandomFromList(TileData.Core Floor)
    {
        if (ForcedTile != null)
        {
            return ForcedTile;
        }

        List<TileData> ValidTiles = new List<TileData>();
        foreach (TileData Tile in Tiles)
        {
            if(CheckFloorPositioning(Tile, Floor))
            {   
                ValidTiles.Add(Tile);
            }   
        }
        
        if (ValidTiles.Count == 0)
        {
            print("This floor is so fat that i ran out of possible tiles to generate here");
            return null;
        }
        int RandomIndex = Random.Range(0, ValidTiles.Count);
        return ValidTiles[RandomIndex];
    }

    public TileData RandomNearBorder(TileData.Core Floor)
    {

     if (ForcedTile != null)
        {
            return ForcedTile;
        }

        List<TileData> ValidTiles = new List<TileData>();
        foreach (TileData Tile in Tiles)
        {
            if(CheckFloorPositioning(Tile, Floor))
            {   
                if (CheckManyDoors(Tile)){
                    ValidTiles.Add(Tile); 
                }
            }   
        }
        
        if (ValidTiles.Count == 0)
        {
            ValidTiles.Add(ErrorTiles[1]);
        }
        
        int RandomIndex = Random.Range(0, ValidTiles.Count);
        return ValidTiles[RandomIndex];
    }

    public bool CheckFloorPositioning(TileData Tile, TileData.Core Floor)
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

    public bool CheckManyDoors(TileData Tile)
    {
        if (Tile.DoorCount == 2)
        {
            if (Tile.NDoor && Tile.SDoor)
            {
                return false;
            }

            if (Tile.EDoor && Tile.WDoor)
            {
                return false;
            }
        }
        return true;
    }
}
