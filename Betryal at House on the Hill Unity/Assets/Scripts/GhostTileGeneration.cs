using UnityEngine;

public class GhostTileGeneration : MonoBehaviour
{
    [SerializeField]
    private GameObject GhostPrefap;
    private GameObject GhostTile;
    private float GhostTimer;
    private float GhostCooldown = 0.2f;

    [SerializeField]
    private TileGenerator TileGenerator;
    void Start()
    {
        GenerateGhostTile();
    }

    // Update is called once per frame
    void Update()
    {
        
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

    public void UpdateGhostPosition(Vector3 Pos)
    {
        GhostTile.transform.position = Pos;
    }
    public bool UpdateGhostCycle()
    {
        GhostTimer += Time.deltaTime;
        if(GhostTimer >= GhostCooldown)
        {
            GhostTimer = 0;
            UpdateGhostSprite();
            return true;
        }
        return false;
    }


    public void UpdateGhostSprite()
    {
        int RandomIndex = Random.Range(0, TileGenerator.Tiles.Count);
        TileData SelectedTile = TileGenerator.Tiles[RandomIndex];
        SpriteRenderer Renderer = GhostTile.GetComponent<SpriteRenderer>();
        Renderer.sprite = SelectedTile.Sprite;
        
    }
    public void VisibilityGhostTile(bool boolean)
    {
        GhostTile.SetActive(boolean);
    }
}
