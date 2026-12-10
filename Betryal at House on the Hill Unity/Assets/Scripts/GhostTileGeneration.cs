using System.Collections.Generic;
using UnityEngine;

public class GhostTileGeneration : MonoBehaviour
{
    [SerializeField]
    private GameObject GhostPrefap;
    private List<GameObject> GhostTiles = new List<GameObject>();
    private float GhostTimer;
    private float GhostCooldown = 0.2f;

    [SerializeField]
    private TileLayout Map;

    void Start()
    {
        GenerateTile();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SetGhostCount(int number)
    {
        while (GhostTiles.Count < number)
        {
            GenerateTile();
        }

        while(GhostTiles.Count > number)
        {
            int LastIndex = GhostTiles.Count - 1;

            GhostTiles.RemoveAt(LastIndex);
            Destroy(GhostTiles[LastIndex]);
        }

    }
    public void GenerateTile()
    {

        GameObject GhostTile = Instantiate(GhostPrefap);
        GhostTile.SetActive(false);
        GhostTiles.Add(GhostTile);
        /*
        if (GhostPrefap == null)
        {
            print("boooo im a spooky ghost....nvm you didnt add me...stupid");
            return;
        }
        GhostTile = Instantiate(GhostPrefap);
        */
    }

    public void UpdatePosition(int PlayerNumber, int x, int y)
    {
        Vector3 Pos = new Vector3(x, y, 0);

        GhostTiles[PlayerNumber].transform.position = Pos;
    }
    public bool UpdateGhostCycle()
    {
        GhostTimer += Time.deltaTime;

        if(GhostTimer >= GhostCooldown)
        {
            GhostTimer = 0;

            for (int i = 0; i < GhostTiles.Count; i++)
            {
                if (GhostTiles[i].activeSelf == true)
                {
                    TileData Tile = Map.ForcedTile;

                    if(Tile == null)
                    {
                        Tile = Map.RandomFromList();
                    }
                    UpdateGhostSprite(i, Tile);
                }
            }
            return true;
        }
        return false;
    }


    public void UpdateGhostSprite(int PlayerNumber, TileData Tile)
    {
        SpriteRenderer Renderer = GhostTiles[PlayerNumber].GetComponent<SpriteRenderer>();
        Renderer.sprite = Tile.Sprite;   
    }
    public void Visibility(int PlayerNumber, bool boolean)
    {
        GhostTiles[PlayerNumber].SetActive(boolean);
    }
}
