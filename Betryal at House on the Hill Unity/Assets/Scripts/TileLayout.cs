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
    public TileData[] BlueprintTiles;
    public List<TileData> Tiles;
    public TileData[] BlueprintsStartingTiles;
    public List<TileData> StartingTiles;
    public UITilesCount UITiles;
    public TileData[] ErrorTiles;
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
            for (int y = 0; y < GridSize; y++)
            {
                Column.Colomn.Add(null);
            }
            Mapping.Add(Column);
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
    public void SetTileAt(int x, int y, TileData Tile)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;

        Mapping[PosX].Colomn[PosY] = Tile;
        Tiles.Remove(Tile);
        UITiles.CalculateInterface(Tile.UpperFloor, Tile.GroundFloor, Tile.Basement);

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
        TileData temp = Mapping[PosX].Colomn[PosY];
        Mapping[PosX].Colomn[PosY] = null;
        Tiles.Add(temp);
    }

    public void RemoveTile(string Id)
    {
        return;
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
