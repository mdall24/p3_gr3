using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UITilesCount : MonoBehaviour
{
    [Header("Informance")]
    [SerializeField] private int TotalTileCount;
    [SerializeField] private int UpperTileCount;
    [SerializeField] private int GroundTileCount;
    [SerializeField] private int BasementTileCount;
    
    [Header("Interface")]
    [SerializeField] TextMeshProUGUI TXTTileCount;
    [SerializeField] TextMeshProUGUI TXTTileCountUpper;
    [SerializeField] TextMeshProUGUI TXTTileCountGround;
    [SerializeField] TextMeshProUGUI TXTTileCountBasement;

    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void GernerateInterface(int Total, int Upper, int Ground, int Basement)
    {
        TotalTileCount = Total + 6;
        UpperTileCount = Upper;
        GroundTileCount = Ground;
        BasementTileCount = Basement;
        UpdateInterface();
    }

    public void CalculateInterface(bool Upper, bool Ground, bool Basement)
    {
        TotalTileCount--;
        if (Upper)
        {
            UpperTileCount--;
        }
        if (Ground)
        {
            GroundTileCount--;
        }
        if (Basement)
        {
            BasementTileCount--;
        }
        UpdateInterface();
    }

    private void UpdateInterface()
    {
    
        // TXTTileCount.text = "Remaning Tiles: " + TotalTileCount;
        // TXTTileCountUpper.text = "Remaning Upper Tiles: " + UpperTileCount;
        // TXTTileCountGround.text = "Remaning Ground Tiles: " + GroundTileCount;
        // TXTTileCountBasement.text = "Remaning Basement Tiles: " + BasementTileCount;
        TXTTileCount.text = "Total: " + TotalTileCount;
        TXTTileCountUpper.text = "Upper: " + UpperTileCount;
        TXTTileCountGround.text = "Ground: " + GroundTileCount;
        TXTTileCountBasement.text = "Basement: " + BasementTileCount;
    }

}
