using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Tilemaps;

public class MenuHelper : MonoBehaviour
{
    [SerializeField]
    private GameObject GeneratorOBJ;
    private TileGenerator tileGenerator;
    [SerializeField]
    private GameObject TileMap;
    private TileLayout tileLayout;
    [SerializeField] GameObject SymbolBG;

    // public string TileID, TileDescription;

    [Header("Interface")]
    [SerializeField] TextMeshProUGUI TXTTileId;
    [SerializeField] TextMeshProUGUI TXTTileDescription;
    [SerializeField] Image IMGTileSprite;
    Image IMGSymbolSprite;

    void Start()
    {
        tileGenerator = GeneratorOBJ.GetComponent<TileGenerator>();
        tileLayout = TileMap.GetComponent<TileLayout>();
        IMGSymbolSprite = SymbolBG.GetComponent<Image>();
    }

    public void GetSetLastTileData(){
        // TileID = tileGenerator.LastPlacedData.Id;
        // TileDescription = tileGenerator.LastPlacedData.Description;

        IMGTileSprite.sprite = tileGenerator.LastPlacedData.Sprite;
        TXTTileId.text = "" + tileGenerator.LastPlacedData.Name;
        IMGSymbolSprite.sprite = tileGenerator.LastPlacedData.Symbol;
        if (string.IsNullOrEmpty(tileGenerator.LastPlacedData.Description)){
            TXTTileDescription.text = "No Description";
        }
        else {
            TXTTileDescription.text = "" + tileGenerator.LastPlacedData.Description;
        }
    }
    public void GetSetLastTileData(int x, int y){
        // Vector3 Position = Positions[i]; // hvis argument er istedet en vector3.
        // int x = Mathf.RoundToInt(Position.x);
        // int y = Mathf.RoundToInt(Position.y);
        TileData tileMoveTo = tileLayout.GetTileAt(x,y);

        if(tileMoveTo != null){
            IMGTileSprite.sprite = tileMoveTo.Sprite;
            TXTTileId.text = "" + tileMoveTo.Name;
            IMGSymbolSprite.sprite = tileMoveTo.Symbol;
            if (string.IsNullOrEmpty(tileMoveTo.Description)){
                TXTTileDescription.text = "No Description";
            }
            else {
                TXTTileDescription.text = "" + tileMoveTo.Description;
            }
        }
    }
}
