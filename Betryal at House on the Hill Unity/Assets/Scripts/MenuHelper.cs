using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuHelper : MonoBehaviour
{
    [SerializeField]
    private GameObject GeneratorOBJ;
    private TileGenerator tileGenerator;

    // public string TileID, TileDescription;

    [Header("Interface")]
    [SerializeField] TextMeshProUGUI TXTTileId;
    [SerializeField] TextMeshProUGUI TXTTileDescription;
    [SerializeField] Image IMGTileSprite;

    void Start()
    {
        tileGenerator = GeneratorOBJ.GetComponent<TileGenerator>();
    }

    public void GetSetLastTileData(){
        // TileID = tileGenerator.LastPlacedData.Id;
        // TileDescription = tileGenerator.LastPlacedData.Description;

        IMGTileSprite.sprite = tileGenerator.LastPlacedData.Sprite;
        TXTTileId.text = "" + tileGenerator.LastPlacedData.Id;
        if (string.IsNullOrEmpty(tileGenerator.LastPlacedData.Description)){
            TXTTileDescription.text = "No Description";
        }
        else {
            TXTTileDescription.text = "" + tileGenerator.LastPlacedData.Description;
        }
    }
}
