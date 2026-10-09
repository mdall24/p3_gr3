using System.Collections.Generic;
using UnityEngine;

public class TileLayout : MonoBehaviour
{
    [SerializeField]
    public List<List<TileData>> Mapping = new List<List<TileData>>();
    public TileData test;



    private void Start()
    {
     for (int x = -10; x <= 10; x++)
        {
            List<TileData> row = new List<TileData>();
            for (int y = -5; y <= 5; y++)
            {
                row.Add(null); // Populate with placeholder data
            }
            Mapping.Add(row);
        }
    }
}
