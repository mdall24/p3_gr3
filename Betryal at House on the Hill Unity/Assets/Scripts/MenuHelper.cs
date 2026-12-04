using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuHelper : MonoBehaviour
{
    [SerializeField]
    private GameObject GeneratorOBJ;
    private TileGenerator tileGenerator;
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
}
