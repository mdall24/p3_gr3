using UnityEngine;
using System.Collections.Generic;
using Unity.VisualScripting;
using System;

public class TileLayout : MonoBehaviour
{
    public List<List<TileData>> Mapping = new List<List<TileData>>();
    public int GridOffset = 50;
    public int GridSize = 100;

    void Start()
    {
        MakeTheMap();
    }

    void Update()
    {
        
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

    public void RemoveTile(int x, int y)
    {
        int PosX = x + GridOffset;
        int PosY = y + GridOffset;
        Mapping[PosX][PosY] = null;
    }

    public void RemoveTile(String Id)
    {
        
    }

    public bool Occupied(int x, int y)
    {
        if(GetTileAt(x,y) != null)
        {
            return true;
        }
        return false;
    }
}
