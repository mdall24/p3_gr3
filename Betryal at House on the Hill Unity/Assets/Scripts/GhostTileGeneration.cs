using UnityEngine;

public class GhostTileGeneration : MonoBehaviour
{
    [SerializeField]
    private GameObject GhostPrefap;
    private GameObject GhostTile;
    private float GhostTimer;
    private float GhostCooldown = 0.2f;

    [SerializeField]

    private FloorMovement FloorMovement;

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

    public void GenerateTile()
    {
        if (GhostPrefap == null)
        {
            print("boooo im a spooky ghost....nvm you didnt add me...stupid");
            return;
        }
        GhostTile = Instantiate(GhostPrefap);
    }

    public void UpdatePosition(int x, int y)
    {
        Vector3 Pos = new Vector3(x,y,0);
        GhostTile.transform.position = Pos;
    }
    public bool UpdateGhostCycle()
    {
        GhostTimer += Time.deltaTime;
        if(GhostTimer >= GhostCooldown)
        {
            GhostTimer = 0;
            UpdateGhostSprite(Map.RandomFromList());
            return true;
        }
        return false;
    }


    public void UpdateGhostSprite(TileData Tile)
    {
        SpriteRenderer Renderer = GhostTile.GetComponent<SpriteRenderer>();
        Renderer.sprite = Tile.Sprite;   
    }
    public void Visibility(bool boolean)
    {
        GhostTile.SetActive(boolean);
    }
}
